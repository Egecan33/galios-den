# Player counter

Daily totals for the browser version: page opens, players, minutes. No ids. The database already exists in Cloudflare D1 (`gabalios-den-players`) with `schema.sql` applied.

| Piece | File |
| --- | --- |
| Server | `backend/players/worker.js` (`POST /count`) |
| Page script | `docs/count.js`, loaded by one line at the end of the WebGL template |
| Privacy text | `docs/privacy.html` |

## Going live

1. `cd backend/players && npx wrangler deploy`
2. Put the printed address in `SERVER` in `docs/count.js` (replace `WORKERS_SUBDOMAIN`).
3. Publish `docs/count.js`, `docs/privacy.html` and a `docs/play/index.html` that has the `count.js` line. The next WebGL build writes that line by itself.

## What the numbers mean

- `player`: a browser with at least 60 seconds of play that day, counted once a day. Rows with `age = 0` are first days of play, so their sum is the number of players so far. One person on a phone and a computer is two; clearing the browser's data starts over.
- `minutes`: play time. It stops when the tab is hidden or nothing is pressed for two minutes. Whole minutes only, so it runs slightly low.
- `new`: browsers that opened the page for the first time. `open`: every page load. `ready`: the game finished loading. `fail`: the loading screen showed an error.
- `runs` (a table of its own): how descents end. One row per day, mode, class, floor and ending (`fell`, `escaped`, `left`), without source, device or country.
- `src`: for `open`, where that visit came from; for the rest, the first source that brought the browser. Links can name it: `play/?from=linkedin`.
- Browsers opened once with `?count=off` and automated browsers are left out. Android and Mac builds are not counted.
