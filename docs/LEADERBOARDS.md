# Leaderboards

Gabalio's Den has five kinds of board. Today they are all local: the family's best runs stand against rival houses simulated from the date. This document is the plan for the online version (a Supabase project, approved but not created yet). It gives the tables, the policies, the submit check and the client so the online boards can be built from it without guessing. Nothing in the game contacts a server yet.

## The boards

| Board | Key | Period | Family | Who is on it | Score |
| --- | --- | --- | --- | --- | --- |
| Daily Den | `daily:<day>` | one UTC day | **Fair** | the Daily Den run of the day | gold banked (`ModeCatalog.Score`) |
| Class, today | `class:<Class>:day:<day>` | one UTC day | Open | Bloodline runs with an heir of that class | open score |
| Class, all time | `class:<Class>:all` | none (0) | Open | Bloodline runs with an heir of that class | open score |
| This week | `week:<week>` | Monday 00:00 UTC to Sunday 24:00 | Open | every Bloodline run | open score, ×1.15 for the week's featured class |
| This season | `season:<season>` | 28 days | Open | every Bloodline run | open score |

- `<day>` counts UTC days from Monday 5 January 2026 (`LiveCalendar.Epoch`). `<week>` is `floor(day / 7)`, `<season>` is `floor(day / 28)`. `<Class>` is the C# enum name (`Knight`, `Duelist`, `Brute`, `Alchemist`, `Bard`).
- **Fair** boards give everyone the same heir, den and rule of the day, with no manor, gear, heirlooms or House Rank perks. **Open** boards take real Bloodline runs with everything the family has built. The UI says which one a board is.
- The **open score** is `(50 × floors cleared + 50 × deepest floor cleared + 300 × distinct bosses beaten + banked gold / 2) × (1 + 0.1 × Blight)` (`LiveScore.Open`). Blight is the run's sworn pact (`LiveScore.BlightOf` reads `RunSummary.Blight`; 0 with no pact).
- A board keeps each player's **best** entry. Ties are broken by escaping, then by depth, then real players before rivals (`BoardRanking`).

## In the client

```csharp
public interface ILeaderboards
{
    void Submit(LeaderboardEntry entry, Action<SubmitResult> done);
    void Top(BoardId board, int count, Action<BoardPage> done);
    void Around(BoardId board, string playerId, int radius, Action<BoardPage> done);
}
```

- Every call is asynchronous and answers through its callback once. The callback may come on a later frame.
- `LocalLeaderboards` answers at once, from the family's save and the simulated rival fields.
- `FallbackLeaderboards(remote, local, family, timeout = 4)` is what the game uses (`LiveBoards.For(family)`).
  - Each call goes to `remote`.
  - If no answer comes within 4 seconds (the director calls `Tick` every frame), or the answer is an error, the local answer is used and marked `Offline`.
  - An online board with fewer than 8 entries is padded with local rivals (`IsRival`; these are never sent anywhere).
  - Submissions are always kept locally first. Ones that fail or time out go to the family's **outbox** (`HouseLive.Outbox`, saved with the family) and are sent again by `Flush()`.
- To go online, set `LiveBoards.Remote = new SupabaseLeaderboards(url, anonKey)` once at start, before the Hall opens. Nothing else in the game changes.

### Entry fields

| Field | Meaning |
| --- | --- |
| `PlayerId` | The anonymous player id: 16 hex characters made on the first load and saved with the family (`LiveRecord.playerId`). Rivals use `rival:...`. |
| `House` | `"House " + family name`. A new family's name is suggested from the language's name list, and the player may type their own (2 to 16 letters, with single spaces, hyphens and apostrophes; `HouseName.Clean`). |
| `Title` | The worn title ("the Bold"), or empty. Titles come from a fixed list. |
| `Class` | The heir's class, or null on the Daily Den. |
| `Score`, `Floor`, `Blight`, `Escaped` | As above. `Floor` is the floor the run ended on. |
| `Board` / `BoardKey`, `Period` | Which board and which day, week or season. |

Titles are chosen from a fixed list. House names can be typed by the player, so the boards do show free text, limited by the client to 2 to 16 letters (`HouseName.Clean` refuses digits, symbols and rich-text brackets). Online, the server must check a name again before it shows it: a name filter is not written yet, and the `house` column below only checks its length.

## Tables (Postgres, Supabase)

```sql
create table players (
  player_id   text primary key check (player_id ~ '^[0-9a-f]{16}$'),
  auth_uid    uuid not null unique,            -- Supabase anonymous sign-in
  house       text not null check (char_length(house) between 2 and 40),
  title       text not null default '' check (char_length(title) <= 30),
  created_at  timestamptz not null default now(),
  banned      boolean not null default false
);

create table board_entries (
  board_key    text not null,                  -- 'class:Knight:day:340'
  kind         text not null check (kind in ('daily','class_day','class_all','week','season')),
  period       int  not null,                  -- day, week or season index; 0 for all time
  hero_class   text,                           -- null on the Daily Den
  player_id    text not null references players(player_id) on delete cascade,
  house        text not null,
  title        text not null default '',
  score        int  not null check (score >= 0),
  floor        int  not null check (floor between 0 and 99),
  blight       int  not null default 0 check (blight between 0 and 10),
  escaped      boolean not null,
  app_version  text not null,
  submitted_at timestamptz not null default now(),
  primary key (board_key, player_id)
);

create index board_entries_rank on board_entries (board_key, score desc, escaped desc, floor desc);

create table submissions (                     -- every attempt, for rate limits and review
  id           bigserial primary key,
  player_id    text not null,
  board_key    text not null,
  score        int  not null,
  accepted     boolean not null,
  reason       text,
  at           timestamptz not null default now()
);
```

- The **server's day** is `floor(extract(epoch from now() - timestamptz '2026-01-05 00:00+00') / 86400)`. The week and the season follow from it. A device's own clock is never trusted for a period.

```sql
create function live_day() returns int language sql stable as
$$ select floor(extract(epoch from now() - timestamptz '2026-01-05 00:00+00') / 86400)::int $$;
```

## Policies (row-level security)

```sql
alter table players       enable row level security;
alter table board_entries enable row level security;
alter table submissions   enable row level security;

-- Anyone may read the boards; nobody writes them directly.
create policy read_boards  on board_entries for select using (true);
create policy read_players on players       for select using (not banned);
-- No insert/update/delete policies: writes go only through the functions below,
-- which are SECURITY DEFINER and check the caller.
revoke insert, update, delete on board_entries, players, submissions from anon, authenticated;
```

## Functions

`claim_player(player_id, house, title)` binds the save's anonymous id to the caller's anonymous Supabase user the first time, and refreshes the house name and title later. It fails if the id is already bound to another `auth.uid()`.

`submit_entry(entry jsonb)` is the only way onto a board. It returns `{accepted, new_best, rank_before, rank_after, overtaken[], server_day, reason}`. It runs these checks, in this order, and logs every attempt in `submissions`.

1. **Who.** `players.auth_uid = auth.uid()` for `entry.player_id`, and the player is not banned.
2. **Rate.** At most 40 submissions an hour and 300 a day per player.
3. **Which board.** `board_key` parses to `(kind, period, class)` (the same grammar as `BoardId.TryParse`). `hero_class` matches the key, and is null on `daily`.
4. **When (server time).** For `daily` and `class_day`, `period` is `live_day()`, or `live_day() - 1` within 10 minutes after midnight UTC (a run that ended at 23:58). For `week` it is `live_day() / 7` with the same grace, for `season` it is `live_day() / 28`, and for `class_all` it is 0. Anything else is rejected with `reason = 'period'` and the server day, so the client can see that its clock is wrong.
5. **Plausible.** `floor ≤ 60`, `blight ≤ 10`, and the score is at most what the floor allows:
   - open boards: `score ≤ (50·floor + 50·floor + 300·4 + 450·floor) × (1 + 0.1·blight)`. That is floors, depth, all four bosses, and banked gold at no more than 900 a floor.
   - `daily`: `score ≤ 900 · floor`.
   - the `week` key allows the 1.15 theme bonus on top.

   A score over the bound is rejected (`reason = 'bound'`) and flagged for review, not silently clipped.
6. **Keep the best.** `insert ... on conflict (board_key, player_id) do update set ... where excluded.score > board_entries.score`. `new_best` says whether it moved, and the ranks come from `board_entries_rank`.

`board_top(board_key, n)` and `board_around(board_key, player_id, radius)` are plain `select`s (stable SQL functions) ordered like `BoardRanking`. Each row carries its 1-based rank, and each result carries the board's total.

These checks keep out the obvious faking (a wrong period, an impossible score, flooding). They do not make a client-side game cheat-proof. The Daily Den, the fair board, is the one worth protecting more later. Its seed is public, so the server could re-simulate a submitted run's floor and gold from a short replay log; that is noted here, not planned.

## Day boundaries

- Days, weeks and seasons turn at **00:00 UTC**, both in the game (`LiveCalendar`, `ClockGuard`) and on the server (`live_day()`).
- Offline, the game uses the device's UTC clock behind a guard: the day never moves back, so setting the clock back gives no second gift or second set of deeds. A clock more than 30 days behind is believed (it was a real reset).
- Online, the server's day decides which period an entry belongs to (check 4). A future client can take `server_day` from any answer and show the server's day rather than the device's.
- The Daily Den's seed is built from the date the run started. A run that crosses midnight still belongs to the day it started on, which is why check 4 allows the 10-minute grace.

## The anonymous id and the family

- The id is made from the family's own random stream the first time a save loads (`LiveMapper.NewPlayerId`), and it is saved in `LiveRecord.playerId`. Old saves get one on load.
- One family is one player. A second device with a copy of the save would share the id; `claim_player` lets the first binding win, so the copy reads the boards but cannot submit.
- No e-mail, personal name or device identifier is ever sent. The house name is sent, and the player may have typed it (see above), so it should be treated as public text.

## The client (to write when the project exists)

`SupabaseLeaderboards : ILeaderboards`, using `UnityWebRequest` (it works in WebGL), with the URL and the public anon key from a `ScriptableObject` that is not committed:

| Call | Request |
| --- | --- |
| first use | `POST /auth/v1/signup` with `{}` (anonymous), keep the session; `POST /rest/v1/rpc/claim_player` |
| `Submit` | `POST /rest/v1/rpc/submit_entry` with the entry as JSON; map the answer to `SubmitResult` (`Offline = false`) |
| `Top` | `POST /rest/v1/rpc/board_top` → `BoardPage(board, entries, firstRank, playerRank, total, offline: false)` |
| `Around` | `POST /rest/v1/rpc/board_around` → `BoardPage` |

- On a network error, or a 5xx, call back with `null` (or a page with `Offline = true`). `FallbackLeaderboards` then serves the local board and puts the entry in the outbox.
- A 4xx with `reason` (period, bound, rate) is a real rejection: call back with `SubmitResult(accepted: false, ..., error: reason)`. It is not queued again.
- After a run, `GameDirector.SubmitBoards` sends each new best and flushes the outbox. Call `Flush()` once more when the Hall opens.

## Rival houses

- Rival fields are simulated from the board key with the game's own run simulator: 8 rivals a class-day, week or season board, and 9 a Daily Den.
- The class all-time board has 6 champions, each with a best season run that only grows as seasons pass. They play the last 6 seasons on a new save, which takes about 180 ms per class the first time it is opened.
- The UI warms a field one rival a frame, so opening a board never stalls the game.
- Online, rivals only fill thin boards (fewer than 8 real entries). They are marked as rivals and never submitted.
