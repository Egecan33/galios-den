// End-to-end check of the online boards against a real Supabase API.
//
//   SUPABASE_URL=https://<ref>.supabase.co SUPABASE_ANON_KEY=<publishable key> node backend/supabase/e2e.mjs
//
// It only uses the public key and the two RPCs, like the game. Every row it
// makes has a house name starting "House Zzqa" and a fresh random device id.
// It cannot delete them (the public key has no delete); at the end it prints
// the SQL that does, to run with the SQL editor or the MCP SQL tool.
import { randomUUID, createHash } from 'node:crypto';

const url = (process.env.SUPABASE_URL || '').replace(/\/$/, '');
const key = process.env.SUPABASE_ANON_KEY || '';
if (!url || !key) {
  console.error('Set SUPABASE_URL and SUPABASE_ANON_KEY.');
  process.exit(2);
}

const headers = { apikey: key, authorization: 'Bearer ' + key, 'content-type': 'application/json' };
const devices = [];
let failures = 0;
const check = (ok, what, detail) => {
  console.log((ok ? 'PASS ' : 'FAIL ') + what + (ok || detail === undefined ? '' : '  -> ' + JSON.stringify(detail)));
  if (!ok) failures++;
};
const device = () => {
  const id = randomUUID();
  devices.push(id);
  return id;
};
const rpc = async (name, args) => {
  const r = await fetch(`${url}/rest/v1/rpc/${name}`, { method: 'POST', headers, body: JSON.stringify(args) });
  const text = await r.text();
  let body = null;
  try { body = JSON.parse(text); } catch { body = text; }
  return { status: r.status, body };
};
const submit = (dev, over = {}) => rpc('submit_score', {
  p_device: dev, p_board: 'daily', p_class: null, p_period: day, p_house: 'House Zzqa Alpha',
  p_score: 120, p_floor: 4, p_blight: 0, p_escaped: true, ...over,
});
const top = (over = {}) => rpc('board_top', { p_board: 'daily', p_class: null, p_period: day, p_limit: 10, p_device: null, ...over });

// The server's day, from a read.
let day = Math.floor((Date.now() - Date.UTC(2026, 0, 5)) / 86400000);
const probe = await top({ p_period: day });
check(probe.status === 200 && Array.isArray(probe.body), 'board_top answers', probe);
const first = await rpc('submit_score', { p_device: 'not-a-guid', p_board: 'daily', p_class: null, p_period: day, p_house: 'House Zzqa', p_score: 0, p_floor: 1, p_blight: 0, p_escaped: true });
if (first.body && typeof first.body.server_day === 'number') day = first.body.server_day;
check(first.body && first.body.accepted === false && first.body.reason === 'device', 'a malformed device id is refused', first.body);

// A good submit, then a worse one, then a better one from the same device.
const a = device();
let r = await submit(a);
check(r.status === 200 && r.body.accepted === true && r.body.new_best === true && r.body.rank >= 1, 'submit: accepted, new best', r.body);
r = await submit(a, { p_score: 60 });
check(r.body.accepted === true && r.body.new_best === false, 'a lower score keeps the best', r.body);
r = await submit(a, { p_score: 240, p_floor: 5 });
check(r.body.accepted === true && r.body.new_best === true, 'a higher score replaces it', r.body);

// A second device, and the read.
const b = device();
r = await submit(b, { p_house: "House Zzqa D'Arc-Beta", p_score: 90, p_floor: 3 });
check(r.body.accepted === true, 'a name with an apostrophe and a hyphen is accepted', r.body);

r = await top({ p_device: a, p_limit: 50 });
const mine = Array.isArray(r.body) ? r.body.filter(x => x.is_mine) : [];
const ours = Array.isArray(r.body) ? r.body.filter(x => x.house.startsWith('House Zzqa')) : [];
check(r.status === 200 && mine.length === 1 && mine[0].score === 240 && mine[0].floor === 5 && mine[0].house === 'House Zzqa Alpha', 'top: my row, marked mine, with its best', r.body);
check(ours.length === 2, 'top: one row per device', ours);
check(Array.isArray(r.body) && r.body.every(x => !('device_hash' in x) && !('p_device' in x)), 'top: no device id or hash in the answer', r.body && r.body[0]);
check(Array.isArray(r.body) && r.body.every((x, i) => x.rank === i + 1 || x.is_mine), 'top: ranks in order', r.body);
r = await top({ p_device: null, p_limit: 50 });
check(Array.isArray(r.body) && r.body.every(x => x.is_mine === false), 'top without a device marks nothing mine', r.body);

// Class boards.
r = await submit(device(), { p_board: 'class_day', p_class: 'Bard', p_score: 800, p_floor: 6, p_blight: 3, p_escaped: false });
check(r.body.accepted === true, 'class board: accepted', r.body);
r = await top({ p_board: 'class_day', p_class: 'Bard' });
check(Array.isArray(r.body) && r.body.some(x => x.house === 'House Zzqa Alpha' && x.blight === 3), 'class board: read back', r.body);

// Refusals.
const refused = async (what, over, reason) => {
  const res = await submit(device(), over);
  check(res.status === 200 && res.body.accepted === false && res.body.reason === reason, `refused (${reason}): ${what}`, res.body);
};
await refused('an unknown board', { p_board: 'alltime' }, 'board');
await refused('a class on the Daily Den', { p_class: 'Knight' }, 'board');
await refused('a class board without a class', { p_board: 'class_day', p_class: null }, 'board');
await refused('an unknown class', { p_board: 'class_day', p_class: 'Wizard' }, 'board');
await refused('tomorrow', { p_period: day + 1 }, 'period');
await refused('two days ago', { p_period: day - 2 }, 'period');
await refused('an impossible score for floor 1', { p_floor: 1, p_score: 50000 }, 'bounds');
await refused('a gold score after a death', { p_escaped: false, p_score: 10 }, 'bounds');
await refused('Blight on the fair board', { p_blight: 2 }, 'bounds');
await refused('floor 0', { p_floor: 0, p_score: 0 }, 'bounds');
await refused('a digit in the name', { p_house: 'House Zzqa7' }, 'house');
await refused('rich text in the name', { p_house: 'House <b>Zzqa</b>' }, 'house');
await refused('a name without "House "', { p_house: 'Zzqa' }, 'house');
await refused('a name too long', { p_house: 'House Zzqaabcdefghijklmnop' }, 'house');
await refused('a double space', { p_house: 'House Zzqa  Beta' }, 'house');
r = await submit(device(), { p_house: 'House Zzqa Shit' });
check(r.body.accepted === true && r.body.reason === 'renamed', 'a blocked word: accepted, shown as House Nameless', r.body);
r = await submit(device(), { p_board: 'class_day', p_class: 'Knight', p_period: day - 1, p_score: 300 });
check(r.body.accepted === true, 'yesterday is still accepted (late submit)', r.body);

// Direct table access with the public key.
for (const path of ['entries', 'private.entries', 'submit_log', 'blocked_words']) {
  const res = await fetch(`${url}/rest/v1/${path}?select=*`, { headers });
  check(res.status >= 400, `no direct read of ${path} (HTTP ${res.status})`);
}
const write = await fetch(`${url}/rest/v1/entries`, { method: 'POST', headers, body: JSON.stringify({ house: 'House Zzqa' }) });
check(write.status >= 400, `no direct write (HTTP ${write.status})`);

// The rate limit: 30 attempts in 10 minutes per device.
const flood = device();
let limited = 0, accepted = 0;
for (let i = 0; i < 34; i++) {
  const res = await submit(flood, { p_score: 10 + i, p_house: 'House Zzqa Flood' });
  if (res.body.accepted) accepted++;
  else if (res.body.reason === 'rate') limited++;
}
check(accepted === 30 && limited === 4, `rate limit: ${accepted} accepted, then ${limited} refused`);

const hashes = devices.map(d => createHash('sha256').update(d, 'utf8').digest('hex'));
console.log(`\n${failures === 0 ? 'ALL PASSED' : failures + ' FAILED'} (server day ${day}, ${devices.length} test devices)`);
console.log('\n-- Remove the test rows (run as the database owner):');
console.log(`delete from private.entries where house like 'House Zzqa%' or device_hash in (${hashes.map(h => `'${h}'`).join(', ')});`);
console.log(`delete from private.submit_log where device_hash in (${hashes.map(h => `'${h}'`).join(', ')});`);
process.exit(failures === 0 ? 0 : 1);
