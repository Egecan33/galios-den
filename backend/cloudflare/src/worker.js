// Gabalio's Den: the online boards and the cloud save. One POST per call, JSON in and out.
// The body arrives as text/plain, so browsers need no extra permission request first.
import { DAY, boardOk, codeOk, hash, houseBlocked, houseKey, houseOk, isGuid, isInt, liveDay, periodOk, scoreOk } from './rules.js';

const LARGEST_BODY = 450000;

async function submitScore(db, env, b) {
  const server_day = liveDay();
  const no = (reason) => ({ accepted: false, reason, server_day });
  if (!isGuid(b.p_device)) return no('device');
  const device = await hash(b.p_device);
  if (env.SUBMITS && !(await env.SUBMITS.limit({ key: device })).success) return no('rate');
  const cls = b.p_class ?? '', board = b.p_board;
  if (!boardOk(board, cls)) return no('board');
  if (!periodOk(board, b.p_period, server_day)) return no('period');
  if (!houseOk(b.p_house)) return no('house');
  const run = { score: b.p_score, floor: b.p_floor, blight: b.p_blight, escaped: b.p_escaped };
  if (!scoreOk(board, run)) return no('bounds');
  const renamed = houseBlocked(b.p_house), house = renamed ? 'House Nameless' : b.p_house, now = Date.now();
  const better = '(excluded.score, excluded.escaped, excluded.floor) > (entries.score, entries.escaped, entries.floor)';
  const keep = ['score', 'floor', 'blight', 'escaped', 'updated_at'].map((c) => `${c} = CASE WHEN ${better} THEN excluded.${c} ELSE entries.${c} END`).join(', ');
  const here = 'board = ?1 AND hero_class = ?2 AND period = ?3';
  const [saved, place] = await db.batch([
    db.prepare(`INSERT INTO entries (board, hero_class, period, device, house, score, floor, blight, escaped, updated_at)
      VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?9, ?10)
      ON CONFLICT DO UPDATE SET house = excluded.house, ${keep} RETURNING updated_at`)
      .bind(board, cls, b.p_period, device, house, run.score, run.floor, run.blight, run.escaped ? 1 : 0, now),
    db.prepare(`WITH me AS (SELECT score, escaped, floor, -updated_at AS early FROM entries WHERE ${here} AND device = ?4)
      SELECT 1 + (SELECT count(*) FROM entries e, me WHERE e.board = ?1 AND e.hero_class = ?2 AND e.period = ?3
                  AND (e.score, e.escaped, e.floor, -e.updated_at) > (me.score, me.escaped, me.floor, me.early)) AS rank,
             (SELECT count(*) FROM entries WHERE ${here}) AS total`).bind(board, cls, b.p_period, device),
  ]);
  return { accepted: true, reason: renamed ? 'renamed' : null, new_best: saved.results[0].updated_at === now, rank: place.results[0].rank, total: place.results[0].total, server_day };
}

async function boardTop(db, env, b) {
  const cls = b.p_class ?? '';
  if (!boardOk(b.p_board, cls) || !isInt(b.p_period, 0, 1e6)) return [];
  const limit = Math.min(50, Math.max(1, Number.isSafeInteger(b.p_limit) ? b.p_limit : 10));
  const me = isGuid(b.p_device) ? await hash(b.p_device) : '';
  const { results } = await db.prepare(`SELECT * FROM (
      SELECT row_number() OVER (ORDER BY score DESC, escaped DESC, floor DESC, updated_at, device) AS rank,
             house, score, floor, blight, escaped, device = ?5 AS is_mine, count(*) OVER () AS total
      FROM entries WHERE board = ?1 AND hero_class = ?2 AND period = ?3)
    WHERE rank <= ?4 OR is_mine ORDER BY rank`).bind(b.p_board, cls, b.p_period, limit, me).all();
  const server_day = liveDay();
  return results.map((r) => ({ ...r, escaped: !!r.escaped, is_mine: !!r.is_mine, server_day }));
}

// A house goes up with the revision it was last in step with. When another device has saved since,
// nothing is written and the newer house comes back; the player then chooses ("force").
async function savePut(db, env, b) {
  const key = houseKey(b.key);
  if (!key) return { ok: false, reason: 'key' };
  if (!codeOk(b.code)) return { ok: false, reason: 'code' };
  const id = await hash(key), now = Date.now(), base = isInt(b.rev, 0, 1e9) ? b.rev : 0;
  const { results } = await db.prepare(`INSERT INTO saves (key_hash, code, rev, updated_at) VALUES (?1, ?2, ?3 + 1, ?4)
      ON CONFLICT DO UPDATE SET code = excluded.code, rev = saves.rev + 1, updated_at = excluded.updated_at
      WHERE saves.rev = ?3 OR ?5 RETURNING rev`).bind(id, b.code, base, now, b.force === true ? 1 : 0).all();
  if (results.length) return { ok: true, rev: results[0].rev, at: now };
  const other = await db.prepare('SELECT code, rev, updated_at FROM saves WHERE key_hash = ?').bind(id).first();
  // The same house sent twice (an answer that got lost on the way) is no conflict.
  if (other && other.code === b.code) return { ok: true, rev: other.rev, at: other.updated_at };
  return { ok: false, reason: 'newer', rev: other?.rev ?? 0, code: other?.code ?? '', at: other?.updated_at ?? 0 };
}

async function saveGet(db, env, b) {
  const key = houseKey(b.key);
  if (!key) return { ok: false, reason: 'key' };
  const row = await db.prepare('SELECT code, rev, updated_at FROM saves WHERE key_hash = ?').bind(await hash(key)).first();
  if (!row) return { ok: false, reason: 'none' };
  // In step already: the house itself need not travel.
  return { ok: true, rev: row.rev, at: row.updated_at, code: b.rev === row.rev ? '' : row.code };
}

async function saveDrop(db, env, b) {
  const key = houseKey(b.key);
  if (!key) return { ok: false, reason: 'key' };
  await db.prepare('DELETE FROM saves WHERE key_hash = ?').bind(await hash(key)).run();
  return { ok: true };
}

const CALLS = {
  submit_score: submitScore, board_top: boardTop,
  save_put: savePut, save_get: saveGet, save_drop: saveDrop,
};

function allowed(env, origin) {
  return (env.ORIGINS ?? '').split(',').some((o) => (o.endsWith(':*') ? origin.startsWith(o.slice(0, -1)) : o === origin));
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url), origin = request.headers.get('Origin');
    const headers = { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff', Vary: 'Origin' };
    if (origin && allowed(env, origin)) headers['Access-Control-Allow-Origin'] = origin;
    const answer = (body, status = 200) => new Response(JSON.stringify(body), { status, headers });
    if (request.method === 'OPTIONS') return new Response(null, { status: 204, headers: { ...headers, 'Access-Control-Allow-Methods': 'POST', 'Access-Control-Allow-Headers': 'Content-Type', 'Access-Control-Max-Age': '86400' } });
    const name = url.pathname.startsWith('/rpc/') ? url.pathname.slice(5) : '';
    if (!Object.hasOwn(CALLS, name)) return answer({ game: "Gabalio's Den" }, url.pathname === '/' ? 200 : 404);
    if (request.method !== 'POST') return answer({ reason: 'method' }, 405);
    if (origin && !allowed(env, origin)) return answer({ reason: 'origin' }, 403);
    const from = request.headers.get('CF-Connecting-IP') ?? 'local', gate = name.startsWith('save_') ? env.SAVES : env.CALLS;
    if (gate && !(await gate.limit({ key: from })).success) return answer({ reason: 'rate' }, 429);
    if (Number(request.headers.get('Content-Length') ?? 0) > LARGEST_BODY) return answer({ reason: 'size' }, 413);
    let body;
    try {
      const text = await request.text();
      if (text.length > LARGEST_BODY) return answer({ reason: 'size' }, 413);
      body = JSON.parse(text);
    } catch { body = null; }
    if (!body || typeof body !== 'object' || Array.isArray(body)) return answer({ reason: 'json' }, 400);
    try {
      return answer(await CALLS[name](env.DB, env, body));
    } catch (error) {
      console.error(name, error?.message);
      return answer({ reason: 'busy' }, 503);
    }
  },

  // Once a night: what no longer has a use is deleted.
  async scheduled(event, env) {
    const day = liveDay(), db = env.DB;
    await db.batch([
      db.prepare("DELETE FROM entries WHERE (board IN ('daily', 'class_day') AND period < ?1 - 7) OR (board = 'week' AND period < ?1 / 7 - 2) OR (board = 'season' AND period < ?1 / 28 - 2)").bind(day),
      db.prepare('DELETE FROM saves WHERE updated_at < ?').bind(Date.now() - 730 * DAY),
    ]);
  },
};
