// Checks a running server: node e2e.mjs http://127.0.0.1:8787   (start one with: wrangler dev --local)
import assert from 'node:assert/strict';
import { hash, houseBlocked, houseKey, liveDay, maxScore } from './src/rules.js';
const root = process.argv[2] ?? 'http://127.0.0.1:8787', live = !root.includes('127.0.0.1');
const post = async (name, body, origin) => {
  const r = await fetch(`${root}/rpc/${name}`, { method: 'POST', body: typeof body === 'string' ? body : JSON.stringify(body), headers: origin ? { Origin: origin } : {} });
  return { status: r.status, cors: r.headers.get('access-control-allow-origin'), json: await r.json() };
};
const call = async (name, body) => (await post(name, body)).json;
let n = 0;
const test = async (name, run) => { await run(); n++; console.log('ok', name); };
const day = liveDay(), period = 0;
const run = (device, more = {}) => ({ p_device: device, p_board: 'class_all', p_class: 'Bard', p_period: period, p_house: 'House Testing', p_score: 1200, p_floor: 6, p_blight: 0, p_escaped: true, ...more });
const key = () => Array.from(crypto.getRandomValues(new Uint8Array(16)), (b) => '0123456789ABCDEFGHJKMNPQRSTVWXYZ'[b & 31]).join('');

await test('names, keys and bounds', async () => {
  assert.ok(houseBlocked('House Orospu')); assert.ok(houseBlocked('House Sık')); assert.ok(!houseBlocked('House Görgülü')); assert.ok(!houseBlocked('House Akın'));
  assert.equal(houseKey('abcd-efgh jkmn-pqrO'), 'ABCDEFGHJKMNPQR0'); assert.equal(houseKey('abcd'), null);
  assert.ok(maxScore('week', 18, 3) > maxScore('season', 18, 3));
  assert.equal((await hash('a')).length, 64);
});
await test('only the game\'s pages may call it', async () => {
  assert.equal((await post('board_top', { p_board: 'daily', p_period: day }, 'https://egecan33.github.io')).cors, 'https://egecan33.github.io');
  assert.equal((await post('board_top', { p_board: 'daily', p_period: day }, 'https://example.com')).status, 403);
  assert.equal((await post('board_top', 'not json')).status, 400);
  assert.equal((await post('nothing', {})).status, 404);
  assert.equal((await fetch(`${root}/rpc/board_top`)).status, 405);
});
if (!live) {
  const a = crypto.randomUUID(), b = crypto.randomUUID(), c = crypto.randomUUID();
  await test('two players see each other, best first', async () => {
    const one = await call('submit_score', run(a)); assert.equal(one.accepted, true); assert.equal(one.new_best, true);
    const two = await call('submit_score', run(b, { p_score: 2400, p_house: 'House Rival' })); assert.equal(two.rank < (await call('submit_score', run(a))).rank, true);
    const top = await call('board_top', { p_board: 'class_all', p_class: 'Bard', p_period: 0, p_limit: 50, p_device: a });
    const me = top.find((r) => r.is_mine), rival = top.find((r) => r.house === 'House Rival');
    assert.ok(me && rival && rival.rank < me.rank); assert.equal(typeof me.escaped, 'boolean'); assert.equal(me.server_day, day); assert.ok(!JSON.stringify(top).includes(a));
  });
  await test('a worse run keeps the best, a better one replaces it', async () => {
    const worse = await call('submit_score', run(a, { p_score: 10 })); assert.equal(worse.accepted, true); assert.equal(worse.new_best, false);
    assert.equal((await call('submit_score', run(a, { p_score: 1300 }))).new_best, true);
  });
  await test('the caller\'s own row comes below a short board', async () => {
    const top = await call('board_top', { p_board: 'class_all', p_class: 'Bard', p_period: 0, p_limit: 1, p_device: a }); assert.equal(top.length, 2); assert.equal(top[1].is_mine, true);
  });
  await test('what cannot happen in the game is refused', async () => {
    const why = async (more, d = c) => (await call('submit_score', run(d, more))).reason;
    assert.equal(await why({}, 'nobody'), 'device'); assert.equal(await why({ p_board: 'gold' }), 'board'); assert.equal(await why({ p_class: '' }), 'board');
    assert.equal(await why({ p_period: 3 }), 'period'); assert.equal(await why({ p_house: '<b>x</b>' }), 'house'); assert.equal(await why({ p_house: 'House Fuck' }), 'renamed');
    assert.equal(await why({ p_score: 1e12 }), 'bounds'); assert.equal(await why({ p_floor: 0 }), 'bounds'); assert.equal(await why({ p_escaped: 1 }), 'bounds');
    assert.equal(await why({ p_board: 'daily', p_class: null, p_period: day, p_escaped: false }), 'bounds');
    assert.equal(await why({ p_board: 'daily', p_class: null, p_period: day - 2 }), 'period');
    assert.equal((await call('submit_score', run(c, { p_board: 'daily', p_class: null, p_period: day - 1 }))).accepted, true);
  });
  await test('one device cannot flood a board', async () => {
    const d = crypto.randomUUID(), said = []; for (let i = 0; i < 30; i++) said.push((await call('submit_score', run(d))).reason);
    assert.ok(said.includes('rate'));
  });
}
await test('a house goes up, comes down on another device, and a conflict is told', async () => {
  const k = key(), code = 'GABALIO1-house-10-abc-' + 'A'.repeat(live ? 100 : 200000), other = 'GABALIO1-house-10-abc-other';
  assert.equal((await call('save_get', { key: k })).reason, 'none');
  assert.deepEqual([(await call('save_put', { key: k, code, rev: 0 })).rev, (await call('save_put', { key: k, code: other, rev: 1 })).rev], [1, 2]);
  const got = await call('save_get', { key: k.toLowerCase().replace(/(.{4})(?=.)/g, '$1-'), rev: 0 }); assert.equal(got.code, other); assert.equal(got.rev, 2);
  assert.equal((await call('save_get', { key: k, rev: 2 })).code, '');
  const late = await call('save_put', { key: k, code, rev: 1 }); assert.equal(late.ok, false); assert.equal(late.reason, 'newer'); assert.equal(late.code, other);
  assert.equal((await call('save_put', { key: k, code: other, rev: 1 })).ok, true);
  assert.equal((await call('save_put', { key: k, code, rev: 1, force: true })).rev, 3);
  assert.equal((await call('save_put', { key: k, code: 'x', rev: 3 })).reason, 'code'); assert.equal((await call('save_put', { key: 'short', code, rev: 3 })).reason, 'key');
  assert.equal((await call('save_drop', { key: k })).ok, true); assert.equal((await call('save_get', { key: k })).reason, 'none');
});
console.log(n, 'checks passed on', root);
