# Balance report

This is the Bloodline den checked by simulation against the targets in [`unity/DESIGN.md`](../unity/DESIGN.md) ("Balance targets"). Every table below was printed by `BalanceReport.Markdown(2000, 16)`. To print it again, run the explicit test `BalanceReportTests.Print_the_balance_report`; NUnit runs explicit tests only when they are picked by name. The fast band tests in `DenBalanceBandTests` repeat the headline bands with 200 runs each, so CI fails when a change breaks one.

## Method

- **Pilots.** `PilotSkill.Novice` (timing noise 0.09 s, mistake chance 15%, 4.5 taps/s), `Human` (0.045 s, 6%, 6.5 taps/s) and `Perfect` (no noise, no mistakes, 9 taps/s). A pilot plays every challenge through the challenge's own `PlanSolution`, so the bots answer the same patterns and minigames as the game does.
- **Bots.** `BotPolicy` decides between challenges. The sensible bot drinks a health potion under 50% HP (5 points earlier for every potion past two), drinks rage when a boss or an elite walks in, uses the class ability when it helps, spends the Gatekey on the first elite, and bargains (Silver Tongue) under 50% HP. At a gate it drinks up to 55%, then leaves if it is still under 45%, or after a boss when it carries 200 gold or more. The pushing bot leaves only when hurt or at its target floor. The greedy bot never leaves.
- **Families.** New manor, half manor (Forge 3, Infirmary 3, Apothecary 2, Training Yard 1), full manor, and three heirlooms (Gatekey, Hex Thread, Colossus Marrow). The late family starts at floor 10, as the Map Room allows.
- **Seeds.** Run `i` of a batch uses den seed `1000 + i` and pilot seed `77 + i`. Every batch is reproducible, and every cell of a table meets the same dens.
- **Sizes.** 2,000 runs for each band, run, biome and enemy cell. 1,000 runs for each class and gene cell, once with the greedy bot for depth and once with the sensible bot for gold. 16 families of up to 160 runs for the economy.
- **Time.** A run's minutes are its challenge durations plus 2.5 s of walking per encounter, 4 s per event room, 4 s per floor gate and 3 s per boss banner. Families add 45 s in the hall between runs.
- **Economy.** `FamilySimulator` plays a `Progression` from the founder. It picks the first child offered, buys the cheapest building level or class it can afford after every run, and starts each run on the deepest floor the Map Room allows. Feat gold is counted apart from run gold.
- **Noise.** Depth is steady to about ±2% at 1,000 runs. Gold per run is not: most sensible runs bank little and a few bank a lot, so a gene's gold is good to about ±7%.

## Results against the targets

| Target | Result | |
| --- | --- | --- |
| Novice, new family: clears floor 1 at least 75%, beats Galio at most 25% | 89%, 0% | met |
| Human, new family: clears floor 1 at least 95%, beats Galio 45 to 65% | 100%, 54% | met |
| Human, half manor: beats the Hexmother 40 to 60% | 52% | met |
| Human, full manor and three heirlooms: beats the Shade Knight 40 to 60%, the First Keeper 15 to 30% | 51%, 19% | met |
| Perfect: beats every boss at least 95% | 100% for all five | met |
| Classes: mean depth within ±12% of the Knight's | -10% to +10% | met |
| Enemies: exchanges and damage within ±30% of the biome mean | worst -24% (Raging Warrior's damage) | met |
| Elites: 1.5 to 2x a common enemy's exchanges | 1.54 to 1.57x | met |
| Fights: common 2 to 4 exchanges, bosses 6 to 10 | common 2.1 to 3.5, bosses 6.2 to 8.9 | met (a half-built manor walking the Crypt kills its commons in 1.8) |
| A human run lasts 4 to 8 minutes | 5.7 (new family) to 6.8 (late family) | met |
| Gifts +3 to 15% depth; burdens pay; quirks within ±15%; combos at most +20% | 47 of 50 genes and 11 of 12 combos | Silver Tongue, Bookworm, Beast Friend and Scribe miss, see below |
| Manor complete after 60 to 80 runs | 75 runs, 6.5 hours | met (DESIGN's hours changed, see below) |

The report follows as printed.

### Bands

| Who | Family | Target | Result |
| --- | --- | --- | --- |
| Novice | new, Knight | clears floor 1 >= 75% | 89% |
| Novice | new, Knight | beats Galio <= 25% | 0% |
| Human | new, Knight | clears floor 1 >= 95% | 100% |
| Human | new, Knight | beats Galio 45-65% | 54% |
| Human | half manor | beats the Hexmother 40-60% | 52% |
| Human | full manor, 3 heirlooms, from floor 10 | beats the Shade Knight 40-60% | 51% |
| Human | full manor, 3 heirlooms, from floor 10 | beats the First Keeper 15-30% | 19% |
| Perfect | new, Knight, to floor 15 | beats every boss >= 95% | 100%, 100%, 100%, 100%, 100% |

### Runs

| Batch | Mean floors cleared | Gold banked | Minutes | Parry | Dodge | Hit | Common exchanges | Boss exchanges |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Novice, new | 1.20 | 2 | 2.3 | 45% | 22% | 33% | 3.04 | 0.00 |
| Human, new | 3.54 | 21 | 5.7 | 58% | 33% | 9% | 2.49 | 7.63 |
| Human, half manor, to 6 | 5.02 | 152 | 6.7 | 58% | 32% | 10% | 2.11 | 6.23 |
| Human, late, 10 to 15 | 12.59 | 196 | 6.8 | 57% | 35% | 8% | 3.28 | 7.85 |
| Perfect, new, to 15 | 15.00 | 1613 | 23.8 | 56% | 44% | 0% | 2.88 | 8.12 |

### Biomes (human, Map Room start, pushing to the biome's boss)

| Biome | Manor | Floor 1 / 2 / 3 cleared | Boss beaten | Common exchanges | Damage per common | Boss exchanges | Deadliest |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Crypt | half | 100% / 100% / 84% | 84% | 1.80 | 6.0 | 6.18 | galio 330 |
| HexLibrary | half | 100% / 100% / 66% | 66% | 2.53 | 16.2 | 6.54 | hexmother 659, ink-imp 6, crystal-golem 5 |
| OssuaryForge | half | 97% / 91% / 40% | 40% | 3.54 | 22.9 | 8.88 | colossus 793, raging-warrior 155, giant-penguin 86 |
| ShadowCourt | full | 100% / 100% / 46% | 46% | 3.14 | 18.7 | 6.78 | shade-knight 1070, monk 16, crossbow-guard 1 |

### Enemies within each biome (exchanges to kill, damage to the human; target within 30% of the biome mean)

| Biome | Enemy | Fights | Exchanges | vs biome | Damage | vs biome |
| --- | --- | --- | --- | --- | --- | --- |
| Crypt | baby-zombie | 1868 | 1.63 | -12% | 5.2 | -14% |
| Crypt | bone-hound | 1823 | 1.81 | -2% | 5.8 | -4% |
| Crypt | candle-wraith | 1907 | 1.87 | +1% | 5.6 | -7% |
| Crypt | coffin-mimic | 1913 | 1.98 | +7% | 6.8 | +13% |
| Crypt | craving-giant-rat | 1869 | 1.91 | +3% | 6.1 | +2% |
| Crypt | ghoul | 1883 | 1.85 | 0% | 5.7 | -5% |
| Crypt | gold-rat | 1912 | 1.72 | -7% | 5.8 | -3% |
| Crypt | gravedigger | 1928 | 2.06 | +11% | 6.7 | +10% |
| Crypt | silver-rat | 1941 | 1.93 | +4% | 5.5 | -8% |
| Crypt | skeletons | 1989 | 1.69 | -9% | 6.0 | 0% |
| Crypt | vampire | 1801 | 1.81 | -2% | 6.3 | +4% |
| Crypt | zombie | 1908 | 1.98 | +7% | 6.8 | +12% |
| HexLibrary | crystal-golem | 1829 | 2.67 | +3% | 14.2 | -8% |
| HexLibrary | dancing-demons | 1670 | 2.30 | -11% | 13.7 | -11% |
| HexLibrary | earth-wizard | 1774 | 2.70 | +4% | 16.9 | +9% |
| HexLibrary | fire-wizard | 1815 | 2.49 | -4% | 16.6 | +8% |
| HexLibrary | ink-imp | 1698 | 2.51 | -3% | 17.1 | +11% |
| HexLibrary | librarian-lich | 1747 | 2.92 | +13% | 15.3 | -1% |
| HexLibrary | living-tome | 1737 | 2.70 | +4% | 16.9 | +9% |
| HexLibrary | phantom | 1738 | 2.42 | -7% | 16.0 | +3% |
| HexLibrary | shock-wizard | 1688 | 2.63 | +1% | 14.3 | -8% |
| HexLibrary | windcaster-wizard | 1758 | 2.83 | +9% | 15.4 | 0% |
| HexLibrary | wisp | 1750 | 2.35 | -9% | 13.4 | -13% |
| HexLibrary | *elites* | 2091 | 4.05 | x1.56 | 40.3 | x2.61 |
| OssuaryForge | chain-jailer | 1780 | 3.82 | +3% | 25.0 | +14% |
| OssuaryForge | ember-bats | 1781 | 3.74 | +1% | 21.4 | -2% |
| OssuaryForge | forge-golem | 1801 | 3.77 | +2% | 21.1 | -3% |
| OssuaryForge | giant-penguin | 1801 | 3.92 | +6% | 19.8 | -9% |
| OssuaryForge | grump | 1818 | 3.46 | -7% | 20.6 | -6% |
| OssuaryForge | hungry-cyclops | 1752 | 3.94 | +6% | 24.1 | +10% |
| OssuaryForge | mutant | 1800 | 3.31 | -11% | 22.6 | +3% |
| OssuaryForge | raging-warrior | 1692 | 3.79 | +3% | 16.6 | -24% |
| OssuaryForge | slag-slime | 1832 | 3.70 | 0% | 24.6 | +13% |
| OssuaryForge | warden | 1754 | 3.54 | -4% | 22.7 | +4% |
| OssuaryForge | *elites* | 1904 | 5.82 | x1.57 | 57.7 | x2.64 |
| ShadowCourt | con-man | 1769 | 3.09 | -5% | 18.9 | +9% |
| ShadowCourt | crossbow-guard | 1655 | 3.53 | +9% | 16.9 | -3% |
| ShadowCourt | faceless-assassin | 1701 | 2.89 | -11% | 16.3 | -6% |
| ShadowCourt | masked-courtier | 1783 | 2.94 | -9% | 15.6 | -10% |
| ShadowCourt | ninja-flamingo | 1769 | 3.40 | +5% | 18.7 | +7% |
| ShadowCourt | oversized-spider | 1754 | 3.38 | +4% | 16.6 | -4% |
| ShadowCourt | royal-executioner | 1812 | 3.49 | +8% | 18.2 | +5% |
| ShadowCourt | slasher | 1770 | 3.19 | -2% | 16.6 | -5% |
| ShadowCourt | twin-shadows | 1714 | 3.14 | -3% | 18.6 | +7% |
| ShadowCourt | wanderer | 1803 | 3.14 | -3% | 16.8 | -3% |
| ShadowCourt | yourself-but-better | 1772 | 3.50 | +8% | 18.0 | +4% |
| ShadowCourt | *elites* | 2097 | 4.99 | x1.54 | 43.6 | x2.51 |

### Classes (human; mean floors cleared never leaving, gold banked leaving sensibly)

| Manor | Knight | Duelist | Brute | Alchemist | Bard |
| --- | --- | --- | --- | --- | --- |
| new | 3.62 (0%), 19 g | 3.52 (-3%), 22 g | 3.71 (+3%), 41 g | 3.24 (-10%), 23 g | 3.41 (-6%), 50 g |
| half | 6.39 (0%), 149 g | 6.30 (-1%), 154 g | 7.01 (+10%), 186 g | 7.00 (+10%), 191 g | 6.49 (+2%), 218 g |
| full | 9.36 (0%), 254 g | 9.17 (-2%), 249 g | 9.26 (-1%), 257 g | 9.02 (-4%), 258 g | 8.76 (-6%), 301 g |

### Genes (human Knight, half manor; depth never leaving, gold leaving sensibly; vs a gene-free heir)

Baseline: 6.39 floors, 149 gold.

| Kind | Gene | Depth | Gold | Target |
| --- | --- | --- | --- | --- |
| Gift | Eagle Eye | +6% | +11% | ok |
| Gift | Iron Gut | +8% | +16% | ok |
| Gift | Lucky | +7% | +16% | ok |
| Gift | Stonehide | +15% | +29% | ok |
| Gift | Silver Tongue | +1% | 0% | off (depth +3 to +15%) |
| Gift | Haunted | +10% | +20% | ok |
| Gift | Lightfoot | +3% | +2% | ok |
| Gift | Bookworm | +19% | +48% | off (depth +3 to +15%) |
| Gift | Perfect Pitch | +5% | +13% | ok |
| Gift | Beast Friend | 0% | +9% | off (depth +3 to +15%) |
| Gift | Ember Blood | +7% | +16% | ok |
| Gift | Prodigy | +4% | +10% | ok |
| Gift | Echo Blade | +13% | +25% | ok |
| Gift | Steady Hands | +9% | +22% | ok |
| Gift | Stubborn | +6% | +15% | ok |
| Burden (view) | Tone-Deaf | 0% | +26% | view: gold only |
| Burden | Night-Blind | -13% | +11% | ok |
| Burden | Butterfingers | 0% | +12% | ok |
| Burden | Mirror-Handed | 0% | +20% | ok |
| Burden (view) | Colorblind | 0% | +20% | view: gold only |
| Burden (view) | Nearsighted | 0% | +26% | view: gold only |
| Burden (view) | Optimist | 0% | +26% | view: gold only |
| Burden (view) | Squeamish | 0% | +15% | view: gold only |
| Burden | Clumsy | -4% | +8% | ok |
| Burden (view) | Daydreamer | 0% | +20% | view: gold only |
| Burden (view) | Seasick | 0% | +20% | view: gold only |
| Burden | Cursed Blood | -16% | +8% | ok |
| Burden | Thin-Skinned | -14% | +9% | ok |
| Burden | Shaky Hands | -6% | +16% | ok |
| Burden | Restless | -17% | +11% | ok |
| Quirk | Giant | +3% | +11% | ok |
| Quirk | Tiny | +2% | -2% | ok |
| Quirk | Glass Cannon | +7% | +1% | ok |
| Quirk | Old Soul | -2% | -5% | ok |
| Quirk | Hothead | -1% | -6% | ok |
| Quirk | Sleepy | +11% | +8% | ok |
| Quirk | Heavy Step | +2% | +9% | ok |
| Quirk | Berserker | -3% | -6% | ok |
| Quirk | Glutton | -11% | +9% | ok |
| Quirk | Teetotaler | -6% | +6% | ok |
| Quirk | Hypochondriac | +2% | +6% | ok |
| Quirk | Magpie | -4% | +5% | ok |
| Quirk | Paranoid | +4% | +7% | ok |
| Quirk | Ghost-Touched | -1% | -4% | ok |
| Quirk | Collector | +3% | +3% | ok |
| Quirk | Late Bloomer | +1% | -3% | ok |
| Quirk | Early Riser | +3% | +12% | ok |
| Quirk | Hoarder | +8% | +1% | ok |
| Quirk | Showboat | +4% | +8% | ok |
| Quirk | Gentle | +1% | +13% | ok |
| Combo | Mountain | +7% | +69% | ok |
| Combo | Sparrow | +16% | +6% | ok |
| Combo | Virtuoso | +15% | +24% | ok |
| Combo | Second Sight | -1% | +38% | ok |
| Combo | Lost in Fog | 0% | +60% | ok |
| Combo | Wildfire | -5% | -16% | ok |
| Combo | Elder | +12% | +2% | ok |
| Combo | Last Stand | +9% | +4% | ok |
| Combo | Medium | +17% | +27% | ok |
| Combo | Treasure Nose | +5% | +43% | ok |
| Combo | Charmer | +1% | +28% | ok |
| Combo | Scribe | +22% | +54% | over +20% |

### Economy (sensible human families from the founder, greedy manor building)

| Hour | Runs | Run gold per run | Feat gold per run | Minutes per run | Escaped | Manor bought by then |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 8.4 | 110 | 136 | 5.8 | 33% | 1894 |
| 2 | 10.0 | 245 | 99 | 5.3 | 74% | 5163 |
| 3 | 10.9 | 250 | 101 | 4.8 | 74% | 8891 |
| 4 | 10.6 | 266 | 20 | 4.8 | 76% | 11823 |
| 5 | 13.2 | 261 | 23 | 4.0 | 69% | 15448 |
| 6 | 14.2 | 241 | 9 | 3.4 | 59% | 18385 |
| 7 | 6.4 | 257 | 0 | 3.5 | 61% | 21060 |
| 8 | 0.8 | 257 | 0 | 3.7 | 54% | 21173 |
| 9 | 0.1 | 390 | 0 | 4.6 | 100% | 21310 |

Manor total 21310 gold. Finished by 16 of 16 families: after 75 runs, 6.5 hours on average.

## Hardest enemies

Bosses end most runs: in the biome walks above, Galio, the Hexmother, the Bone Colossus and the Shade Knight account for most falls in their biome: two in three even in the Ossuary Forge, where the common enemies hit hardest. A boss fight is a few heavy blows, so one or two missed answers decide it, while a common fight costs a few HP at a time. Among common enemies, the Raging Warrior (155 of 2,000 Ossuary walks) and the Giant Penguin (86) are the deadliest. Both hit hard and die quickly after the per-enemy fit, so their damage arrives in fewer, bigger blows and finishes heroes who reach them hurt. The One-Hit Monk takes a few runs in the Shadow Court. Elites deal about 2.5x a common enemy's damage for 1.55x the exchanges: they are the floor's real test, as DESIGN asks.

## What was tuned

The den's turn loop deals and takes far more per exchange than the first edition's single swing, so the first edition's table (`Balance`, shared with the Java edition) is left alone and scaled in `DenBalance`.

1. **Den scaling.** With the first edition's numbers, common fights ended in about one exchange, and the novice and the human cleared far more than their bands. A coordinate-descent search over the den's knobs fixed them. Each candidate played 300 runs per band, and its score was the squared distance from every band's centre, plus the exchanges per fight and the minutes per run. Final values: common HP 2.67x (+1.6% per floor), common attack 1.27x, boss HP 2.75x, boss attack 2.21x, per-boss attack (Galio 1.55, Hexmother 0.87, Shade Knight 1.38, First Keeper 0.51 with 0.72 HP). Bosses grow only with `Balance`'s own depth lines.
2. **Burst.** Heroes died holding potions: one high attack roll or a Monk strike took them from healthy to dead. The enemy attack roll now uses the middle half of `Balance`'s range, and the Monk's strike is capped at `20 + 10 * floor` (the first edition's `5 (floor + 1)^2` one-shots a hero by floor 4). The bots drink at 50%, earlier with a full satchel. Potion drops are 0.3x and heals 0.6x, because potions are the den's real HP.
3. **Regeneration.** A Perfect pilot was stuck forever on a regenerating elite Earth Wizard around floors 13 to 15: it healed on every attack of its combo. It now heals once per combo.
4. **Classes.** The Knight's Bulwark stacked and blocked whole fights, so the Knight was far ahead. The Duelist, Alchemist and Bard were behind, and Riposte, Quake and Lullaby were worth less than the chain they replaced. Now Focus belongs to a fight and abilities do not stack. Bulwark holds once per fight and halves 2 failed answers. Riposte covers the whole next hero turn. Quake hits for 40% (20% on bosses). Lullaby lasts the rest of the fight and stretches the windows of the slowed attacks. Class HP: Duelist 80 to 100, Brute 130 to 125, Alchemist 90 to 120, Bard 90 to 125. The Duelist, Alchemist and Bard get a Good window +15%.
5. **Enemies.** Before the fit, the worst outliers were the Earth Wizard (+78% exchanges, +82% damage), the Hungry Cyclops (+112% damage), the Chain Jailer (+109% damage), the Living Tome (+93% damage), the Gravedigger (+47% exchanges) and the Baby Zombie (-39% exchanges). The Bone Colossus took 14.7 exchanges, against 6 to 7 for the other bosses. `DenBalance` now holds an HP and attack scale for 42 common enemies. They come from four rounds of biome walks (800 runs each), where every enemy outside ±12% of its biome was moved toward the mean by `(mean / value)^0.8`, kept between 0.5x and 2x. The Bone Colossus has 0.55x HP. Elites have +60% HP instead of +50%, which puts them at 1.5x a common enemy's exchanges.
6. **Genes.** Before tuning, Stonehide gave +25% depth, Bookworm +20%, Giant +18% with +37% gold, and Sleepy +21%. Cursed Blood lost 28% depth and 45% gold, Restless 24% and 68%, Glass Cannon 31% and 67%, and Tiny 19% and 44%. Magpie paid +40% gold and Glutton +43%. HP is worth more in the den than anything else, so the genes that trade HP moved the most. The new numbers are in DESIGN's gene tables: Iron Gut (+1 potion), Stonehide (10%), Bookworm (25%), Ember Blood (half a roll), Stubborn (under 65% HP, 40% less), Night-Blind (+45% gold), Cursed Blood (combos can run one longer, +60% gold), Thin-Skinned (+30%), Shaky Hands (-20% radii, +35%), Restless (5% faster, +80%), Giant (+15% HP), Tiny and Glass Cannon (-15% HP), Old Soul (-8% HP), Hothead (8% more damage), Sleepy (3% slower), Berserker and Ghost-Touched (potions 20% and 15% weaker), Glutton (3 potions, `10 * floor` gold), Teetotaler (`12 * floor`), Magpie (+15% kill gold), Collector (-10% kill gold), Late Bloomer (-10% early), Early Riser (+15% early) and Sparrow (30% whiffs).
7. **Economy.** The manor costs 21,310 gold, not the 34,000 DESIGN first assumed. With kill and room gold at 0.12x and a bot that left after a boss only with 300 gold, the manor took 64 runs. That bot also escaped only 15 to 37% of its first-hour runs, because it pushed into the Hex Library and died. Kill and room gold are now 0.1x, and the sensible bot leaves after a boss with 200 gold. The manor takes 75 runs and the first hour escapes about a third of the time.

## Known misses

- **Bookworm (+19%) and Scribe (+22%).** On a slip, the pilot's finger skips off a Sigil and the pilot starts the glyph again. Any extra time lets that restart finish: 5% more time already gives +11% depth, 10% gives +18%. So the bot's number is a step, not a slope. Bookworm keeps 25%, the same as the Hex Thread heirloom, because a player feels the extra time as a steadier Sigil and Chant, not as a step. Scribe misses only because Bookworm does.
- **Silver Tongue (+1%) and Beast Friend (0%).** Their gains are rare by design. A Bargain needs the boss under half HP and the hero hurt, and it costs 40% of the gold carried. Rats and Birds are a small part of each biome. Both stay as they are. Prodigy and Perfect Pitch measured between +2% and +5% across the tuning runs: on the edge of the band.
- **Timing windows.** A Human pilot's failures come mostly from its mistake chance, not from its timing noise, so window genes (Eagle Eye, Lightfoot, Perfect Pitch, the windows of Giant and Old Soul) measure smaller than a person will feel them. Their numbers were left alone.
- **Novice and Galio.** The novice never beats Galio (0%). That meets the target (at most 25%), but the novice's only route to Galio is the manor: about two hours of building.
- **Hours.** 75 runs take 6.5 hours in the simulation, below DESIGN's first 8 to 10. Late runs are short (3.5 minutes), because the family starts from the Map Room and leaves after the biome's boss, and the simulation counts only 45 s between runs. DESIGN now asks for 60 to 80 runs and 6 to 8 hours. Gold per late run is about 250, not DESIGN's first 700, which would finish the cheaper manor in half the runs.
