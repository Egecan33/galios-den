# Gabalio's Den: Bloodline design

This is the design of the Unity edition after the Bloodline update. It is the contract the code follows: numbers here are the numbers in `Balance` and the catalogs. The base rules shared with the Java edition stay in [`docs/GAME_RULES.md`](../docs/GAME_RULES.md).

## Pillars

1. **Defend, then strike.** A fight is a dance of turns. On the enemy's turn it throws a combo, and you answer each attack: **parry** (tight timing) or **dodge** (wider and safe). What works depends on the attack, and so on the enemy. Parry the whole combo and you **counter**. On your turn you swing an attack chain on the beat, and every Perfect is a crit. Patterns, minigames and genes change how you answer, never this rhythm.
2. **Every pattern says what it wants.** As an attack starts, its verb and icon appear over the enemy: TAP, HOLD, SWIPE ←, MASH, WIGGLE, TRACE, REPEAT, DODGE, FLICK, HIT THE SPOT. The first time a family meets a pattern, the game pauses, shows a one-line card, then plays that attack at 60% speed with no damage.
3. **The family is the save file.** You never play the same hero twice. Each heir is a person with a class, genes you can see on their body, and a story written into the family tree when they fall or escape.
4. **Know when to leave.** The original game's tension stays: gold you carry is lost if you fall, and banked only if you escape at a floor gate.

## Session shape

| Time | What the player does |
| --- | --- |
| 30 s | One encounter: 3 to 6 attacks |
| 4 to 8 min | One heir's run: a few floors, an event room, maybe a boss, then escape or fall |
| 1 to 3 h | Unlock classes, beat the first two bosses, grow the manor, generation 10 |
| 6 to 15 h | Manor maxed (about 75 runs), all four bosses and heirlooms, every pattern and minigame mastered, the Deep |
| Days | Den Curses (eight difficulty modifiers), daily dens, feats, codex completion, deepest-floor records |

## The combat loop

An encounter repeats one **exchange** until someone falls:

1. **Enemy turn.** The enemy throws a combo: 1 attack on the first floor of a biome, 1 to 2 on the second, 1 to 3 on the third, up to 4 for bosses and the Deep. The attacks come from its move set, 0.35 s apart. Each attack is a challenge, and its verdict says how the hero answered it:
   - **Parry.** Perfect or Good timing. No damage. A Perfect parry adds 2 Focus, a Good one adds 1.
   - **Dodge.** No damage, or chip damage for projectiles. A perfectly timed dodge adds 1 Focus. A dodge breaks the counter.
   - **Hit.** Whiff or Late. The hero takes the incoming scale times the enemy's attack roll.
2. **Stagger.** If every attack of the combo was parried, the enemy reels for 2.4 s (divided by speed). Slash freely: every swipe in any direction is a slash for 0.35x an attack roll, up to 8. A **finisher** of three arrows shows over the enemy. Swipe them in order inside the window and the finisher lands for 1.5x a roll, or 2.5x if every parry was Perfect. A stagger can finish the enemy. It is the reward for reading a combo, and the loudest moment of a fight.
3. **Hero turn.** A **slash chain**: beat markers, each with an arrow (← → ↑ ↓), slide to a strike line at the darbuka's tempo. Swipe the arrow's way as each one arrives. The right way with Perfect timing is a crit (2x). The right way with Good timing is a hit (1x). The wrong way or a miss does nothing. Each hit deals half an attack roll. The chain is 3 beats long: the Duelist swings 4 light beats, the Brute 2 heavy beats (always ↓, a chop) at 1.5x each. Mirror-Handed mirrors the arrows. Some enemies expose a **weak spot** instead: tap it for 2.5x in the core, 1x in the ring. When Focus is full, the ability button replaces the chain with the class ability.

Swipes are sword strokes: on the hero's turn a swipe is a slash, on the enemy's turn it is a dodge. Taps are parries and precise hits.

Gene and class effects on damage apply to counters, chain hits and abilities alike.

### How each attack is answered

| Attack | Parry | Dodge | Tell |
| --- | --- | --- | --- |
| Strike, Shadow, Feint, Twin | TAP at impact | SWIPE any way, window -0.30 to +0.15 s (x dodge scale) | white ring |
| Heavy Slam | cannot be parried: a tap is a hit at 1.5x | SWIPE | **red** ring |
| Charge | HOLD, release on the line | cannot be dodged: a swipe is a hit | **gold** bar |
| Sweep | cannot be parried | SWIPE the way the arrow points; ↑ means jump | arrow |
| Flurry | meter full | meter at least 60% | jabs |
| Grapple | free in the first half of the time | free in time | hands |
| Sigil | Perfect trace: the spell is reflected | Good trace: dispelled | glyph |
| Chant | Perfect rhythm | Good rhythm | drum pips |
| Volley | cannot be parried | 0 hits, or 1 hit with 0.35 chip | lane markers |
| Bomb | FLICK it back: it also hits the enemy for 0.5x a roll | cannot be dodged | lit fuse |

So enemies feel different. A Volley archer can never be countered. A Charge brute must be met head-on. Learning a boss means learning its combos.

## Gameplay mechanics

### Attack patterns (14)

Every pattern produces one or more verdicts: a `StrikeJudgement`, a `DefenseKind` (Parry, Dodge or None), an incoming damage scale (how much of the enemy's attack roll the hero takes) and an outgoing scale. In the table below, Perfect and Good map to Parry or Dodge as listed in "How each attack is answered". Weak Spot is not an enemy attack: it belongs to the hero's turn.

| # | Pattern | Verb | Input | Perfect | Good | Fail |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Strike | TAP | Tap as the ring closes | within the Perfect window | within the Good window | early tap: Whiff; no tap: Late |
| 2 | Heavy Slam | SWIPE | As Strike, red ring: swipe to dodge; a tap is a hit | dodge as Strike | dodge as Strike | takes 1.5x |
| 3 | Feint | WAIT… TAP | The ring breaks at 55%: do not tap. A quick real swing (0.65x windup) follows | as Strike on the real swing | as Strike | any tap during the fake: Whiff |
| 4 | Shadow Strike | TAP | The ring fades halfway; follow the darbuka | as Strike | as Strike | as Strike |
| 5 | Twin Strike | TAP TAP | Two rings back to back; each is judged and resolved on its own | per ring | per ring | per ring |
| 6 | Charge | HOLD | Press and hold while the bar fills, release on the line | release within 1.2x the Perfect window | release within 1.2x the Good window | release early: Whiff; never pressed or held too long: Late (1.3x) |
| 7 | Sweep | SWIPE ← → ↑ ↓ | Swipe the way the arrow points as it lands | right direction, within 0.10 s of impact | right direction, from 0.40 s before to 0.15 s after (stretched like every dodge window: Lightfoot, Heavy Step, Sparrow, Giant) | wrong direction: Whiff; nothing: Late |
| 8 | Flurry | MASH | Tap fast; every tap fills the guard meter (10 taps in 2.0 s) | meter full | meter at least 60% | Late, taking 1x scaled by the unfilled part |
| 9 | Grapple | WIGGLE | Tap left and right halves of the screen in turn; 10 alternating taps in 2.6 s | free in the first half of the time | free in time | Late, 1.3x |
| 10 | Sigil | TRACE | Draw the glyph through its dots, in order, before the spell lands (2.8 s) | done with 40% of the time left | done in time | Late, 1.2x. Lifting the finger restarts the glyph |
| 11 | Chant | REPEAT | The enemy plays a 3 to 5 beat rhythm, then you tap it back. The first tap anchors | mean error ≤ 0.06 s | ≤ 0.14 s | a worse rhythm: Whiff; no taps in time: Late |
| 12 | Volley | DODGE | Drag the hero between three lanes. Telegraphed bolts land 0.7 s after their marker | no hits | one hit (0.35x chip damage). A Volley is dodged, so it is never countered | Late, 0.35x per hit |
| 13 | Bomb | FLICK | Press on the lobbed bomb and swipe up to send it back | flicked in the red zone (last 35% of the flight) | flicked earlier. Sent back, it hits the enemy for 0.5x a roll either way | Late, 1.4x (it blows up) |
| 14 | Weak Spot | HIT THE SPOT | Tap the glowing spot before it closes (1.3 s) | inside the core (inner half) | inside the spot | tap elsewhere: Whiff; none: Late |

Patterns are classes in `Core/Combat/Patterns`. Ring-based patterns (1 to 5) share `RingStrike`. Timing windows come from the hero's `TimingProfile`. Damage scales multiply the enemy's attack roll.

### Enemy traits (6)

Kept from the trait system. They are passive and work with any pattern.

| # | Trait | Effect |
| --- | --- | --- |
| 15 | Armor | A Good counter deals 50% |
| 16 | Evasion | N% of Good counters miss |
| 17 | Thorns | A Good counter pricks the hero for `3 + depth / 3` |
| 18 | Regeneration | Heals N% of max HP as each combo starts (once per enemy turn) |
| 19 | Life Drain | Heals by the damage it deals |
| 20 | Erratic Tempo | Each attack is up to ±N% faster or slower |

### Hero classes (5)

Each class has its own model, weapon and silhouette, a passive and an **ability**. Every Perfect adds one Focus pip. At 3 pips the ability button lights up. Focus belongs to a fight: it empties when the fight ends, and an ability that is still running (a raised Bulwark, a pending Riposte, a Lullaby) ends with it. Abilities do not stack: using one again only refreshes it.

| # | Class | HP | Passive | Ability | Unlock |
| --- | --- | --- | --- | --- | --- |
| 21 | Knight | 100 | Good and dodge windows +25% | **Bulwark**: once per fight, the next 2 failed challenges deal half damage | start |
| 22 | Duelist | 100 | Perfect window +35%, Good window +15% | **Riposte**: the next hero turn's chain, or the next counter, deals 4x | Barracks, 300 |
| 23 | Brute | 125 | Counters deal +30%, Perfect window -20% | **Quake**: hit the enemy for 40% of its max HP (20% on bosses) | Barracks, 700 |
| 24 | Alchemist | 125 | Potions heal +50%, +1 starting health potion, Good window +15% | **Transmute**: brew one health and one rage potion | Barracks, 500 |
| 25 | Bard | 125 | Run gold +20%. The beat is always shown as pips: Good window +15% | **Lullaby**: the enemy's attacks play at 70% speed, their windows stretched, for the rest of the fight | Barracks, 1000 |

### Genes (50) and gene combos (12)

An heir has 0 to 3 genes: none 10%, one 45%, two 35%, three 10%. Genes are what make the family matter.
- They change the numbers.
- Many change the heir's body.
- Some change how the hero perceives the den, such as colour, blur, labels or the HP bar.

There are three kinds:
- **Gifts** are pure upsides and rare: weight 1.
- **Burdens** make a run harder and pay for it in gold: weight 2.
- **Quirks** trade one thing for another: weight 2.5.

Gold bonuses add up. Effects marked *(view)* change only presentation: the rules are untouched, so the bots and tests ignore them.

**Gifts (15)**

| # | Gene | Effect | On the model |
| --- | --- | --- | --- |
| 1 | Eagle Eye | Perfect window +40% | Golden eyes, feather in the headgear |
| 2 | Iron Gut | Health potions heal +50%; one extra starting health potion | Wide belt, rounder body |
| 3 | Lucky | Potion drops x1.5, Gold Rats twice as common | Four-leaf charm |
| 4 | Stonehide | Takes 10% less damage | Grey stony patches |
| 5 | Silver Tongue | Once per boss, under 50% HP: **Bargain**, pay 40% of carried gold and the boss lets you pass | Fancy collar, earring |
| 6 | Haunted | The parent's ghost strikes for 15% of the enemy's max HP as each encounter starts | Small ghost of the parent |
| 7 | Lightfoot | Dodge window +40% | Soft boots, light step |
| 8 | Bookworm | Sigil, Chant and Rune Door get 25% more time | Book on the belt, ink-stained fingers |
| 9 | Perfect Pitch | Beat pips always shown; slash-chain Perfect window +25% | Tiny bell earring |
| 10 | Beast Friend | Rats and Birds only ever throw one attack per combo; Gold Rats drop double | A pet rat on the shoulder |
| 11 | Ember Blood | Every Perfect parry scorches the attacker for half an attack roll | Glowing veins, ember eyes |
| 12 | Prodigy | The class ability needs one Focus pip less | Bright sash, star pin |
| 13 | Echo Blade | Every Perfect slash repeats as an echo for half damage | Blade leaves an afterimage |
| 14 | Steady Hands | Trace and weak-spot radii +40% | Calm, leather gloves |
| 15 | Stubborn | Under 65% HP, takes 40% less damage | Headband, set jaw |

**Burdens (15)**

| # | Gene | Effect | Gold | On the model |
| --- | --- | --- | --- | --- |
| 16 | Tone-Deaf | No beat or chant sounds *(view)* | +25% | Earmuffs |
| 17 | Night-Blind | Every ring fades halfway | +45% | Squint, lantern on the belt |
| 18 | Butterfingers | Potions slip 25% of the time; potion drops x1.6 | +10% | Bandaged hands |
| 19 | Mirror-Handed | Swipes and slash arrows are mirrored | +20% | Gear on the other side |
| 20 | Colorblind | The den is grey: red, gold and arrow colours are gone. Shapes still tell them apart (spiked ring = heavy, striped bar = charge) *(view)* | +20% | none |
| 21 | Nearsighted | Rare. Everything is blurred the whole descent, interface included; rings, arrows and markers appear only in the last 60% of a windup *(view)* | +40% | Thick round glasses |
| 22 | Optimist | Your HP bar always looks full; only the heart beats faster when you are low *(view)* | +25% | Big grin |
| 23 | Squeamish | No damage numbers and no enemy HP bar *(view)* | +15% | Pale, hand over the mouth when hit |
| 24 | Clumsy | 10% of slashes slip, whatever the timing | +15% | Bandage on the forehead |
| 25 | Daydreamer | No pattern labels (TAP, SWIPE…): read the tell *(view)* | +20% | Head in the clouds: tiny cloud puff |
| 26 | Seasick | The den sways gently and the strike line drifts *(view)* | +20% | Green-tinted face |
| 27 | Cursed Blood | Enemy combos can run one attack longer | +60% | Dark veins |
| 28 | Thin-Skinned | Chip damage, thorns and heavy slams hurt 1.5x as much | +30% | Pink, sunburnt look |
| 29 | Shaky Hands | Trace and weak-spot radii -20% | +35% | Trembling hands |
| 30 | Restless | Everything is 5% faster | +80% | Fidgeting idle |

**Quirks (20)**

| # | Gene | Effect | On the model |
| --- | --- | --- | --- |
| 31 | Giant | Max HP +15%, Good and dodge windows -20% | Scale 1.3 from the feet, heavier build |
| 32 | Tiny | Max HP -15%; 25% of failed answers whiff past you | Scale 0.72 from the feet, big head |
| 33 | Glass Cannon | Max HP -15%, all damage dealt x2 | Crystal shoulders, pale skin |
| 34 | Old Soul | Max HP -8%, Perfect window +25%, Good window +15% | Grey hair, long beard, slight hunch |
| 35 | Hothead | Starts with a rage potion, rage gives +2 charges, takes 8% more damage | Red skin, steam puffs |
| 36 | Sleepy | Everything is 3% slower; run gold -15% | Tilted head, drooping plume, drifting Zs; yawns in idle |
| 37 | Heavy Step | Dodge window -25%; every parry gives one extra Focus | Big iron boots |
| 38 | Berserker | Under 50% HP, damage +50%; potions heal 20% less | Scars, wild hair |
| 39 | Glutton | Potions heal +100%, but you carry at most 3 of each; extras turn into `10 * floor` gold | Drumstick on the belt |
| 40 | Teetotaler | Never drinks rage; each rage potion found becomes `12 * floor` gold | Water flask |
| 41 | Hypochondriac | A health potion drinks itself when HP falls under 30%; potion drops +20% | Scarf, pill pouch |
| 42 | Magpie | Kill gold +15%; event rooms never give potions | Shiny trinkets |
| 43 | Paranoid | Every tell shows 0.15 s earlier, but decoy rings appear now and then (tapping one is a Whiff) | Darting eyes |
| 44 | Ghost-Touched | Rings never fade: Shadow strikes stay visible; potions heal 15% less | Pale glow |
| 45 | Collector | Event rooms twice as common; kill gold -10% | Satchel of curios |
| 46 | Late Bloomer | Damage -10% on floors 1-6, +30% from floor 7 | Sprout pin |
| 47 | Early Riser | Damage +15% on floors 1-6, -15% from floor 7 | Rooster feather |
| 48 | Hoarder | Starts with 2 extra health potions; run gold -15% | Huge backpack |
| 49 | Showboat | Perfect answers give double Focus, Good answers give none | Flashy cape |
| 50 | Gentle | You never crit (Perfect deals Good damage), enemies hit 25% softer | Flower behind the ear |

Rules:
- These pairs never meet: Giant/Tiny, Sleepy/Restless, Early Riser/Late Bloomer, Lightfoot/Heavy Step, Steady Hands/Shaky Hands, Hothead/Teetotaler.
- Haunted needs a parent, so the founder never has it.
- A gene first seen in the family is announced on the child's card ("NEW GENE") and enters the Codex.

**Gene combos.** When two genes meet in one heir, a named combo can appear, with a bonus of its own. Combos are found by breeding across generations: inheritance makes it possible to chase one. The Codex shows undiscovered combos as silhouettes.

| Combo | Genes | Bonus |
| --- | --- | --- |
| Mountain | Giant + Glutton | +20% more max HP |
| Sparrow | Tiny + Lightfoot | Dodge window +20% more, and failed answers whiff past 30% of the time |
| Virtuoso | Eagle Eye + Perfect Pitch | Perfect slashes deal 2.5x instead of 2x |
| Second Sight | Night-Blind + Ghost-Touched | Rings never fade, and Night-Blind's gold stays |
| Lost in Fog | Colorblind + Daydreamer | +20% more gold |
| Wildfire | Hothead + Berserker | Rage potions give 2 more charges |
| Elder | Old Soul + Sleepy | Perfect and Good windows +10% more |
| Last Stand | Glass Cannon + Stubborn | Under 25% HP, damage x3 |
| Medium | Haunted + Ghost-Touched | The ghost strikes twice |
| Treasure Nose | Lucky + Magpie | A Gold Rat appears once on every floor |
| Charmer | Silver Tongue + Optimist | Bargains cost 25% instead of 40% |
| Scribe | Bookworm + Steady Hands | A finished Sigil is always reflected |

**Later genes (51-60).** Ten more, added after the first fifty, so their numbers follow on and their ids sit at the end of the saved list. Each one does something you can see happen in a fight, and each has its own first-meeting card.

| # | Gene | Kind | Effect | Look |
| --- | --- | --- | --- | --- |
| 51 | Thick Skull | Gift | The first blow you take in every fight is halved | Dented pot helm |
| 52 | Grudge | Gift | After a blow lands on you, your next slash deals double | Scowl, red war paint |
| 53 | Hiccups | Burden, +20% gold | Every fourth slash is hiccuped away | Puffed cheeks, a hic bubble |
| 54 | Stage Fright | Burden, +30% gold | Against bosses and elites the Perfect window is 30% smaller | Pale, sweat drops |
| 55 | Sleepwalker | Quirk | The first attack of every fight is parried for you; your first slash of every fight misses | Nightcap, shut eyes |
| 56 | Pacifist | Quirk | Slashes deal no damage on your first turn of a fight; every fight starts with 2 Focus | White feather, open hands |
| 57 | Night Owl | Quirk | Damage +25% on even floors, -15% on odd floors | Wide ringed eyes, owl feather |
| 58 | Fanged | Quirk | Every kill heals 8% of max HP; potions heal 30% less | Pale, small fangs |
| 59 | Gambler | Quirk | Every kill pays double or a quarter, even odds | Dice on the belt |
| 60 | Loudmouth | Quirk | Elites are twice as likely on the fourth slot | Horn on the belt |

**Squeamish and Optimist** are kept by the HUD: a Squeamish heir gets no damage numbers, their own included, and no bar over the enemy; an Optimist's bar and count always look full. The heart beside the bar beats under half health and faster in the last quarter, for every heir, so an Optimist can still tell.

**Senses last the whole descent.** A gene that changes what the player sees or hears (Tone-Deaf, Night-Blind, Colorblind, Nearsighted, Seasick and the two below) is on for as long as that heir lives: in the Hall for the heir by the fire (every page: Today, the family tree and chronicle, the Armory, the Manor, the Feats, the Pact and its sheet, the match sheet), in the heir picker for the child being looked at (so the player sees what they are choosing), and in the den through fights, rooms, den events, the gate and the summary. The interface is changed with the world, by one full-screen pass drawn after the canvases; under Topsy-Turvy every tap and swipe is turned back with the picture, so it lands on the control the player sees. Word-Blind leaves numbers readable. Settings (with the Reset tips question), the pause panel, every lesson card, the whole Codex, the house naming sheet and the credits always stay as they are, so nobody gets stuck (`SenseWatch`). Anything that moves follows Reduced motion.

**Menus stay readable for a Nearsighted heir.** Nearsightedness is about far things. In a fight the whole screen, interface included, keeps the full blur: that is the gene's point. In the menus (the Hall and all its tabs, sheets opened from it, the picker, the Armory, the family tree, the gate and the run summary) the full blur goes on the world camera's image only, so the camp and far models are soft, and the interface keeps only a faint share of it (`HeirSenses.MenuBlur`, 8%), so the smallest type (tab labels, captions, numbers) reads comfortably at 390x844. The menu strength must stay well below the fight strength (`StandingSenseTests` pins it). The other senses stay whole in the menus: Colorblind greys, Night-Blind darkens the edges, Topsy-Turvy turns the picture (and the taps with it), Word-Blind scrambles letters but never digits; none of them leaves a menu unusable.

The heavy senses are rare rolls: two tickets each in the draw, whatever their kind (about one fresh gene in 117, as rare as a Gift), and they pay well.

| # | Gene | Kind | Effect | Look |
| --- | --- | --- | --- | --- |
| 61 | Word-Blind | Burden (rare, view), +45% gold | Words turn to gibberish with Greek letters, most of all where the player chooses (event choices, gene and item names, shop, heir cards). The same string always scrambles the same way; numbers stay readable | Book held upside down |
| 62 | Topsy-Turvy | Burden (rare, view), +50% gold | The whole game is drawn upside down, and touches turn with the picture. Turning the phone makes it playable, which is the joke | Hair standing on end |

| Combo | Genes | Bonus |
| --- | --- | --- |
| Dreamwalker | Sleepwalker + Sleepy | Two attacks of every fight are parried for you |
| Blood Feud | Grudge + Hothead | The grudge slash deals triple |
| High Roller | Gambler + Lucky | The toss lands on double 65% of the time |
| Saint | Pacifist + Gentle | Fights start with a full Focus bar |

## Minigames (9)

Event rooms break up the fights. In Bloodline mode, the third slot of a floor without a boss is an event room 45% of the time (never two floors in a row without one). Each minigame is a `Challenge` and uses the same input as the patterns, so learning one teaches the other.

| Room | Minigame | Input | Reward (Perfect / Good / Fail) |
| --- | --- | --- | --- |
| Treasure Chest | **Lockpick**: three pins, a pick sweeps around the lock faster each pin; tap when it crosses the sweet spot | Tap timing | `40 * floor` gold + potion / `40 * floor` gold / the chest bites, 10% max HP |
| Trap Corridor | **Spike Run**: 6 s of spikes across three lanes, coins in the gaps | Lane drag | coins collected, +`20 * floor` for no hits / coins / 8% max HP per hit |
| Rune Door | **Rune Door**: trace three glyphs in a row (4 s each) | Trace | a rage potion + `60 * floor` gold / `60 * floor` gold / the door stays shut |
| Alchemist's Table | **Brew**: four flasks flash in a sequence (length 4 to 6), tap them back in order | Memory taps | 2 health potions / 1 / a fizzle (nothing) |
| Rat Hole | **Rat Chase**: a Gold Rat darts between holes; tap it 5 times in 7 s | Target taps | `80 * floor` gold / `40 * floor` per catch fraction / nothing |
| Forge Anvil | **Temper**: hammer on the beat, eight beats | Rhythm taps | +6 attack for the run / +3 / nothing |
| Gambler's Table | **Skull Cups**: a coin goes under one of three skull cups, the cups trade places, tap the one that hides it; three rounds | Watch, then one tap | `80 * floor` gold for all three / `40 * floor` for two / nothing |
| Dart Gallery | **Dart Gallery**: darts fly in from the four sides; swipe toward each one to knock it away | Swipe toward the threat | `50 * floor` gold + a rage potion / `50 * floor` gold / 4% max HP per dart that landed |
| Sunken Chest | **Chain Haul**: hold to haul a chest up on its chain, let go before the chain snaps | Hold and release | +3 attack for the run + a health potion / +1 attack / the chest sinks |

The last three use verbs the first six do not: watching and then picking, swiping toward a threat from any of four sides, and holding with a release that is the player's to time.

Each of the three has a picture of its own game on its lesson card and its Codex entry (`RoomDemo`): a small loop, drawn from the room's sprites, of the cups trading places and the tap that finds the coin, a dart knocked back by a swipe, and a chest hauled up on a held chain. The other rooms keep the gesture sketch (`GestureDemo`) in the Codex.

**Skull Cups** (Gambler's Table). Three cups in a row. Each round the coin's cup lifts for 0.6 s, the cups come down and swap places two at a time, then one tap picks a cup; the cups lift to show the coin for 0.5 s and the next round starts.
- Rounds: 3, 4 and 5 swaps, each swap 0.42 s, 0.36 s and 0.30 s long. Every six floors add one swap per round (at most two more). Swap time shrinks with tempo but never under 0.22 s. The first swap always moves the coin's cup and no swap undoes the one before it.
- Picking: 2.5 s at any depth; taps before the cups stop, or between cups, do nothing. A round nobody picks in is lost.
- Outcome: three found is Perfect, two is Good, fewer fails; the game ends as soon as two rounds are lost. About 9 s.
- Favoured by the Crypt.

**Dart Gallery.** Seven darts, one more every five floors, at most nine. Each comes from a random side (left, right, ceiling, floor), flies 0.85 s (shrinks with tempo, never under the 0.45 s reaction floor), and the wait before the next starts at 1.05 s and shrinks by a tenth each dart (never under 0.4 s), so the last darts share the air.
- A swipe toward a dart's side knocks the nearest dart from that side away. A swipe toward a side with no dart in the air opens the guard: the nearest dart can no longer be stopped. Swipes with nothing in the air cost nothing. A Mirror-Handed heir swipes away from the dart instead.
- Outcome: no hits is Perfect, one or two is Good, three or more fails and every dart that landed costs 4% max HP. About 6 s.
- Favoured by the Shadow Court.

**Chain Haul** (Sunken Chest). A gauge and a chest on a chain. Holding winds tension on (0.8 per second, faster with tempo); letting go bleeds it off (1.6 per second). The chest climbs only while the chain is held: all the way in 3.4 s while the tension is in the bite (0.55 and up), in 7.5 s below it, so the quick way up is to ride close to the limit.
- At the limit a link slips: the chest drops back 12% and the tension falls to 0.3. A second slip snaps the chain.
- Something below tugs back twice (three times from floor 7): bubbles rise 0.8 s ahead (shrinks with tempo), then the tension jumps by 0.3. A chain held tight when the tug comes slips.
- Outcome: up with no slip is Perfect, up with one is Good; a snapped chain, or a chest still under water after 10 s, fails. About 6 s.
- Favoured by the Ossuary Forge.

A biome's favoured rooms weigh 3 in the room roll and every other room 1. The Crypt, the Ossuary Forge and the Shadow Court favour three rooms each, the Hex Library two, and the Deep rolls all nine evenly. The new rewards were chosen so the mix a run gets (gold, potions, attack, harm) stays what it was with six rooms.

**Sound cues.** Some games speak by sound: Chant's drummed rhythm, the Shadow's hidden-ring beat (tek, tek, tek, dum on the impact), the anvil's count-in, Brew's flask notes, the Chain Haul winch's ratchet (higher as the chain tightens), and less so a dart's launch and a cup's swap (`CueLevels`). They are made for a phone speaker, which plays almost nothing under 300 Hz: every cue keeps at least half its energy between 700 Hz and 5 kHz (the dum 40%: its 82 Hz membrane carries a 700 Hz head ring and a palm slap), lasts at least 50 ms within 20 dB of its peak, and the dum (deep, ringing) and tek (bright, short) differ in timbre and length, the ratchet in rhythm (three ticks). While such a game listens, the music and ambience step back to a quarter (12 dB) in 0.3 s and return in 0.9 s, so each cue stands at least 10 dB over them (`SoundCueTests`). Every cue also has a twin on screen that is enough to play by (a drum that flares with a ring, gold for the dum; ripples out of the hidden ring's target; the count-in rings and numbers; the flask's flare; the tension needle), since a phone's silent switch can mute the page. **Shadow Strike stays a game for the ear** (the owner's rule, December 2026): its beat ripples show only when the player cannot hear the drum or asks to see it, that is when the game is muted or its volume is zero, when the heir is Tone-Deaf, or when the Settings switch **Visual sound cues** is on (off by default; a device preference saved with the family's settings and kept by Reset all progress; it exists because the game cannot tell that an iPhone's silent switch has muted the page, and for players who cannot hear). The condition is read on every beat, so muting or unmuting mid-ring (the SOUND ON button) takes effect at once. Perfect Pitch keeps its beat pips in every case. Only Shadow Strike is gated: Chant's flares and the other games' twins were part of those games already or do not give the answer away, so they always show (`RingStrikeView.RipplesShow`; `SoundGameTests`). Starting one of the first five with the game muted shows "Sound is off. Follow the pulses." with a SOUND ON button for six seconds. A Tone-Deaf heir keeps the twins and hears no beats, as before.

## Den events (10)

A second kind of stop between fights: a choice card. No timing, no minigame. The heir finds something, the card says what each choice costs and pays (and the odds when there are any), and the rules resolve it. Nothing is hidden and nothing is a blind coin flip.

- Where: in Bloodline and the Daily Den, from floor 2 on, after the first fight of a floor. 50% of floors have one, never two floors in a row without (Collector doubles the chance). Boss Rush, the Gauntlet and Classic have no events, and the No Rest curse removes these too.
- The card does not use a slot, so a floor keeps its five slots and the depth count is unchanged.
- Events roll on their own dice, seeded from the run's seed: the same seed gives the same events on the same floors (the Daily Den stays the same den for everyone), and the fights' own dice are not disturbed.
- An event does not repeat within a run until all have been seen, and never comes twice in a row, not even when they come round again. In its home biome an event is three times as likely.
- A prize of gold is written `n * floor` and pays `n * floor * 0.14` coins (`DenEventTuning.Gold`, the same scale as the event rooms' gold, `DenBalance.RoomGoldScale`), at least 1, through the heir's run-gold scale. Prices are written and paid in coins as they stand: the Hooded Trader asks `40 * floor`. HP costs are a share of max HP and never kill (they stop at 1 HP). Potions follow the heir's rules: Glutton's cap, Teetotaler's trade, and Magpie takes none. Silver Tongue haggles a quarter off anything bought.
- The Codex has a Den Events section: an event is sealed until met, and each choice is written in once the family has taken it.

| Event | Home | Choices (cost → result) |
| --- | --- | --- |
| **The Shut Gate** | any, not a boss floor | *Let it shut*: kills on the rest of the floor pay double, and this floor's gate has no ESCAPE, only the stairs down. *Hold it open*: nothing changes |
| **The Carved Hall** | any | *Swear*: three carved orders, drawn from Parry, Perfect slash, Stagger and Kill, to be done in order before the floor ends. Kept: `45 * floor` gold and a health potion. Broken: 20% max HP. *Pry out the eyes*: `15 * floor` gold now, enemies of this floor hit 15% harder. *Bow and pass*: nothing |
| **The Open Ledger** | Hex Library | Once per run. *The hard line*: win the next fight without taking a blow for `50 * floor` gold and a rage potion. *The easy line*: land 3 Perfects in the next fight for `20 * floor` gold. *Shut the book*: the ledger fines idle hands 10% of carried gold |
| **The Lingering Shade** | Shadow Court | The shade of the strongest thing killed this run. *Bind it with blood* (12% max HP) or *with gold* (`25 * floor`): it opens each of the next 3 fights with a blow for 20% of the enemy's max HP (10% if it was only a common; halved against bosses). *Lay it to rest*: heal 10% max HP and start the next fight with 2 Focus |
| **A Rank Deeper** | any | The floor is worse than its number. *Push through*: enemies of this floor +30% HP and +15% damage, gold +75%. *Go quiet*: 60% nothing changes, 40% the danger stays without the gold. *Throw them your purse*: pay 20% of carried gold (5 at least), nothing changes |
| **The Buckled Pack** | Crypt | A fallen delver's pack (an ancestor's, when one fell on this floor). *The flask*: a health potion. *The purse*: `30 * floor` gold. *Empty it out*: 50% both and a rage potion, 50% a needle trap, 15% max HP |
| **The Quenching Trough** | Ossuary Forge | *Quench the blade*: 15% max HP for +4 attack this run. *Drink*: 65% heal 30% max HP, 35% lose 10%. *Walk on*: nothing |
| **The Hooded Trader** | any | *Buy the lot*: `40 * floor` gold for a health and a rage potion. *Rob it*: 50% both for free, 50% it bites, 20% max HP. *Walk on*: nothing |
| **The Whispering Idol** | Hex Library | A sleeping curse. *Carry it*: for the rest of the run enemies hit 10% harder and kills pay 30% more. *Smash it*: 70% `40 * floor` gold, 30% lose 15% max HP. *Leave it*: nothing |
| **The Tithe Bowl** | Crypt | *Tithe*: 15% of carried gold (5 at least; a thinner purse cannot tithe) to heal 35% max HP. *Take from the bowl*: `70 * floor` gold, lose 5% max HP. *Pass*: nothing |

The bots choose by weighing each choice in floor-gold: HP is worth more the less of it is left, a trial is worth its prize times the pilot's chance, and a bot never takes a choice whose cost it cannot pay.

## Level design: biomes

Floors are grouped into biomes of three floors. The third floor ends at the biome's boss. There are 57 characters, and each appears in its home biome:
- 48 common enemies: the original 28, plus 4 new ones per biome and 4 natives of the Deep
- the Servant and the Monk
- the Fallen Kin
- 5 bosses and a secret sixth, Ultimate Gabalio

In a biome, each enemy uses only its **signature move** on the first floor, adds its second move on the second floor, and its full move set on the third. New patterns arrive a few at a time, and each is taught once.

| Floors | Biome | Look | Enemies (signature move first) | Boss |
| --- | --- | --- | --- | --- |
| 1-3 | **The Crypt** | Cold violet stone, candles, coffins | Skeletons (Strike, Twin; thorns), Baby Zombie (Strike; fast), Zombie (Heavy, Strike), Ghoul (Strike, Grapple; regen), Vampire (Strike, Grapple; drain), Craving Giant Rat (Twin, Flurry), Silver Rat (Strike, Sweep; evasion), Gold Rat (Strike; fast, rich) | **Gatekeeper Gabalio**: Strike, Heavy → Charge → Sweep |
| 4-6 | **The Hex Library** | Teal and gold, floating books, green fire | Shock Wizard (Strike, Sigil; fast), Earth Wizard (Heavy, Sigil, Weak Spot), Fire Wizard (Sigil, Bomb), Windcaster (Sweep, Feint; erratic), Wisp (Shadow, Strike), Phantom (Feint, Shadow; evasion), Dancing Demons (Chant, Twin; erratic) | **The Hexmother**: Feint, Sigil → Chant → Shadow |
| 7-9 | **The Ossuary Forge** | Bone and ember, lava cracks, chains | Hungry Cyclops (Heavy, Grapple), Grump (Charge, Heavy; regen), Mutant (Flurry, Bomb; thorns, erratic), Giant Penguin (Sweep, Heavy), Raging Warrior (Heavy, Flurry), Warden (Charge, Strike; armor) | **Bone Colossus**: Heavy, Weak Spot → Volley → Grapple (armor) |
| 10-12 | **The Shadow Court** | Black marble, red banners, moonlight | Faceless Assassin (Shadow, Twin), Slasher (Twin, Flurry), Wanderer (Strike, Sweep), Yourself but Better (Sweep, Feint, Chant; evasion), Ninja Flamingo (Volley, Sweep; fast), Con-man (Feint, Bomb), Oversized Spider (Volley, Weak Spot, Shadow) | **The Shade Knight**: Shadow, Twin → Sweep → Chant |
| 13+ | **The Deep** | Every biome's palette, darker each floor | Everyone, full move sets | Floor 15: **The First Keeper**, the final boss. From floor 18 on, the five bosses repeat with a fourth phase: all their moves. A run that beat the First Keeper finds **Ultimate Gabalio** on floor 18 instead of Gabalio |

**New enemies (20).** Each joins its biome's pool. Moves are listed signature first; the extra traits use the trait system. The id is in brackets.

| Biome | Enemy | Archetype | Moves | Traits | Look |
| --- | --- | --- | --- | --- | --- |
| Crypt | Gravedigger [gravedigger] | Humanoid | Heavy, Sweep | | Hunched, lantern, shovel |
| Crypt | Coffin Mimic [coffin-mimic] | Brute | Grapple, Heavy | armor 30 | A standing coffin with a toothy lid |
| Crypt | Candle Wraith [candle-wraith] | Spirit | Twin, Flurry | erratic 0.2 | Melting wax body, flame head |
| Crypt | Bone Hound [bone-hound] | Rat | Twin, Strike | windup 0.8 | Skeletal dog, glowing eyes |
| Hex Library | Ink Imp [ink-imp] | Spirit | Feint, Bomb | evasion 20 | Small, inky, quill horns |
| Hex Library | Librarian Lich [librarian-lich] | Caster | Sigil, Chant | regen 4 | Robed skeleton, spectacles, floating tome |
| Hex Library | Living Tome [living-tome] | Caster | Flurry, Sigil | thorns | A flapping book with paper teeth |
| Hex Library | Crystal Golem [crystal-golem] | Brute | Heavy, Charge, Weak Spot | armor 50 | Teal crystal body, glowing core |
| Ossuary Forge | Forge Golem [forge-golem] | Brute | Charge, Heavy | armor 40, HP 1.3 | Iron body, furnace belly |
| Ossuary Forge | Ember Bats [ember-bats] | Bird | Volley, Flurry | windup 0.85 | Three small bats with glowing wings |
| Ossuary Forge | Chain Jailer [chain-jailer] | Humanoid | Grapple, Sweep | | Masked, chains and hooks |
| Ossuary Forge | Slag Slime [slag-slime] | Spirit | Bomb, Grapple | regen 6 | Molten blob with a crust |
| Shadow Court | Masked Courtier [masked-courtier] | Humanoid | Feint, Chant | evasion 25 | Porcelain mask, fan, long coat |
| Shadow Court | Royal Executioner [royal-executioner] | Brute | Heavy, Charge | attack 1.3 | Hood, huge axe |
| Shadow Court | Twin Shadows [twin-shadows] | Spirit | Twin, Sweep, Shadow | erratic 0.2 | Two mirrored silhouettes |
| Shadow Court | Crossbow Guard [crossbow-guard] | Humanoid | Volley, Strike | armor 25 | Plumed helmet, crossbow |
| Deep | Abyss Eye [abyss-eye] | Spirit | Shadow, Volley, Weak Spot | | A floating eye with tendrils |
| Deep | Rust Sentinel [rust-sentinel] | Humanoid | Charge, Heavy, Sweep | armor 50 | Rusted full plate, glowing visor |
| Deep | Den Leech [den-leech] | Rat | Grapple, Flurry | life drain | Segmented, many teeth |
| Deep | Mirror Shade [mirror-shade] | Spirit | Feint, Chant, Sweep | evasion 30 | Glassy silhouette that reflects the hero |

**Fallen Kin.** The family's dead stay in the den.
- From floor 2 on, on a floor where an ancestor fell, the fourth slot can be that ancestor's shade: 50% chance, at most once per floor.
- The shade looks like the fallen heir, with the same class model and genes, ghost-tinted. It fights with its class's moves:
  - Knight: Strike, Heavy, Charge
  - Duelist: Twin, Feint, Sweep
  - Brute: Heavy, Charge, Grapple
  - Alchemist: Bomb, Sigil, Flurry
  - Bard: Chant, Shadow, Twin
- It has HP scale 1.3.
- Beating it returns 25% of the gold that heir lost and lays them to rest in the tree: "laid to rest by Ece the Bard". A shade is laid to rest only once.

Servants of Gabalio (signature Strike, feeds the next boss) and the One-Hit Monk can appear on any floor from 2 on, as before. The Monk throws one crushing Strike per turn. On your turn it shows only a weak spot, and only a hit in the core lands.

Weak Spot in a move list is not an attack. It means that on the hero's turn this enemy shows a weak spot instead of the attack chain, half of the time.

**The First Keeper** is Gabalio's ancestor, who built the den. It is tall, stone and gold, and carries a lantern and a ring of keys. It has four phases at 75%, 50% and 25% HP: phase 1 is Gabalio's moves, phase 2 the Hexmother's, phase 3 the Colossus's, phase 4 the Shade Knight's. Its HP scale is 1.6 and its attack 1.2, and it is armored. Beating it ends the family's saga: a short ending, the founder's name and the heir who did it written at the top of the tree. Then the Deep goes on.

**Ultimate Gabalio** is the secret sixth boss (`BossId.UltimateGalio`): the Gatekeeper again, woken by the First Keeper's fall, 12% taller, with red eyes, runes, core and lantern. A run that beat the First Keeper on floor 15 meets him on floor 18 in place of Gabalio, once. Only the den wakes him (Bloodline and the Daily Den). Classic, the Boss Rush and the Gauntlet never do. He has four phases of his own, and each adds moves: Strike, Heavy and Charge, then Sweep and Feint, then Twin and Flurry, then Shadow. His HP and attack are 1.1 times Gabalio's, he is armored (a Good counter deals 50%), and his windup is 1.0 against Gabalio's 1.15. The numbers are small on purpose. On floor 18 a human with a full manor already beats Gabalio only about one time in four (26%). The same heroes beat Ultimate Gabalio about one time in five (21%), and a perfect player always beats him. Nothing names him before he is met: the floor gate says "Something red-eyed guards floor 18", and the Codex has no row for him or for his lesson, sealed or not. Meeting him teaches his lesson, and from then on his tile in the Codex's Bosses and his lesson's tile in its Rules show his picture, a dark gatekeeper with burning eyes. Beating him gives the feat The Last Gate (3,000 gold) and no heirloom.

**Elites.** From floor 4 on, the fourth slot of a floor is an elite 35% of the time: a common enemy of the biome with a gold outline and an extra trait (Armor, Evasion, Thorns, Regeneration or Life Drain). It has +60% HP and +1 at both ends of its combo length, and drops 3x gold and always a potion. Elites are the floor's mid-point test.

Four more elite traits were added later. Like the first five, each has a line under the elite's name and a first-meeting card.

| Trait | Rule | How to beat it |
| --- | --- | --- |
| Warded | A ward eats the first slash of each of your turns (never the weak spot) | Stagger it: finishers and abilities go around the ward |
| Frenzied | Under half HP it hits 40% harder | Save Focus and rage for the second half |
| Thieving | Each blow it lands takes 8% of your carried gold | Kill it and the gold comes back; walk past it and it is gone |
| Deathless | The first time it falls it gets up with 35% HP | Keep something for the second fall |

A boss changes phase at 66% and 33% HP. Each phase adds a move (the arrows in the table), with a roar and a banner, so a boss fight builds up.

Scaling with depth stays as in the base rules (HP, attack, windup), and the den scales those lines once more (`DenBalance`, see "Balance targets"). Pattern timings shrink with depth too: `speed = 1 + 0.02 * (depth - 1)`, capped at 1.6. Depth counts encounter slots: a run starts at `(start floor - 1) * 3` and every slot played, event rooms and fourth slots included, adds one.

## Light and surface (1.0)

Two pictures of one world. **Standard** is what phones run: everything is baked into the meshes or worked out in the one pass a surface is drawn with. **High** is what computers run: Standard plus one real shadow and one pass over the finished world. Nothing in a fight is ever readable on one and not on the other.

- **Lamplight lies on stone.** The bake (`WorldShade`, `WorldMeshBuilder.AppendSurface`) knows every lamp, candle and halo of a segment and writes the light each vertex gets, with a falloff that wraps round corners, and the shade of its neighbours. A long edge is cut only where the light between its ends is not the average of its ends (`WorldShade.OffLine`), and never below 0.05 m2, so a segment stays under 45,000 vertices.
- **Live lamps** (a flickering lantern, a rage potion's light) are point lights tagged `WorldLamp`. `WorldLamps.Give` hands each camera the eight that matter to it as plain numbers, and every **vertex** adds them up. The room's own dark, the mist and the share of far light in the haze are worked out at the vertices too. Before, each lit object was drawn once more per lamp. Adding them up for every pixel was tried: the pictures could not be told apart, and it cost 1.9 ms of the 4.8 ms a phone-sized frame took the graphics card. Never put a loop over the lamps in the pixel stage; `ShaderPlatformTests` looks for one.
- **What a thing is made of** (`WorldSurface`): stone, metal, cloth, bone, wood or skin, told from its paint and declared by the dresser that mixes the paint. Each kind has its own grain, its own way with a highlight and, for cut stone, worn edges: every vertex carries its distance to the edges of its face (`FaceEdges`), so an edge needs no extra triangle. The grain is one 128-pixel noise tile made at load. It averages to nothing and melts away with distance (mipmaps), so it does not shimmer.
- **Shade is plum, light is amber.** The dark side of everything leans to the biome's own dark and the lit side to its fire. The haze takes the colour of the light it stands in front of (`Atmosphere.HazeGlow`), and the cast gets a fuller key and a rim that the room does not, which lifts the two fighters off it.
- **Colour that means something keeps its colour.** Lamplight mixes violet stone towards amber, but never strong paint, and what glows by itself takes little of it: the brew room's green flask must stay green beside a torch.
- **Each floor has one thing no other has.** Crypt: lantern pools, ground mist and a puddle that finds the lamps. Hex Library: gold that glints in teal gloom. Ossuary Forge: the slag lights whatever hangs over it. Shadow Court: moonlight through the windows, on the floor and on whoever steps into it. Deep: water that holds the whole hall upside down (the same baked meshes drawn once more, mirrored, under a skin of water).
- **The Hall's mountains** come from layered noise with an erosion pass (`WorldTerrain`): ridges, gullies, scree, snow only where it can lie. Seeded, made at load, still faceted and violet. Such a mesh is land (`WorldSurface.Land`): it was not cut, so it has no worn edges, and far away it has no grain. The sky is a mesh with the glow where the sun went down, and two rings of cloud turn behind the peaks. Its mist is counted from the den, not from the camera (`Atmosphere.MistFrom`): the menu looks from 25 m away and the picker from 14, and in both the den must stand clear of what is behind it. Judge the Hall by `GameDirector.MenuPose`, which is what players see; `HallView.HallPose` only serves galleries and icons.
- **High** (`SceneLook`): the key light casts a real soft shadow (`KeyShadow`: its own 1024 map over the seven metres of the fight, sixteen soft looks, of which twelve are only taken where the first four disagree). `SceneGrade` runs over the world only, under the UI: bloom that only bright things feed, a grade per biome (`BiomeTheme.Grade`), a slight vignette. Four samples a pixel instead of two. It is a pass of its own and not a part of `SenseScreenPass`, because that one runs after the UI, on the whole screen, and only for an heir with a sense in the blood: together they would blur words. A camera that clears to nothing (a cut-out picture) is not graded.
- **Blur** belongs to High and never covers a cue. `SceneGrade.Blow(at, power)` smears a heavy blow for under a fifth of a second; `SceneGrade.Focus(...)` pulls a scene's focus. On Standard a scene's focus is pulled by haze instead. Reduced motion switches both off, and with them the flicker of baked light and the sway of water.
- **Who gets which.** Settings, Graphics: Auto, High, Light (saved as a device preference, kept by Reset). Auto is High on a computer and Standard on a phone or tablet, in the app and in its browser (`GraphicsQuality.OnPhone`; Unity's own platform check calls every browser a computer). It steps down once, after two windows of 3 s under 48 frames a second (`LateFrames`; the first 8 s and single hitches do not count), and does not climb back in that session, so it cannot flicker between the two. Choosing in Settings starts it over. A chosen High is never lowered.
- **Switches** for `?gfx=`: `high`, `light`, `noshadow`, `nobloom`, `nograde`, `noblur`.
- **Left out:** a volume for clouds and mist on High. Soft geometry looks right from every camera the game has, so none was built (and none was timed).

## The Bloodline

### Heirs

```text
Heir: id, parentId, generation, name, class, genes[0..2], look, fate
Look: skinTone, hairColor, hairStyle, beard, eyeColor, crestColor (the family's, fixed)
Fate: none (alive), Fell(floor, killer), Escaped(floor, gold), Retired (the next heir was chosen while this one was alive)
```

- The founder (generation 1) is a Knight with no genes.
- *First edition, replaced by the living family below:* when an heir's run ends, three children are offered (four with Nursery 1, five with Nursery 3). The odds below still breed every child; only when and to whom they are born changed.
  - **Class**: the parent's class with 40% chance, otherwise a random unlocked class.
  - **Genes**: 15% none, 55% one, 30% two. Each child has a 50% chance to inherit one of the parent's genes. Inherited genes are marked in the UI: "from Kaan".
  - **Look**: skin tone from the parent, nudged a little. Hair colour from the parent 60% of the time. Hair style, beard and eyes are rolled. Nobody is born grey (the last two hair colours are ash blond and flaxen): the hair greys with the heir's years, from 42 to 68, and the face has lines from 60 (`HeroLooks.HairFor`, `HeroSpec.Age`, `HeroAgeTests`). Old Soul is grey at any age.
- The children you do not choose stay in the tree as siblings who "stayed home".
- Names come from a pool of Anatolian names (Aras, Defne, Kaan, Selin, Bora, Ece, …). The epithet comes from the first gene ("Kaan the Giant") or the class ("Ece the Bard").

### Family tree

A vertical tree, generation 1 at the top. Each heir node shows a portrait (a photograph of the heir's own model on the class colour, see "Photographs"), name, genes and fate. The chosen line is drawn bold, siblings are dimmed. Tap a node for the heir's story card: "Defne the Eagle-Eyed, Duelist, generation 4. Beat Gatekeeper Gabalio. Fell to the Hexmother on floor 6 with 410 gold." Heirlooms show the heir who found them.

### The Living Family

The owner's ask: the ones at home should be how the next generation happens, the family should grow stronger, the whole tree should show, anyone alive of the blood should be playable, children should not come three at a time, and people who married in must never be playable. The rules (numbers in `Core/Lineage/FamilyTuning.cs`):

**Time.** The house keeps a calendar, "Year 37 of the House". A new house is founded in Year 1. Every descent takes 3 to 5 years (rolled). Everyone ages; the descent is the step's first year, the rest is home.

**The founding household.** The founder is 26, a Knight with no genes as before, already married to someone of another house, with two small children (4 and 1). So there is someone to grow up while the founder is below, and a first fall is not the end: years roll forward until the eldest comes of age.

**Ages.** Of age (playable) at 16. A match can be arranged from 18; unwed adults marry on their own from 20 (35% a step, +5% a year, at most 80%, never after 50). Lifespans are rolled at birth, 60 to 80, moved by genes (Iron Gut +6, Old Soul +8, Stonehide +4, Cursed Blood -8, Glass Cannon -6, Restless -4; never under 50 or over 90). Death of old age happens at home and is written into the tree. A fall in the den is death as before, dated to the descent, and the shade walks as before.

**Who goes down.** Everyone alive and of the blood who has come of age: the heir who came home, siblings, aunts, uncles, cousins, a grandparent. The picker asks "who goes down?". A married-in spouse can never be chosen: `Bloodline.CheckSend` says `NotOfTheBlood` and `Send` refuses, and the card says why. Never a dead end: if no one of the blood is of age, more years roll until a child comes of age; if no one of the blood lives at all, a cousin of a cadet branch (20, any unlocked class, up to two genes, the house's crest, no parents in the tree, marked "of a cadet branch") answers the summons.

**Marriage.** The next generation comes from couples, never from nowhere. A spouse is an outsider with a name and a house from the language's name pack, a class flavour, their own look and crest, 0 to 2 genes (40/45/15%, never Haunted) and a house renown of 0 to 2. They show in the tree and on cards marked "married in", and are never playable. The player arranges matches: any unwed adult of the blood (18+) gets three suitors whose genes, renown and dowry are visible. A suitor asks 120 gold per Gift they carry and 60 per point of renown (a gold sink, never a source); the others come free. The suitors stay the same until the years pass, so leaving the sheet does not reroll them, and neither does another wedding, a cousin coming home or a new name for the house (only a suitor whose own name someone has just brought into the house goes by another). Adults the player ignores marry on their own, so the house never stalls. No one weds or has a child while below, so the heir who came home has half the chance of either in the years after.

**Children.** Each couple may have a child in each step of years while both are 45 or younger: 75%, 12 points less for every child they already have, 15 less when the older is past 40, halved for the one who was below. No child is born while 14 of the blood already live in the manor. A child takes after both parents: the class leaning of either (then the usual 40% follow, else any unlocked class); a gene both parents carry runs true 70% of the time ("true-bred", tagged TRUE-BRED on the card); then one gene from each parent at 50%; the rest of the rolled count (the usual 10/45/35/10%) is new. Provenance shows on the card beside each gene: FROM KAAN (the parent of the blood), FROM ELIF (the one who married in) or TRUE-BRED. Looks blend: skin from either parent nudged, hair from one parent 80% of the time, the house's crest. Over a lifetime a couple ends with zero to about four.

**A new class comes home.** Classes are fixed at birth and only newborns roll from the open classes, so on its own a class bought in the Barracks reached the family only through a baby who then needed 16 years: measured over 200 houses, the first heir of the new class could go down 3 to 17 descents later (median 6), never at the next choice. The owner's report was "a new class never appears in the family". Rule now (`Bloodline.WelcomeClass`, called by `Progression.TryUnlock`): when a class opens and no one of the blood in the whole tree has ever carried it, a cousin of a cadet branch trained in it comes home at once: 20 years old, that class, up to two genes, the house's crest, no blood might, marked "Cadet branch", playable at the very next heir choice. The chronicle keeps the line "Selin, a Duelist of a cadet branch, came home to the manor." and the Barracks toast names the cousin. After that the class is born like any open class (and the cousin's own children lean to it). The cousin is rolled from the house's name, year, next id and the class, so the same save brings the same cousin; a save that already bought a class the blood never carried gets its cousin once on load, and never again (the tree keeps the cousin even after death). People who marry in still roll a class flavour from every class, as before; a class still locked is never born into the blood.

**The Nursery, re-mapped.** Same prices, same levels, same value: level 1 "a fourth child" and level 3 "a fifth child" now raise how many children one couple may have (3, 4, 4, 5: the old offer sizes), and level 2 "one reroll" now calls new suitors once between two descents.

**Stronger and stronger, bounded.** Might, in percent, multiplies max HP and damage dealt in the den (Bloodline and the modes that carry the family; never Classic or the Daily Den's guest). Two parts, both on the card:
- *Blood*, fixed at birth: the blood parent's blood, +1 if that parent was proven (has a season), + the other parent's renown, +1 per true-bred gene; capped at 5.
- *Veteran*: +1 per season of experience (a descent that reached floor 3, and one more for every boss felled), capped at 4. Great age takes one point back every 5 years past 50, down to -4. Experience dies with the person: a reason to send the young down too.
- Together capped at 8 (floor -4). The first draft allowed 15; the bands below showed it made the Hexmother an 80% fight, so it was cut (see docs/BALANCE.md).

**The chronicle.** After a family run, before the picker: "Meanwhile at the manor", a short skippable list of what the years brought (the years, weddings, births, comings of age, deaths of old age, a cadet's summons), each line with its picture (a quill, linked rings, a sprout, a candle, the banner) written in one after the other. The tree's CHRONICLE button shows the latest 40 lines again, across every step of years; they are saved with the family (`BloodlineRecord.chronicle`, an optional field, so a save from before it loads with an empty chronicle). It replaces the old "three children are offered" moment. The run summary's button still reads "THE FAMILY GROWS".

**The family tree.** One row a generation, labelled "GEN IV · BORN 48–52" (the founders' row "BORN BEFORE THE HOUSE"); the label stays at the view's left edge, and at its top while the row is half scrolled away, so it is readable at any zoom. One line joins each married couple face to face; their children hang from its middle on square elbows (one stem, one bar over the children, one drop to each; a lone parent's stem starts under their name). Every person carries one mark and one short line under a name of at most two lines: the heir (crown, gold, "heir, 24"), can go down (the Descend mark), too young (hourglass, "7, too young", "newborn"), married in (rings, dimmer, "married in, 27"), fell (skull, red, "fell at 38"), died at home (candle, "died at 77"), the saga's end (star); an unwed adult reads "21, unwed". A header sums up the house ("Year 75 · 5 generations · 9 living · 5 fell, 2 died", then "Heir: Toprak, 24 · 2 can go down") over a legend of the marks. It is built for 60+ people (a long family reaches about 200 by run 120): `FamilyTreeLayout` (Core) places everyone once, children centred under the couple, cadet branches to the right; the screen pans both ways, pinches (and Ctrl or Cmd with the wheel) to zoom between 20% and 130%, has – and + buttons, FIT ALL (the whole house in view, centred when it is narrower than the screen; CLOSE UP goes back to life size on the heir) and HEIR, and opens at life size on the heir. Only the people and lines in view are built from a small pool. Tap anyone for their card: story, age, parents, spouse, children, genes with provenance, might (for the living) and deeds; a child's fate reads "Growing up at the manor", an adult's "At home, ready to go down". Before and after stills: `FamilyTreeTests` writes tree-*.png at three family sizes and four screens.

**The family at scale.** Measured on a house of 16 generations (190 people, 26 alive, 15 of the blood, 92 married in) at 390x844, the old tree opened on 14.9 by 4 screens of content, 6,420 pt of panning, 3 of 15 living blood in view, names at 9.0 pt and lines at 7.2 pt (under the game's own 26 px floor, and auto-shrinking further), FIT ALL at 20% with names of 1.8 pt and still three screens wide; a cousin of a cadet branch, 20 years old, sat on the infants' row; the picker was a strip of 23 to 26 faces, 4 to 4.6 screens wide, mixing the 10 to 12 who may go with those who may not. What it does now:
- *Three views*, chips under the legend: LIVING (the default) draws the living, the line down to the heir and whoever joins them (spouses, a widow on her partner's row); LINE draws the heir's own forebears and children; ALL draws everyone. Tapping the chip that is on closes every opened fold again.
- *Folded branches.* In LIVING and LINE the children who lead to no one the view keeps fold into one stub after their kept siblings, in birth order: a disc "+7" and "7 more", where 7 counts the children, their spouses and everyone under them. One tap opens it in place (the eldest folded child stands where the stub was); its children may fold again one level down. A whole dead root becomes a stub too.
- *Folded generations.* The generations above the eldest living fold into a strip at the top: one line a generation ("GEN IX", the forebears who carried the house in gold, "+N"), at most four, the older ones sharing a first line ("GEN I–VIII"). The strip is one tap target (at least 44 pt) and opens the old rows.
- *Readable at life size.* Slots of 212, rows of 352; names 34 down to 30 (never smaller), lines 30 that wrap to a second line in long languages, faces 120 (98 for those who married in, drawn dimmer), row labels 30. The heir stands on a framed plate and the line of descent down to them is thicker and gold; everyone of the blood wears their class badge; the tree fades out at the view edges. Every node, stub, chip and list row is at least 44 pt tall and wide on a 390-wide phone. FIT ALL fits the current view, not the whole house.
- *FIND* lists everyone alive (the blood by birth, each spouse after their partner, widows last); a tap closes the list and goes to them, switching to LIVING (or ALL) if the view folds them, at life size, with a pop: any living person is two taps away.
- *Cousins on their row.* A cousin of a cadet branch has no parents in the tree; the layout puts them on the row whose people were born nearest their year (not the deepest row), and the node carries a small shield at the face's top right. That corner is the place for how a person joined the house (born in, married in from outside or from within, came home as a cousin); the line under the name is the place for a death's year and cause, and the card for a teacher or pupil.
- *The crowded picker.* With more than four who may go down, the row shows up to three suggestions, each with its reason in gold where the age was (strongest; the one with the most Potential, when that is somebody else; a new class the house never sent down, or another class; then the youngest, the veteran with the most seasons, or the eldest), then an ALL tile with the count. ALL opens a list over the card: "12 can go down", sort buttons POWER, POTENTIAL, AGE, CLASS, those who may go first, each row with face, name, class and age (or why not), Power and Potential; a tap selects and closes, and the one picked joins the row before ALL. Who may go is unchanged (`Bloodline.CheckSend`), and the picker's indices are still those of the whole roster. Four or fewer keep the old row.
- The lesson "A Big Family" (FOLD, picture `tree-views`: a couple whose folded children open from a "+") is a good-to-know tip, chip not card, taught the first time the tree folds something or the picker is crowded.
- Android Back on the tree shown after a fall presses WHO GOES DOWN? instead of leaving the app.
- `?fresh&house=12` grows a fresh family to 12 generations (`BigHouse`) for playtests; `FamilyScaleGallery` (`GALIOS_TREE=1`) pictures houses of 4, 8, 12 and 16 generations and `FamilyScaleTests` guards them.

**Family choices.** The owner's ask: whom he married someone to, from the family or from outside, who died and when, who trained whom, should matter, and he should be the one choosing. Three choices, each with a measured effect and shown wherever the person appears.
- *True blood or new blood.* The match sheet offers the three outsiders as before, then one suitor of the house: a new distant cousin of the blood (`FamilyBreeding.HouseCousin`) who carries 60% of the person's genes and the house's crest colour. Measured over 277 houses, 12 children per suitor: a house match gives a child 0.76 true-bred genes and 0.21 doubled hidden flaws, and nothing new; an outsider gives 0.01 true-bred, 0.004 doubled flaws and 0.18 new genes. Each suitor's row says its kind ("OF THE HOUSE · TRUE BLOOD" or "OUTSIDER · NEW BLOOD") and what it brings ("Shares 3 of Rowan's genes…", "Brings 2 genes new to Rowan"). The wedding records its kind and year (`Heir.Match`, `Heir.WedYear`, saved; old saves read "Unknown" and show no year); there is still no remarriage, and the late self-match stays as the fallback. On the tree a house match is a gold couple line and a gold rings medallion; the card says "Wed in year 82, a match within the house." The family bot never picks the house suitor. The Family tab wears a dot when an adult who could be matched has not been seen there yet (once per person, not for everyone unwed).
- *Teacher and pupil.* Anyone of the blood who has been down and is alive at home may take one pupil: of the blood, at least 10, younger, never down and not chosen to go down next. The house keeps one pair per Training Yard level (at least one). TEACH on the teacher's card (up to three pupils offered, else the reason) starts it; the lessons last 2 descents of anyone (`TrainingSteps`). Finished, the pupil keeps up to 2 might of the teacher's (`TaughtMightCap`) and a technique themed on the teacher's class at full strength: Knight Shield Drill (dodge window +8%), Duelist Fencing Lesson (perfect window +6%), Brute Heavy Swing (damage +4%), Alchemist Field Remedy (potions heal 15% more), Bard Old Songs (+5% gold from every descent). If the teacher dies first, the pupil keeps the part done (one descent of two: half) and the mark "Unfinished lessons"; a pupil who goes down early ends the lessons the same way, and so does one who dies at home (the teacher and the place are free again). A teacher who later dies at home after finishing adds only a chronicle line ("Ivy carries on the lessons of Bram."). The card shows lessons in progress ("1 of 2 descents"), what was taught, and who someone teaches; the tree marks a pupil with a book medallion; the picker notes "in lessons with Bram" or "taught by Bram".
- *Marks a death leaves.* Someone of the blood whose parent fell below before they were 16, or whose teacher fell below in the middle of their lessons, gets "A score to settle": +5% damage against the foe that killed them (the latest such death counts; a room's trap is no foe, and a teacher who falls after the pupil left the lessons leaves no score: `Heir.LessonsEnded` keeps the year) (the duel's raw damage, `HeroProfile.ScoreAgainst`). A child who loses both parents young is "Raised by the house": +1 might. The marks and their effects are on the card in the burden colour, and the picker notes "has a score to settle". The score was 10% at first; over 150 simulated families both 5% and 10% moved a Legendary in the first 30 descents of the average player from 0.19 to 0.23 (the strong player 0.33 either way), and the 20-family ledger test's band (at most 0.45) held only at 5%, so 5% it is.
- Three lessons teach it the first time each appears: "Kin or Outsider" (CHOOSE, on the match sheet), "Lessons" (TEACH) and "Family Marks" (REMEMBER), each with a picture, and the Codex keeps them. Tests: `FamilyChoicesTests` (the trade-off measured, the wedding recorded, who may teach, finished and unfinished lessons, techniques, each mark, saves) and `FamilyChoicesScreenTests` (the nudge, the sheet and the card at 390x844 and 390x664 in four languages).

**Old saves.** A tree saved before this loads into a living family (`FamilyMigration`): every heir and fate is kept and the current heir stays current; birth years come from the generation (25 years apart, siblings a year apart) and the calendar stands where the youngest of the last generation is 20, so the last generation or two are alive at home and playable and older ones died of old age at their rolled lifespan; children still on offer join the family alive and the picker asks who goes down; every parent gets an invented spouse so everyone shows two parents; deeds and blood are read from the old runs. `Retired` now means "alive at home". The same old save always migrates the same way.

**What still hangs on heirs.** The Haunted gene's ghost is the nearest dead ancestor of the blood (the parent while they live). Shades, gear left on bodies (keyed by heir id), the Codex's "first seen by" (births, spouses and the founding household enter it), feats that count generations (the generation of the heir who ran), the Daily Den's guest (no family, no might) and the Hall's generation line work as before. The credits list the people who went down. The simulator's `FamilyBot` sends the strongest living adult (might, then the younger) and arranges the best affordable match (worth: Gifts and renown, less Burdens and the dowry in hundreds; dowry at most 5% of the gold not set aside); "strongest" counts a point of might for every 5% of gold a Burden pays.

**Power and Potential** (`PersonScore`, Core). How good each person of the blood is, as two numbers from 1 to 99.
- *The unit is depth.* What a person is made of is counted in percent of floors reached. The game's own simulator played every class, gene and combo against a plain heir on the same seeds, in a new, a half-built and a finished house: 6,000 descents each with an average player, 1,500 each with a good one. The table holds the mean. Ten burdens the simulator cannot feel (sight, sound, mirrored controls) cost what their gold bonus says. Class, genes, combos and might (1.2 for each percent) add up; the card lists them as "Knight +5% · Thick Skull +45% · Might +2%".
- *The scale is made for real houses.* Among 6,173 grown people of the blood in 3,200 simulated houses, eight in ten were within 7% of the middle one, so the plain sum made everybody look alike. `PersonScore.OnScale` turns the sum into 1 to 99: 50 stands between a newcomer and what that newcomer can become, a percent counts most around it, and the ends flatten. In those houses eight in ten now read 29 to 57, and fewer than one in a hundred reads above 90. 99 takes the three best genes, the best class and a full veteran together. The order never changes.
- *Checked against the simulator.* For 90 people drawn at random, Power and the depth they really reached go together with a correlation of 0.945.
- *Same person, same number.* No dice and no clock: only class, genes, might and age. Manor, gear and heirlooms are left out, since whoever goes down has them.
- *Potential* is the best Power training and experience can still give: a good teacher's lessons for whoever was never down and never taught (lessons under way count for what their teacher knows), seasons in the den (four at most count) and growing up for children. Lessons take two descents and each season one, all before 60, so the old have less ahead. The first descent ends the chance of lessons. It never reads the hidden lifespan, so it gives nothing away. A newcomer usually has 12 to 16 points ahead; somebody with four seasons has none.
- *Tests.* `PersonScoreTests` (the values, what makes them, that more Power goes deeper, that real houses are told apart), `PowerOnThePageTests` (card, faces, row and list).

**Screens as built.**
- *Who goes down?* (the picker): with four or fewer who may go (more: see "The family at scale" above), a sideways-scrolling row of every living person, those who may go first, the most Power first, then the children, then the married-in, with Power beside each face, age under it and a lock on those who cannot go. The one with the most Power is selected first. The card shows Power and Potential on top and, further down, what makes them; it adds age, kin, might, descents, parents, spouse and children, and for anyone who cannot go the reason in red; the button then reads the lock ("MARRIED IN: CANNOT GO DOWN", "COMES OF AGE IN 3 YEARS"), shakes and refuses, and Core refuses too. The first few who may go stand in the Hall in 3D. Old saves stopped mid-choice still finish the old way (children on offer, REROLL).
- *MATCH* on the picker opens the match sheet for the selected unwed adult of the blood: three suitors with face, house, class, age, genes and their effects, renown and the dowry on the WED button (locked with the price when the house cannot pay). NEW SUITORS is the Nursery II reroll. The spouse joins the row at once, married in and locked.
- The Hall header reads "YEAR 37 · GEN IV"; the Descend card adds the heir's might.
- Six lessons, each with a small looping picture drawn on its card and beside its Codex entry (`FamilyDemo`): The Living Family (a couple, children popping in, one lit), Married In (a spouse beside a pulsing lock), Might (a bar filling season by season), Matches (three suitors around the rings, a coin), Meanwhile at the Manor (a quill writing), and a sixth, A Big Family (folded children opening from a "+"). Each is taught the first time its rule shows.
- Sounds in the cellar's palette: a wedding (oud phrase and zils), a birth (high ney), an old-age death (a tolling dum under a falling ney), the chronicle's page.

### Fate of the gold

Escape banks all carried gold. A fall sends a fifth of the purse home (the heir's purse, `Manor.VaultKeepPercent` at level 0) and the Family Vault raises that to 30%, 40% and 50%; the rest is lost. The run summary calls it "SENT HOME". (Before the economy pass of December 2026 a fall kept nothing without the Vault: a new player who fell on floors 1 to 3 banked about 7 gold a descent.)

## The story in the runs

Nobody explains the den. The wardens remember the house, the Hexmother's torn pages turn up on the stairs, and the family says one line about whoever did not come home. Tone: dry, short, a little wicked, then suddenly not. No line says what the picture already shows.

### Wardens talk

- **When.** As they walk in, at a change of phase (the First Keeper and Ultimate Gabalio at each; the others once, early for a house that has never beaten them, at the last turn for one that has), over a fallen heir, and when they are beaten. Shades of the family speak too. Every other enemy keeps its floating one-liner, and a shade whose body still holds gear still says that first.
- **What is said** comes from the save and the run, never from the run's dice (`Core/Story`: `WardenLines` is the table, `StoryFacts` what they can know, `StoryPicker` the choice). The same seed is still the same run.
  - They know the house by the fights: who fell to them, how long ago, whose child stands there now, how often they were beaten, whether the last descent ended right here, whether they were beaten further up in this very descent, which heirloom of theirs the family wears.
  - A line said once in the life of a house comes first, then a memory of the family, then something they notice, then small talk. A memory rests for a few meetings, no line comes twice in a row, and of what is left the one said longest ago is next.
  - Gabalio's lines move with the whole relation (55 of them): a bored doorman, then someone who knows your boots, then the brother at the gate. After the true end he holds the gate open and fights all the same, because it is a gate.
  - The Daily Den's hero is a guest: no memories, no first meeting, nothing about kin.
- **Voices.** Each can be told apart without the name: Gabalio a tired doorman with old pride, the Hexmother exact and tender, the Colossus several people finishing one sentence, the Shade Knight a relative who corrects your stance, the First Keeper warm.
- **The plate** (`SpeechPlate`): one plate low on the screen, over the heir's back and the two round buttons, never over the enemy. Name in the speaker's colour, one line in IM Fell at 48 units, two rows at most and about the same length. Letters appear at 52 a second; with reduced motion the line is simply there. It takes no taps and stands still while the game does.
- **Time.** A line is shown inside the entrance the fight already has and may keep it at most 1.2 seconds longer (`WardenSpeech.MostWait`). A tap sends it away. It is always gone before the challenge begins. At a phase change it adds nothing; a beaten warden's last word never holds the spoils or the stairs. The autopilot does not wait for lines.
- **Sound.** Every line has an id, and `VoiceBank` plays `StreamingAssets/Voice/en|tr/ID.mp3` when `Voice/lines.txt` lists it; the music steps back while it does. The files are fetched shortly before they are needed (a warden's at the gate above his floor, a scene's as it begins, a ledger page's when it opens), so the first load of the web game does not grow. No recording: the old mumble. Lines with a name or a number in them are never recorded. The other languages hear the English voice over their own text.
- **Scenes.** `WardenSpeech.SceneHasTheWord` is asked as a boss falls. When a scene follows, the warden says nothing here and the scene has the last word.

### The torn ledger

- Twenty-four pages the Hexmother tore from her own book (`LedgerPages`). One is found at the end of a family descent, the earliest that is due; the rest wait for the next ones. Each is due after something the family did (a first fall, a wedding, five wins against Gabalio), and all of it only ever grows, so no page can be missed.
- The summary says "On the stairs: a torn page" with READ beside it. The page opens as itself: a torn leaf, her words, the small ink drawing she left on it (24 drawings, `LedgerArt`, all strokes in code). That row never falls off a full summary.
- The Codex shelf shows all twenty-four in order and its sheet holds up the same leaf (`LedgerPaper`), with the arrows under it. A missing page leaves a dark leaf with its number and when it turns up. The late pages change what the early ones meant, so the order matters more than the date.
- **Old saves** get the pages they have earned at once and quietly, marked new on the shelf. The wardens meet such a house as an old acquaintance: nothing that says "first" is used.

### Family echoes

One line where it matters, about the last to fall and not yet laid to rest: under "Who goes down?" for a child, a brother, a sister or a parent; at the stairs, when the next floor's boss is the one who took a parent or the last of the house; on the summary, when that score was settled or lost again; and one sentence in the chronicle of the year. No gender is ever assumed: "the one who raised you".

## Meta-progression: the Manor

Gold buys buildings. The whole manor costs 40,750 gold: about 89 runs for a sensible human family with the shrine (73 without it). The first level of every combat building is cheap, so a new player buys something within the first two or three descents; the last levels (Forge and Infirmary 8, Apothecary 4, Training Yard 3, Nursery 3, Family Vault 3, Map Room 3) are the long goals. The five-level Manor (25,350 gold) is still finished after about 65 runs; the raised levels (Forge and Infirmary 6 to 8, Apothecary 4: 15,400 gold, added with the deep-floor pass of December 2026) spend the 290 to 460 gold a descent a finished family used to bank with nothing to buy.

| Building | Levels and effect | Costs |
| --- | --- | --- |
| **Barracks** | Unlock Duelist, Alchemist, Brute, Bard | 300, 500, 700, 1000 |
| **Forge** | +3 attack per level (8) | 50, 200, 400, 800, 1600, 1800, 2200, 2600 |
| **Infirmary** | +15 max HP per level (8) | 50, 200, 400, 800, 1600, 1800, 2200, 2600 |
| **Apothecary** | +1 starting health potion per level (4) | 100, 450, 1000, 2200 |
| **Training Yard** | Timing windows +6% per level (3) | 150, 700, 2000 |
| **Nursery** | 1: a fourth child; 2: one reroll of the children per generation; 3: a fifth child | 400, 900, 2600 |
| **Family Vault** | A fall keeps 30% / 40% / 50% of carried gold (20% with no Vault) | 150, 800, 2400 |
| **Map Room** | Start Bloodline runs on floor 4, 7 or 10, once the boss before each has fallen | 500, 1600, 3000 |

A save from before this update maps Sword, Heart and Flask levels to Forge, Infirmary and Apothecary.

### The family's legacy

The Manor is bought with gold; the legacy is earned by deeds and never lost. Every deed of the house adds legacy points, worked out from the lifetime record (so an older save starts with what its family already did):

| Deed | Points |
| --- | --- |
| Each floor of the family's deepest descent (up to floor 36) | 2 |
| The first fall of each boss | 8 |
| Each feat earned | 2 |
| Each descent (any mode but practice) | 1 |

The points buy **boons** in steps, below the Manor's buildings on the Manor page. Every heir after is born with them, in every mode where the Manor counts:

| Boon | Each step | Steps and costs |
| --- | --- | --- |
| **Vigor** | +20 max HP (after gene percentages) | 6, 9, 12, 15, 18 |
| **Edge** | +3 attack on both ends of the roll | 6, 9, 12, 15, 18 |
| **Clear Mind** | PERFECT parries and dodges give 50% more Focus | 10, 20 |
| **Brew** | Health potions heal 10% more | 6, 9, 12, 15 |
| **Second Wind** | Once a descent, a killing blow leaves the heir at 50% HP | 30 |

222 points in all. A family has every step after about 140 descents, average or good player alike; the whole Manor takes 81 (good) to 127 (average). The first steps come within the first three descents. The save keeps "Boon:steps" in `legacy` (missing in older saves: none bought). The developer house has every step.

**Boss spoils.** A boss felled inside a descent leaves the heir +8 attack for the rest of that descent and heals half the heir's max HP, so the deep floors, which grow faster than a built heir, do not turn into pure attrition. Not in the Boss Rush or the first edition. A sworn pact takes a tenth of the spoils per Blight, all of them from Blight 10: the Pact stays the maxed house's challenge.

**Gear** levels go to +8 (shards per level 10, 20, 35, 55, 80, 110, 150, 200, times the rarity's scale), and the loadout caps rise with them: attack 16, max HP 80, damage reduction 15%, potion heal 40%.

Each new thing has a lesson (The Legacy on the Manor page once the family knows the Manor and has points; Boss Spoils and Second Wind at the gate after they first happen) and a Codex shelf, "The Legacy", with a page and a mark of its own for every boon and for the spoils.

### Heirlooms (boss relics)

Beating a boss for the first time gives the family its heirloom, kept forever:

| Heirloom | From | Effect |
| --- | --- | --- |
| **Gatekey** | Gatekeeper Gabalio | Once per run, walk past a non-boss enemy |
| **Hex Thread** | The Hexmother | Feints flash purple as they start; Sigils and Chants get 25% more time |
| **Colossus Marrow** | Bone Colossus | +12 max HP for every heir |
| **Shade Cloak** | The Shade Knight | Once per run, a lethal hit leaves you at 1 HP |
| **Keeper's Lantern** | The First Keeper | Every heir starts with one extra Focus pip filled, and run gold +10% |

### Den Curses

After the Shade Knight falls once, curses unlock. Each one is optional, makes every run harder and raises the gold of that run:

| Curse | Effect | Gold |
| --- | --- | --- |
| Swift Foes | Attacks 15% faster | +20% |
| Iron Hides | Enemy HP +25% | +20% |
| Heavy Hands | Enemy damage +25% | +20% |
| Dry Flasks | Potions heal 30% less | +15% |
| Fog | Every ring fades halfway | +25% |
| Lean Times | Potion drop chance halved | +15% |
| No Rest | No event rooms | +10% |
| Restless Dead | Bosses start in their second phase | +30% |

### Feats (25)

Feats are long-term goals with a one-time gold reward, listed in the Codex: discover six gene combos, each boss beaten (4), all four bosses in one run, 10 Perfects in a row, 25 Perfects in a row, escape with 1,000 and 5,000 gold, reach floors 7 and 13, beat the First Keeper, generation 10 and 25, an heir with two inherited genes, a run with every class, a Perfect on every pattern, every minigame cleared Perfect, a Bargain, the One-Hit Monk beaten, a Daily Den finished, 50 kills in the Gauntlet, the Boss Rush cleared, a run with three curses, and The Last Gate for beating the secret boss (its text does not name him).

## Gear

The family also owns gear: items found in the den and won at the shrine, worn by whoever the heir is. It sits beside the Manor, heirlooms and curses and spends the same two things (gold, and shards, which come only from gear). No other currency exists. The code is `Scripts/Core/Gear`; every number is in `GearTuning`, and `docs/BALANCE.md` says how they were checked.

### Slots, types and rarity

Six slots, one item worn in each: **Weapon**, **Armor** and **Charm** (the major slots), and **Helm**, **Boots** and **Ring** (minor: a fifth of a major item's stat power). 54 base items, each in five rarities. Every base has a `ModelKey` the game switches on to draw it on the hero.

| Slot | Bases | Gives | Model keys |
| --- | --- | --- | --- |
| Weapon | 12 | Attack, plus Perfect window (swords, spears), health and gold (axes), luck and Focus (daggers), weight (hammers) | sword, axe, spear, dagger, hammer, whip |
| Armor | 10 | max HP or damage reduction | leather, mail, plate, robe, scale |
| Charm | 8 | gold find, potion healing, starting Focus or a wider Perfect window | tooth, coin, vial, herb, flame, bead, hourglass, metronome |
| Helm, Boots, Ring | 8 each | small amounts of HP, damage reduction, Perfect window, gold, potion healing | cap, helm, hood, crown, boots, sandals, slippers, greaves, wraps, ring |

| Rarity | Colour | Stats | Extra |
| --- | --- | --- | --- |
| Common | #9A9A9A | primary | |
| Uncommon | #5DBB63 | primary + 1 affix | |
| Rare | #4A90E2 | stronger primary + 1 affix | |
| Epic | #A55EEA | primary + 2 affixes | |
| Legendary | #F5A623 | primary + 2 affixes | a named perk (one of ten, counted once however many worn items carry it) |

An item has a level from +0 to +8. Each level adds 8% to its stats (+8 is x1.64). Shards pay for levels: 10, 20, 35, 55, 80, 110, 150 and 200 shards for a Common, times 1, 1, 1.5, 2 and 3 for the rarity. Gear is capped like everything else: total attack +16, max HP +80, damage reduction 15%, gold find 25%, potion healing 40%, one Focus pip, Perfect window 12%. A full Legendary +8 loadout stays a lesser power than the full Manor (`docs/BALANCE.md`; a test keeps it true).

### Equipping

The player chooses what the heir wears in the Armory (the seventh Hall tab, third from the left): tap an item to put it on or take it off, or EQUIP BEST. At the start of every descent each **empty** slot is filled with the strongest owned item for it (`Progression.FillEmptySlots`, called by `GameDirector.StartRun`); a slot that already wears something keeps it, so an item the player chose is never swapped out. "Strongest" means the most power among the items that are not broken; a broken item is taken only when the slot has nothing whole. A slot emptied in the Armory is filled again at the next descent. The Daily Den and practice runs wear nothing. The autopilot also mends what it wears (`RepairWorn()`) and runs `EquipBest()` before it descends, as a careful player would. An item's sheet sets it against the item worn in its slot, line by line (`GearComparison`); the line under the stats names what is worn, and when both share a name it says which rarity or level is worn ("Against the Common Bone-Handled Axe, level 2, worn now."). The worn item itself (or another copy of it, the same key and level) is not compared: "You are wearing this."

### Durability and repair

Every item has durability: weapons 40, armor 36, helm 30, boots 36, charm and ring 40 at Common +0, times 1.0, 1.25, 1.5, 1.8 and 2.2 for the rarity, plus 10% per level. Worn items lose it as the run is recorded: a weapon a point for every enemy defeated, armor and helms a point for every hit taken, charms, boots and rings a point for every floor cleared. At 0 an item is **broken**: it stays worn and gives nothing until repaired (a level gained while broken raises the maximum and does not mend it). Repair costs gold per missing point: 0.1, 0.2, 0.6, 1.0 and 1.6 by rarity, plus 25% per level (at least 1). A sensible player repairs after every run: about 25 to 30 gold, under a tenth of a run's income (Commons and Uncommons were halved in the economy pass, because a new player wearing them paid half of a shallow run's gold to mend them).

### Drops, falls and bodies

**The first kill of every descent drops an item** (`GearDrops.FirstKillDrops`; only the drop chance is skipped, the rarity rolls as usual), and that **first find goes home whatever happens**: a fall still banks it. After it, any enemy can drop gear: commons 3% of the time, elites 30% (never Common), bosses always (never below Rare). Deeper floors move the odds up:

| Floors | Common | Uncommon | Rare | Epic | Legendary |
| --- | --- | --- | --- | --- | --- |
| 1 to 3 | 76% | 20.5% | 3.2% | 0.3% | 0% |
| 4 to 6 | 60% | 29% | 9.5% | 1.4% | 0.1% |
| 7 to 9 | 44% | 33% | 17% | 5.3% | 0.7% |
| 10 to 12 | 32% | 34% | 23% | 9.5% | 1.5% |
| 13 and deeper | 22% | 32% | 28% | 15% | 3% |

Every other find is carried like gold: an escape banks it, a fall leaves it on the body. Measured (docs/BALANCE.md, "Economy ledger"): every new family owns an item after its first descent; a player who still dies on floors 1 to 3 banks about one item a descent, an average one about two and a half; the average family's first Rare comes around descent 4, its first Epic around 11, and only a fifth of families see a Legendary in their first 30 descents. Floors 1 to 6 were made a little plainer (fewer Rares and Epics) so the extra items do not add power faster than before.

**Shiny items.** Any item from any source (a drop, the first find, the shrine, a pack) can come **shiny**: a gleam on top of its rarity, not a sixth rarity. The chance is 1 in 40 per item (`GearTuning.ShinyChance`), leaned up 2% of itself per point of Blight and capped at 1.5 times (`GearShiny.Chance`); a Shiny Legendary is the product of both odds and the rarest find in the den. A shiny's stat lines are 15% stronger, it wears 25% slower, and it sells, salvages (the rarity's shards; the refund of its levels is unchanged) and breaks as a duplicate for five times as much; selling or salvaging one always asks first. It is a property of the item: the save keeps it (`GearItemRecord.shiny`, false in older saves), levelling keeps it, a shiny and a plain copy of the same base and rarity are two different items, Equip best prefers the shiny at equal power, and every name says it ("the Shiny Rare Hexwire Whip"). In the game a shiny gleams (a sheen sweeping across, small stars twinkling, a gold star in the corner) on its card, its sheet and its reveal; the drop and the shrine give it its own chime (`UiCue.Shiny`) and a second shower of gold, the biggest moment for a Shiny Legendary (two chimes, a shake). Reduced Motion keeps the star and stops the sweep. The first one is taught by the "Shiny Gear" lesson; the Codex's Gear Found page stars every base held shiny, and the lesson's page counts them. Measured in the ledger: the average family's first shiny comes at a median descent of 17 and the strong family's at 12 (the weak bot's at 39, because it banks one item a descent). The `?shiny=Rare` test switch gives a shiny weapon and its plain copy.

A fall does not make it vanish. The loot carried stays on the heir's **body** on the floor where the heir fell, and each worn item has a 30% chance to stay with it too (never the family's only item in a slot, and the next best is worn at once). When a later heir lays that fallen heir's **shade** to rest, the heir finds the body: the best item comes back for sure, every other item with a 40% chance, and the rest is gone for good. Recovered items are carried loot of the current run: they still have to be banked by escaping, and if the heir falls they stay on the new body. A recovered item can carry levels: when the family has found the same item meanwhile, it keeps the copy with more levels, wear and all, and the other turns into shards (`GearLocker.Bank`).

### Shrine and packs

The shrine pulls at 80 gold (one) or 680 gold (ten, with a Rare or better guaranteed). Rates are Common 50%, Uncommon 30%, Rare 14%, Epic 5%, Legendary 1%. Pity: an Epic or better within 20 pulls, a Legendary within 60 (about 41 on average, about 3,300 gold at single pulls). A copy of an item the family owns turns into shards (5, 10, 25, 60, 150 by rarity).

Packs cost gold and unlock with a boss: **Crypt Cache** (Gabalio, 200 gold, three items, one Uncommon or better), **Forge Crate** (Hexmother, 400, two weapons, one Rare or better), **Plate Chest** (Colossus, 560, three armors, one Rare or better) and **Royal Coffer** (Shade Knight, 1,200, five items, one Epic or better). Their odds are listed on the card.

**The ceremony.** What is bought is given on the thing itself (`GearReveal` keeps the time, `TreasureStage` moves the models, `TreasureModels` builds them). Odds and prices know nothing of it.

- **The shrine** is an altar bowl with a fire in it, under a round arch. Six coins for one pull and fourteen for ten fly into the bowl; the fire leaps as each lands. Then the light climbs: the fire takes each rarity's colour in turn, from Common up to the item's own, and the marks on the arch light with it, four on each pillar and the keystone for Legendary. How far it climbs says what is coming before it comes.
- **The item rises** out of the fire, spinning, and settles into a slow turn in the arch while the camera comes near; the fire bows under it. Its card (rarity, name, stats) comes in below. A shiny is answered twice. A copy breaks into shards in the air.
- **The packs** are four chests: the Crypt Cache a stone coffer, the Forge Crate oak and iron with fire between the boards, the Plate Chest riveted steel, the Royal Coffer plum and gold with a crown. The pack rattles twice, its lid goes back and its items rise the same way.
- **The row.** A ten-pull or a pack has one place at the foot of the screen for each item; every item flies to its own, a copy leaves its shards there. A tap anywhere, SKIP or Back goes to the summary at once.
- **Reduced motion** shows every state (the lit marks, the item, its card, the shards) in a third of the time, with no coins in flight, no spin and no camera move.
- It is a small scene of its own on the photographer's stage, drawn into one texture of 512 x 640 at most (about 6 MB with its samples) and freed at the summary. The still photographs of the same models are the pictures on the shelves.

### What earns and what spends

| | Gold | Shards |
| --- | --- | --- |
| **Earns** | runs (escape banks all, a fall sends 20% home, more with the Vault); selling a spare item (4, 10, 28, 75, 190 by rarity, +20% per level, half for a broken one); the Fallen Kin's returned gold | duplicates from drops, the shrine and packs; salvaging an item (5, 8, 15, 36, 90, and half of the shards it was leveled with) |
| **Spends** | the Manor; shrine pulls and packs; repairing gear | leveling gear |

Gold is the main currency: the Manor is still the main sink (40,750 gold, 25,350 of it for the first five levels). Gear takes under a tenth of a run's income in repairs and, at the assumed ten percent set aside, another tenth for the shrine; the five-level Manor takes about 62 runs without the shrine and 67 with it. Selling pays far less than the shrine costs (a pull's average sale is about 15 gold for 80 spent), so selling is a small refund and never a way to farm. Shards cannot be bought.

### First meetings

Seven lessons (`LessonKind.Gear`, `GearLesson`) explain the first drop, wearing gear, the shrine, packs, durability and repair, a body holding gear, and finding a body. The Codex lists every item the family has held, even after it was sold or lost (`Codex.FoundGear`).

## The Pact of Damnation

Once a family has felled the **Bone Colossus**, the third boss of the den (floor 9, `PactRules.OpeningBoss`), it can swear a **pact** before a descent. The pact opens for good the first time a **Bloodline** heir kills the Colossus: a Boss Rush, Gauntlet, Daily Den or Training Yard kill does not count, because those modes do not change what the family itself has reached, and the pact is the family's endgame. Until then the Hall shows no pact bar, no lesson, and the Codex's pact sections are sealed with "Beat the Bone Colossus to open". A save from before this rule opens the pact if the family has felled the Colossus or already has pact progress (a Blight record, a bounty, a title or a class record), so nothing earned is stranded; a family that had only felled Gabalio finds it closed again (`PactRules.OpenForOldSave`, the save's `pact.opened` is 0 for such a save, 1 closed, 2 open). The `?pact=` playtest option keeps working before it opens. Gabalio's own conditions (Whetted Fangs and the rest of his chapter) are all open at once with the pact. (The pact first opened with Gabalio; the owner moved it to the third boss in December 2026 so a new player meets the Manor, gear and the first two bosses before the endgame dial. Sigils, bounties and the pact's loot lean therefore start later. In the economy ledger the sensible average family first fells the Colossus in a median descent of 43 and the strong one at 33; the weak bot never reaches it in 200 descents.) A pact is a set of conditions that make the den crueler, each worth Blight points. The run's **Blight** is their sum. Higher Blight pays a little more gold, rarer loot, a higher score and one-time boss bounties; past the player's skill it costs more than it pays. It is the endgame dial: a mastered family turns the den back up instead of farming it. The code is `Scripts/Core/Meta/Pact.cs` (the catalog and the `Pact` value) and `PactRules.cs` (`PactTuning`, the effects, bounties, milestones, the `PactBook` the save keeps); every number is in `PactTuning`, and `docs/BALANCE.md` ("Pact of Damnation") says how they were checked. The older Den Curses stay as they are, and a heir can carry both.

### Conditions

Twenty conditions, one to three ranks each, 50 Blight in all. Each boss unlocks a chapter the first time the family fells it; the conditions are original to this game.

| Unlocked by | Condition | Ranks (Blight) | Rule |
| --- | --- | --- | --- |
| Gabalio | Whetted Fangs | 1 / 1 / 1 | Enemies hit 6% harder per rank |
| | Bloated Flesh | 1 / 1 / 1 | Enemies have 8% more health per rank |
| | Bitter Draughts | 1 / 1 / 1 | One health potion fewer to start; potions heal 30%, then 50%, less |
| | Withered Heir | 1 / 1 | Max health 6% lower per rank |
| | The Gate's Toll | 1 / 1 | Escaping keeps 85%, then 70%, of the gold carried |
| | Quickened Pulse | 2 / 2 | Enemy attacks 3% faster per rank |
| Hexmother | Narrow Path | 1 / 1 / 1 | Timing windows 5% narrower per rank |
| | Forked Tongues | 1 / 1 | One combo in three (two in three) hides an extra Feint |
| | Veiled Den | 1 | Every ring fades halfway, and false rings appear (25%) |
| | Rust and Rot | 2 | Gear gives half its health and attack, and wears out twice as fast |
| Bone Colossus | Stone Skin | 1 / 1 | GOOD hits deal 65%, then 45% |
| | Gilded Host | 1 / 1 | Elites from floor 2 on 75% of fourth slots, paying a common's gold and no sure potion; rank 2: a second elite slot (50%) and two extra traits each |
| | Blood Fury | 1 / 1 | Under half health a foe (not a boss or Monk) rages: +1 attack per combo, +25% (+50%) damage |
| | Sleeping Relics | 2 | Heirlooms do nothing |
| Shade Knight | Endless Litany | 2 / 2 | Combos up to one (two) attacks longer |
| | Wardens' Wrath | 2 / 2 | Bosses end every combo with a learned move (Gabalio Grapple, Hexmother Bomb, Colossus Charge, Shade Knight Feint, First Keeper Flurry, Ultimate Gabalio Sigil); rank 2: one more phase that throws everything and heals the boss by a fifth |
| | Sealed Gate | 1 | No escape at the gate on a boss floor |
| | Tainted Blood | 2 | The heir carries one more burden, chosen from the heir's id, with none of its gold |
| First Keeper | Sands of the Floor | 1 / 1 | After 90 s (70 s) of challenges on a floor, every exchange costs 3% max health |
| | Cold Hearth | 2 / 2 | The Apothecary sleeps; rank 2: the Forge, Infirmary and Training Yard too |

Decisions. Every condition costs something measurable, either win rate or gold (`PactBalanceTests.No_condition_is_free_points`). The first edition of the table made some conditions easier: a Feint swapped in for a Strike, or a learned move that diluted a boss's harder moves. Forked Tongues now adds an attack and Wardens' Wrath ends each combo, so both only add. Weak first ranks got real teeth: Bitter Draughts starts by taking a potion, and Rust and Rot halves gear's flat stats. Points follow the measured cost. Quickened Pulse and Rust are 2 a rank because they are the steepest, and the Gate's Toll and the Sealed Gate are 1 because they tax gold, not survival. Pact dice come from their own stream (`Run.PactRandom`, seed ^ `PactTuning.SeedMix`), so a seed without a pact replays exactly as before.

### Where the pact applies

| Mode | Pact | Bounties, records, milestones |
| --- | --- | --- |
| Bloodline | yes | yes |
| Boss Rush, Gauntlet | yes (their scores carry the multiplier); a condition that cannot act there counts for nothing: the Gate's Toll, Sealed Gate and Gilded Host in both, Blood Fury in the Boss Rush, Warden's Wrath in the Gauntlet | no |
| Daily Den | never: the same den for everyone | no |
| Classic, Training Yard | never | no |

### What Blight pays

- **Gold.** +10% gold carried per Blight point, capped at +35% (reached at Blight 4). It is added to the run's gold percent like a gene's.
- **Loot.** Gear drop rarity leans rarer by 3% per point, capped at 30% (Blight 10): Common weights lose that share, Uncommon half of it, Rare gains it, Epic and Legendary twice it (`PactRules.ShiftWeights`).
- **Score.** Leaderboard scores multiply by 1 + 0.1 per Blight (`PactRules.ScoreMultiplier`; Blight 10 doubles a score).
- **Bounties.** In Bloodline, a boss felled at Blight 2 or more pays a bounty once per boss and **threshold** (2, 4, ... 20, then 25, 30 ... 50; a run counts at the highest threshold its Blight reaches). It pays 20 + 4 × threshold gold and 3 + threshold / 2 shards, ×1.5 for the First Keeper. One method pays it, `PactRewards.Pay(Progression, PactBounty)`. Every bounty also pays Sigils (1 + threshold / 5, ×1.5 for the First Keeper) through the live reward door, `Rewards.Grant(progression, reward, RewardSource.Pact)`, which is a one-time track and not capped.
- **Prestige.** Felling a boss at Blight 4, 8, 12, 16, 20, 30, 40 and 50 earns a title and a trophy: Oathbound, Bitter-Sworn, Ashen Vow, Blightwalker, Den-Scourged, Gravebound, Damned of the Den, The Unforgiven. The latest title shows as a quiet chip on the heir's card. The sheet shows the title and the trophy count, and the Codex keeps the whole shelf. The family also keeps each class's highest Blight cleared against each boss (`PactBook.Record`), and the summary announces a new record. Each milestone also pays **5 Sigils** once (`PactRewards.MilestoneSigils`, 40 in all). Every bounty of every boss and every milestone together pay 558 Sigils over a whole game, less than a daily player's month on the live side (about 590).

The caps are deliberate: the measured income peaks at about +10 to 15% for a human-skill family and falls below Blight 0 once the Blight is past its skill (see BALANCE). A perfect player earns at most the cap.

### The game

- **The bar.** "PACT OF DAMNATION · BLIGHT N" sits directly above DESCEND on the Hall's first tab, 104 units tall, only for modes that take the pact and only once the pact is open; the heir's card grows to make room so DESCEND stays at the bottom.
- **The sheet** (`PactSheet`) is full screen. At the top: the Blight sigil (`PactVisual`), the running total (a rolling number tinted from green-gold to red as Blight rises), what it pays (gold, loot, score), the title and trophies, and the open bounties at this Blight. Below that, five chapters by boss. Each row has the condition's moving picture, its name, its rule at the sworn rank and the next rank, rank pips and 96-unit − and + steppers. Locked rows say which boss opens them. CLEAR ALL and DONE sit at the foot. The family keeps the sworn pact between descents (`PactRecord.sworn`). It opens with `Motion`, spells its title with `MagicText` and follows Reduced Motion.
- **In a run.** The HUD shows the Blight sigil under the pause button; a tap lists the sworn conditions. With Sands of the Floor a timer counts down under it and turns red when the sand runs out. Each floor's banner and each boss intro name the Blight, and a boss under Wardens' Wrath names its learned move. The gate shows the toll, and the Sealed Gate locks ESCAPE with the reason. Blood Fury shouts ENRAGED, and the sand's cost floats as "-N SAND".
- **The summary** lists the Blight and the score multiplier, the bounties paid (with the bounty sting), the pact's share of the gold, the gate's toll, titles earned, records set, and when the pact or new conditions opened.
- **Sounds.** `Sfx.Swear` (a low ney step down over a muffled dum) when a rank is raised, `Sfx.Bounty` (a rising oud figure under zils) when a bounty pays. Both are synthesized like the rest of the palette.
- **Lessons** (`LessonKind.Pact`, `PactLesson`): **Opened**, which spotlights the bar the first time it shows; **Blight**, on the first fight of the first pact run, which spotlights the HUD sigil; and **Bounty**, which spotlights the summary's bounty line. Each card carries a picture: the Blight sigil, or a coin dropping into the chest. The autopilot never sees them.
- **The Codex** has two sections for it (see **Codex** below): **The Pact** (the pact's three lessons, then the Blight sigil, the bounties and the trophies) and **Pact Conditions**. Together they hold the Blight sigil, the bounties and the trophies with their pictures, then every condition, sealed until its boss falls. Each unlocked condition has its icon, its flavor line, every rank with its points, and its moving picture: a fang biting, a health bar growing, a potion draining, the heir's bar shrinking, a coin slipping away, a faster beat, a timing ring shrinking past its old close, a feint ring breaking, a ring fading beside a false one, the anvil rusting, a glancing hit, an elite gaining a second mark, a foe flushing red, an heirloom going dark, a chain gaining a link, a crown gaining a point of light, a lock snapping shut, a dark drop, sand running, a candle guttering.
- **Playtests.** `?blight=12` swears the standard pact for that Blight on every run, and `?pact=WhettedFangs:2,Hourglass:1` swears exact conditions (`LaunchOptions.Blight`, `Pact`). Both ignore unlocks and are never saved (`Progression.PlaytestPact`). The bots and the autopilot use `PactRules.Standard(blight)`, a fixed order that reaches every Blight from 0 to 50 exactly, light conditions first.

## Balance targets

Balance is checked by simulation, not by feel alone. `RunSimulator.Simulate` plays seeded runs with the challenge pilots (`PilotSkill.Perfect`, `Human`, `Novice`), which play every challenge through its own `PlanSolution`, and a `BotPolicy` that drinks, rages, uses the ability and leaves. `BalanceReport` measures the bands below, the band tests (`DenBalanceBandTests`, 200 runs each) keep them in CI, and `docs/BALANCE.md` records the full report (2,000 runs per cell).

| Who | Family state | Bot | Target |
| --- | --- | --- | --- |
| Novice | new family, Knight | sensible | clears floor 1: at least 75%. Beats Gabalio: at most 25% |
| Human | new family, Knight | sensible | clears floor 1: at least 95%. Beats Gabalio: 45 to 65% |
| Human | manor about half built (Forge 3, Infirmary 3, Apothecary 2, Training Yard 1) | pushes to floor 6 | beats the Hexmother: 40 to 60% |
| Human | manor complete, three heirlooms, starting at floor 10 (Map Room) | pushes to floor 15 | beats the Shade Knight: 40 to 60%. Beats the First Keeper: 15 to 30% |
| Perfect | new family, Knight | pushes to floor 15 | beats every boss: at least 95%. The game is always fair |
| Human | manor complete, three heirlooms, on floor 18 after the First Keeper | pushes to floor 18 | beats Ultimate Gabalio in 20 to 45% of the fights, and less often than Gabalio on the same floor. A Perfect pilot beats him at least 95% |

The "manor complete" rows above are the five-level Manor (`SimFamilies.FiveLevelManor`), the stage a family reaches after about 65 descents; boss spoils lift their First Keeper to 22 to 44%. The deep-floor targets (`DepthTargetTests`, docs/BALANCE.md "Depth and the wall") measure whole descents from floor 1 that never leave, with three players: struggling (`Novice`), average (`DepthReport.Steady`, halfway between Novice and Human, calibrated on the owner's phone descent with the developer house: floor 8 before this pass) and good (`Human`):

| House | Target |
| --- | --- |
| Fresh (Knight, nothing built) | falls on floors 2 to 4 (median) for the struggling and the average player |
| Half-built (Forge and Infirmary 4, Apothecary 2, Training Yard 1, mid gear, three heirlooms, Vigor 3, Edge 3, Brew 2, Clear Mind 1) | the average player reaches floor 9 in more than 70% of descents and falls around floors 8 to 12; the First Keeper stays under 10% |
| Maxed (the developer house) | beats the First Keeper in more than 60% of descents for the average player and more than 95% for the good one; under 20% for the struggling one |
| Maxed, good player, under the Pact | Blight 20 costs at least a quarter of its First Keeper wins; Blight 30 leaves under 15%. Every curse at once costs at least a fifth |

The **sensible** bot leaves at a gate when HP is under 45% after drinking up to 55%, or after a boss when it carries at least 200 gold. It drinks a health potion in a fight under 50% HP (5 points earlier for every potion past two). The **pushing** bot leaves only when hurt or at its target floor. The bands for later bosses push, because a sensible bot would leave before the boss it is measured on. Depth comparisons (classes, genes) use a bot that never leaves.

- **Classes.** At the same manor level (new, half, full), every class's mean depth is within ±12% of the Knight's.
- **Genes.** The simulator runs every gene alone and every combo for the human pilot on a half-built manor's Knight, with a gene-free heir as the baseline.
  - Every **burden** must pay: gold per run at least the baseline, and mean depth at most 25% lower.
  - Every **quirk** keeps gold per run within ±15% of the baseline, and mean depth within ±15%.
  - Every **gift** raises mean depth by 3 to 15%, never more.
  - Every **combo** raises it by at most 20%.
  - *(view)* genes are balanced by their gold bonus alone; the bots ignore them.
- **Enemies.** Within a biome, every common enemy's mean exchanges-to-kill and damage dealt to a human are within ±30% of the biome's average. Elites take 1.5 to 2x the exchanges of a common one.
- **Economy.**
  - A human run lasts 4 to 8 minutes, estimated from challenge durations plus walking and banners.
  - A sensible human family banks about 150 to 200 gold per run in the first hour, plus feat gold (raised from 100 to 150 by the economy pass, so a new player can buy something at almost every return), and about 250 by hour five.
  - The whole manor costs 40,750 gold, so it is complete after about 70 to 100 runs (the five-level part, 25,350 gold, after 60 to 80): 6 to 8 hours for the five levels counting 45 s in the hall between runs.
  - The economy ledger (`EconomyLedger`, `EconomyLedgerTests`; docs/BALANCE.md "Economy ledger") follows the first 30 descents of 20 families for a weak (Novice), an average (Human) and a strong player: at least 90% of first descents bring an item home; a weak player banks 0.8 to 1.6 items a descent, an average one 1.8 to 3.5; the average family's first Rare by descent 2 to 8 and first Epic by 5 to 20 (6 since the legacy's first steps take a new family deeper sooner); at most 40% of families have a Legendary by descent 30; the average and strong players never go more than 3 returns (mean longest stretch) without buying a Manor step, a ten-pull or an item level, the weak player at most 10 (it was 18); shards buy 0.5 to 1.2 levels a descent; repairs take at most 12% of run gold (35% for the weak player); every den event's gold prize is at least 8% of what its floor pays.
- **Fights.** A common enemy takes 2 to 4 exchanges, a boss 6 to 10.
- **Fair difficulty.** No pattern can be scheduled that the Perfect pilot cannot beat at depth 40.

The levers are, in this order: the den's scaling (`DenBalance`), combo length, the pattern timings, then rewards. `Balance` keeps the first edition's table, shared with the Java edition, and `DenBalance` scales it for the turn loop:

| Lever | Value | Why |
| --- | --- | --- |
| Common HP | 2.67x, +1.6% per floor | the turn loop deals far more damage per exchange than the first edition's one swing |
| Common attack | 1.27x | combos answer many attacks, but a Human misses few of them |
| Boss HP, attack | 2.75x, 2.21x | a boss is few heavy blows: one or two misses decide the fight |
| Gabalio's attack | 1.55 | the first wall, fought before the family has gear |
| Later bosses, HP and attack | Hexmother 1.65 and 1.13, Bone Colossus 0.72 and 1.25, Shade Knight 1.3 and 1.84, First Keeper 1.08 and 0.77 (on top of its own 1.6 and 1.2) | tuned for a hero who wears gear: the mid and late families the bands measure carry an Epic or a Legendary, so these bosses carry the gear's power (docs/BALANCE.md, "Gear"). The Colossus has less HP because armor and a weak spot make its fight long |
| Ultimate Gabalio HP, attack | 1.1x, 1.1x Gabalio's, with armor 50 and windup 1.0 | Gabalio on floor 18 is already beaten only 26% of the time, so a little more takes it to 21% |
| Per-enemy HP and attack | a table of 42 common enemies | brings every enemy within 30% of its biome |
| Attack roll | the middle half of `Balance`'s range | one roll never decides a fight |
| The Monk's strike | at most `20 + 10 * floor` | the first edition's `5 (floor + 1)^2` one-shots a hero by floor 4 |
| Potions | drops 0.3x, heals 0.6x | potions are the den's real HP, so they must be scarce |
| Kill and room gold | 0.14x, and every common kill adds 20 written gold first (`DenBalance.CommonKillGoldFlat`) | first 0.1x, then 0.12x for the shrine, then 0.14x once repairs cost a tenth of a run. The flat 20 (December 2026) makes a floor-1 kill pay 4 coins instead of 1, so the shallow floors a new heir dies on still fill a purse; floor 1 now pays about 21 gold instead of 8, floor 10 about 150 as before. The Manor's long goals were raised to keep it at 60 to 80 runs (docs/BALANCE.md) |

## Integration decisions

How the Bloodline core was put together, where it differs from the rest of this document or adds to it.

**The turn loop.** `Duel` plays an encounter as steps: `NextChallenge()` returns the next `DuelStep` (kind Attack, Stagger, Chain or WeakSpot, with its `Challenge`), the game or a pilot plays the challenge, and `Complete()` (or `Resolve(verdict)`) applies it and returns a `DuelOutcome`. `UseAbility()` spends the hero's turn on the class ability. `EventRaised` reports every `DuelEvent`: ComboStarted, EnemyRegenerated, Parried, Dodged, HeroHit, WhiffedPast, Blocked, ShadeCloak, FocusGained, AbilityReady, AbilityUsed, EnemyHit, Evaded, Drained, StaggerStarted, FinisherLanded, PhaseChanged, EnemyDefeated, HeroDefeated, PotionDrunk and TurnChanged. `Run` drives the floor: `OpenRoom`/`ResolveRoom` for event rooms, `NextEncounter`, `Descend`, `Escape`, `UseGatekey`, `Bargain`, the potions, and its `Report` for `Progression.Record`. A `RunSetup` (profile, seed, mode, start floor, daily date, the floor's shades) starts a run. The first edition's clock-driven `Duel`, `Run(HeroLoadout, IRandom)`, `RunSimulator.Play` and the timing pilots stay as they were, so the Classic screens and the Java parity tests keep working.

**Combat.**
- Focus belongs to a fight and abilities do not stack (see "Hero classes"). Bulwark holds once per fight and halves the damage of the next 2 failed challenges. Riposte multiplies every blow of the next hero turn by 4, or the next finisher, bomb return or reflected spell if one comes first. Quake hits for 40% of max HP (20% on bosses). Lullaby lasts the rest of the fight and stretches the slowed attacks' windows with them.
- Regeneration heals once per enemy turn, as the combo starts, not on every attack: per attack, a regenerating elite out-healed a Perfect player.
- Enemy traits act on the hero's Good blows. Armor cuts every Good blow. Evasion can dodge Good chain hits, weak-spot hits, stagger slashes and finishers. Thorns prick back on Good chain and weak-spot hits. Perfect blows, bomb returns, reflected spells and Ember Blood burns are never cut, dodged or pricked.
- Heavy Slam's verb is SWIPE (a dodge). A tap on it is a hit at 1.5x, carried by its incoming scale, so the first edition's separate heavy-damage scale is gone.
- Sigil time is `min(2.8, 1.0 + 0.8 * glyph length)` seconds.
- Hero-turn verdicts score 1 on a hit and count no hits taken. A beat a swipe skips counts as missed; a slipped stagger slash resets the finisher. Weak Spot size follows the trace radius scale (Steady and Shaky Hands).

**Pilots.** Human parries carry twice the pilot's timing noise (a Strike parry lands about 84% of the time). The pilot traces at a fixed pace, aims half of a Volley's bolts at the sensible lane, never parries a Grapple (it frees itself after halfway, a Good), and a Rune Door slip is fatal for it. Minigame pilots: Lockpick sweeps at 180/240/300 degrees per second with a ±16 degree set and ±7 degree Perfect, 2 picks and 9 s; Spike Run is Good with at most 2 hits; Temper is Perfect at 7 points and Good at 4; Brew fails at once on a wrong flask; Rat Chase is Good from 3 catches, and a tap on the wrong hole scares the rat for that peek.

**World and meta.**
- `BossId` lives in World; its names match `EnemyKind`.
- The fourth slot rolls the Fallen Kin before an elite. A shade's moves are cut to the floor's tier. Shade gold (25% of what that heir lost) reaches the wallet when the run is recorded.
- Elites get +1 at both ends of the combo range. "armor N" in the enemy tables means a Good counter deals `100 - N`%.
- The First Keeper's phases use the four bosses' full move sets.
- Feats: "first kill" became "discover six gene combos", and "reach floor 20" became "beat the First Keeper".
- The Codex records genes and combos when a child is offered. Second Sight adds no rule of its own. The Daily Den pays no gold.
- Classic uses the turn loop and the den's scaling, with the first edition's roster, Strike and Heavy only, Gabalio every third floor, and the Monk and the Servant from floor 2. Boss Rush puts each boss on its own floor (3, 6, 9, 12), gives a potion between bosses and allows no escape. The Gauntlet is one endless floor drawing from every biome; move tier and combo length grow every few kills, with a potion every few kills.

**Balance changes from the first draft of this document.** Class HP and windows (Duelist 80 to 100 with Good +15%, Brute 130 to 125, Alchemist 90 to 125 with Good +15%, Bard 90 to 125 with Good +15%), the abilities above, and gene numbers: Iron Gut, Stonehide, Bookworm, Ember Blood, Stubborn, Night-Blind, Cursed Blood, Thin-Skinned, Shaky Hands, Restless, Giant, Tiny, Glass Cannon, Old Soul, Hothead, Sleepy, Berserker, Glutton, Teetotaler, Magpie, Ghost-Touched, Collector, Late Bloomer, Early Riser and Sparrow. The tables above hold the new numbers; `docs/BALANCE.md` says why. The economy targets changed with the manor's real cost: 21,310 gold then (25,350 since the economy pass of December 2026), not 34,000, so a late run is worth about 250 gold, not 700, and the manor takes about 75 runs.

**The game on the turn loop.** `GameDirector` starts every run from a `RunSetup` (`ForFamily` with the family's shades, `ForDaily` for the day's heir and seed) and plays each `DuelStep`'s challenge on the `ChallengePresenter`. Each verdict goes to `Duel.Resolve` the moment it is judged, so damage, Focus and the HP bars land with the blow; `Complete()` closes the step when the challenge ends. `CombatPresenter` shows the duel's events around the challenge views (which already play the hero's parry, dodge, slash, finisher, counter and cast). An event room builds ahead, the hero walks to its spot, the camera takes the room's pose, the minigame plays, `ResolveRoom` pays or bites, and the room folds away. The run's own `RunReport` is recorded on the family at the run's end; the family's change hook saves it. Where the game differs from the rest of this document:
- **First meeting of a pattern.** The pattern's one-line rule rides under the verb pill the first time the family meets it, and the codex marks it taught. There is no pause and no 60%-speed replay without damage (pillar 2).
- **The ability button** pressed outside the hero's turn waits for it ("ON YOUR TURN") instead of being refused. It shows the active's own mark (not the class's) and its name, gold with a full ring and a glow when ready, dim while Focus fills. Holding it (0.35 s) opens a small panel beside it with the name, READY or NEEDS FOCUS, and the same two lines as the active's tip; letting go closes it, and that press does not use the ability.
- **Class actives are taught once each.** The first fight of an heir who has an active asks for its tip (`LessonCatalog.For(AbilityId)`, a `BasicLesson` per active: what it does, then its cost and when it works). It is good to know, so it comes as a "New tip" chip at the next calm moment, never a card in the fight. Its Codex page (Rules of the Den) and the active's own page under the classes share its mark; the active's page says what it does, when, what it costs and where the button is. `LessonCoverageTests` fails for an active without a short tip, and `CodexCoverageTests` for one without a page or tip page with a picture of its own.
- **Gatekey and Bargain** share one HUD button above the health potion, mirroring the ability button on the right, shown only while the run allows one of them (the G key on a keyboard; Q is the ability).
- **Map Room.** The Hall does not offer a start floor yet. A run starts on `GameDirector.StartFloor` when the manor has opened that floor, and on floor 1 otherwise.
- **Training Yard.** `Run` refuses practice modes, so the yard is its own short loop on a sparring enemy: up to five patterns the family has met (Strike and Heavy for a new family), each with its rule line, then a slash chain. Nothing is at stake and only the codex records it. There is no pattern picker and no minigame practice yet.
- **Bosses.** Every enemy view has one clip hook (`IBossClips`). Gatekeeper Gabalio plays his own clips: Intro the first time a run meets him and Roar after that, PhaseShift with the phase banner, Strike, Heavy, Charge or Sweep timed to land on the attack's impact, Hit, Stagger, and Death with the crumble before the floor clears. Other bosses use a generic fallback on their rig (shudder, flash, squash). An entrance, a phase shift or a death is never cut short by a later flinch, and a killing blow that crosses a phase line plays the death, not the shift. Phase banners carry the boss's own name and the phase's moves.
- **Camera.** In a fight the camera rises and leans over the hero (`CameraRig.Fight`), and the challenge's sideways nudge is wider (0.5 m for the hero, 0.7 m for the enemy), so the hero fills the bottom third with the feet just above the HUD, the enemy stands whole in the middle third with floor between them, and the corridor sits above. Between fights the follow camera is as before. For a Giant, or any heir whose model stands over 1.15x, the fight camera pulls back at least 55% of the way to the wide frame so the enemy stays in view. A boss's wide frame looks a little lower, so Gabalio fills the arch. Gabalio's gatehouse body is 3.4 m wide and would need a camera about 11 m up to clear the hero completely, so for a boss the check is his head and chest core, not the whole shell.
- **Hall camera.** The menu pose keeps its horizontal field of view across phone shapes (a taller phone sees more above and below, not less to the sides): the den's face sits large in the upper half, the tent on the left, and the heir small at lower right by the fire, above the bottom panel, at both 1080x1920 and 1080x2340.
- **Type.** The challenges' carved lettering (verb pills, judgement words, the stagger) uses Cinzel, the display face.
- **Face to face.** As the walk-in begins the hero steps left and the enemy right, so the enemy shows beside the hero from its first step and before any lesson card (`FightFraming`, `FightFramingTests`; `WalkInFramingTests` walks in every enemy at three sizes). A figure that would cross the right edge of the screen steps out less (`FightFraming.Room`, never under 0.4 m), and for the widest on a narrow phone (the spider, the giant rat, the golems) the camera first stands back a little (`WideFor`). A walk moves along the corridor only: whoever placed the two sideways keeps them there. What a figure waves counts at both ends of its wave (`EnemyLife.Reach`), so the room does not depend on the moment it walked in.
- **A blow is built in layers**, each on its own clock (`FxFactory.Blow`, `FellingTests`): a white core (0.07 s), the shape (the crescent, 0.18 s), the light it throws round it (0.28 s), sparks (up to 0.46 s) and embers that drift on (up to 0.95 s). A Perfect parry gets the light and the embers too. Core, light and embers are one particle system, so the layers cost one more draw. Reduced motion dims the light and halves the embers.
- **The heavy blow, for whoever answers it.** `FxFactory.HeavyBlow(at, power)` fires as a heavy blow lands, with `HeavyBlowAt` (unscaled time) and `HeavyBlowPower` (0.6 and up with a run of Perfects; 1 for a boss bursting) to read afterwards. The High picture's smear listens to it; nothing else has to know what was heavy.
- **An enemy's moves blend** (`CharacterRig`, `EnemyMotionTests`, every enemy in nine poses). The hips turn first and the arm follows, both arrive together, and a blow lets go over a few frames instead of snapping back. A figure that is hit is pressed together with its arm thrown back (it used to stretch thin, up to a third narrower). A staggered enemy reels on its heels for the length of the opening. A robe or a cape that reaches the floor carries a leaning body on its hem, so nothing sinks into the floor. Heroes and Gabalio have clips of their own and are not touched by this.
- **Felled foes come apart** (`Remains`, own code, no physics engine): every part flies off, falls, bounces with less speed each time, tips onto a broad side, lies for about 1.5 s and sinks away. One array of 72 pieces, the enemy's own parts, nothing allocated while they move, and the corridor's walls hold them. With Reduced motion there are no pieces: the figure goes in its smoke.
- **A boss's fall.** The killing blow starts the slow motion (0.25 speed for 0.7 s), the boss reels while light breaks out of it four times, then it bursts (0.55 s of game time after the blow) into light, a floor ring, smoke and its pieces, and the "FALLS" banner comes. Its spoils rise from the remains as 14 gold sparks and fly into the heir; "BOSS SPOILS" and the healing bar follow in the beat they always had. Gabalio keeps his own crumble: the burst comes as he collapses and the sparks leave the heap. The descent waits 2.3 s where it waited 1.4 s.
- **Text never lands on text.** An enemy's line is shorter (about 1.4 seconds), and a fight with one waits for it before the first attack, so it never sits under the verb pill. A phase banner waits 0.75 seconds for the judgement word of the blow that crossed the line, and the next step waits for the banner. A room's banner fades before its minigame starts. Damage numbers that land together (a finisher's beats, an echo) come a beat apart, each in its own lane. Judgement words anchored to an enemy near the side of the screen slide in so no letter leaves it, and a word that would cross the hero rises over the hero's head (hat and crest included). A floating word is measured in the language it is shown in and slides in from the edge, or shrinks, so no letter leaves the screen; a boss's words stay under the line on its rule, even when that line takes three rows.
- **Event rooms.** The hero walks toward the room's spot but stops behind the room's camera, so the minigame is never hidden behind the hero. Only 0.6 m behind, the weapon arm, the head and the glows still reached into the room camera's view, a huge near-lens shape lit white by the room's lamps (the owner's iPhone, a Duelist in the rat holes, December 2026), so the hero is not drawn at all while the room's camera holds (`Actor.SetHidden`, every renderer's `forceRenderingOff`; shown again when the room is left or the run ends there). A result's sparkle rises with its words, not from the hidden weapon tip. The ability button is hidden in a room (it only works in a fight); the potions stay, since they can be drunk anywhere. `MinigameRoomFramingTests` plays every room at 390x844 and 390x664 and fails if one pixel of the heir is drawn, if anything solid that is not the room's covers a board target, or if a HUD button sits within a finger's width of one.

## Modes (6)

| Mode | Rules | Unlock |
| --- | --- | --- |
| **Bloodline** | The full game: heirs, biomes, events, manor, heirlooms, curses | start |
| **Daily Den** | The seed is the date, the UTC day the live side counts (`DailyDen.Today`), so the den, its board and the deeds turn over together at UTC midnight. Everyone gets the same heir (random class, two genes) and den. Manor bonuses are off, so it is fair. Best score per day is kept | first escape |
| **Boss Rush** | The four bosses back to back with your current heir, one potion between bosses. No escape. Time and gold score | first boss beaten |
| **Gauntlet** | One endless floor, enemies from every biome, harder every 5 kills, a potion every 10. Score: kills. The HUD counts "FIGHT n" where a run shows its floor | reach floor 4 |
| **Classic** | The original rules: Strike and Heavy only, Gatekeeper Gabalio every third floor, the whole roster everywhere, no classes or events | start |
| **Training Yard** | Pick any pattern or minigame you have met and practise it on a dummy. No damage, feedback after each try | start |

The Pact of Damnation applies in Bloodline, Boss Rush and the Gauntlet, and never in the Daily Den, Classic or the Training Yard (`ModeRules.PactApplies`; see "The Pact of Damnation").

## Live: the daily side

Gabalio's Den gives a reason to come back each day: a small gift, three deeds, a rule of the day, boards to climb and looks to earn. None of it is sold, none of it runs out, and none of it is a second income. All of it follows the **UTC date** through one clock (`ILiveClock`, `LiveCalendar`; days counted from Monday 5 January 2026), so every player has the same day. The code is in `Core/Live`; the Today sheet is in `Game/UI/Hall/TodaySheet*.cs`.

**Decisions (made without asking; recorded here).**

- No monetization of any kind: there is no shop for money, no ads, and nothing that looks like either.
- Nothing is lost by skipping days:
  - deeds wait for the day;
  - the Hearth's round never resets, a missed week only cools the streak, and one missed day a week is forgiven;
  - season tiers pay the moment they are reached.
- Perks are small and only apply in open modes. The Daily Den is the fair board: everyone gets the same heir, den and rule, with no manor, gear or perks.
- The boards are online (`OnlineLeaderboards`, a Cloudflare Worker with a D1 database) behind `ILeaderboards`, with the device's own boards behind them: a board opens at once from the device or the last online page, updates when the network answers, and says in one line when it could not. The den's own houses only fill a board with fewer than eight players (`FallbackLeaderboards.MinField`) and carry the mark "Of the den". Settings > Online turns sending and fetching off, for the boards and the cloud save alike. See docs/LEADERBOARDS.md.
- Everything a player reads says "Gabalio" and "Gabalio's Den": names, lessons, the Codex, credits and the event cards. Code names (`GaliosDen`, `BossId.Galio`), ids and keys (`galio`, `ultimate-galio`), the project's `productName` and the save's place keep the old spelling, so an old save still loads; the names a save wrote (a heir's killer, chronicle lines) are brought up to date as it is read (`Renames`). `PlayerFacingNameTests` fails on any display text that still says "Gabalio".

### The clock

- `ClockGuard` remembers the latest day it has seen. The day never moves back, so setting the device clock back gives no second gift or second set of deeds.
- A clock more than **30 days** behind is believed (a real reset). The Hearth then accepts that day.
- `Progression.Clock` is injectable; tests use `FixedClock`.

### One reward door, Sigils and the ledger

`Rewards.Grant(progression, reward, source)` is the only way the live side pays. The pact branch pays its Sigils through it too.

- **Kinds:** Gold, Shards, Sigils, Renown, Gear, Pack, Cosmetic, Title.
- **Sources:** DailyDeed, WeeklyDeed, Hearth, Rank, Season, Pact, Run.
- **Daily caps** (deeds and the Hearth only): **250 gold, 12 shards, 40 Sigils**. Anything over the cap becomes Renown (1 per gold, 8 per shard, 4 per Sigil), so nothing is lost and nothing piles up.
- A cosmetic already owned pays **10 Sigils** instead.
- The ledger keeps the last **40** lines (day, source, kind, amount, id) and the day's totals.
- **Sigils** are the house's cosmetic currency. They come only from play: deeds, the Hearth, House Rank, the season track and pacts. They buy looks and nothing else.

### House Rank and Renown

| | |
| --- | --- |
| Ranks | **50**. Rank r to r+1 needs **600 + 60·(r−1)** Renown; rank 50 needs **99,960** in all. Past 50, every **4,000** Renown is a laurel worth **10 Sigils** |
| Renown per run | 10 a floor cleared, 50 a boss (×2 in that boss's theme week), 15 an elite, 8 an event room won, 25 a shade laid to rest. An escape adds 20 plus 1 per 10 gold banked (at most 60 more). New Codex entries add 10 each (at most 50). The first Daily Den run of the day adds 60. In Delvers' Week, floors past the 5th count double. At most **600** a run. The Training Yard gives **0** |
| Track | Every rank from 2 to 50 pays: even ranks give Sigils (15 + 5·⌊r/8⌋), odd ranks give shards (10 + 5·⌊r/10⌋). The special ranks below replace those |
| Perks (open modes only) | rank **10** +2 max HP; **25** +1 starting Focus; **40** +2 more max HP; **50** potions heal 10% more |

The special ranks on the track:

| Rank | Reward |
| --- | --- |
| 5 | title "the Wanderer" |
| 7, 13 | Crypt Cache |
| 9 | Ash crest |
| 10 | 20 Sigils |
| 15 | title "the Dauntless" |
| 17 | Snowfield cloak |
| 19, 27 | Forge Crate |
| 20 | Gilt Edge trail |
| 24 | Gold Leaf crest |
| 25 | 25 shards |
| 30 | Crown device |
| 33, 39, 45 | Plate Chest |
| 35 | title "the Deep Delver" |
| 37 | Trophy Rack |
| 40 | 40 Sigils |
| 50 | title "the Undying" |

The perks were first a potion and a rage potion; the guard test measured that at +11 to +13 points on the boss bands. They were cut to the current four, which together move the bands by **+4.5 points** (Hexmother, half manor) and **+3.3 points** (Shade Knight, late family) at rank 50.

### Deeds

- **Daily.** **43** daily deeds (parries, perfects, dodges, chains, kills, elites, bosses, floors, rooms, escapes, best escape, gold banked, shades, repairs, level-ups, class floors, mode runs, Gauntlet kills, the deepest floor).
  - **3** are drawn a day from the date: everyone gets the same three.
  - The draw is a deterministic shuffle of the pool in blocks of 14 days, so no deed repeats within 3 days.
  - Deeds the family cannot do yet (no elites met, a class not unlocked, a mode locked) are swapped for one it can.
- **Weekly.** **12** weekly deeds, **3** a week, plus a class deed for the week's featured class. They reset on Monday at 00:00 UTC.
- **Rewards.**
  - Daily: **80 Renown** (120 for a hard deed) and **50 gold**; the second slot adds **3 shards** and the third **5 Sigils**.
  - Weekly: **300 Renown, 150 gold, 15 Sigils**.
- **One free swap a day.** It pays nothing.
- **Real runs only.** Deeds fill from real runs and family actions (a repair, a level-up). A Training Yard report fills nothing, so practice cannot fake them. A deed is claimed once.

### The Hearth

- **28 gifts** in a round. A round pays **390 gold**, **36 shards**, **700 Renown** and **26 Sigils** in currencies, plus:
  - slot 7: the title "the Steadfast" (15 Sigils in later rounds);
  - slot 14: a Crypt Cache;
  - slot 21: the Ember crest (15 Sigils later);
  - slot 28: the Hearthfire cloak, then the Heart device, then a Forge Crate.
- **Streak.** It grows by one each day. One missed day a week is forgiven. A longer gap halves it (it never drops to zero). Every 7th day of a streak adds **10 Sigils**.
- **The round never resets.** The next gift waits however long the player is away.

### Rotations

- **14 rules of the day** (Daily Den only, applied to the profile of the day; the rival houses play under them too):
  - Gilded Peril: gold ×2, foes hit 60% harder.
  - Dry Flasks: no potions, +40% health.
  - Iron Hides: foes +35% health, +30% gold.
  - Quick Wind-ups: attacks wind up 15% faster.
  - Open Doors: event rooms ×2.
  - No Rest: no event rooms, +1 potion.
  - Restless Bosses: bosses start in phase two, gold ×1.3.
  - Long Combos: +1 attack a combo.
  - Rat Tide: a Gold Rat every floor.
  - Glass Den: −40% health for everyone.
  - Elite Hunt: every floor's fourth fight is an elite.
  - Brimming Focus: a full Focus bar to start.
  - Rage Feast: two rage potions, rage hits harder.
  - Fading Rings: every ring fades halfway.

  They are drawn in 14-day shuffled blocks, never the same two days running.
- **10 weekly themes**, shuffled every 10 weeks:
  - five class weeks (the class scores ×1.15 on the weekly board);
  - four boss weeks (that boss gives double Renown; one of them is "Gabalio's Week");
  - Delvers' Week (floors past the 5th give double Renown).
- **Seasons of 28 days**, named in a cycle of 8.
  - Each has its own board and an 8-tier track on the season's Renown:

    | Season Renown | Reward |
    | --- | --- |
    | 1,000 | 10 Sigils |
    | 2,500 | 15 shards |
    | 4,500 | 15 Sigils |
    | 7,000 | Crypt Cache |
    | 10,000 | 20 Sigils |
    | 13,500 | 25 shards |
    | 17,500 | the season's look (Skull device, Gabalio's Night cloak, Shade Edge trail, Great Brazier, title "of the Season", in turn) |
    | 22,000 | 30 Sigils |

  - A season look comes round again five seasons later: nothing is gone for good.

### Boards

Five kinds of board: the Daily Den (**fair**), plus class today, class all time, this week and this season (**open**). The keys, the open score, the server and its checks are in docs/LEADERBOARDS.md.

- **The open score** is `(50·floors cleared + 50·depth + 300·distinct bosses + banked/2) × (1 + 0.1·Blight)`.
  - Blight comes from `LiveScore.BlightOf(summary)`: the run's `RunSummary.Blight`, 0 with no pact.
  - Floor 1 cannot be farmed: a board keeps a player's best, and a short run scores little.
- **Local rivals.** Rivals are simulated from the board key: **8** for class-day, week and season boards (stages from a new family to a late one, Human pilots pushing to a target floor). The Daily Den keeps its 9 rival houses.
- **Champions.** The class all-time board has **6 champions**. Each keeps its best season run of the last **6** seasons, so they only ever grow.
- **Faces.** Every row has one. A rival house's face is made from its name (`RivalFace`), in the class it played, so a house is known again the next day; nothing is saved. The family's own row shows the heir who goes down next. On the Daily Den's board every face wears the class of the day's heir.
- **Cost.** A class field takes about **15 ms** to simulate; the six champions take about **180 ms** for one class the first time. The UI warms one rival a frame.
- **The anonymous player id** (16 hex characters) is saved with the family. Entries carry the house, title, class, score, floor, Blight, board and period.

### Looks (the wardrobe)

| Slot | Items | Where it shows |
| --- | --- | --- |
| Crest colour | Blood Colour (each heir's own), Ivory 40, Moss 40, Tide 40, Plum 60, Ash (rank 9), Gold Leaf (rank 24), Ember (Hearth) | the Hall header, banners and tent, HUD, portraits, the heir's cloth |
| Crest device | Banner, Shield 50, Star 70, Candle 70, Heart (Hearth), Crown (rank 30), Skull (season) | the Hall header's crest |
| Cloak | Family Cloth, Midnight 60, Forest 60, Wine 80, Snowfield (rank 17), Hearthfire (Hearth), Gabalio's Night (season) | the 3D heir's cape and sash |
| Trail | Plain Steel, Ember Edge 90, Frost Edge 90, Gilt Edge (rank 20), Shade Edge (season) | an arc of colour off the blade on every slash |
| Hall | Bare Camp, Lantern Row 80, Trophy Rack (rank 37), House Standards 120, Great Brazier (season) | built in the 3D Hall by the fire |
| Title (4 tiers) | the Wanderer (I, rank 5), the Steadfast (I, Hearth), the Dauntless (II, rank 15), the Bold (II, 100), the Deep Delver (III, rank 35), of the Season (III), the Undying (IV, rank 50) | after the house name on every board |

- **Live preview.** Tapping an item previews it at once: the sheet's portrait and marks, the header crest, and the 3D heir and Hall behind the sheet. WEAR or BUY makes it stay. Closing the sheet ends the preview.
- **Prices are in Sigils (shown above).** A daily player earns about **590 Sigils** in four weeks, enough for most of the Sigil items in two months.

### The Today sheet and the summary

- **The banner.** It sits at the top of the Descend page, under the header and far from DESCEND, and is 136 tall. It shows the Hearth's flame with the streak, deeds done, and the rule of the day. A dot and a breathing flame mean something waits to be claimed; the flame is still under Reduced Motion.
- **The sheet.** One tap opens a full-screen sheet with five pages:
  - **Today:** the Hearth with its week and 28-gift round, today's and tomorrow's rule, the weekly theme, the season.
  - **Deeds:** with bars, CLAIM and SWAP.
  - **Rank:** House Rank with the next six steps, the perks, and the season track.
  - **Boards:** Daily Den, class (five classes, today or all time), week and season, each labelled FAIR or OPEN with one line saying what that means. Rows are pooled.
  - **Looks.**
- **Touch targets.** Every button in the sheet is at least 96 px at the 1080 reference.
- **No allocation per frame.** Rows are rebuilt only when a page opens or the family changes.
- **The run summary** adds a live strip:
  - the Renown earned and House Rank, with a bar and "UP n!";
  - deeds done or moved;
  - the board the run climbed ("Knight, today: 3rd, up from 7th, passed House Vell"), worked out one rival a frame.
- **Stings.** Recorded since 1.0.2, with one made in code behind each as a stand-in: `DeedDone`, `GiftClaimed`, `RankUp` and `Overtaken`.
- **The autopilot is never blocked.** It never opens the sheet, lessons are off for it, and DESCEND closes the sheet.

### Lessons and the Codex

- **Seven lessons** (`LessonKind.Live`, `LiveLesson`): Today, the Hearth, deeds, House Rank, the rule of the day, fair and open boards, Sigils and the wardrobe.
  - Each is shown once: Today and the Hearth when the sheet first opens, the others with their page.
  - The lesson card spotlights the page's tab and carries a small moving picture (`LivePicture`): a flickering flame over seven days, a bar that fills to a check, a laurel ring that fills, a turning twist, two marks trading places on a podium, a shield trying on colours.
- **The Codex** lists the live lessons with the same pictures in its **Today** section, and has a **Your House** section: rank and perks, every rule of the day, the week and the season, Sigils and looks, the boards, and the Hearth.

### Codex and lesson coverage (the rule)

Every catalog item the player can meet, own, earn or choose has a Codex page, and every mechanic has a lesson.

- **One page per item, with its own picture.** Creatures and bosses, attacks, elite traits, rooms, modes, biomes, classes and their abilities, genes, combos, heirlooms, gear bases, den events, ledger pages, family events, manor buildings, curses, feats, pact conditions, deeds and the rules of the day.
  - Two items of one catalog may share a picture only when they look the same in the game. Today the only case is gear: bases cut from the same model in the same material (five rings, three helms, three boots and a few pairs) are drawn the same on the hero, so their Codex photos match too.
  - Pictures are the thing itself where the game draws it: a photo of the creature, of the heir wearing the gene, of the heir dressed for the class, of the gear model as worn. Otherwise a sketch made for that item (each of the 14 attacks and the rooms without a game of their own have their own `GestureDemo` sketch) or a mark of its own (heirlooms, curses, feats, deeds, rules of the day, buildings, the older elite traits).
  - Guard: `CodexCoverageTests` lists the catalogs. A new item of a listed catalog is checked with no test change; a new catalog must be added to its list.
- **One lesson per mechanic.** `LessonCoverage.Mechanics` is the explicit list (the duel, each attack, trait, room and mode, gear, today, the pact, the family, the den events, each sense, the secret boss, and the "between fights" discoveries: classes, genes, combos, heirlooms, the manor, curses, feats, biomes). Guard: `LessonCoverageTests`. A new mechanic goes on the list with its lesson.
- **Lessons stay short and out of the way.** Two or three lines in the game's voice, a picture (the Codex shelf's mark or sketch), shown once. They never stop a fight: the discoveries are taught on the page that shows the thing (Manor, Curses, Feats), in the heir picker, or at the floor gate before a new biome. A lesson asked for while another is up waits its turn.
- **Coverage, measured.** Before this rule (QA pass at 1120a34): 157 features without a lesson of their own, 51 without a Codex page, about 59 with no picture or a shared one. After: every catalog item has a page, every listed mechanic a lesson; the per-item lesson gaps that remain (each gene, combo, feat, building, curse, biome) are taught by their mechanic's lesson and their own page.

### Pacing the lessons

A new player meets many things for the first time in the first minutes. Before 0.8.1 every first showed a card, and the cards piled up (measured below). Now every card passes one gate, `Progression.MarkLearned` asking `LessonCard.Admit`, which asks the budget in `LessonPacer` (`Core/Meta/LessonPacing.cs`).

- **Two kinds** (`LessonNeeds.Of`).
  - *Needed now*: the player cannot get through the moment without it. These still interrupt at their moment:
    - parry and dodge: Strike and Heavy Slam, the first time each is thrown;
    - your turn's slash chain (`basics:YourTurn`) and the stagger's finisher (`basics:Stagger`);
    - every mini-game room, the first time it is played (`room:*`);
    - the gate's choice to go down or escape (`basics:FloorGate`);
    - "who goes down?" after the first fall (`family:WhoGoesDown`).
  - *Good to know*: everything else. That covers the later attacks (each already shows its verb and a line on how to answer it over the enemy), potions, Focus, bosses, elites, elite traits, genes and senses, den events, gear (drops, wear, the body, the shrine, packs, shiny), the Manor and the other discoveries, Today and the live side, the pact, the family's other lessons, the modes and continuing a descent.
- **Good-to-know lessons never interrupt.** At their moment a small chip slides in at the right edge for 5 seconds ("NEW TIP · TAP TO READ" and the title, `TipChip`). It does not pause the game.
  - The chip never shows while a fight is on screen. A lesson whose moment comes in a fight waits in a queue (most useful first: the rules of play, then the family and gear, then the rest) and goes out at the next calm moment, between rooms, at a gate or in the Hall, 6 s apart.
  - A tap opens the card, with the spotlight its moment had.
  - Over a Hall page with a heading (all but Descend) the chip sits in the page's heading strip instead, and the heading steps aside while it is up: those pages are cards and buttons to their edges, so its own spot would cover one (`HallScreen.TipLane`; guarded on every tab at 390x664 and 390x844 in English, Turkish, German and Spanish).
  - In the den the chip hangs under the satchel, above the gate's sheet (`TipChip.DenDrop`). An open event card and the run's end count as a fight: on a short phone both reach the edges, and neither a choice nor a fall is the time for a tip. Guarded by `LessonPacingTests.The_tip_chip_keeps_clear_of_the_dens_cards`.
  - Untapped, the lesson stays unread. Its Codex page opens, marked new, and reading it there reads the lesson. Its chip may come back once at a later moment, at least 2 minutes of play on (`TipShows` = 2, `TipReturn`); after that it lives only in the Codex. The count is saved with the family (`codex.tips`).
- **The budget on cards.**
  - Never two cards back to back: a needed-now card waits at least 8 s of play after another (`BackToBack`; paused time does not count). Held back, it asks again at its next moment.
  - Since only needed-now cards interrupt, two cards closer than about 45 s are always both about the thing on screen.
  - The Hall shows at most one card a visit. The rest wait for later visits.
- **Nothing is lost.** Every lesson can still be reached (its moment, its chip, the Codex), and the coverage guards are unchanged.
  - The Tips switch off means no cards and no chips.
  - "Reset tips" brings both back, the chip counts included.
  - The Training Yard practises on a dummy and is left as it was; coming back from it to the Hall costs at most the Hall's one card.
- **Guards.**
  - `LessonPacerTests` (EditMode) checks the kinds, the gap, the Hall's one card, the queue order, and the chip then the Codex.
  - `LessonPacingTests` (PlayMode) plays a fresh family's first descent with the cards on (the autopilot reads each for 2.5 s, `?lessons=1`). It fails if two cards come closer than `BackToBack`, if a good-to-know lesson shows a card, or if the descent shows more than 6 cards. It also checks the chip's place at 390x664 and 390x844, clear of the Hall's header, Today banner, mode row, heir card and tabs.
  - `LessonTimelineTests` with `GALIOS_LESSONS=1` writes the timeline of three descents.
- **A card is never left up.** A card runs on its caller's coroutine; if the caller closes under it (the heir picker chosen from the keyboard while its card was up), the card lets go of the screen and the clock by itself. The picker and the growth screen also ignore Return and the autopilot while any card is up (`LessonCardTests`).
- **Cards with two ideas** (left whole for now, noted for a later split): Potions (the healing flask and the rage flask), Stagger and Finisher, Focus and Ability, The Living Family (the family ages; who may go down), Loot (what drops; what is kept after a fall), Might (veteran might; blood might) and The Pact of Damnation (the pact; Blight).

### Economy guard (measured)

The live side must stay a top-up. `LiveEconomyTests` play a daily player through the family simulator (`LiveEconomy.Month`) for 28 days at 4 Bloodline runs a day. The player claims the Hearth's gift, every finished deed and every track reward, and swaps a deed a day. The ledger then says what the live side added. Three seeds:

| | Runs (112) | Live side | Uplift |
| --- | --- | --- | --- |
| Gold | 44,539–52,500 | 4,380–4,530 gold, plus 86–163 gold if every reward item were sold | **9.5%** (limit 20%) |
| Shards | 1,166–1,583 | 190–242 | **15.5%** (limit 20%) |
| Sigils | – | about 591 | looks only |
| House Rank reached | – | 22 | – |
| Deeds claimed / gifts | – | 69–72 / 28 | – |

The guard tests also check:

- No day pays more than the caps, however much is claimed.
- A swap pays nothing, and a deed or a gift cannot be claimed twice.
- Selling every rank-track pack at the best price is under a quarter of the Manor.
- Rank 50's perks move the boss bands by at most 5 points. Measured: Hexmother 53.5% → 58.0%, Shade Knight 48.2% → 51.5%, over 400 runs each.

## Continuing a descent

A phone kills a backgrounded game and a tab gets closed; a run should not die with it. The descent is saved at safe points beside the family, and the Hall offers to continue it.

- **Safe points.** The run is written only between rooms, never inside one: before the first room (the run set up, not started), after each fight's loot, after an event room, after a den event resolves, after a potion drunk between rooms, at the gate, and again once the stairs are chosen. A fight, a room's minigame or a den event's card is never saved: a game closed there continues from the safe point before it, and the next room is dealt again from the same dice, so it is the same enemy, the same room, the same event card. A fight cut short starts again from its beginning with the heir as they were before it. Nothing is rerolled: the dice, the gate's choice and every count are in the snapshot.
- **What the snapshot holds** (`RunSnapshot`, Core, versioned, JsonUtility records): the family stamp (its run count and year when the descent began), the mode, seed, start floor and Daily Den date, what to do first when continued (start, take the stairs, or nothing), the resume count, and the record the hero was built from (`ProfileSourceRecord`: the heir as recorded, the Haunted ghost, might, manor, rank, pact, heirlooms, worn gear, curses, the family's legacy boons, the day's mutators; a snapshot from before the legacy was saved takes the family's book as it stands), so a continued hero is the same hero whatever was changed in the Hall since. Then the run: phase, floor, room, depth, gold, kills, the run's, gear's and pact's dice, the floor plan and the room schedule, the den events (their schedule and dice, the floor's event and its effects, the vow, the trial, the trophy, the shade's strikes), the heir in the den (health, potions, rage, focus, Bulwark, Riposte, Lullaby, the Shade Cloak), the Hiccup gene's count, and every count the summary, the feats, the deeds and the boards read at the end. The dice are hex text and the few fractions the bits of a double, so nothing rounds. A playtest's autopilot adds its own dice so a seeded playtest continues with the same hand. A snapshot is a few kilobytes.
- **Determinism.** `RunSnapshotTests` play seeded autopilot runs in five modes (Bloodline with gear and a pact, the Daily Den, Boss Rush with a pact, the Gauntlet, Classic, and den events forced and taken), snapshot every safe point, continue each one in a fresh object graph and require the very end the run that never stopped reached.
- **Saving.** Under `galiosden.run` (with the save slot's suffix) in the same store as the family: IndexedDB through PlayerPrefs on the web, a file on phones. It is written only at safe points. The page's `visibilitychange` (to hidden) and `pagehide` write the family again and flush PlayerPrefs, then the page syncs IndexedDB (`GaliosDen_WatchPage`). A snapshot that cannot be read, that another version wrote, or whose stamp no longer matches the family (a run was recorded since, or another year) is dropped at launch. The run is recorded on the family the moment it ends, before the fall or escape plays out, and only then is the snapshot cleared, so a game closed during the fall finds the death already written. Abandoning clears it too. Old family saves load unchanged; the snapshot is a separate key they never had.
- **The heir is below.** While a descent is under way or waits (`Progression.InTheDen`, not saved), the worn gear stays on: it cannot be equipped, taken off, swapped, sold or salvaged ("Worn in the den. It comes off when the descent ends."). The Hall's other changes (manor, curses, the pact, legacy boons) do not reach the waiting hero, who was built from the snapshot's own record.
- **The Hall card.** Above DESCEND, where the mode strip stands: "IN THE DEN", the heir's name, "Mode · Floor N · Room S of 5" (at the gate, "At the gate"; Boss Rush has floors only, the Gauntlet's rooms have no end), a wide CONTINUE and a smaller ABANDON. While it shows, the mode strip, the pact bar and the Daily board step aside and DESCEND is locked ("Continue or abandon the descent below first"): no other run starts while one waits. ABANDON asks first ("ABANDON THE DESCENT?", ABANDON or KEEP IT) and then follows the pause menu's ABANDON RUN: the descent is dropped and nothing is recorded, the heir comes home with nothing. The pause menu's ABANDON RUN asks the very same question first (`AbandonQuestion`) and clears the snapshot the same way. KEEP IT is the gold button; a tap outside, Escape and Android's back all mean KEEP IT.
- **No free rerolls, counted.** Each continue adds one to the run's resume count (`RunReport.Resumes`). The summary says "Resumed once" or "Resumed N times". The kicker on the card shows it once a descent has been resumed.
- **The Daily Den and the boards.** A resumed run counts in full: the Daily Den keeps its snapshot's date and seed (continued the next day, it is still that day's run and its score goes to that day), and the boards take it like any other. The resume count is stored beside the score on every board entry (`LeaderboardEntry.Resumes`, `BoardEntryRecord.resumes`; old saves read 0), so a board can show or weigh it later. Since a fight restarts from its beginning and every room is dealt from the same dice, closing the game buys no reroll, only the same fight again.
- **Lesson.** The first time the card shows, the Continuing a Descent lesson ("CONTINUE") explains it, with its own small picture (the heir on the stairs, the dark falling and lifting, the heir still there); the Codex keeps it under Rules of the Den with the same picture.
- **Proof.** `ResumeTests` (PlayMode): a seeded autopilot run closed mid-fight and opened again ends exactly as the same run never closed, with "Resumed once" on the summary; ABANDON asks, cancels and drops; the pause menu's abandon clears the snapshot; broken, older and stale snapshots are dropped while the family loads; each of the five run modes is saved and continued in its mode; the card fits at 390x844 and 1080x1920 beside the seven tabs and the Today banner; the lesson shows once and the Codex keeps its picture.

## Moving a house

A house lives on one device. Settings, Save backup takes it to another: the web, Android and a Mac read the same code. While Online is on, the house's key does the same with sixteen letters (see "The cloud save"); a code needs no server and no connection.

- **The code** (`BackupCode`, Core): `GABALIO1-<slot>-<length>-<checksum>-<text>`, the save as it is written, compressed, in letters a message does not change; spaces and line breaks on the way do no harm. The length finds a cut code, the checksum a changed one, and only the code's own version or the save's decides that it is newer. Each has one sentence for the player, and nothing is touched. SAVE FILE writes the same text with a line for people above it.
- **Before a house is replaced** both stand side by side: name, year, generation, gold. REPLACE IT writes the present house as a code beside the save (the `.backup` copy) and only then the new one; without room for both nothing changes. The page offers that copy with BRING BACK, which is itself a replacing, so it can be turned round.
- **What moves** is the family. The device keeps its own preferences (sound, language, reduced motion, haptics, tips switch, visual cues, the Hall's music). A waiting descent is not in the code and ends with the house that leaves, and the question says so.
- **Developer houses** (a `?dev` slot) go only into the same slot, players' houses only into a player's.
- **The way out** (`IDevice`): the clipboard and files of each system. The game reads the clipboard or a file only on PASTE CODE and OPEN FILE. In a browser the page itself shows a small card where a tap in the canvas is not enough. The iOS app has the clipboard only.
- **Lasting storage.** After the first descent is recorded the page asks the browser to keep its data (`navigator.storage.persist`); Firefox shows a question for it, so it is asked once. Safari clears a site's data after a week without a visit, and every browser on an iPhone is Safari: only there Settings and the page say so. A game on the home screen has a store of its own, so a house goes there with a code too.
- Proof: `BackupCodeTests`, `BackupTests`, `SoundLevelTests`.

## The cloud save

While Settings > Online is on, a copy of the house is kept on the server (the boards' own). The device's save stays the one that counts: the copy never slows, blocks or replaces it without a yes.

- **The key** (`HouseKey`): sixteen letters and digits from the system's secure random source, in Crockford's base 32 (no I, L, O or U), shown as XXXX-XXXX-XXXX-XXXX. Reading one forgives small letters, spaces, missing dashes, and O, I and L written for 0 and 1. There is no account: whoever has the key has the house. It is made at the first upload and lives beside the save (`galiosden.cloud`, `SaveService.CloudKey`), never in the save or a backup code. In a browser it is also kept in localStorage (`PageNotes`), which writes at once: IndexedDB loses what a closing tab wrote last, and the house that went up in that moment would come back as "played on another device".
- **Going up** (`CloudSave`, Core): only from the Hall, only after the first descent, only when the house changed, once a minute at most. Leaving the page or switching Online on again may send ten seconds after the last one. A failure, a 429 among them, is silent: the next try comes after a minute, then two, up to ten. Never sent: a house from `?fresh`, `?dev` or the lab, the autopilot's, or one in a test's slot (`OnlineConfig.IsPlayers`).
- **Two devices.** The server counts the saves under a key, and an upload names the count it knows. The first Hall of a session asks whether the count has moved. If another device has saved since, nothing is written over: "Which house stays?" shows both houses, and the gold button goes to the one with more descents (`HouseQuestion`). Taking the other house keeps this one as the backup copy (`GameDirector.ReplaceHouse`); keeping this one sends it over the other. Back means not now: nothing goes up, and the question returns in the next session or on Save backup. This device's own save, whose answer was lost on the way, and a house that differs only by a new day are no question.
- **Never in the way** (`CloudWatch`): the question and the reminder wait until the Hall has been quiet for 1.2 seconds, with no descent, scene, lesson, tip or sheet. A frozen frame does not count as quiet.
- **Save backup** shows the key with COPY KEY and one line on how the copy stands. PASTE CODE takes a key as well as a code. The device goes on under the key it was given, and BRING BACK returns the old house to its old key. After the third descent a tip tells of the key, once (`LiveLesson.HouseKey`).
- **Going away.** Online off deletes the copy and keeps the key, so switching it on again saves under the same one. Reset all progress deletes the copy, and the next house gets a new key. A deletion that could not be sent is written down and sent later.
- **Which server** (`OnlineConfig.Choose`): released games use the players' server. The editor and batch runs never do. A page served from this machine or the home network has none unless it says `?boards=live`, and `?boards=http://127.0.0.1:8787` points a playtest at a local copy.
- Proof: `HouseKeyTests`, `CloudSaveTests`, `HouseMatchTests`, `LaunchOptionsTests`, `CloudSaveScreenTests` (a server in memory), and `LocalServerTests` against `wrangler dev` on 127.0.0.1:8787, skipped when nothing answers there.

## Feel and polish

The game should feel finished at 120 fps. Small animations everywhere, none of them in the way.

- **Frame rate.** 120 fps in the WebGL build on a recent laptop, and steady 60 on a mid-range phone. Every animation is driven by delta time (unscaled time for UI, so pause and hit-stop do not freeze menus). Springs are substepped. Nothing allocates per frame: no LINQ, closures or new arrays in `Update`. Popups, particles and coins are pooled.
- **What a fight costs** (`FightCostTests` prints it and holds the limits). Draws of the corridor alone: Crypt 56, Library 73, Forge 81, Court 43, Deep 48 (limits a tenth above, the Deep 57); hero and enemy together at most 53. A blow, a fall and a boss's burst allocate nothing worth counting and cost no long frame.
- **Nothing is baked twice.** Baking an enemy (merging and painting its shapes) took 12 to 35 ms on a laptop, several frames on a phone, each time one walked in. The meshes of the last 14 kinds are kept (`FigureCache`), so the next of a kind takes under 1 ms. Not kept: Galio, who repaints his, and figures made after an heir (the Mirror Shade, a fallen heir's shade). The corridor's 12 variants are all baked under the curtain when a biome opens (`DungeonView.BakeRest`): two or three of them used to be baked in the middle of a walk, a 47 ms frame each.
- **One motion language.** A small tween and spring helper is used by every screen: ease-out-back for things that appear, ease-in for things that leave, 120 to 220 ms for UI, springs for anything that follows a finger.
- **UI micro-animations.**
  - Buttons dip to 94% on press and spring back.
  - Tab switches slide an underline, and content cross-fades.
  - Cards and list rows come in staggered by 30 to 40 ms.
  - Numbers roll when they change. Gold coins fly to the wallet.
  - HP bars leave a pale trail that catches up after hits.
  - The Focus pips fill with a pop, and the ability button breathes when ready.
  - Locked items shake gently when tapped and say why they are locked.
- **Combat juice.**
  - The pattern verb pops in with a slight overshoot.
  - A Perfect gets a camera nudge, a ring burst, a quiet oud note on every third of a row (`PerfectRow.Sings`; a Good answer and a landed slash have none, the steel speaks for them) and a hit-stop in two parts: 25 ms when it is judged and 55 ms when the blade lands. The stop slows game time, so it never moves a timing window.
  - A failed challenge gets a red edge flash and a short shake. The shake is off with reduced motion.
  - **Perfects in a row** show from the third on: a small diamond with the count beside the judgement word, never over the enemy. The run counts them (`PerfectRow`, `Run.PerfectsInARow`): attacks, every beat of a slash chain, weak spots and event rooms; a stagger's free slashes neither add nor break. At 3, 6 and 10 the diamond, the light of the blade's arc and the sparks of every blow grow a step and turn from gold to ember, with the particles already there. A Good or a miss ends the row: the last count goes grey beside the word, cracks and falls, a low tek sounds and the oud starts from its tonic again. Reduced motion fades it instead.
  - **Too soon.** A touch while an attack is announced and cannot be answered yet costs nothing and says so once: TOO SOON, small, over the enemy (the early tell of the Paranoid gene or of gear, the gap between a Twin Strike's rings, the moment an enemy squares up). In the first 0.3 s after a verdict a touch still belongs to that verdict and says nothing. The "every tell shows 0.03 s earlier" perk of gear is a real head start now; the timing windows are the same.
  - Drag patterns leave a soft trail under the finger.
- **World life.** Heroes breathe, blink and sway (plumes, capes, oud). Fires and candles flicker. Dust drifts. Props idle (rune circles turn, cauldrons bubble).
- **Reduced motion** turns off shakes and big camera moves. Fades and small scale changes stay.

## Type, text and the look of the UI

The words should feel like magic, and the screens should look like a professional, finished game. Detail and depth matter.

**Three typefaces**, all under the SIL Open Font License, in `Assets/GaliosDen/Fonts` with their licenses:

| Role | Font | Used for |
| --- | --- | --- |
| Display | **Cinzel** (carved fantasy capitals) | Title, biome and boss names, banners, heir names, the pattern verbs (TAP, SWIPE ←, TRACE), PERFECT, STAGGER, damage numbers |
| UI | **Inter** (Regular, SemiBold, Bold) | Buttons, counters (HP, gold, Focus), short labels, effect text in cards |
| Lore | **IM Fell English** (and Italic) | Enemy quotes, heir stories, the family tree's inscriptions, Codex entries, gene flavour |

**Type scale.** 72 for the title, 44 for banners, 32 for headings, 22 for body, 16 for captions. Line height 1.2. Never more than two sizes in one card.

**Magic in the letters.** Used with restraint: the bigger the moment, the more effect.
- **Gold fill.** Display text uses a vertical gradient: pale gold at the top, deep amber at the bottom. It has a thin dark outline and a soft warm glow underlay (TMP SDF), never a hard drop shadow.
- **Shimmer.** On titles, boss names and newly unlocked items, a bright band sweeps across the letters every few seconds.
- **Spelled-in reveals.** Banners write themselves letter by letter. Each letter rises 6 px, fades in and leaves a short spark. Lore text types in, but faster.
- **Living words.**
  - PERFECT pulses and throws a few sparks.
  - Damage numbers pop with an overshoot, drift up and fade. An enemy's stand in lanes beside it (`DamageNumbers`): a new one always takes the lowest lane and pushes the older ones up, smaller, so no two print on the same spot. Size says weight: side effects 54, slashes 64, crits 86, a finisher or weak spot 104, and up to 16 more for a bite of a quarter of the enemy's health. A stagger's finisher shows its own number first, then the slashes run into it and it rolls up to the TOTAL of the row.
  - STAGGER and FINISHER slam in with a brief chromatic glow.
  - The pattern verbs ride over the enemy with a small bob.
  - Gold, scores and HP roll up or down instead of jumping; the last digit lands with a tiny bump.
- **Always readable.** Effects never cover the letters. Fight text keeps its outline over any background, and reduced motion keeps the colour but drops the shimmer and sparks.
- **Runes and ornaments.** Thin gold dividers with a diamond in the middle, corner flourishes on panels, small rune glyphs as bullets. They are built in code like the rest of the art.

**Depth in the panels.** Every panel is layered:
- a soft outer shadow
- a dark obsidian fill with a vertical gradient; only big cards carry grain
- a light inner edge along the top
- a thin gold trim that carries its own corner ornaments

Buttons are carved:
- a bevelled top, a darker lip underneath
- pressed, they sink 6 units and darken
- a chosen tab or filter has a small gold diamond under it
- a locked one is flat and grey
- primary buttons are gold; one stands on a screen at a time

A lesson darkens the screen and leaves one round, soft-edged hole over what it is about (`SpotlightDim`).

**The kit in 1.0** (`Scripts/Game/UI/Kit`). Same places, same names, more depth:
- **Panels** (`Chrome.Panel`) are lit from above: a pale edge along the top that fades down the sides, an inner light that dies by a third of the way down, and grain in three sizes. Rows are flatter than cards, so a list still reads as one thing.
- **Buttons.** Pressed, the face sinks onto its lip, its light goes out and its label follows it.
- **One warm light a screen.** `Chrome.Warm` puts a single soft glow of the screen's own colour behind its head: fire in the Hall, forge orange in the Manor, brass over the feats.
- **Sheets have weight** (`SheetMotion`): 0.21 s in with a small overshoot, 0.15 s out the way they came. A sheet on its way out is closed already: it takes no taps, and `Open` says no. Reduced motion: a fade in place.
- **Tabs move the way you went**: a tab further right comes in from the right.
- **Small print starts at 30 units** (`UiSpace.MinText`); `UiShot` fails on anything smaller.
- **Bars** (`FillBar`: health, the enemy's health) have a black edge that cuts them out of any background, glass over the colour, a bright tip where the colour ends and quarter marks at the foot. Every bar stands where it stood, in the size it had.

Icons sit in round medallions with a rim light. The HUD floats over a gentle vignette. Colour is disciplined:
- obsidian and gold for chrome
- the crest colour for the family
- red only for danger
- teal for magic and Focus
- green only for healing

**Text is short.** One line of rules per card. Numbers carry the meaning, words give the flavour.

**French.** Nothing agrees with a person, because the game never says whether an heir is a man or a woman: titles are noun groups ("Kaan Tête de Mule"), the chronicle is in the passé simple. A new creature, boss, attack, class or mode puts its first word into the gender list of `FrenchWords`; `FrenchTests` fails until it does.

## Screens

All screens are built in code with `UiKit`, portrait, one-thumb.

**Any window.** The world fills the window at every shape; the interface keeps the portrait column it was made for.

- **One column** (`SafeArea.Column`): as wide as the screen up to 9:16, else 9/16 of the height, in the middle. Every root with a `SafeAreaFitter` is that column, so it is always 1080 units wide. Layers that run under a cutout on purpose (popups, tip chip, credits) use `SafeAreaFitter.FitColumn`.
- **The column shows the phone's picture.** The camera's vertical angle does not change with the width, and a pose framed for a shape counts the column's, not the window's (`CameraRig.Shape`). World to screen, touches, the challenge stage, the 180 degree gene and a lesson's light therefore agree at every shape. `WideWindowTests` compares them with 1080x1920.
- **What belongs to the edges crosses the window**: scrims, fades, flashes, vignette, embers (`WindowCover`), top and bottom shades, the Hall's tab bar plate. No shade between column and sides: the vignette and the plates behind texts were enough in every place looked at.
- **Wide extras** stand only in a wide window (over 0.68, `HallSides`): forest, mountains, stars, two lanterns and fireflies left and right of the Hall. Nothing of them stands in the strip a phone sees, and a phone never builds them. Corridors, gates and event rooms go on past the column by themselves.
- **The Hall steps aside** in a window wide enough for both (`SafeArea.Aside`): its cards and pages stand in a column at the right, and the camera looks at the den, the tent and the heir from a pose of its own, so nothing covers them.
- **Past 21:9** (2.4) the sides go dark (`SideShade`) instead of showing more world.
- **Words keep off the names.** A verdict (PERFECT, MISS) rises no higher than the foot of the enemy's plate (`JudgementPopups.Ceiling`), whatever the window's height. `WideWindowTests` holds it there on a small enemy and a tall one.
- **Night-Blind** measures its dark rim from the column, so a wide window is no lamp. Grey, blur and sway work on the whole window.
- **A phone on its side** (touch first, page under 500 CSS px high) gets a card, "Turn your phone upright" (`SidewaysCard`), over everything. It pauses a fight through the same door as a hidden tab, so the pause sheet waits behind it. Tablets, computers and the store apps never see it.
- **The macOS app** opens at 1280x800, can be resized and can fill the screen.
- **In a first fight** the verb plate, with its rule line, stays under the instruction line (`HudView.HintFoot`).

- **Hall** (home): the den's mouth at dusk, the current heir standing by a fire. Title and the family name at the top, wallet and generation under it. Bottom tab bar, seven tabs of 152 px at 1080 wide (hit areas 176 px tall): **Descend**, **Family**, **Armory**, **Manor**, **Codex**, **Feats**, **Curses**, plus a cog for settings. `HallTab.Armory` was added last so the saved numbers of the older tabs hold; on screen it stands third.
  - **Descend**: a big Bloodline card (heir portrait, "Generation 7, Selin the Bard"), and smaller mode cards with lock hints. Curses toggle when unlocked.
  - **Family**: the tree. **Manor**: building cards with level pips, cost, and a lock reason. **Codex**: a picture book of collapsible sections (see **Codex** below).
- **Choose an heir**: the children stand side by side in 3D, each lit in turn as you swipe. The card under the selected child shows name, class, genes with one-line effects, and the inherited marker. Then **Descend**.
- **Fight HUD**: floor and biome, encounter dots, the enemy's name and traits, HP bars, potion buttons, the Focus pips and the ability button, the Gatekey or Bargain button when it applies. The pattern verb appears over the enemy as each attack starts.
- **Event room**: the room's name, a one-line rule, the minigame, the result.
- **Floor gate**: Descend or Escape, the next boss's name and portrait if a boss floor is next.
- **Result**: fall or escape, the heir's story sentence, gold banked or lost, new feats, then the children. Decisions:
  - **SHARE** stands beside the way on, small and quiet, and only where a picture can go somewhere (`IDevice.TakesPictures`). It draws one 1080 by 1350 picture (`RunPicture`): the heir in 3D as they went down, name, class, generation, how it ended, floor, gold, kills, the house and its year, the game's name. The Daily Den's guest has no generation. The picture is shown first; only a second tap sends it. Nothing is drawn or sent by itself, and nothing is in the file that is not in the picture.
  - Where it goes: the browser's or Android's share sheet (Android 10 and later also keeps a copy in Pictures), a download where a browser has no such sheet, `~/Pictures` on a Mac, with the place named.
- **Pictures in the screens** (`UI/Stage`). A small 3D scene in a frame says what the words used to say. Decisions:
  - **How.** `SceneStage` draws a scene of its own (layer 29, one light, own ambient) into a texture the size of the picture, at most 30 times a second, and only while its screen is up, in view and not transparent. With Reduced motion it is drawn once and holds still. The texture goes when the screen goes, so a fight carries none of it. Everything that does not move is baked into at most three meshes; a test holds every scene under 90 renderers.
  - **Fallen**: the heir's own helmet and weapon on a small grave with a candle, the house's crest over it, and the floor and the killer carved into the stone. The carving is real text laid on the stone (`RunSummaryView.Carve`), so it is in the player's language and stays sharp. **Escaped**: the heir as they looked that day walks out of the den into the morning, and the pile of gold they carry grows with what they bring home.
  - **The numbers land** one after the other, each with a small thud, floor first and gold last; a tap lands them all at once. The picture takes whatever height the lines leave, never less than 360 units.
  - **Manor**: the house on its hill at dusk. Every building stands where it will always stand and is drawn from its level (`ManorScene`): staked ground at none, then more with each step. The forge smokes, the infirmary hangs out lanterns, the barracks raise a banner per class, the nursery lights its window, and the old tree carries a lantern for every step of the family's legacy. A coin floats over whatever the purse can pay for. A tap leans the camera in and opens a plate with the next step and its price; a tap on the hill leans back. The list with its buttons stays underneath, for buying quickly.
  - **Gate**: the stair down in the light of the biome that waits below, the way up open or barred, and a boss on the next floor as a pair of eyes in its own colour. **Den events**: ten dioramas, one for each event, over its story; the picture takes the height the choices leave (190 to 440 units).
- **Feats** are medals on a board, three to a row (`Medal`). The metal says what a feat pays: bronze up to 200 gold, silver up to 500, gold above. Until it is earned the medal is grey iron on a grey ribbon; earned, the ribbon takes the house's colour. The plate on top holds the medal that was tapped, what it asks and what it pays.
- **Today** opens on the family's hearth (`HearthScene`): the fire is as big as the streak (cold ash and one ember at none, full at seven days), the seven candles on the mantel are the days of this week, lit where the gift was taken, and today's gift waits tied up on the bench until CLAIM. On a short phone the picture is lower, so CLAIM stays in sight.
- **Pact**: every condition is a seal pressed in wax (`PactVisual.Press`), its picture stamped into it. Not sworn it is cold and grey; sworn, it takes its boss's colour and cracks glow through it, brighter with each rank. The great seal at the top burns with the Blight (full heat at 20) and warms the head of the sheet.
- **Credits**: a slow roll over the 3D Hall (the camera drifts past the banners, the fire and the den's mouth), with embers, a vignette and each section's title writing itself in. Decisions:
  - **Words.** Built in Core (`Credits.Build`) from the save, so they are tested without the screen. Every role (design, programming, art and animation, music, sound, writing, balance, testing) reads Egecan Aktan. Then the family's own page: "The House of X", founded by the founder, each heir who descended (class, generation, escaped with N gold, fell on floor N to the killer, or still living; the sibling who stayed home is not listed; more than 40 heirs ends with a count), the bosses felled, deepest floor, gold banked. A line is left out when the save holds nothing for it. It ends on "Thank you for playing.", the game's name, and small, the typeface licence line and "Made with Unity". Nothing else is credited.
  - **When.** The first time the saga ends (the First Keeper falls, `RunSummary.SagaEnded`) the credits roll once after the victory summary and before the Hall, with the words "The den goes deeper. The descent goes on." That they were shown is `Progression.CreditsSeen` (saved in the settings record; an old save reads false). Settings has a Credits row that replays the whole sequence any time, without the epilogue, and does not touch the flag. The autopilot never rolls them. `Credits.WhenSagaEnds` is the single hook: a later boss (the secret one) passes its own "first time" and gets `CreditsKind.Reprise`, the shorter sequence without the role list, through the same `RollCredits` flow.
  - **Timing and control.** About 68 seconds at normal speed (`CreditsView.BaseSeconds`; it was 3.5 minutes, the track's length, until the owner found that too slow in December 2026), with every line on screen for at least 4.5 seconds (`MinOnScreen`): a family page long enough to break that lengthens the roll instead. The song is not tied to the roll. Holding a touch, the mouse button or Space hurries it about four times (`HoldSpeed`) and letting go returns to normal; two quick taps, the Back button or Escape leave. With Reduced Motion it is calm pages that fade in and out, no roll, no embers, a still camera.
  - **The track plays to its end** (`MusicPlayer.PlayOnce`): it does not loop, and leaving the credits does not cut it. While it sounds the Hall and its menus can ask for their music but wait; when it ends the player moves on to the last request. The one rule that cuts it short is a descent: starting a run or the Training Yard asks through `MusicPlayer.PlayDescent`, and the den's track cross-fades in over it. Mute silences it without ending it. The end is found on a real-time clock against the clip's length (not `AudioSource.time`), that runs while the voice sounds and, after a short grace, even when it does not, so a device with no sound cannot hold the Hall's music back for ever; a cut-off voice resumes where the clock says. A browser does not know a downloaded track's length at first (Chrome until it is decoded, Safari and iOS until the audio element has read the header, which may wait for playback), so the length is asked for until it is known, the length written in `tracks.txt` (the editor counts the mp3's frames, `Mp3Length`) stands in meanwhile, a track whose length never becomes known ends when it has sounded and stopped by itself, and one that never sounds is let go after `LongestOnce` (10 minutes). A track never ends because its length is unknown.
  - **Training Yard** has its own track (`yard`), falling back to the Hall's; leaving the yard goes back to the Hall track.
- **Settings** (the cog): Language; the sliders Music (its left half opens the track list) and Effects; switches for Visual sound cues, Reduced motion, Graphics (a tap goes round Auto, High and Light; see "Light and surface"), Haptics on a phone (a Controls row elsewhere, see "Keys and controllers"), Tips and Online (boards with other players, cloud save); Reset tips; Save backup; then, apart and in red, Reset all progress. At the foot CREDITS and DONE side by side, so a 390 by 664 page still shows every row at a finger's size. Four groups with a gap between them, no headings. A round button beside the title mutes everything. A short screen scales the card down to fit. Escape, Back or a tap outside closes it, or answers no to a question it is asking. Decisions:
  - **Sound.** Two sliders, 0 to 100 in fives, kept with the device's preferences (`SettingsRecord.musicCut` and `effectsCut` hold what is taken away, so an old save reads as 100 and 100). The Sound switch of older versions lives on as the mute: a save with the sound off opens muted, and the mute (Settings, and MUTE on the pause sheet) leaves the sliders where they are. Moving a slider ends the mute; SOUND ON with both at zero puts both back to 100. The gain is the square of the level, so the middle sounds like half. Rooms and fires belong to Effects. With Effects at zero the games played by ear show their beats as they do when muted (`SoundBank.Inaudible`). A slider sounds a tick at its new level when let go.
  - **Save backup** opens the page described in "Moving a house" and "The cloud save".
  - **Tips.** On by default. Off, no first-time card interrupts play or the Hall: `Progression.HasLearned`, the question every card asks before it shows, answers yes for an unread lesson and notes it (`SkippedLessons`), and `LessonCard.Show` returns at once, so nothing dims, spotlights or pauses. The Codex keeps such lessons unread and, while the tips are off, opens every lesson page so one can still be looked up. Turned back on, unread lessons show at their next natural moment; nothing replays at once. Reset tips keeps its meaning; with the tips off its question says so and offers to turn them on.
  - **Visual sound cues.** Off by default. On, a game played by ear shows its beats on screen with the sound on too (today that changes only Shadow Strike's ripples; see "Sound cues" in the mini-game section).
  - **Reset all progress** asks three times, each in the house's voice and with the step shown ("STEP 2 OF 3"): the first yes sits on the left as RESET, the second on the right as YES, ALL OF IT, the third is a seal held for 1.2 s while its ring fills. KEEP MY HOUSE is always the big gold button; any no changes nothing. A yes erases the save, its backup and any waiting descent (`SaveService.EraseAll`), founds a new family in place (`Progression.StartOver`) and writes it at once; the Hall opens as on a first launch (the house asks for its name, the lessons wait for their moments). Kept: the sound's mute and sliders, reduced motion, haptics, language, the Tips switch, Visual sound cues and the Hall's music. Not offered while a descent is on screen.
  - **Music** opens a list of every track `tracks.txt` names: its title, where it plays ("The Hall", "Any boss fight"; `MusicKeys.PlaceOf`), and "Music by Egecan Aktan" once at the top. A tap on a row tries the track (`MusicPlayer.Preview`): it plays over everything, its row lit with moving bars, a turning ring while it downloads, "Could not load this track." if the download fails; a second tap or closing the list gives the music back (`EndPreview`). The round HALL mark on each row chooses the Hall's music; DEFAULT (its own track) and SHUFFLE (another track each time the Hall opens, never the credits song and never the same one twice in a row) sit above, and exactly one of them or one row is marked. The choice is a device preference (`SettingsRecord.hallMusic`, kept by Reset all progress), applies at once in the Hall, and like any request waits behind a credits song still sounding; a preview does not end that song, which resumes where its clock stopped. Track titles live in `tracks.txt` as `key<TAB>title<TAB>seconds`; the older one- and two-column lines still read, and a track with no title shows one made from its file name. The editor's index refresh keeps the titles and recounts the lengths. The credits name the credits song by its title under the composer.
- **Codex** (the Hall's Codex tab): a picture book. Decisions:
  - **Sections.** A scroll of collapsible sections, each a header (icon, name, "known / listed" over a thin bar, a gold "N NEW" pill, a chevron) and a grid of tiles under it: Creatures (50), Bosses (5, and Ultimate Gabalio once met), Attacks (14), Elite Traits (5), Rooms (6), Rules of the Den (7 basics, and the secret boss's lesson once read), Ways to Play (6), Gear (the 7 gear lessons), Genes (50), Gene Combos (12), Heirlooms (5): 167 pages. Later additions: Elite Traits grew to 9 (Warded, Frenzied, Thieving, Deathless), Gear Found (54, one per gear base), Genes grew to 79 (62 genes, then the 17 gene lessons: the ten later genes, the two rare senses and the five older senses), Gene Combos to 16, Den Events (11: the events lesson, then the ten events), and Rules of the Den to 8 (Continuing a Descent). A tap on a header opens or closes it with a short height animation (snapped under Reduced motion). The first section starts open; what the player opens or closes is remembered for the session. A section with no entry for the family is hidden, header and all.
  - **Data-driven.** `CodexBook.Sections` is a list of `CodexSection` (id, title, icon, tint, family -> entries); a feature adds its own with `CodexBook.Register(section, after)`. A `CodexEntry` carries a key, a short name, known or sealed, a `CodexPicture`, then the sheet's kicker, verb, facts and links. The API is documented at the top of `CodexPage.cs`.
  - **Tiles.** Four a row on a phone (five on a wide screen): the picture on a plate tinted by the section, the short name under it (two lines, auto-sized from 28 down to 20, then an ellipsis; a page whose name would shrink has a shorter tile name, `CodexEntry.TileName`: the pact lesson's tile reads "The Pact", its sheet "The Pact of Damnation"), and a mark in the corner: NEW (known, its page never opened), a gold check (mastered: a creature fully known, an attack or room perfected) or a lock (sealed). Sealed tiles stay tappable and their page says how the entry is found without naming it. The secret boss has no tile and no place in any count until he is met (`CodexKnowledge.IsListed`).
  - **Sections, in order** (entries for a full family): Creatures, Bosses, Attacks, Elite Traits, Rooms, Rules of the Den, Ways to Play, Gear, Gear Found (every gear base by slot: the rarities the family has held in their colours, a silhouette until one is found, mastered when every rarity has been held), Genes, Gene Combos, Heirlooms, Den Events (each event sealed until met, then its picture, how often it was met, its story and every choice, each written in once the family has taken it; mastered when every choice was tried), The Living Family (the five family lessons), Your House (rank, rules of the day, the week and season, Sigils and looks, the boards, the Hearth: six pages, always known), Today (the eight live lessons), The Pact (three pact lessons, then the sigil, bounties and trophies, sealed until the Bone Colossus falls in a Bloodline run) and Pact Conditions (every condition, sealed until its boss falls).
  - **Moving pictures.** Entries with a picture of their own (`CodexPicture.Demo`) show it held still on the tile and playing on the sheet: the three rooms with a game of their own (`RoomDemo`), the live lessons and the house's pages (`LivePicture`), the pact's lessons, sigil, bounties, trophies and conditions (`PactVisual`), the family lessons (`FamilyDemo`), the gear lessons (`GearDemo`), the den event lessons, the later elite traits and the gene lessons (`DenPicture`, `SensePreview`) and each den event (`DenPicture.Event`). New genes and combos are heir photos like the first fifty. The order is the lesson card's: the secret boss's portrait, then the live, pact, room and family pictures, then the gesture.
  - **Pictures for all.** Creatures and bosses are their real 3D models, and a gene or combo is the founder's knight wearing it (so only the genes differ), photographed at runtime by a hidden camera 400 m under the world on layer 30, which no other camera or light sees; it has its own key light, and fog is off for the shot. The camera is placed in perspective, corner by corner: every corner of the model's bounds lands inside the shot with a margin all round, so a tall or deep model (a group of skeletons, whose back row a camera above sees higher up the frame) never touches the frame; the turning model on a sheet is framed on the upright cylinder it sweeps. A mesh rewritten every frame (the Gatekeeper's chains, light and falling pieces) is measured by its vertices, not by the wide culling box it carries. The pictures come from the photographer every screen shares (see "Photographs"); the Codex keeps its own while it is open, about 175 of the 192 cells for a full book. A sealed entry shows the same photo tinted near black: its silhouette. Lessons show the gesture they teach (`GestureDemo`, frozen on a telling frame on the tile, playing on the sheet) with their kind as a badge; rules, ways to play and gear lessons, and heirlooms, show their icon in a medallion; the secret boss shows his wrath portrait. A photo still being shot shows a faint icon in its place.
  - **The sheet.** A tap opens the entry's page over the Hall: the big picture on top (a model turns slowly and breathes its idle, drawn live into a texture of up to 896 px freed on close; it does not turn under Reduced motion), the position in the section ("3 / 50"), the kicker, the name and the gesture plate, then every fact in a scrolling body, so no text is ever cut: what it is, where it lives, how often it was met, its traits, moves and how to beat it (each sealed until enough meetings), what a gene does and how it looks, who showed it first, what an heirloom does and who won it. Related pages are chips under the facts (a creature's revealed moves and traits, the creatures that use an attack, a boss's heirloom and lesson, a gene's combos, a combo's genes) and a tap follows them. Previous and next walk the section and wrap; the close button, a tap on the dark around the card, Escape and Android's back close it. Opening a page marks it read (`Codex.ReadPages`, saved; a save from before reads everything it knew as read on the first open), and the Codex tab wears a dot while some known page is unread.
  - **The picture takes the room.** The page is one card with its arrows and the count fixed at the foot. The facts are measured first and the picture gets what they leave, up to 900 units, so a page with three lines is not half empty (`CodexSheet.Arrange`). The shrine in the Armory stands live and large by the same rule (`LiveStand`) and sways instead of turning, because its back is bare.
  - **Smooth on a phone.** Tiles are built only when their section first opens, twelve a frame, and pooled (a change in the family rebinds them); the page rebuilds nothing unless the family's Codex changed. A still tile does no work per frame. Layout is absolute (no layout groups), each grid is clipped by a `RectMask2D` while it opens.
  - **Read marks.** Opening a page clears its NEW mark at once; the marks go to disk when the sheet closes or the Codex is left (`CodexPage.SaveWanted`), not with every page turned.
  - **Proof.** `CodexPageTests` fill the Codex completely, open every section and every sheet at 390x844 and 1080x1920, and fail if any label overflows its box (`TMP_Text.isTextOverflowing` for labels that do not cut with an ellipsis) or its glyphs leave the tile, header or card that holds them (sideways only for the scrolling facts). They also test opening and closing, the remembered sections, tap to open, previous and next, the three ways to close, the chips, sealed silhouettes, the secret boss staying hidden, and a picture (and, for a model, a finished photo) on every tile, every photo's model inside its frame with a margin, no known tile's name squeezed to the smallest size, no page that says "Galio" or shows an id where words belong, and read marks saved on close.

### Figures: how heroes, enemies and bosses are built (1.0)

Low-poly toon stays; what changed is the finish. The rules, so new figures keep it:

- **No strings of beads, no planks.** Hair, beards, brows, plumes, straps, horns, claws and smoke are one swept stroke each (`HeroKit.Stroke`, `EnemyKit.Stroke`: points with a width, a thin side, a tip colour). Cloth is a surface with folds (`SculptMeshes`: `Skirt`, `Drape`, `Brim`, `Fur`), torsos and plates are bent round the body (`Trunk`, `Plate`, `Hoop`), feet and bones are `Shoe`, `Sole`, `Bone`, `Skull`. A ball is for round things only.
- **Paint.** Every shape runs from a cool, darker foot to a warm, lighter top (`FigurePaint`), a fold is shaded in its valley and light on its crest (`SculptMeshes.Fold`, vertex tints that multiply the paint, so family colours and genes recolour the whole cloth), and where shapes meet there is contact shade. No surface is one flat colour.
- **Metal.** Paints that are steel, gold or iron carry gloss in TEXCOORD3.x: `HeroKit.Shine` for heroes and gear, the `Metals` list in `EnemyKit` for the cast. Cloth, skin and bone carry none. A new metal colour goes into that list.
- **Size decides detail.** `FigureShape` keeps each mesh welded and gives small balls, pills and cones fewer sides. A figure may not weigh more than 25% over what it weighed in 0.9.1, nor build slower; `FigureSheets` with `GALIOS_FIGURES=stats` prints both, and every sheet for the eye. A finished mesh carries its paint as four bytes a vertex (`FigurePaint.Pack`), not sixteen.
- **Heroes.** The hero is seen from behind, so his back is his face: a cape with weight in folds under the family mark (hems, patches, stripes and rips are cut from the same folds: `FoldedCape`), a neck guard in three lames, a plume that is swept back over the dome (narrow, so the enemy's face stays free), pleats, coat skirts, combed hair. Hands are fists with fingers round what they hold. In front: single-stroke lashes and brows, irises lighter below, cheek plates that leave the face open.
- **Bosses.** Same scale, anchors and ids as before. One thing each to remember: the Hexmother's drooping nose and scarf, the Colossus's heart in the gap of broken ribs, the Shade Knight's horned shoulders and torn cloak, the First Keeper's cowl and pleated stone robe.
- **Enemies.** The fourteen named biome enemies that looked weakest beside the rest were rebuilt with the same parts and kept their outline. The common ones share `CastBuilder.Cloth`, which now shades its folds. Bent things (tails, horns, hats, straws) run on a curve unless `Sweep` is told they are kinked, and a cape's lining has the folds of its outside.

## Scenes

Seven short scenes tell the story of the den (what everyone says at the gate, one thing from each warden, what the den was for from the First Keeper, whose place it was at the end). They are played by the real models in the real Hall and the real corridor; nothing is a video.

- **Who owns what.** Words, order and "when" are Core: `Core/Story/SceneLines.cs` (every spoken line: id, speaker, seconds, English) and `Core/Meta/Scenes.cs` (`Build` puts them on shots from the save, as `Credits.Build` does). Pictures are `Game/Flow/ScenePlayer*.cs` (one method that sets a shot up, one that runs it), bars and text `Game/UI/SceneView.cs`, acting `HeirActing`, `WardenActing`, `GalioModel`.
- **When.** The opening: first launch, before the house is named, and it hands over to the naming sheet over the same picture, with no black between. A boss's scene: the first time the family beats it on its own descent (Bloodline mode), on the spot, after the finisher's words and before the spoils and the gate. Never for the autopilot, with `scenes=0`, for a boss met in another mode; the opening also never with `naming=0` or `dev`. A scene is marked seen on its first frame, so one that was closed half-way does not come back uninvited. The First Keeper's and Ultimate Gabalio's scenes are owed: a family that missed one (a win outside a descent, scenes off) gets it on the way back to the Hall. The credits stay where they were, after the summary; the secret boss's first fall now calls the reprise.
- **The run knows nothing of it.** Nothing in a scene is rolled, paid or saved in the run. The run is saved before the scene, and behind the scene's last black the corridor, the heir's place, the camera, the music and the HUD are put back.
- **Old saves** count the opening and every fall they already have as seen, quietly. All can be watched.
- **Codex: Scenes.** A page for each scene, sealed until seen or earned, with WATCH THE SCENE. The true end is not listed before it happened, like his own page. The opening is open to any family that has gone down once.
- **Control.** A tap (Space, Enter) is the next line; holding, or Back, leaves. Every shot says where everything stands when it begins, so tapping fast or leaving at any moment never leaves a lantern out, a night in the Hall or the heir with closed eyes (`SceneFlowTests` leaves every scene in every line, twice).
- **Text.** One line at a time, two rows at most, in the lower bar, never over a face, still while it is read. It stays for the longer of reading time (a moment, then 14 letters a second, 3 to 9 seconds) and its spoken length. Words come 0.3 s after a cut: one looks first, then reads. A character's line has the name over it, the narrator's has none.
- **Voices.** A line meant for a voice has no name and no number in it; lines that have one ("It took the House of ...") are only read. The recordings come from `VoiceBank` like the wardens' lines; none is no mistake (a warden then murmurs as in a fight). The scene waits for a longer one and cuts it with a tap.
- **Camera.** The heir stands on one side of the line and the warden on the other, and the camera stays on one side of it: the heir looks to the right of the picture, the warden to the left. A move is slow, eased and has one reason; a cut comes on a movement or a sound. Close-ups are framed on the real eyes of the model (`On`), not on a guessed height. The bars slide in over the fight's last picture and out again over the run. Every shot says where the eye belongs (`ScenePlayer.Focused`: a point, the metres round it that stay sharp, how soft the rest, seconds), a close-up its face, and three shots pull it: to what gets up behind the heir, to the lantern, to the key. A graphics level with a blur follows it; the light alone says the same on the others.
- **Light.** One idea a scene, and it changes once: the lanterns catch; the statue's eyes light; the page goes dry; the lights leave the bones; the court empties; the lantern goes out; the red goes out of his eyes.
- **Reduced motion.** Every shot is a still picture as the line leaves it, with a short black between; no shake, no drift.
- **The mark.** Since he gave up the key (`Progression.HoldsTheKey`, which is the record of his fall, nothing new in the save) the stone face in the Hall has gold eyes and the key hangs on the right of the gate. It follows Reset all progress.

**Shot list.** Lens is the vertical angle on a phone; length is the line's, or as given.

| Scene, shot | What it says | Frame and move | Light, sound |
| --- | --- | --- | --- |
| **Opening** DenAtNight | a mountain, and something carved in it | wide, 46, slow push from the valley | night, all lights out; wind |
| LanternsCatch | somebody keeps this gate | medium on the mouth, push | left lantern, then right; two soft strikes |
| MouthLights | it is warm inside | low before the steps, creeping in | the glow comes up between the teeth |
| EyesOpen | it is a face, and it looks at you | tilt up from the mouth to the eyes | the eyes last, on "your family's turn" |
| Title | the menu's own framing | glides into it, bars open | as the Hall is |
| **Gabalio, floor 3** PastTheStatue | a statue again | over the heir's shoulder, 41, push | dark; his eyes light just before he speaks |
| BehindYou | it is behind you | the heir's face, he rises out of focus behind | torch on the heir, embers behind |
| StoneGetsUp (2.4 s) | he does nothing. That is the joke | reverse, low, 47 | one dum |
| **Hexmother** PagesFall | the pages of names come down | wide, she kneels in them | cold, slow paper |
| SheLooksUp | she had two sons | her face | her own light on it |
| TheOtherOne | the heir does not know who is meant | the heir's face, looking down at her | pages pass |
| **Bone Colossus** WhatItIsMadeOf | those are people | slow pan over the ribs | forge light from below |
| TheyLeave | they go | medium; his head lifts | lights leave the bones, his eyes go out with the last |
| OneStops | one of them knows the heir | the heir's face, one light stays beside it | only that light |
| **Shade Knight** SameStance | the same stance, twice | two-shot from the side, both kneel to the sword | moon through dust |
| UnderTheHelmet | there is somebody in there | his helmet, 36 | amber eyes |
| NeverHeard | the heir has never heard of him | the heir's face, the eyes go down | |
| CourtEmpties (3 s) | nobody else ever will | wide from behind the heir | he goes in motes |
| **First Keeper** KeeperStands | he is not angry | wide, the lantern the only light | |
| KeeperFace | the gold was bait | from the lock on his chest up to the face | lantern |
| HeirListens | this is about us | the heir's face | lantern from below |
| KeeperLeans | he is ashamed, a little | he leans in, over the heir's shoulder | |
| LanternOffered | take my place | the lantern between them, the heir reaches | the lantern grows |
| HeirRefuses | no | the heir's face, the hand comes back | |
| LanternGoesOut (3 s) | that was all that kept him | close on the glass | gutters twice, out; the last chain |
| WayDown | what it cost | wide, the heir small before him, his eyes dark | nothing left but the corridor |
| GateHears | far above | the stone face at night | teal eyes |
| EyesTurnRed (2.6 s) | he heard | closer | teal goes out, red comes; one low note |
| LeavesTheGate | he walks away from it | from outside, low, into the mouth | a shape with two red eyes; it turns, the key on its back, and the gold and the lanterns go out after it |
| **True end** Kneels (3.6 s) | he goes down on one knee | low wide, the ground answers | red |
| HeadBowed | he has been tired a long time | his head, going down | red |
| RedLeaves | it was never for me | his face, coming up | the red goes out, gold comes; the only light that changes |
| KeyOffered | here, cousin | the heir in front, the key toward us | gold |
| KeyTaken | the heir has it | the heir's face, the key comes in upright | torch |
| KeyInTheStone (2.6 s) | it fits | the sign beside the gate, close | the key turns; the sign lights |
| KeyTurns | the gate wakes for somebody new | the heir from the side, the face above | mouth, lanterns, eyes, gold |
| NamesRise | the ones who did not come back | up over the mountain with them | one small light and a name for each fallen heir (40 at most, then a count, as in the credits); they rise in four lanes so no two names cross, and a light leaves its lane when its name has gone |
| GateOpen | the key hangs where anybody can reach it | from the sign and the lantern to the key and the eye above | gold |
| BackDown | and there is more | the heir on the steps, going down | the mouth's light |

**How a scene is looked at.** `SCENE_FILM="KeeperFalls@390x844-en" python3 tools/u10.py play <checkout> SceneFilm` writes a picture every twelfth of a second of the scene's own time, and `python3 tools/scene_film.py KeeperFalls` makes the strip and the video. `SceneGallery` takes two pictures a line at the sizes the game must work at and holds the text to the text rule.

## Keys and controllers

The whole game can be played with a keyboard alone, or with a standard controller (browser and Mac). A finger and a mouse work as before: nothing about them changed, and nothing on screen talks about keys until one is used. Decisions:

- **One reader.** `Controls` (`Scripts/Game/Gestures`) reads the keyboard and the pad once a frame and turns both into acts (`Act`: Strike, Left, Health, Confirm and so on). Fights, menus and tests all ask it. `Controls.Last` says what was used last; the mouse has to travel 12 px after a key before it takes over again, so a nudged desk does not hide the ring.
- **The keys.**

| Does | Keyboard | Controller |
| --- | --- | --- |
| Strike, parry, hold; press what the ring is on | SPACE (or J); ENTER in menus | lower face button (A, cross) |
| Dodge, slash, aim, move the ring | arrows or WASD | D-pad or left stick |
| Health potion, Rage potion | H, R | left, upper face button (X, Y) |
| Class ability; Gatekey or bargain | Q; G | right; left shoulder |
| Satchel; the pact's list | I; T | View; left stick pressed |
| Pause; back | P; ESC | Menu; right face button (B, circle) |
| Change the tab; scroll | Q and E; Page Up and Page Down | shoulders; right stick or triggers |

- **What answers what.** The judgement windows are the same for every hand. A challenge that asks for a tap, a hold or a swipe takes SPACE and the arrows. The rest name a `KeyboardStyle`:

| Challenge | With keys or a pad |
| --- | --- |
| Volley, Spike Run | left and right step one lane |
| Grapple | left and right in turn |
| Sigil, Rune Door | the arrow nearest to the way to the next dot draws to it. A slanted stroke takes either of its two arrows, and the second of the two pressed together is ignored. An arrow more than 80 degrees off lifts the pen and the glyph starts over |
| Weak Spot | the arrows move a crosshair (760 units a second, half that over the spot), SPACE strikes where it stands. It starts in the middle of where spots open |
| Brew, Skull Cups, Rat Hole | a ring picks a flask, a cup or a hole, SPACE taps it. The number keys tap one at once. The stick points straight at a hole |
| Bomb | up throws it back |

  Before 1.0 Sigil, Rune Door, Brew, Skull Cups and Rat Hole had no key at all, and SPACE hit the Weak Spot's core by itself; now it has to be aimed.
- **Topsy-Turvy** turns the arrows and the stick with the picture, so up is always up on the screen.
- **The focus ring.** `MenuFocus` is one object over the whole interface. No screen registers with it: every `Button` in the scene is a candidate, and it counts only when a tap on it would really reach it (the same raycast a finger uses), so a sheet, a lesson card or a fade shuts out what lies under it. What takes a tap without being a button carries a `FocusMark`; a row of tabs carries `FocusTabs`.
  - An arrow goes to the nearest control that way: the gap in that direction plus twice what it lies to the side. Left and right stay in their row. Inside a list the list's own next item comes first and is scrolled into view; past the last one the page scrolls.
  - A screen first puts the ring on its big gold button, never on a red one. After that each screen remembers its last six places, so a closed sheet gives the ring back to the row that opened it.
  - While a page is still sliding in (0.35 s) the place is chosen again every 0.1 s, so the ring ends on the page's first control and not on the first one to arrive. A page's header (`FocusLast`) comes after the page itself.
  - The first key only shows the ring. ENTER alone keeps doing what it always did (DESCEND, CONTINUE). A screen takes no press in its first 0.35 s, so the last blow of a fight cannot choose at the gate.
  - The ring sleeps in a fight and during the credits: their keys are their own. The HUD's buttons each have a key and are left out. The satchel's and the pact's keys work only while their buttons are on screen.
  - The event system's own navigation is off. It used to press the last clicked button again on SPACE.
- **Key caps.** The verb pill, the lesson cards, the Codex sheets, the pause sheet and the credits draw the key or the pad's button (`KeyCap`, `KeyRow`) while keys or a pad are in use, in the letters of the pad in hand: A B X Y, the four shapes, or A and B the other way round. The lower button always presses, whatever it says.
- **Pads.** A browser gives them through the Gamepad API (`GaliosDenPad.jslib`), a Mac through Apple's GameController framework (`MacPad`, no plugin), the rest through the old Input Manager's axes `Pad 1` to `Pad 7`. The stick has a dead zone of 0.22; it counts as pushed from 0.55 and as let go under 0.35. A pad that goes away in a fight pauses it.
- **Settings > Controls** lists all of it (`ControlsSheet`). On a phone the Haptics switch keeps that place.
- **Proof.** `KeyFightTests`: hands that see after 0.3 s and are 30 ms off press only keys, a D-pad or a stick, and answer every pattern, chain, stagger and room at floors 1 and 10. `KeyMenuTests` walks the ring over 28 screens and fails for any control it cannot reach. `KeyRunTests` plays from the Hall through a floor and out of the gate. `MacPadTests` reads a controller object made in memory. No real controller has been tried.

### Photographs

Where the game shows a person or a thing, it shows a photograph of the model it draws, not a symbol of it. One photographer (`CodexPhotos.Shared`) takes them all with a hidden camera on layer 30; a screen shows one through a `PhotoView`.

- **Subjects** (`PhotoSubject`): an enemy, a whole heir, an heir's face, an item, the shrine, a pack. Everything that changes the picture is in the subject's key (class, look, genes, the wardrobe's crest and cloak; model, rarity, tone, broken, shiny), so two who look alike share one picture and nothing has to be told that a picture is out of date.
- **Faces.** The heir's own model from the hips up, face to the camera, on a wall in the class colour with a lamp on it, in a round edge under the medallion's rim. A knight is bareheaded for it; a hat that leaves the face free stays on. The genes are there because they are on the model. The drawn face stays under it as the stand-in and is what shows if a model cannot be built. A portrait of 150 units or more gets a picture four times as large.
- **Items** stand out of a dark disc lit in their rarity's colour (`GearPicture`): cards, the satchel, the drop flying to the satchel, what a body gave back, the shrine's row and summary. The rarity also lights the model's edges from behind. A broken item is dull and its glow is out. On the item's sheet the photograph opens with the sheet and, once that has come to rest, the model itself takes its place and turns slowly.
- **Memory.** Six atlas pages of 1152 x 576 at most (15.2 MB), 8 x 4 cells of 144 px, a large picture taking four. A view holds its picture while it can be seen, not while its page is closed or a list has scrolled it away. A picture nobody holds stays until its cell is needed, the one unseen longest going first. With the one live texture (the turning model or the ceremony, never both) every cache together stays under 24 MB.
- **Time.** A picture is two steps, building the model and drawing it. A frame does what fits in 5 ms, one step at least, and after a slow step it rests one to three frames, so a list goes on scrolling while its faces come in.
- **Never in a fight.** While a fight or a room's game runs nothing is built or drawn, and the pages nobody shows are freed (`CodexPhotos.Busy`). A picture asked for then waits for the pause or the spoils.
- **Measured.** `?gfx=info` writes the photographer's figures to the console whenever they change: pictures taken and waiting, memory, the longest frame it has cost.
- **Warm before it is seen.** A browser compiles what a picture is drawn with the first time it is used, about a quarter of a second for a face and again for an item. `CodexPhotos.WarmUp` spends that under the black screen before the Hall; a new house warms the items after its first run, so its first loading is no longer than it has to be.
- **Pages before they are seen.** The family tree and the Manor cost a phone a third of a second on their first tap. `HallScreen.Warm` builds their words and the Manor's hill under the same black: as the game starts for a known house, after its first run for a new one.
- **A lost graphics context** (a phone that slept) empties the pages: what is on screen goes back to its stand-in and is taken again.
- **Stand-ins are veiled, not switched off** (`PhotoView.Veil`): a list tells its rows they are out of sight while it walks over them, and nothing may be enabled or disabled in that moment.

## Architecture

```text
Core (pure C#)
  Combat/   Challenge, PlayerAction, ChallengeVerdict, TimingProfile, Duel
  Combat/Patterns/   RingStrike, Charge, Sweep, Flurry, Grapple, Sigil, Chant, Volley, Bomb, WeakSpot, PatternFactory, Glyphs
  Minigames/   Lockpick, SpikeRun, RuneDoor, Brew, RatChase, Temper, SkullCups, DartHall, ChainHaul, MinigameFactory
  Lineage/  HeroClass, Gene, Heir, Look, Bloodline, HeirGenerator, Names
  Meta/     Manor, Heirlooms, Curses, Feats, Progression (save v2)
  World/    Biome, BiomeCatalog, FloorPlan
  Modes/    GameMode, ModeRules
  Model/    Hero (built from a HeroProfile), Enemy (move sets and phases), EnemyCatalog
  Runs/     Run, Encounter, RunSetup
Game (Unity)
  Input/    GestureInput: touch and mouse to PlayerAction
  Challenges/   one view per challenge type, a registry from challenge type to view
  Characters/   HeroModelFactory (class, genes, look), CastBuilder
  UI/       Hall, tabs, family tree, manor, codex, heir picker, HUD, event room
```

- **The offline copy** (`sw.js`, `offline.js`, `manifest.webmanifest` in the page's template). File names do not change between builds, so a build is kept whole or not at all. `OfflineCopy` (the build) writes the stamp and each file's SHA-256 into the worker; the worker fills one cache per stamp, takes only files whose hash fits (asking past the browser's own cache once), and answers every request from that one cache. A new build waits until the next start: a page that opens lets it in before the game loads and starts once more, unless a second window is playing. A new worker can also step in by itself while a page is on its way (the last window closed, the next one opened), which gave a page of one build the files of the next in 6 of 20 trial starts; so the page carries its build's stamp (`den-build`), asks the worker for its own before it loads anything, and starts again when they differ. A download that breaks off keeps the old copy, and the next try goes on from what had arrived. No room: the half copy is dropped, the room belongs to the save. A copy with a file missing is dropped whole and the network answers. The music (25 MB, and Safari asks for it in ranges) stays with the network; offline the synthesised music plays. Caches carry the page's path, so `play` and `next` do not throw each other out. Only on https; `?offline=1` tries it on a local server, `?offline=0` removes it, a browser that saves data is left alone, and `file://` never sees it. The published folder must be the build's, byte for byte. The icons are `AppIcons.RenderWeb`, the app icon's view, the maskable one from further back. Proof: `node --test tools/offline/worker.test.mjs` (a stand-in browser), `node tools/offline/browser.mjs BUILD` (a real one: install, offline start, broken and whole update), `node --test tools/offline/forgets.test.mjs` (which browsers are told that they clear a house), `OfflineCopyTests`.
- **Platforms.** One code base runs in the browser, on iOS and on Android. What differs sits in `Game/Platform` and is chosen by the platform, never by the caller: `SaveService` writes through an `ISaveStore` (PlayerPrefs on the web, a file replaced whole on phones), `WebBridge` reads launch options from the URL where there is one, `Phone` answers the back button and silences a backgrounded app, and `Haptics` taps on a Perfect and thumps on a hit. Every screen root carries a `SafeAreaFitter`, and backgrounds bleed past it to the edge of the glass. Store preparation is in [`docs/MOBILE.md`](../docs/MOBILE.md).
- **Nothing may cost a family.** Each launch that reads the save whole keeps a copy of it (`galiosden.save.good`). A save cut in half, emptied or broken is set aside (`.backup`) and the copy stands in; only without one does a new family start. A save from a newer version waits under `.newer` until the game can read it again. A store without room gives up the spare copies first and never throws into the game: the last whole save stays. On the web a second tab makes the first one out of date (`SaveTabs`): it writes nothing more and loads again when the player returns to it. Proof: `SaveKeepingTests` (PlayMode), `SaveStoreTests`.
- A `Challenge` knows nothing about screens. It runs on its own clock (`Advance(dt)`), takes `PlayerAction`s (press, release, swipe, move, all in a normalised action space where x and y run from -1 to 1), and emits verdicts. The same class runs in the game, in tests and in the simulator.
- Each challenge can plan its own solution (`PlanSolution`) with a skill level. The autopilot, the simulator and the balance tests use that plan, so every pattern is played by a bot in the tests.
- `HeroProfile` is computed from class, genes, manor, heirlooms and curses by applying modifiers in order. `Hero`, the challenges and the loot rules read only the profile.
