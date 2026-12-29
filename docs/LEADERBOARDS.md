# Online boards and cloud save

Gabalio's Den has five kinds of board. Each one is online: a player's best runs stand next to other players' houses, with rival houses (simulated from the date) filling a board until enough players arrive. Every board also works on its own on the device, so the game never waits on the network and plays the same offline. The cloud save keeps the family itself, so that it can be played on from another device.

Both are one small server: a Cloudflare Worker with a D1 database, on the free plan ([`backend/cloudflare`](../backend/cloudflare/README.md)). It answers five calls: `submit_score`, `board_top`, `save_put`, `save_get` and `save_drop`, each a `POST /rpc/NAME` with JSON in and out.

## The boards

| Board | Server name | Period | Family | Who is on it | Score |
| --- | --- | --- | --- | --- | --- |
| Daily Den | `daily` | one UTC day | **Fair** | the Daily Den run of the day | gold banked (`ModeCatalog.Score`) |
| Class, today | `class_day` + class | one UTC day | Open | Bloodline runs with an heir of that class | open score |
| Class, all time | `class_all` + class | none (0) | Open | Bloodline runs with an heir of that class | open score |
| This week | `week` | Monday 00:00 UTC to Sunday 24:00 | Open | every Bloodline run | open score, ×1.15 for the week's featured class |
| This season | `season` | 28 days | Open | every Bloodline run | open score |

- Periods count UTC days from Monday 5 January 2026 (`LiveCalendar.Epoch`): the day, `floor(day / 7)` for the week, `floor(day / 28)` for the season, 0 for all time. Classes are the C# enum names (`Knight`, `Duelist`, `Brute`, `Alchemist`, `Bard`).
- **Fair** boards give everyone the same heir, den and rule of the day, with no manor, gear, heirlooms or House Rank perks. **Open** boards take real Bloodline runs with everything the family has built.
- The **open score** is `(50 × floors cleared + 50 × deepest floor cleared + 300 × distinct bosses beaten + banked gold / 2) × (1 + 0.1 × Blight)` (`LiveScore.Open`).
- A board keeps each player's **best** row. Ties go to the escaped run, then the deeper one, then the earlier one.

## What is sent, and what is kept

A submit sends exactly: a random device id, the board, the class (class boards only), the period, the house name, the score, the floor the run ended on, its Blight and whether it escaped. Nothing else: no title, no save, no player id, nothing about the device.

- **Device id.** A random version 4 GUID (`Guid.NewGuid()`, lower case), made the first time the game submits (`HouseLive.EnsureDeviceId`) and saved with the family (`LiveRecord.deviceId`). A family that never goes online never gets one. The server keeps only its SHA-256 hash (`device_hash`), never the id, and never shows the hash.
- **House name.** "House " and the family's name, which the player may have typed (2 to 16 drawn letters with single spaces, hyphens or apostrophes; `HouseName.Clean`). It is shown to other players.
- **Stored per row** (`entries`): device hash, board, class, period, house, score, floor, Blight, escaped, time of the best. No IP address, no account, nothing personal. The rate limits count in Cloudflare's memory for a minute and are not stored.
- **Kept for**: day boards about a week after their day, week and season boards two periods after theirs (a nightly job deletes them); all-time class boards for good.

## Security model

- The database has no public door. The Worker is the only thing that reads or writes it, and it only answers the five calls.
- Web pages other than the game's own are refused by their `Origin`. The phone and Mac games send none and are let in; the checks below are the same for everyone.
- Nothing secret is in the game or the repository: the address of the server is public, and there is no key.
- Rate limits: 120 calls a minute from one address, 20 cloud saves a minute from one address, 20 submits a minute from one device.

## `submit_score`

```
{p_device, p_board, p_class, p_period, p_house, p_score, p_floor, p_blight, p_escaped}
→ {accepted, reason, new_best, rank, total, server_day}
```

Checks, in this order. A refusal answers `accepted: false` with its reason (HTTP 200), and the client never queues it again, except `rate`.

1. **Device** (`device`): a lower-case v4 GUID.
2. **Rate** (`rate`): at most 20 submits a minute per device. One run submits at most four rows (class today, class all time, week, season) or one (Daily Den), so a player never meets the limit.
3. **Board** (`board`): one of the five names; a class (one of the five) exactly on the class boards.
4. **Period** (`period`): the server's UTC day decides, never the device's clock. Accepted: the period of today, or of yesterday (a run that ended after midnight, or a submit that waited in the retry queue). `class_all` takes 0 only.
5. **House** (`house`): `House ` and 2 to 16 letters from A to Z or the accented letters every game font draws (`NameLetters.Drawn`), with single spaces, hyphens or apostrophes between letters. A name with a blocked word (English, Turkish, Spanish, German, French, Italian and Polish slurs and obscenities; as a whole word, or for words of four letters or more anywhere in the name with the gaps removed) is **accepted but shown as "House Nameless"** (`reason: "renamed"`), so a player is never silently left off a board.
6. **Bounds** (`bounds`): floor 1 to 99, Blight 0 to 50, score at least 0 and at most what the rules can give on that floor (below). The Daily Den has no Blight and scores 0 after a death.
7. **Keep the best**: one row per (device hash, board, class, period). A better run (score, then escaped, then floor) replaces the row; the house name always follows the latest submit, so a renamed house shows its new name.

The answer carries the row's rank on the board and the board's size.

### Score bounds, and where they come from

The den is endless (floors 13 and on are all the Deep, `BiomeCatalog.DeepFirstFloor`), so the bounds grow with the floor the run ended on. They are generous on purpose: they stop a fabricated score, never a real run. Facts from the Core rules:

- **Floors.** No floor cap exists in the rules. The server takes up to 99, far past anything a run reaches.
- **Bosses.** A boss stands every third floor: Gabalio 3, Hexmother 6, Colossus 9, Shade Knight 12, First Keeper 15 (`Bosses.FinalBossFloor`), and Ultimate Gabalio once a run from floor 18 if the First Keeper fell. So `bosses(F) = min(5, floor(F / 3)) + (F ≥ 18 ? 1 : 0)`, at most 6.
- **Blight.** 20 pact conditions with 39 ranks: 28 worth 1 point and 11 worth 2, so `PactCatalog.MaxBlight = 50`, a ×6 multiplier at most.
- **Gold.** Runs start with none. Five fights a floor (`Balance`), the richest kill an elite rat (30·F gold, ×3 elite) or a boss (150·F), so about 900·F gold a floor before bonuses. Bonuses: kill-gold scales from genes (+15%), gear perks (+6% each), up to ×2 from a den event's floor scale, ×2 from a won Gambler's toss; run gold +10% from the Lantern, up to +25% from gear and +35% from the pact; the Daily Den's mutator up to ×2. Generously together: **3500 · F a floor**. On top, the Whispering Idol event multiplies kill gold by 1.3 for the rest of the run and can be met again after the event deck reshuffles, at most about once every nine floors: allow `floor(F / 9) + 1` idols.
- So **max gold** after floor F is `3500 · 1.3^(floor(F/9)+1) · F(F+1)/2`.
- **Daily Den**: score ≤ max gold (`maxScore('daily', F, 0)` in `rules.js`).
- **Open boards**: score ≤ `(100 · F + 300 · bosses(F) + max gold / 2) × (1 + 0.1 · Blight)`, ×1.15 on the week board, plus 1 for rounding.

`OnlineRules.MaxGold` and `OnlineRules.MaxScore` in Core are the same formulas, and a Core test checks both against hand-worked numbers and checks that every real open score fits.

## `board_top`

```
{p_board, p_class, p_period, p_limit, p_device}
→ [{rank, house, score, floor, blight, escaped, is_mine, total, server_day}, ...]
```

The best `p_limit` rows (1 to 50), ranked. If the caller's own row (found by hashing `p_device`) is below them, it is added at the end with its real rank. Nothing else about other players is returned: no device id or hash, no class on the boards of every class, no time.

## The cloud save

- **House key.** Sixteen letters and digits (80 random bits), made on the device. Whoever has the key has the house, so the game shows it to the player only when asked. The server keeps only its SHA-256 hash.
- **What is kept** (`saves`): the family's backup code (the same text as Settings > Save backup), a revision number and the time. At most 400,000 characters. A house nobody has saved for two years is deleted.
- **`save_put`** `{key, code, rev, force}` writes the house only if the server still holds the revision this device last saw. If another device has saved since, nothing is written and the newer house comes back (`reason: "newer"`), so the player can choose. `force` writes the chosen one.
- **`save_get`** `{key, rev}` answers the newest house, or only its revision when the device already has it.
- **`save_drop`** `{key}` deletes it.

## In the client

| Piece | Where | What it does |
| --- | --- | --- |
| `OnlineRules` | Core | The server's checks, mirrored: device id, board, period, house, bounds. A submit the server would refuse is never sent or queued. |
| `ScorePayload` | Core | The submit's JSON, and `board_top`'s. |
| `OnlineJson` | Core | A small JSON reader and writer for the two answers. |
| `IBoardTransport`, `TransportResult` | Core | One JSON POST answered once, later. |
| `OnlineLeaderboards : ILeaderboards` | Core | The two board calls over a transport. A network failure, a timeout, a 5xx, a 429 or a rate refusal answers "offline" (the entry is queued); any other refusal answers with its reason (not queued). |
| `OnlineMerge` | Core | Builds a page from the online rows and the family's own best: **the player's own line is always shown**, from the server or, when the server does not have it yet (offline when it ran, still queued), from the device, placed where it would rank. |
| `FallbackLeaderboards` | Core | Each call goes to the online boards and falls back to the device's own after 4 seconds or on failure. Submits are kept locally first; ones that fail wait in the family's **outbox** (`HouseLive.Outbox`, at most 20, saved with the family) and are sent again by `Flush()` (after a run, and when a board opens). Online pages are **cached** for the session (`Cache`). A thin online board (fewer than 8 houses) is filled with rival houses, marked as rivals and never sent. |
| `BoardTransport` | Game | `UnityWebRequest` POST in a coroutine (no threads, nothing blocks; works in WebGL), 6-second timeout. The JSON travels as plain text, so a browser asks for no extra permission first. |
| `OnlineConfig` | Game | The server's address, and who may use it: only a player's own game. The editor, test runs, developer houses, the autopilot and throwaway houses never do, and a page served from this machine only with `?boards=live`. `?boards=http://127.0.0.1:8787` points a session at a local copy. |
| `LiveBoards` | Game | One `FallbackLeaderboards` per family, with the online boards behind it only while `Progression.OnlineBoards` is on. |
| `HouseKey` | Core | Makes and reads the house key: sixteen letters from the system's cryptographic source, without the letters that read as others. |
| `CloudSave`, `ICloudHouse` | Core | When a house goes up, comes down or waits: one call at a time, a minute between uploads, longer waits after failures, and no overwriting of a house played elsewhere. |
| `HouseMatch` | Core | Whether two saves are the same house, apart from settings, the day and pages read. Only when they differ is the player asked. |
| `CloudHouse`, `CloudWatch` | Game | The family in play and its notes for the rules above, which take their steps only in a quiet Hall: never in a descent, a scene or a lesson. |
| `HouseQuestion` | Game | "Which house stays?": two houses side by side. Nothing happens before an answer, and the house that leaves is kept as the one before. |

### On the board screen (Today > Boards)

- The board **opens at once**: the last online page of that board this session if there is one, else the device's own board once its rival houses are warm (one a frame). When the online boards are on, it then asks the server, and replaces the rows when the answer comes.
- If no answer comes within 4 seconds, or it fails, the board shows the device's own rows and **one plain line**: "Online board unavailable; showing this device only." Nothing else.
- The **first time** the board goes online it says, under the rows: "Your house name and score are shared on the online board." It does not come back once the sheet is closed (`Progression.OnlineNoticeSeen`, saved).
- The footer says the house's place and "online" when the rows came from the server.

### The player's control

- **Settings > Online**, on by default (`SettingsRecord.onlineOff`, saved as "off" so older saves read as on). Off, nothing is sent or fetched, nothing is queued, and the board says "Online boards are off in Settings; showing this device only."
- The Boards lesson ("Fair and Open Boards") and its Codex page (House > Fair and Open Boards, with its moving picture) say what is shared and where to turn it off.
- `docs/privacy.html` says what is sent, where, for how long, and how to turn it off.

### Android

`MobileBuild` now sets `PlayerSettings.Android.forceInternetPermission = true`: the online boards need the network, so the permission is declared rather than left to Unity to infer. The store answers in `docs/MOBILE.md` were updated to match.

## Rival houses

- Rival fields are simulated from the board key with the game's own run simulator: 8 rivals a class-day, week or season board, and 9 a Daily Den.
- The class all-time board has 6 champions, each with a best season run that only grows as seasons pass.
- The UI warms a field one rival a frame, so opening a board never stalls the game.
- Online, rivals only fill thin boards (fewer than 8 houses). They are marked as rivals and never submitted.

## Testing

- **Core** (`Tests/EditMode/Live/OnlineBoardTests.cs`, run by the Docker dotnet project): device ids, the switch and the id in the save, the exact payload, periods, house names (including every name `HouseName.Clean` makes), score bounds, refusals, JSON reading and junk, the retry queue (failed, 5xx, 4xx, rate), the timeout, the merge of the player's line, the cache and rival padding.
- **PlayMode** (`Tests/PlayMode/OnlineBoardScreenTests.cs`): the board screen with a fake transport (online rows with the notice once; no network; a slow network that answers, then one that times out; switched off in Settings), and the board and the Settings switch at 390×844 and 1080×1920.
- **Cloud save** (`CloudSaveTests.cs` in Core, `CloudSaveScreenTests.cs` in PlayMode): the key, uploads and their pauses, a server that is away, a house played on two devices, both answers of the question, Online switched off, and the Save backup sheet in every language. `LocalServerTests.cs` plays the same against a server on this machine and is skipped when none runs.
- **End to end** (`backend/cloudflare/e2e.mjs`): the real server, local or live: two players who see each other, a lower and a higher score, the caller's own row, every refusal, a blocked word, the rate limit, and a house that goes up, comes down on another device and meets a newer one. Against the live address it runs only the checks that leave no trace.

## Publishing a change of the server

See [`backend/cloudflare/README.md`](../backend/cloudflare/README.md). The free plan allows 100,000 requests a day; past that the server answers nothing until midnight UTC, and the game shows the device's own boards with the "unavailable" line.
