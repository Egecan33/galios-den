# Boards and cloud save

One Cloudflare Worker with a D1 database, on the free plan. The game calls it at `https://gabalios-den.aktanegecan.workers.dev`. What is sent and what is checked: [`docs/LEADERBOARDS.md`](../../docs/LEADERBOARDS.md).

| File | What is in it |
| --- | --- |
| `src/worker.js` | The five calls: `submit_score`, `board_top`, `save_put`, `save_get`, `save_drop`, and the nightly clean-up |
| `src/rules.js` | What may stand on a board: ids, periods, house names, score bounds |
| `migrations/` | The two tables |
| `e2e.mjs` | The end-to-end check |

```bash
npx wrangler d1 migrations apply gabalios-den --local   # once, for a local copy
npx wrangler dev --local                                # http://127.0.0.1:8787
node e2e.mjs http://127.0.0.1:8787                      # every check
node e2e.mjs https://gabalios-den.aktanegecan.workers.dev   # only the checks that leave no trace
```

To publish a change:

```bash
npx wrangler d1 migrations apply gabalios-den --remote
npx wrangler deploy
```
