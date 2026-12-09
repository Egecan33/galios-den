# Gabalio's Den: base game rules

*Formerly "Galio's Den". Code names such as `GaliosDen`, `Balance` and `EnemyKind.Galio` keep the old spelling.*

These are the base rules of the first edition. The Java console game (`java/`) implements them as written. The Unity game's core (`unity/Assets/GaliosDen/Scripts/Core`) still holds the same formulas in `Balance` and the same enemy roster in `EnemyCatalog`, and builds the larger game on top of them. The domain vocabulary (Run, Floor, Encounter, Hero, Enemy, Loot, Potion, Gold) is the same in both, so a class in one edition has a counterpart in the other.

The Unity game's own rules (the turn-based timing duel, the family, classes, genes, gear and the rest) are in [`unity/DESIGN.md`](../unity/DESIGN.md). Where the two disagree, `DESIGN.md` is the rule for the Unity game, and this file is the rule for the Java game. [What the Unity game changes](#what-the-unity-game-changes) lists the differences.

All randomness goes through one seedable random source, so a seed and an input sequence always replay the same run.

## Run

- A run starts on floor 1, encounter 1, with a full-health hero.
- `depth` is the number of encounters started in this run, counting from 1. It drives scaling and replaces the original `gameCount`.
- A floor has 5 encounters. On every third floor (3, 6, 9, ...) the fifth encounter is a boss. In the console edition it is always Gatekeeper Galio. The first Unity edition rotated four bosses (see [Bosses](#bosses-first-unity-edition)); the Unity game now has its own boss table.
- After the last encounter of a floor the player chooses:
  - **Descend**: go on to the next floor.
  - **Escape**: leave the den. The run's gold is banked and the run ends as `Escaped`.
- When hero HP reaches 0 the run ends as `Fallen`. The run's gold is lost: "No loot for whom does not exist."
- The best banked score is kept across runs.

## Hero

| Stat | Value |
| --- | --- |
| Max HP | 100 |
| Starting health potions | 3 |
| Starting rage potions | 0 |
| Attack roll | uniform integer in `[8, 42 + depth / 3]` (integer division) |

- **Health potion**: heals `40 + 19 * (depth / 3)` HP, capped at max HP. Drinking at full HP is refused and the potion is kept.
- **Rage potion** (the "attack potion" from the original to-do list): adds 3 rage charges. While the hero has charges, each attack that lands deals double damage and uses one charge.

## Enemies

| Kind | HP | Attack roll | Gold on kill |
| --- | --- | --- | --- |
| Common | uniform `[20 + depth, 82 + 2 * depth]` | uniform `[6, 26 + depth]` | `10 * floor` |
| Gold Rat | as Common | as Common | `30 * floor` |
| Servant of Galio | as Common | as Common | `10 * floor` |
| One-Hit Monk | 1 | `5 * (floor + 1)^2` (fixed) | `50 * floor` |
| Gatekeeper Galio (boss) | `185 + 5 * depth + 75 * servantsMet` | uniform `[10, 23 + 2 * depth]` | `150 * floor` |
| Other bosses (Unity) | Galio's, scaled by the boss's HP trait | Galio's, scaled by its attack trait | `150 * floor` |

- **Servant of Galio**: each one met makes the next Gatekeeper Galio stronger by 75 HP. The count resets once that Galio appears, so only servants met since the previous Galio count. This fixes the original `galioHealth = +75` bug, which set the HP to 75 instead of adding.
- **One-Hit Monk** replaces the original "One Punch Man". It has 1 HP and a crushing counter.
- Encounter picks, per slot that is not the boss:
  - Floor 1 uses only Common enemies, Gold Rat included, so the first floor is safe to learn on.
  - From floor 2 on: 8% One-Hit Monk, 10% Servant of Galio, otherwise a random Common enemy.

### Common roster

The original roster, curated. Third-party characters and one slur were removed or renamed.

| Name | Archetype |
| --- | --- |
| Skeletons, Baby Zombie, Zombie, Ghoul, Vampire | undead |
| Raging Warrior, Faceless Assassin, Slasher, Warden, Con-man, Wanderer, Yourself but Better | humanoid |
| Wisp, Phantom, Dancing Demons | spirit |
| Shock Wizard, Earth Wizard, Fire Wizard, Windcaster Wizard | caster |
| Craving Giant Rat, Silver Rat, Gold Rat | rat |
| Oversized Spider | spider |
| Ninja Flamingo, Giant Penguin | bird |
| Hungry Cyclops, Grump, Mutant | brute |

The archetype decides the enemy's model in the Unity edition.

## Loot

Rolled after every kill, independently:

- Health potion: `max(10, 47 - 2 * (depth / 3))` percent.
- Rage potion: 12 percent.

## Combat: console edition (turn-based)

Each turn the player picks one action:

1. **Attack**: the hero deals an attack roll (doubled while raging) and the enemy hits back at the same moment with its attack roll. If the hero's HP drops to 0 or below, the run ends as Fallen, even if the enemy died in the same exchange.
2. **Drink health potion**: no retaliation.
3. **Drink rage potion**: no retaliation.
4. **Run**: skip the encounter with no gold and no loot. It still counts toward floor progress. You cannot run from Gatekeeper Galio.
5. **Beg forgiveness** (Galio only): 50% mercy (escape and bank the run's gold), 50% death.

## Combat: first Unity edition (one-tap timing)

The first Unity edition judged one tap per attack. The Unity game no longer plays this way: it plays the turn loop in `DESIGN.md`. The timing code is still in Core (`Balance`, `TimingJudge`, the clock-driven `Duel`) because the first edition's tests keep using it, and the numbers below are the ones in that code.

The enemy winds up an attack. A ring shrinks onto it and closes at the impact moment.

- Base windup length: `max(0.55, 1.2 - 0.035 * (depth - 1))` seconds. Each character scales and colours it with its traits (next section). A heavy slam is shown with a red ring and deals 1.5x damage if it lands.
- Between swings the enemy recovers for 0.55 s, and a new enemy walks in for 0.9 s. Taps during those pauses are ignored.
- The tap is judged by `delta = tapTime - impactTime`:

| Judgement | Window | Result |
| --- | --- | --- |
| Perfect | `abs(delta) <= 0.075 s` | 2x attack roll (crit), enemy attack parried |
| Good | `-0.20 <= delta < -0.075` or `0.075 < delta <= 0.12` | 1x attack roll, enemy attack parried |
| Whiff | tap earlier than `-0.20` | hero misses and takes the enemy's attack roll |
| Late | no tap by `+0.12` | hero takes the enemy's attack roll |

- Rage doubles any landed strike, on top of a crit.
- Health and rage potions are one-tap buttons and never cost a turn.
- A darbuka keeps time during a windup: *dum* as it starts, *tek* at one third and two thirds, the strike on the fourth beat. A player who loses the ring can play by ear.

### Character traits (first Unity edition)

Every enemy has a trait. The console edition keeps the original rules and ignores traits. Traits change how a swing is planned or how a hit is resolved. The Unity game still uses the same trait data for these 28 enemies and the Servant and Monk, and adds move sets on top (see `DESIGN.md`).

| Trait | Effect |
| --- | --- |
| Windup scale | Multiplies the base windup. Never shorter than 0.45 s. |
| Jitter | Each windup is randomly up to ±N% longer or shorter. |
| Feint | N% of swings stop at 55% of the windup, before the Good window opens. A tap then is a Whiff. The real swing follows at 0.65x windup. |
| Hidden ring | On N% of swings the ring fades out halfway through the windup. |
| Heavy slam | N% of swings are heavy slams (red ring, 1.5x damage). |
| Combo | Every swing is followed by a quick twin at 0.65x windup. |
| Armor | A Good hit deals only N% of its damage. A Perfect deals full damage. |
| Dodge | A Good hit counts as a Whiff N% of the time. |
| Thorns | A Good hit pricks the hero for `3 + depth / 3` HP. |
| Regen | Heals N% of max HP at the start of each windup. |
| Vampiric | Heals by the damage it deals to the hero. |
| Stats | Scales the enemy's HP and attack rolls. |

| Enemy | Trait | Tuning |
| --- | --- | --- |
| Skeletons | BONE SPIKES | thorns |
| Baby Zombie | TINY | windup 0.8, HP 0.6 |
| Zombie | SHAMBLING | windup 1.3, attack 1.25 |
| Ghoul | MENDING | regen 6% |
| Vampire | VAMPIRIC | vampiric |
| Raging Warrior | BERSERK | heavy 35% |
| Faceless Assassin | UNSEEN | hidden 50%, windup 0.9 |
| Slasher | FRENZY | combo, attack 0.85 |
| Warden | ARMORED | armor 50% |
| Con-man | TRICKSTER | feints 35% |
| Wanderer | WEARY | windup 1.15, HP 0.85 |
| Yourself but Better | MIRROR | dodge 25%, attack 1.1 |
| Wisp | FLICKER | hidden 60%, HP 0.7 |
| Phantom | INTANGIBLE | dodge 35% |
| Dancing Demons | OFF-BEAT | jitter 30% |
| Shock Wizard | STATIC | windup 0.75 |
| Earth Wizard | BEDROCK | windup 1.15, HP 1.4 |
| Fire Wizard | INFERNO | HP 0.8, attack 1.35 |
| Windcaster Wizard | GUSTY | jitter 20%, feints 20% |
| Craving Giant Rat | GNAWING | combo, HP 1.2 |
| Silver Rat | SLIPPERY | windup 0.85, dodge 25% |
| Gold Rat | GREEDY | windup 0.85, triple gold |
| Oversized Spider | AMBUSH | hidden 35%, feints 15% |
| Ninja Flamingo | NINJA | windup 0.7, dodge 15% |
| Giant Penguin | BELLY SLIDE | windup 1.2, heavy 30% |
| Hungry Cyclops | SMASH | heavy 40%, HP 1.2, attack 1.2 |
| Grump | SULKING | windup 1.2, regen 5% |
| Mutant | UNSTABLE | jitter 25%, thorns, heavy 15% |
| Servant of Galio | DEVOTED | feeds the next boss +75 HP |
| One-Hit Monk | ONE PUNCH | dodge 100%: only a Perfect lands |

### Bosses (first Unity edition)

In the first edition, boss floors cycle through four bosses: floor 3 Gatekeeper Galio, floor 6 the Hexmother, floor 9 the Bone Colossus, floor 12 the Shade Knight, then Galio again on floor 15. Boss HP is `round((185 + 5 * depth) * hpScale) + 75 * servantsMet`. Servants met since the last boss of any kind feed the next boss. Every boss pays `150 * floor` gold.

| Boss | Trait | Tuning | How to beat it |
| --- | --- | --- | --- |
| Gatekeeper Galio | GATEKEEPER | windup 1.15, heavy 33% | Read the red ring |
| The Hexmother | HEXER | feints 45%, HP 0.85 | Wait out the fake swing, then be quick |
| Bone Colossus | COLOSSAL | windup 1.3, armor 50%, heavy 20%, HP 1.25, attack 1.1 | Slow, so aim for Perfects |
| The Shade Knight | SHADOW | ring always hidden, combo, attack 1.1 | Count the darbuka |

### Meta progression (first Unity edition)

In the first edition, banked gold was spent between runs on three upgrades. The Unity game replaced them with the Manor (`DESIGN.md`): Sword became the Forge, Heart the Infirmary and Flask the Apothecary, with new costs, and a save from before the change is mapped across.

| Upgrade | Effect per level | Max level |
| --- | --- | --- |
| Sword | +3 to both ends of the attack roll | 5 |
| Heart | +15 max HP | 5 |
| Flask | +1 starting health potion | 3 |

Cost of the next level in the first edition: `60, 150, 300, 600, 1000`.

## What the Unity game changes

The Unity game keeps the base formulas as its starting table and scales them for its turn loop. Verified against `Balance.cs`, `DenBalance.cs` and `DESIGN.md`:

| Rule | Base (this file) | Unity game |
| --- | --- | --- |
| Combat | One exchange per encounter in the console; one timed tap per attack in the first Unity edition | The enemy throws a combo of 1 to 4 attacks. Each is answered by a parry (tap) or a dodge (swipe) according to its pattern. A fully parried combo staggers the enemy. On the hero's turn a chain of beat-timed swipes hits back. 14 attack patterns in all |
| Hero | One hero, 100 HP, 3 health potions | One heir at a time with a class (HP 100, 100, 125, 125, 125), 0 to 3 genes, the Manor, heirlooms and gear |
| Enemy HP and attack | `Balance` | `DenBalance` multiplies them: common HP 2.67x (+1.6% per floor), common attack 1.27x, boss HP 2.75x, boss attack 2.21x, then a per-boss and per-enemy factor |
| Gold and potions | `Balance` | Kill and room gold 0.14x, potion drops 0.3x, potion heal 0.6x |
| Bosses | Galio only (console) | Gatekeeper Galio (floor 3), the Hexmother (6), the Bone Colossus (9), the Shade Knight (12), the First Keeper (15) and a secret sixth boss |
| Roster | 28 common enemies, Servant, Monk | 48 common enemies in five biomes, the Servant, the Monk, the Fallen Kin and elites |
| Between runs | Sword, Heart, Flask | The Manor, heirlooms, Den Curses, the Pact of Damnation, gear and the family |

Classic mode in the Unity game uses the first edition's roster, with Strike and Heavy attacks only, Gatekeeper Galio on every third floor, and the Monk and the Servant from floor 2, on the turn loop and the den's scaling.
