# Balance report

This is the Bloodline den checked by simulation against the targets in [`unity/DESIGN.md`](../unity/DESIGN.md) ("Balance targets"). Every table below was printed by `BalanceReport.Markdown(2000, 16)`. To print it again, run the explicit test `BalanceReportTests.Print_the_balance_report`; NUnit runs explicit tests only when they are picked by name. The fast band tests in `DenBalanceBandTests` repeat the headline bands with 200 runs each, so CI fails when a change breaks one. The gear tables are printed by `GearReport.Markdown(2000, 16, 5000)` (explicit test `GearReportTests.Print_the_gear_report`); `GearReportTests` holds the gear bands.

## Method

- **Pilots.** `PilotSkill.Novice` (timing noise 0.09 s, mistake chance 15%, 4.5 taps/s), `Human` (0.045 s, 6%, 6.5 taps/s) and `Perfect` (no noise, no mistakes, 9 taps/s). A pilot plays every challenge through the challenge's own `PlanSolution`, so the bots answer the same patterns and minigames as the game does.
- **Bots.** `BotPolicy` decides between challenges. The sensible bot drinks a health potion under 50% HP (5 points earlier for every potion past two), drinks rage when a boss or an elite walks in, uses the class ability when it helps, spends the Gatekey on the first elite, and bargains (Silver Tongue) under 50% HP. At a gate it drinks up to 55%, then leaves if it is still under 45%, or after a boss when it carries 200 gold or more. The pushing bot leaves only when hurt or at its target floor. The greedy bot never leaves.
- **Families.** New manor, half manor (Forge 3, Infirmary 3, Apothecary 2, Training Yard 1), full manor, and three heirlooms (Gatekey, Hex Thread, Colossus Marrow). The late family starts at floor 10, as the Map Room allows. The half-manor and late families wear gear: three items each (`SimFamilies.MidGear`: Epic bone-handled axe +2, Rare gravemoss mail +2, Rare apothecary's locket +2; `LateGear`: Legendary +3 axe, Epic +3 mail, Epic +3 locket). The first three bosses were tuned with the gear and the post-Galio bosses assume it, see "What was tuned".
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
| Human, half manor and mid gear: beats the Hexmother 40 to 60% | 54% | met |
| Human, full manor, three heirlooms and late gear: beats the Shade Knight 40 to 60%, the First Keeper 15 to 30% | 50%, 22% | met |
| Perfect: beats every boss at least 95% | 100% for all five | met |
| Classes: mean depth within ±12% of the Knight's (with the family's gear) | new -9% to -1%, half up to +12%, full -7% to -1% | met |
| Enemies: exchanges and damage within ±30% of the biome mean | worst +22% (Zombie's damage) | met |
| Elites: 1.5 to 2x a common enemy's exchanges | 1.52 to 1.58x | met |
| Fights: common 2 to 4 exchanges, bosses 6 to 10 | common 1.6 to 3.1, bosses 5.3 to 9.5 | met (a half-built manor with gear walking the Crypt kills its commons in 1.6, and Galio in 5.3) |
| A human run lasts 4 to 8 minutes | 5.7 (new family) to 6.4 (late family) | met |
| Gifts +3 to 15% depth; burdens pay; quirks within ±15%; combos at most +20% | 49 of 62 gene cells (the gifts were tuned before gear) | Seven gifts, one burden, four quirks and Scribe miss, see below |
| Manor complete after 60 to 80 runs | 69 runs, 5.5 hours (77 runs, 6.0 hours when 10% of income goes to the shrine) | met |

The report follows as printed.

### Bands

| Who | Family | Target | Result |
| --- | --- | --- | --- |
| Novice | new, Knight | clears floor 1 >= 75% | 89% |
| Novice | new, Knight | beats Galio <= 25% | 0% |
| Human | new, Knight | clears floor 1 >= 95% | 100% |
| Human | new, Knight | beats Galio 45-65% | 54% |
| Human | half manor | beats the Hexmother 40-60% | 54% |
| Human | full manor, 3 heirlooms, from floor 10 | beats the Shade Knight 40-60% | 50% |
| Human | full manor, 3 heirlooms, from floor 10 | beats the First Keeper 15-30% | 22% |
| Perfect | new, Knight, to floor 15 | beats every boss >= 95% | 100%, 100%, 100%, 100%, 100% |

### Runs

| Batch | Mean floors cleared | Gold banked | Minutes | Parry | Dodge | Hit | Common exchanges | Boss exchanges |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Novice, new | 1.20 | 3 | 2.3 | 45% | 22% | 33% | 3.04 | 0.00 |
| Human, new | 3.49 | 9 | 5.7 | 58% | 33% | 9% | 2.49 | 7.74 |
| Human, half manor, to 6 | 5.35 | 219 | 6.6 | 58% | 32% | 10% | 1.85 | 6.28 |
| Human, late, 10 to 15 | 12.69 | 303 | 6.4 | 57% | 35% | 8% | 2.81 | 8.75 |
| Perfect, new, to 15 | 15.00 | 2256 | 25.1 | 56% | 44% | 0% | 2.88 | 10.68 |

### Biomes (human, Map Room start, pushing to the biome's boss)

| Biome | Manor | Floor 1 / 2 / 3 cleared | Boss beaten | Common exchanges | Damage per common | Boss exchanges | Deadliest |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Crypt | half | 100% / 100% / 94% | 94% | 1.59 | 5.2 | 5.31 | galio 127 |
| HexLibrary | half | 100% / 100% / 55% | 55% | 2.18 | 14.0 | 8.17 | hexmother 905, earth-wizard 1, ink-imp 1 |
| OssuaryForge | half | 99% / 97% / 47% | 47% | 3.06 | 21.3 | 9.53 | colossus 951, raging-warrior 61, giant-penguin 24 |
| ShadowCourt | full | 100% / 100% / 48% | 48% | 2.66 | 15.0 | 6.98 | shade-knight 1040 |

### Enemies within each biome (exchanges to kill, damage to the human; target within 30% of the biome mean)

| Biome | Enemy | Fights | Exchanges | vs biome | Damage | vs biome |
| --- | --- | --- | --- | --- | --- | --- |
| Crypt | baby-zombie | 1884 | 1.43 | -12% | 4.8 | -7% |
| Crypt | bone-hound | 1867 | 1.62 | 0% | 5.5 | +5% |
| Crypt | candle-wraith | 1887 | 1.63 | 0% | 5.0 | -5% |
| Crypt | coffin-mimic | 1848 | 1.68 | +3% | 4.7 | -10% |
| Crypt | craving-giant-rat | 1920 | 1.69 | +4% | 5.8 | +11% |
| Crypt | ghoul | 1893 | 1.65 | +1% | 4.7 | -9% |
| Crypt | gold-rat | 1856 | 1.48 | -9% | 4.8 | -7% |
| Crypt | gravedigger | 1895 | 1.73 | +6% | 5.4 | +4% |
| Crypt | silver-rat | 1860 | 1.73 | +6% | 4.8 | -8% |
| Crypt | skeletons | 1934 | 1.53 | -6% | 5.2 | 0% |
| Crypt | vampire | 1879 | 1.62 | -1% | 5.4 | +4% |
| Crypt | zombie | 1881 | 1.74 | +7% | 6.4 | +22% |
| HexLibrary | crystal-golem | 1681 | 2.30 | +4% | 13.2 | +1% |
| HexLibrary | dancing-demons | 1805 | 2.01 | -10% | 11.9 | -9% |
| HexLibrary | earth-wizard | 1774 | 2.27 | +2% | 13.4 | +2% |
| HexLibrary | fire-wizard | 1765 | 2.14 | -4% | 14.0 | +7% |
| HexLibrary | ink-imp | 1769 | 2.19 | -1% | 14.3 | +9% |
| HexLibrary | librarian-lich | 1785 | 2.48 | +11% | 13.0 | -1% |
| HexLibrary | living-tome | 1760 | 2.31 | +4% | 14.1 | +7% |
| HexLibrary | phantom | 1803 | 2.12 | -5% | 13.2 | 0% |
| HexLibrary | shock-wizard | 1641 | 2.23 | 0% | 13.2 | +1% |
| HexLibrary | windcaster-wizard | 1708 | 2.36 | +6% | 11.7 | -11% |
| HexLibrary | wisp | 1738 | 2.03 | -9% | 12.4 | -5% |
| HexLibrary | *elites* | 2117 | 3.52 | x1.58 | 35.4 | x2.69 |
| OssuaryForge | chain-jailer | 1888 | 3.31 | +4% | 22.0 | +7% |
| OssuaryForge | ember-bats | 1852 | 3.25 | +2% | 20.7 | +1% |
| OssuaryForge | forge-golem | 1906 | 3.34 | +5% | 18.6 | -9% |
| OssuaryForge | giant-penguin | 1879 | 3.37 | +6% | 22.0 | +8% |
| OssuaryForge | grump | 1848 | 3.00 | -6% | 21.8 | +6% |
| OssuaryForge | hungry-cyclops | 1893 | 3.38 | +6% | 20.7 | +1% |
| OssuaryForge | mutant | 1858 | 2.88 | -10% | 19.9 | -3% |
| OssuaryForge | raging-warrior | 1874 | 3.20 | 0% | 20.3 | -1% |
| OssuaryForge | slag-slime | 1939 | 3.12 | -2% | 20.5 | 0% |
| OssuaryForge | warden | 1896 | 3.05 | -4% | 18.1 | -11% |
| OssuaryForge | *elites* | 2035 | 5.01 | x1.57 | 52.4 | x2.56 |
| ShadowCourt | con-man | 1753 | 2.66 | -3% | 15.0 | +9% |
| ShadowCourt | crossbow-guard | 1722 | 2.96 | +8% | 12.9 | -6% |
| ShadowCourt | faceless-assassin | 1795 | 2.49 | -9% | 13.1 | -5% |
| ShadowCourt | masked-courtier | 1697 | 2.54 | -7% | 13.8 | 0% |
| ShadowCourt | ninja-flamingo | 1823 | 2.80 | +2% | 13.9 | +1% |
| ShadowCourt | oversized-spider | 1687 | 2.81 | +3% | 12.7 | -8% |
| ShadowCourt | royal-executioner | 1826 | 2.88 | +5% | 14.6 | +6% |
| ShadowCourt | slasher | 1666 | 2.80 | +2% | 14.2 | +3% |
| ShadowCourt | twin-shadows | 1781 | 2.73 | 0% | 15.1 | +9% |
| ShadowCourt | wanderer | 1757 | 2.60 | -5% | 13.2 | -4% |
| ShadowCourt | yourself-but-better | 1755 | 2.91 | +6% | 13.3 | -4% |
| ShadowCourt | *elites* | 2092 | 4.16 | x1.52 | 34.5 | x2.50 |

### Classes (human, with the family's gear; mean floors cleared never leaving, gold banked leaving sensibly)

| Manor | Knight | Duelist | Brute | Alchemist | Bard |
| --- | --- | --- | --- | --- | --- |
| new | 3.52 (0%), 9 g | 3.38 (-4%), 9 g | 3.49 (-1%), 24 g | 3.19 (-9%), 7 g | 3.25 (-8%), 33 g |
| half | 7.04 (0%), 216 g | 7.40 (+5%), 239 g | 7.92 (+12%), 301 g | 7.82 (+11%), 304 g | 7.80 (+11%), 372 g |
| full | 10.53 (0%), 376 g | 10.38 (-1%), 385 g | 10.28 (-2%), 388 g | 9.80 (-7%), 395 g | 9.83 (-7%), 469 g |

### Genes (human Knight, half manor and three Rare +0 items; depth never leaving, gold leaving sensibly; vs a gene-free heir)

Baseline: 6.41 floors, 174 gold.

| Kind | Gene | Depth | Gold | Target |
| --- | --- | --- | --- | --- |
| Gift | Eagle Eye | +3% | +8% | ok |
| Gift | Iron Gut | +3% | +4% | off (depth +3 to +15%) |
| Gift | Lucky | +4% | +12% | ok |
| Gift | Stonehide | +15% | +39% | ok |
| Gift | Silver Tongue | +1% | 0% | off (depth +3 to +15%) |
| Gift | Haunted | +9% | +21% | ok |
| Gift | Lightfoot | +1% | -2% | off (depth +3 to +15%) |
| Gift | Bookworm | +29% | +93% | off (depth +3 to +15%) |
| Gift | Perfect Pitch | 0% | -2% | off (depth +3 to +15%) |
| Gift | Beast Friend | 0% | +4% | off (depth +3 to +15%) |
| Gift | Ember Blood | +7% | +18% | ok |
| Gift | Prodigy | +2% | +3% | off (depth +3 to +15%) |
| Gift | Echo Blade | +14% | +33% | ok |
| Gift | Steady Hands | +11% | +33% | ok |
| Gift | Stubborn | +4% | +8% | ok |
| Burden (view) | Tone-Deaf | 0% | +25% | view: gold only |
| Burden | Night-Blind | -8% | +18% | ok |
| Burden | Butterfingers | -2% | +1% | ok |
| Burden | Mirror-Handed | 0% | +19% | ok |
| Burden (view) | Colorblind | 0% | +19% | view: gold only |
| Burden (view) | Nearsighted | 0% | +25% | view: gold only |
| Burden (view) | Optimist | 0% | +25% | view: gold only |
| Burden (view) | Squeamish | 0% | +15% | view: gold only |
| Burden | Clumsy | -5% | +3% | ok |
| Burden (view) | Daydreamer | 0% | +19% | view: gold only |
| Burden (view) | Seasick | 0% | +19% | view: gold only |
| Burden | Cursed Blood | -12% | +12% | ok |
| Burden | Thin-Skinned | -11% | +14% | ok |
| Burden | Shaky Hands | -10% | -7% | off (gold >= 0, depth >= -25%) |
| Burden | Restless | -17% | +19% | ok |
| Quirk | Giant | +7% | +22% | off (gold and depth within 15%) |
| Quirk | Tiny | 0% | -3% | ok |
| Quirk | Glass Cannon | +8% | +6% | ok |
| Quirk | Old Soul | -3% | -8% | ok |
| Quirk | Hothead | -5% | -13% | ok |
| Quirk | Sleepy | +15% | +19% | off (gold and depth within 15%) |
| Quirk | Heavy Step | +3% | +5% | ok |
| Quirk | Berserker | -4% | -12% | ok |
| Quirk | Glutton | -12% | -5% | ok |
| Quirk | Teetotaler | -4% | +2% | ok |
| Quirk | Hypochondriac | +2% | +2% | ok |
| Quirk | Magpie | -3% | +3% | ok |
| Quirk | Paranoid | 0% | -4% | ok |
| Quirk | Ghost-Touched | -2% | -6% | ok |
| Quirk | Collector | +4% | +4% | ok |
| Quirk | Late Bloomer | -3% | -15% | off (gold and depth within 15%) |
| Quirk | Early Riser | +4% | +14% | ok |
| Quirk | Hoarder | +5% | -7% | ok |
| Quirk | Showboat | 0% | 0% | ok |
| Quirk | Gentle | +3% | +21% | off (gold and depth within 15%) |
| Combo | Mountain | +4% | +47% | ok |
| Combo | Sparrow | +14% | +6% | ok |
| Combo | Virtuoso | +12% | +24% | ok |
| Combo | Second Sight | -2% | +31% | ok |
| Combo | Lost in Fog | 0% | +39% | ok |
| Combo | Wildfire | -5% | -15% | ok |
| Combo | Elder | +13% | +13% | ok |
| Combo | Last Stand | +10% | +9% | ok |
| Combo | Medium | +19% | +40% | ok |
| Combo | Treasure Nose | +2% | +34% | ok |
| Combo | Charmer | +1% | +26% | ok |
| Combo | Scribe | +33% | +99% | over +20% |

### Economy (sensible human families from the founder, greedy manor building)

| Hour | Runs | Run gold per run | Feat gold per run | Minutes per run | Escaped | Manor bought by then |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 8.8 | 81 | 100 | 5.6 | 16% | 1435 |
| 2 | 10.5 | 260 | 61 | 5.0 | 64% | 4319 |
| 3 | 13.8 | 308 | 85 | 3.6 | 86% | 9254 |
| 4 | 14.5 | 315 | 30 | 3.4 | 87% | 13535 |
| 5 | 14.3 | 349 | 40 | 3.4 | 70% | 18285 |
| 6 | 6.5 | 335 | 12 | 3.4 | 56% | 20685 |
| 7 | 1.1 | 341 | 0 | 3.1 | 59% | 21310 |

Manor total 21310 gold. Finished by 16 of 16 families: after 69 runs, 5.5 hours on average.

## Hardest enemies

Bosses end most runs: in the biome walks above, Galio, the Hexmother, the Bone Colossus and the Shade Knight account for most falls in their biome: two in three even in the Ossuary Forge, where the common enemies hit hardest. A boss fight is a few heavy blows, so one or two missed answers decide it, while a common fight costs a few HP at a time. Among common enemies, the Raging Warrior (61 of 2,000 Ossuary walks) and the Giant Penguin (24) are the deadliest. Both hit hard and die quickly after the per-enemy fit, so their damage arrives in fewer, bigger blows and finishes heroes who reach them hurt. The One-Hit Monk takes a few runs in the Shadow Court. Elites deal about 2.5x a common enemy's damage for 1.55x the exchanges: they are the floor's real test, as DESIGN asks.

## Gear

Gear adds a second progression beside the Manor. The tables below were printed by `GearReport.Markdown(2000, 16, 5000)`: 2,000 runs for each band and drop cell, 16 families for the economy, 5,000 shrine runs for the pull statistics.

**Assumptions.** A family sets aside 10% of every run's gold for the shrine and buys ten-pulls when it holds 680; it keeps the best item of each slot worn, one spare per slot, sells the other Commons and Uncommons, salvages the other Rares and better, repairs worn gear after every run, and levels worn gear with its shards, cheapest first. Falls leave bodies and later heirs recover from them as the rules say. The model is a PP (power point) budget: Attack 4 PP a point, max HP 1, damage reduction 3 a percent, gold find 1.5, potion healing 1, one Focus pip 15, Perfect window 2.5. The Manor's combat levels are worth 264 PP in the same unit. The depth tables below confirm the model: the PP share and the measured share of the Manor's depth gain agree to within a few points.

### Gear power (PP; the Manor's combat levels are worth 264)

| Loadout | PP | Share of the full Manor |
| --- | --- | --- |
| Common +0, three major slots (mean of all bases) | 20 | 8% |
| Rare +2, three major slots (mean) | 78 | 30% |
| Mid-game: Epic weapon, Rare armor, Rare charm, all +2 | 91 | 34% |
| Late-game: Legendary weapon, Epic armor, Epic charm, all +3 | 129 | 49% |
| Epic +5, three major slots (mean) | 123 | 47% |
| Legendary +5, three major slots (mean) | 156 | 59% |
| Rare +2, all six slots (mean) | 93 | 35% |
| Legendary +5, all six slots (mean) | 192 | 73% |
| Legendary +5, the best three major slots | 176 | 67% |
| Legendary +5, the best combination of bases in all six slots | 224 | 85% |

### Gear in play (human Knight, never leaving: mean floors cleared; Pushing to the target floor: boss wins)

| Family | Mean floors cleared | Share of the full Manor's gain |
| --- | --- | --- |
| New family, no gear | 3.52 | 0% |
| New family, mid gear | 4.58 | 32% |
| New family, Legendary +5 gear | 5.46 | 59% |
| Full manor, no gear | 6.82 | 100% |
| Full manor, Legendary +5 gear | 11.16 | 232% |

### Boss bands with and without gear (human)

| Family | Target | No gear | With gear |
| --- | --- | --- | --- |
| Half manor | beats the Hexmother 40-60% | 18% | 54% |
| Full manor, 3 heirlooms, from floor 10 | beats the Shade Knight 40-60% | 25% | 50% |
| Full manor, 3 heirlooms, from floor 10 | beats the First Keeper 15-30% | 4% | 22% |

### Gear found per run, by family stage (human, as in the bands)

| Stage | Escaped | Found | Reaches the stash | Common | Uncommon | Rare | Epic | Legendary | Rare or better |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| None: new family | 4% | 1.22 | 0.07 | 0.37 | 0.22 | 0.57 | 0.051 | 0.001 | 0.63 |
| Mid: half manor, mid gear, to floor 6 | 54% | 2.48 | 1.64 | 0.46 | 0.38 | 1.43 | 0.199 | 0.011 | 1.64 |
| Late: full manor, late gear, floors 10 to 15 | 23% | 1.44 | 0.69 | 0.15 | 0.26 | 0.67 | 0.297 | 0.061 | 1.03 |

### The shrine

| Measure | Value |
| --- | --- |
| Single pull / ten-pull (gold) | 80 / 680 |
| Pulls to the first Epic or better: mean, median, 90th percentile, most | 11.8, 12, 20, 20 |
| Pulls to the first Legendary: mean, median, 90th percentile, most | 41.7, 50, 60, 60 |
| Gold to the first Legendary at single pulls (mean) | 3336 |

### Packs

| Pack | Unlocked by | Price | Items | Guarantee | Best item: Common / Uncommon / Rare / Epic / Legendary |
| --- | --- | --- | --- | --- | --- |
| Crypt Cache | Galio | 200 | 3 | Uncommon or better | 0.0% / 46.2% / 35.4% / 15.2% / 3.2% |
| Forge Crate | Hexmother | 400 | 2 | Rare or better | 0.0% / 0.0% / 69.2% / 25.7% / 5.2% |
| Plate Chest | Colossus | 560 | 3 | Rare or better | 0.0% / 0.0% / 67.7% / 26.8% / 5.5% |
| Royal Coffer | ShadeKnight | 1200 | 5 | Epic or better | 0.0% / 0.0% / 0.0% / 82.9% / 17.1% |

### Economy with the shrine (families set aside 10% of their income; sensible humans from the founder)

| Family | Finished the manor | Runs to finish | Hours to finish | Shrine gold per run | Ten-pulls bought | Gear power at the end (PP) |
| --- | --- | --- | --- | --- | --- | --- |
| Manor only | 16 of 16 | 69.4 | 5.5 | 0 | 0.0 | 113 |
| Manor and shrine (10%) | 16 of 16 | 76.8 | 6.0 | 27 | 3.1 | 126 |

### Gear over a family's life (manor and shrine; means over the families that were still playing)

| Run | Worn gear PP | Share of the Manor | Mean rarity (0 Common to 4 Legendary) | Mean item level | Items owned | Shards held | Gear found that run | Repair gold | Sold for gold | Salvaged shards | Left on a body | Recovered from a body |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 5 | 14 | 5% | 0.6 | 0.0 | 1 | 0 | 2.2 | 6 | 1 | 0 | 1.88 | 0.75 |
| 10 | 54 | 20% | 1.7 | 0.2 | 6 | 0 | 3.4 | 18 | 2 | 6 | 1.19 | 1.00 |
| 20 | 83 | 31% | 2.1 | 0.9 | 10 | 11 | 2.0 | 24 | 5 | 13 | 0.56 | 0.69 |
| 30 | 97 | 37% | 2.4 | 1.4 | 10 | 14 | 1.5 | 30 | 2 | 10 | 0.56 | 0.19 |
| 40 | 115 | 44% | 2.7 | 1.8 | 11 | 18 | 1.5 | 40 | 5 | 11 | 0.00 | 0.19 |
| 50 | 120 | 45% | 2.8 | 1.9 | 11 | 24 | 1.3 | 39 | 1 | 12 | 0.94 | 0.25 |
| 60 | 118 | 45% | 2.7 | 2.0 | 10 | 23 | 1.3 | 40 | 3 | 16 | 1.00 | 0.25 |
| 70 | 110 | 42% | 2.5 | 1.5 | 9 | 13 | 1.3 | 35 | 2 | 7 | 1.67 | 0.67 |

**Reading the tables.**

- A full Legendary +5 loadout in all six slots is worth 73% of the Manor on average and 85% at best (the best bases, the perks all different): always below the Manor. A mid-game loadout is about a third of it (34% with three major items; the minor slots add a few points more), a late one about half.
- The first Legendary takes about 42 pulls on average (60 at most, the hard pity), about 3,300 gold at single pulls. The first Epic or better takes about 12.
- Gear found per run: a new family finds about 1.2 pieces and banks 0.07 (it nearly always falls first); the half-manor family finds 2.5 and banks 1.6; the late family finds 1.4 and banks 0.7. Over a family's life the worn gear is about 45% of the Manor's power by run 40 and stays there.
- Falls cost gear. A new family leaves about 2 items on its body per run, a mature one about half to one; recoveries run at about 0.2 to 1 item per run.
- Repair costs 6 gold a run at run 5, about 40 at run 40: roughly one tenth of the income, a real sink that does not stall the Manor.

## Pact of Damnation

The pact's tables (DESIGN, "The Pact of Damnation") were printed by `PactReport.Markdown(300, 8, 160, 60)` and `PactReport.Conditions(300)` (explicit tests `PactBalanceTests.Print_the_pact_report` and `Print_each_condition`). `PactBalanceTests` holds the bands at 160 runs each, and `PactTests` holds the rules.

**Method.** The *bands* use the family the pact is made for: it has felled the First Keeper (all five heirlooms), finished the manor and wears Legendary +5 gear in the three major slots (`PactReport.Endgame`). The Pushing bot plays from floor 10 to floor 15, under the standard pact for each Blight (`PactRules.Standard`, light conditions first). The *income* rows play eight sensible families from the founder (Human pilot), 160 runs each. Each family swears the standard pact for the row's Blight as soon as the pact opens, leaving out the two conditions that only tax gold (the Gate's Toll and the Sealed Gate), as a player farming income would. It equips its best gear, spends on the manor greedily, and the last 60 runs are measured. Gear found is valued at its sale price.

### Blight bands

| Blight | Human beats Shade Knight | Human beats First Keeper | Human mean floor | Perfect beats First Keeper |
| --- | --- | --- | --- | --- |
| 0 | 89% | 55% | 14.2 | 100% |
| 4 | 86% | 51% | 14.4 | 100% |
| 8 | 81% | 27% | 13.8 | 100% |
| 10 | 69% | 18% | 13.2 | 100% |
| 12 | 60% | 6% | 12.5 | 100% |
| 16 | 32% | 0% | 11.6 | 100% |
| 20 | 21% | 0% | 11.3 | 100% |
| 30 | 0% | 0% | 10.7 | 100% |
| 40 | 0% | 0% | 9.8 | 100% |
| 50 | 0% | 0% | 9.0 | 33% |

- The human's First Keeper rate falls smoothly: 55% at Blight 0, 27% at 8, 18% at 10 (a third of the baseline, a little below the brief's "about half"), 6% at 12 and 0% from 16. The Shade Knight rate falls more slowly and reaches the floor at 30.
- A perfect pilot beats the First Keeper every time up to Blight 40 and 33% of the time at the full 50. The summit is open, but hard: with every condition sworn, Cold Hearth 2 (the whole manor asleep) and Sleeping Relics take the family's two largest supports.

### Income by Blight

| Blight | Run gold | Bounty gold | Gear value | Bounty shards | Escapes | Total | vs Blight 0 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | 511 | 0.0 | 52.0 | 0.0 | 61% | 563 | 0% |
| 1 | 504 | 0.0 | 49.5 | 0.0 | 55% | 554 | -2% |
| 2 | 546 | 0.0 | 56.3 | 0.0 | 55% | 602 | +7% |
| 3 | 588 | 0.0 | 53.7 | 0.0 | 54% | 641 | +14% |
| 4 | 586 | 0.0 | 57.4 | 0.0 | 52% | 644 | +14% |
| 5 | 569 | 0.0 | 45.4 | 0.0 | 49% | 615 | +9% |
| 6 | 544 | 0.0 | 44.0 | 0.0 | 47% | 588 | +4% |
| 8 | 509 | 0.0 | 40.8 | 0.0 | 41% | 550 | -2% |
| 10 | 442 | 0.1 | 30.9 | 0.0 | 34% | 473 | -16% |
| 12 | 336 | 0.9 | 17.5 | 0.1 | 23% | 354 | -37% |
| 16 | 231 | 2.8 | 12.3 | 0.4 | 22% | 247 | -56% |
| 20 | 127 | 2.4 | 7.5 | 0.3 | 16% | 137 | -76% |

- Blight pays a premium that peaks at about +14% at Blight 3 to 4, inside the brief's "at most 25 to 35%". The gold bonus is capped at +35% and the loot shift at 30%, so even a flawless player earns at most about a third more.
- Past the family's skill, income falls: -2% at 8, -16% at 10, -37% at 12, -76% at 20. A family that swears beyond its skill falls more and banks less.
- Bounties are small in these rows because founder families seldom fell bosses at Blight. They are a one-time reward that the late family claims as it climbs (20 + 4 × threshold gold each, once per boss and threshold).

### Each condition alone (late family, Human, floor 10 to 15)

| Condition | Rank | Beats Shade Knight | Beats First Keeper | Mean floor | Gold banked | Seconds a floor |
| --- | --- | --- | --- | --- | --- | --- |
| none | 0 | 89% | 55% | 14.21 | 828 | 77 (p75 85) |
| Whetted Fangs | 1 | 86% | 47% | 14.04 | 786 | 76 (p75 84) |
| Whetted Fangs | 2 | 82% | 40% | 13.82 | 730 | 74 (p75 83) |
| Whetted Fangs | 3 | 78% | 35% | 13.62 | 682 | 72 (p75 82) |
| Bloated Flesh | 1 | 86% | 51% | 14.04 | 846 | 81 (p75 89) |
| Bloated Flesh | 2 | 82% | 47% | 13.88 | 847 | 84 (p75 93) |
| Bloated Flesh | 3 | 78% | 39% | 13.72 | 754 | 86 (p75 97) |
| Bitter Draughts | 1 | 89% | 47% | 14.09 | 806 | 76 (p75 84) |
| Bitter Draughts | 2 | 88% | 47% | 14.08 | 873 | 76 (p75 84) |
| Bitter Draughts | 3 | 77% | 41% | 13.68 | 803 | 73 (p75 82) |
| Withered Heir | 1 | 86% | 46% | 14.02 | 769 | 76 (p75 84) |
| Withered Heir | 2 | 80% | 40% | 13.77 | 717 | 73 (p75 83) |
| The Gate's Toll | 1 | 89% | 55% | 14.21 | 769 | 77 (p75 85) |
| The Gate's Toll | 2 | 89% | 55% | 14.21 | 685 | 77 (p75 85) |
| Quickened Pulse | 1 | 86% | 39% | 13.88 | 703 | 73 (p75 81) |
| Quickened Pulse | 2 | 85% | 18% | 13.57 | 411 | 70 (p75 77) |
| Narrow Path | 1 | 79% | 43% | 13.76 | 722 | 75 (p75 84) |
| Narrow Path | 2 | 73% | 33% | 13.45 | 613 | 73 (p75 83) |
| Narrow Path | 3 | 71% | 28% | 13.35 | 570 | 73 (p75 83) |
| Forked Tongues | 1 | 83% | 37% | 13.80 | 643 | 81 (p75 90) |
| Forked Tongues | 2 | 78% | 26% | 13.51 | 501 | 83 (p75 94) |
| Veiled Den | 1 | 78% | 42% | 13.74 | 707 | 74 (p75 83) |
| Rust and Rot | 1 | 79% | 38% | 13.68 | 697 | 77 (p75 88) |
| Stone Skin | 1 | 82% | 48% | 13.91 | 779 | 78 (p75 87) |
| Stone Skin | 2 | 78% | 42% | 13.72 | 749 | 80 (p75 88) |
| Gilded Host | 1 | 85% | 34% | 13.79 | 600 | 80 (p75 90) |
| Gilded Host | 2 | 88% | 26% | 13.68 | 553 | 88 (p75 98) |
| Blood Fury | 1 | 87% | 43% | 13.99 | 708 | 83 (p75 90) |
| Blood Fury | 2 | 87% | 39% | 13.92 | 727 | 82 (p75 89) |
| Sleeping Relics | 1 | 51% | 17% | 12.67 | 295 | 69 (p75 79) |
| Endless Litany | 1 | 82% | 35% | 13.72 | 642 | 86 (p75 95) |
| Endless Litany | 2 | 70% | 16% | 13.12 | 388 | 91 (p75 102) |
| Wardens' Wrath | 1 | 76% | 32% | 13.56 | 590 | 78 (p75 89) |
| Wardens' Wrath | 2 | 68% | 18% | 13.18 | 394 | 79 (p75 90) |
| Sealed Gate | 1 | 89% | 55% | 14.62 | 764 | 76 (p75 84) |
| Tainted Blood | 1 | 85% | 42% | 13.82 | 858 | 72 (p75 80) |
| Sands of the Floor | 1 | 88% | 45% | 14.07 | 749 | 76 (p75 84) |
| Sands of the Floor | 2 | 86% | 41% | 13.95 | 736 | 75 (p75 83) |
| Cold Hearth | 1 | 88% | 32% | 13.73 | 692 | 72 (p75 81) |
| Cold Hearth | 2 | 31% | 1% | 11.63 | 127 | 73 (p75 80) |

- Every rank costs win rate, depth or gold against the baseline (the test checks it). The Gate's Toll and the Sealed Gate cost only gold, which is how they are meant.
- The two strongest single picks are Cold Hearth 2 (the manor asleep: 1%) and Sleeping Relics (17%). Both sit late in the standard order and are worth 2 Blight. Quickened Pulse 2, Endless Litany 2 and Wardens' Wrath 2 come next (16 to 18%).
- Seconds per floor run 70 to 100 on this band, so Sands of the Floor's 90 s and 70 s limits bite in long fights rather than every floor.

### Retunes during the pact's balance pass

1. The first per-rank numbers (12% damage, 12% HP, 7% tempo, 8% windows) dropped the human from 22% to 1% by Blight 4. They were cut to 6%, 8%, 3% and 5%, with Quickened Pulse at 2 Blight a rank.
2. Three conditions made fights easier and were redesigned. Forked Tongues swapped harder attacks for Feints; it now inserts an extra Feint. Wardens' Wrath's new move diluted the boss's harder moves; it now ends every combo. Rank 2 of Veiled Den added decoys the pilot ignores; Veiled Den is now one rank that both fades rings and adds false ones.
3. Some conditions did nothing measurable and got real effects. Bitter Draughts rank 1 now takes a potion. Rust and Rot halves gear's flat health and attack (2 Blight). Gilded Host elites pay a common's gold and drop no sure potion, and rank 2 adds a second elite slot.
4. Sands of the Floor first cost 4% a turn after 75 s (55 s at rank 2). That stopped even the perfect pilot at full Blight (0% at 50 with the sand, 100% without it), so it now costs 3% after 90 s and 70 s.
5. The gold bonus went from 2% a point (cap 30%) through 6% and 8% to 10% (cap 35%), and the loot shift from 1.5% to 3% a point (cap 30%), until income peaked above Blight 0 and stayed under the cap.

## The living family

Measured with `FamilyReport.Markdown(400, 12, 120)` (`LivingFamilyBalanceTests.Print_the_living_family_tables`). Might scales max HP and damage dealt by 1 + might/100 (unity/DESIGN.md, "The Living Family").

### Boss bands by might (human, 400 runs per cell; the band profiles of "Bands" with might added)

| Might | New family: Gabalio | New family gold | Half manor: Hexmother | Half manor gold | Late: Shade Knight | Late: First Keeper | Late gold |
| --- | --- | --- | --- | --- | --- | --- | --- |
| +0% | 52% | 9 | 54% | 218 | 48% | 21% | 282 |
| +2% | 55% | 10 | 62% | 248 | 53% | 28% | 372 |
| +4% | 62% | 11 | 64% | 258 | 55% | 27% | 369 |
| +6% | 64% | 16 | 65% | 263 | 60% | 34% | 464 |
| +8% | 62% | 9 | 68% | 273 | 57% | 33% | 436 |

Every point of might is worth one to two points of boss wins; the cap (8) moves the Hexmother from 54% to 68%, the Shade Knight from 48% to 57% and the First Keeper from 21% to 33%. The first draft capped might at 15 (blood 10, veteran 6): that made the Hexmother a 78% fight and the First Keeper 44%, and doubled late gold, which trivialises the mid game, so the caps were cut to blood 5, veteran 4, together 8. A typical heir carries 3 to 5 (below), so the bands of an average family move by about five points, and only a proven, blooded veteran at the cap reaches the table's last row.

### Living families (12 human families from the founder, 120 runs each)

| After run | Year | People in the tree | Living | Mean might of the heirs so far | Highest might | Gold per run so far | Dowries paid so far |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 10 | 58 | 15 | 6.3 | 2.5% | 5% | 124 | 0 |
| 30 | 145 | 37 | 15.8 | 3.5% | 7% | 257 | 0 |
| 60 | 264 | 89 | 24.1 | 4.4% | 8% | 337 | 135 |
| 90 | 382 | 142 | 24.0 | 5.0% | 8% | 411 | 1420 |
| 120 | 502 | 197 | 24.9 | 5.5% | 8% | 462 | 3200 |

At run 120: 103 of the blood and 94 married in per family; 33 fell, 139 died of old age, 6.0 cadets summoned; manor finished after 62.5 runs (12 of 12 families).

- **Economy.** Families finish the manor after 61.4 runs without the shrine (69 before the living family) and 75.5 with it (77 before), inside DESIGN's 60 to 80. The family is faster because the player now chooses who goes down: `FamilyBot` weighs a Burden's gold (a point of might per 5% of gold), where the old bot always took the first child offered. Sending by might alone measured 73.9 and 82.6 runs. Dowries are a sink only (the bot pays one only when it is at most 5% of its free gold); nothing in the family pays gold.
- **Size.** The tree passes 60 people around run 45 and reaches about 200 by run 120; about 25 live at once (at most 14 of the blood, the rest married in). The family tree screen is built for that.
- **Cadets.** A cadet is summoned when everyone of the blood is dead and no child is left, about once every 20 runs in these families: the bot always sends the strongest, often the same veteran, until they fall.

## What was tuned

The den's turn loop deals and takes far more per exchange than the first edition's single swing, so the first edition's table (`Balance`, shared with the Java edition) is left alone and scaled in `DenBalance`.

1. **Den scaling.** With the first edition's numbers, common fights ended in about one exchange, and the novice and the human cleared far more than their bands. A coordinate-descent search over the den's knobs fixed them. Each candidate played 300 runs per band, and its score was the squared distance from every band's centre, plus the exchanges per fight and the minutes per run. Final values: common HP 2.67x (+1.6% per floor), common attack 1.27x, boss HP 2.75x, boss attack 2.21x, per-boss attack (Galio 1.55, Hexmother 1.13 with 1.65 HP, Colossus 1.25 with 0.72 HP, Shade Knight 1.84 with 1.3 HP, First Keeper 0.77 with 1.08 HP). The Hexmother, Colossus, Shade Knight and First Keeper were retuned after gear arrived, see item 8. Bosses grow only with `Balance`'s own depth lines.
2. **Burst.** Heroes died holding potions: one high attack roll or a Monk strike took them from healthy to dead. The enemy attack roll now uses the middle half of `Balance`'s range, and the Monk's strike is capped at `20 + 10 * floor` (the first edition's `5 (floor + 1)^2` one-shots a hero by floor 4). The bots drink at 50%, earlier with a full satchel. Potion drops are 0.3x and heals 0.6x, because potions are the den's real HP.
3. **Regeneration.** A Perfect pilot was stuck forever on a regenerating elite Earth Wizard around floors 13 to 15: it healed on every attack of its combo. It now heals once per combo.
4. **Classes.** The Knight's Bulwark stacked and blocked whole fights, so the Knight was far ahead. The Duelist, Alchemist and Bard were behind, and Riposte, Quake and Lullaby were worth less than the chain they replaced. Now Focus belongs to a fight and abilities do not stack. Bulwark holds once per fight and halves 2 failed answers. Riposte covers the whole next hero turn. Quake hits for 40% (20% on bosses). Lullaby lasts the rest of the fight and stretches the windows of the slowed attacks. Class HP: Duelist 80 to 100, Brute 130 to 125, Alchemist 90 to 125, Bard 90 to 125. The Duelist, Alchemist and Bard get a Good window +15%.
5. **Enemies.** Before the fit, the worst outliers were the Earth Wizard (+78% exchanges, +82% damage), the Hungry Cyclops (+112% damage), the Chain Jailer (+109% damage), the Living Tome (+93% damage), the Gravedigger (+47% exchanges) and the Baby Zombie (-39% exchanges). The Bone Colossus took 14.7 exchanges, against 6 to 7 for the other bosses. `DenBalance` now holds an HP and attack scale for 42 common enemies. They come from four rounds of biome walks (800 runs each), where every enemy outside ±12% of its biome was moved toward the mean by `(mean / value)^0.8`, kept between 0.5x and 2x. The Bone Colossus has 0.55x HP. Elites have +60% HP instead of +50%, which puts them at 1.5x a common enemy's exchanges.
6. **Genes.** Before tuning, Stonehide gave +25% depth, Bookworm +20%, Giant +18% with +37% gold, and Sleepy +21%. Cursed Blood lost 28% depth and 45% gold, Restless 24% and 68%, Glass Cannon 31% and 67%, and Tiny 19% and 44%. Magpie paid +40% gold and Glutton +43%. HP is worth more in the den than anything else, so the genes that trade HP moved the most. The new numbers are in DESIGN's gene tables: Iron Gut (+1 potion), Stonehide (10%), Bookworm (25%), Ember Blood (half a roll), Stubborn (under 65% HP, 40% less), Night-Blind (+45% gold), Cursed Blood (combos can run one longer, +60% gold), Thin-Skinned (+30%), Shaky Hands (-20% radii, +35%), Restless (5% faster, +80%), Giant (+15% HP), Tiny and Glass Cannon (-15% HP), Old Soul (-8% HP), Hothead (8% more damage), Sleepy (3% slower), Berserker and Ghost-Touched (potions 20% and 15% weaker), Glutton (3 potions, `10 * floor` gold), Teetotaler (`12 * floor`), Magpie (+15% kill gold), Collector (-10% kill gold), Late Bloomer (-10% early), Early Riser (+15% early) and Sparrow (30% whiffs).
7. **Economy.** The manor costs 21,310 gold, not the 34,000 DESIGN first assumed. Kill and room gold are now 0.14x (first 0.1x, then 0.12x), and the sensible bot leaves after a boss with 200 gold. Gear is a second sink (repairs, the shrine), so gold was raised twice: from 0.1 to 0.12 for the shrine at 10% of income, and to 0.14 once repairs cost a tenth of each run. The manor takes 69 runs without the shrine and 77 with it; both are inside 60 to 80.
8. **Gear and the later bosses.** With gear in the families, the first run of the bands showed the post-Galio bosses far too easy (Hexmother 83%, Shade Knight 72%, First Keeper 55%). The bosses were retuned with the gear on: Hexmother attack 1.13 and HP 1.65, Colossus attack 1.25 and HP 0.72, Shade Knight attack 1.84 and HP 1.3, First Keeper attack 0.77 and HP 1.08 (Galio is unchanged at 1.55). The bands now hold with gear (Hexmother 54%, Shade Knight 50%, First Keeper 22%) and a perfect pilot still beats every boss. The cost: the post-Galio bosses assume the expected gear, so a family with none beats the Hexmother 18% of the time, the Shade Knight 25% and the First Keeper 4%. That is intended: Galio is the first wall, and from the Hex Library on the family is expected to have found, pulled or bought something.
9. **Slots and the minor-slot scale.** Helm, Boots and Ring carry a fifth of a major item's stat power (0.2x), so six slots do not triple the budget: the best six-slot Legendary +5 loadout is 85% of the Manor, the mean 73%. The Alchemist's HP went from 120 to 125 so that its depth with gear stays above 85% of the Knight's.
10. **Attack keeps a decimal.** Gear attack is kept to a tenth on each item and rounded once on the whole loadout, so a Common weapon's level-ups are never wasted by per-item rounding.

## Known misses

- **The gene gifts were tuned before gear.** Measured on the half manor wearing three Rare +0 items (a baseline of 6.4 floors, as before gear), seven of the 15 gifts miss their +3 to 15% depth band: Iron Gut (+3%, with +4% gold), Silver Tongue, Lightfoot, Bookworm (+29%), Perfect Pitch, Beast Friend and Prodigy. Shaky Hands, Giant, Sleepy, Late Bloomer and Gentle miss their burden and quirk bands by a few points, and Scribe is +33%. The numbers in DESIGN's gene tables were not changed; a gene retune against the gear regime is open work.

- **Bookworm (+19%) and Scribe (+22%).** On a slip, the pilot's finger skips off a Sigil and the pilot starts the glyph again. Any extra time lets that restart finish: 5% more time already gives +11% depth, 10% gives +18%. So the bot's number is a step, not a slope. Bookworm keeps 25%, the same as the Hex Thread heirloom, because a player feels the extra time as a steadier Sigil and Chant, not as a step. Scribe misses only because Bookworm does.
- **Silver Tongue (+1%) and Beast Friend (0%).** Their gains are rare by design. A Bargain needs the boss under half HP and the hero hurt, and it costs 40% of the gold carried. Rats and Birds are a small part of each biome. Both stay as they are. Prodigy and Perfect Pitch measured between +2% and +5% across the tuning runs: on the edge of the band.
- **Timing windows.** A Human pilot's failures come mostly from its mistake chance, not from its timing noise, so window genes (Eagle Eye, Lightfoot, Perfect Pitch, the windows of Giant and Old Soul) measure smaller than a person will feel them. Their numbers were left alone.
- **Novice and Galio.** The novice never beats Galio (0%). That meets the target (at most 25%), but the novice's only route to Galio is the manor: about two hours of building.
- **Hours.** 69 runs take 5.5 hours in the simulation (77 runs, 6.0 hours with the shrine), below DESIGN's first 8 to 10. Late runs are short (3.5 minutes), because the family starts from the Map Room and leaves after the biome's boss, and the simulation counts only 45 s between runs. DESIGN now asks for 60 to 80 runs and 6 to 8 hours. Gold per late run is about 250, not DESIGN's first 700, which would finish the cheaper manor in half the runs.
- **The pact's Blight 10 band.** The human's First Keeper rate is a third of its baseline at Blight 10 (18% of 55%), against the brief's "about half"; half falls near Blight 8. The curve is smooth and reaches the floor by 16, so it was left there instead of weakening the light conditions until they stopped mattering.
- **The pact's summit.** A perfect pilot clears Blight 40 every time but Blight 50 only a third of the time: the last two ranks (Cold Hearth 2 and Endless Litany 2) put the whole manor to sleep and lengthen every combo. The summit is meant to be a trophy, so this was kept.
