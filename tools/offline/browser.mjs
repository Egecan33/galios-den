// One real browser, one finished web build: installs, starts without a network, updates.
//   node tools/offline/browser.mjs BUILD_FOLDER [port=8154] [pictures folder]
// Headless Chrome with a profile of its own. The server answers like GitHub Pages: every file may be
// kept for ten minutes, under a name that never changes. Later builds are the first one with a
// marked page and a marked loader, so a mixed start would show. Ten of them follow each other in
// the end, each opened the moment it waits: a new worker may step in at any point of a page's start.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import http from 'node:http';
import { spawn } from 'node:child_process';
import { createHash } from 'node:crypto';

const [folder, port = '8154', pictures = ''] = process.argv.slice(2);
const sleep = ms => new Promise(r => setTimeout(r, ms));
const types = { '.html': 'text/html', '.js': 'text/javascript', '.png': 'image/png', '.webmanifest': 'application/manifest+json', '.mp3': 'audio/mpeg' };
const read = p => fs.readFileSync(path.join(folder, p));

function later(name) {
  const page = Buffer.from(read('index.html').toString().replace('<head>', `<head><script>window.denPage="${name}"</script>`).replace(/(name="den-build" content=")[^"]*/, '$1build ' + name));
  const loader = Buffer.concat([read('Build/' + loaderName), Buffer.from(`\n;window.denLoader="${name}";`)]);
  const changed = { 'index.html': page, ['Build/' + loaderName]: loader };
  let worker = read('sw.js').toString().replace(/stamp: "[^"]*"/, 'stamp: "build ' + name + '"');
  for (const [p, body] of Object.entries(changed)) {
    const at = worker.indexOf(`path: "${p}", sha256: "`) + `path: "${p}", sha256: "`.length;
    worker = worker.slice(0, at) + createHash('sha256').update(body).digest('hex') + worker.slice(at + 64);
  }
  return { ...changed, 'sw.js': Buffer.from(worker) };
}

const loaderName = fs.readdirSync(path.join(folder, 'Build')).find(f => f.endsWith('.loader.js'));
let changed = {}, broken = '', asked = [], server = null;
const sockets = new Set();
const up = () => new Promise(done => {
  server = http.createServer((q, r) => {
    let p = decodeURIComponent(q.url.split('?')[0]).slice(1) || 'index.html';
    asked.push(p);
    const file = path.join(folder, path.normalize('/' + p));
    if (!changed[p] && !fs.existsSync(file)) { r.writeHead(404); return r.end(); }
    const body = changed[p] || fs.readFileSync(file);
    r.writeHead(200, { 'content-type': types[path.extname(p)] || 'application/octet-stream', 'content-length': body.length, 'cache-control': 'max-age=600' });
    if (p === broken) { r.write(body.subarray(0, body.length >> 1)); setTimeout(() => r.destroy(), 100); return; }
    r.end(body);
  });
  server.on('connection', s => { sockets.add(s); s.on('close', () => sockets.delete(s)); });
  server.listen(+port, '127.0.0.1', done);
});
const down = () => new Promise(done => { server.close(done); for (const s of sockets) s.destroy(); });

await up();
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'gd-offline-'));
const chrome = spawn('/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, '--window-size=390,844', '--mute-audio', '--no-first-run', '--no-default-browser-check', '--disable-extensions', '--disable-sync', '--disable-background-networking', '--use-angle=metal', '--ignore-gpu-blocklist', 'about:blank'], { stdio: 'ignore' });
let end; for (let i = 0; i < 200 && !end; i++) { try { const t = fs.readFileSync(path.join(profile, 'DevToolsActivePort'), 'utf8').split('\n'); if (t[1]) end = t; } catch {} await sleep(100); }
const ws = new WebSocket(`ws://127.0.0.1:${end[0].trim()}${end[1].trim()}`); await new Promise(r => { ws.onopen = r; });
let n = 0; const waiting = new Map();
ws.onmessage = e => { const m = JSON.parse(e.data); const w = m.id && waiting.get(m.id); if (w) { waiting.delete(m.id); m.error ? w[1](new Error(m.error.message)) : w[0](m.result); } };
const raw = (method, params = {}, sessionId) => new Promise((a, b) => { const id = ++n; waiting.set(id, [a, b]); ws.send(JSON.stringify({ id, method, params, sessionId })); });
const { targetId } = await raw('Target.createTarget', { url: 'about:blank' });
const { sessionId } = await raw('Target.attachToTarget', { targetId, flatten: true });
const S = (m, p) => raw(m, p, sessionId);
await S('Page.enable'); await S('Runtime.enable');
await S('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
const ev = async code => { const r = await S('Runtime.evaluate', { expression: code, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description); return r.result.value; };

let bad = 0;
const check = (what, right, seen = '') => { console.log((right ? 'ok   ' : 'FAIL ') + what + (seen === '' ? '' : '  [' + seen + ']')); if (!right) bad++; };
const until = async (code, ms = 60000) => { const last = Date.now() + ms; while (Date.now() < last) { if (await ev(code).catch(() => false)) return true; await sleep(150); } return false; };
const START = `http://127.0.0.1:${port}/?offline=1&lang=en&seed=5&naming=0`;
async function open() { asked = []; const t = Date.now(); await S('Page.navigate', { url: 'about:blank' }); await S('Page.navigate', { url: START }); const opened = await until('!!window.galiosDenInstance'); return { opened, ms: Date.now() - t }; }
async function shot(name) { if (!pictures) return; fs.mkdirSync(pictures, { recursive: true }); await sleep(3500); const r = await S('Page.captureScreenshot', { format: 'jpeg', quality: 86 }); fs.writeFileSync(path.join(pictures, name + '.jpg'), Buffer.from(r.data, 'base64')); }
const which = () => ev('(window.denPage||"one")+"/"+(window.denLoader||"one")');
const state = () => ev('navigator.serviceWorker.getRegistration().then(r=>r?[r.installing,r.waiting,r.active].map(w=>w?w.state:"-").join(" "):"none")');
// Unity's loader keeps a store of its own beside the copies; it asks again at every start, so it is not counted.
const copies = () => ev('caches.keys().then(k=>k.filter(n=>n.startsWith("gabalios-den ")).join(" | "))');
const ACTIVE = 'navigator.serviceWorker.getRegistration().then(r=>!!r&&!!r.active&&!r.installing)';

try {
  let run = await open();
  check('first visit opens from the network', run.opened, run.ms + ' ms');
  check('the copy fills behind the game', await until(ACTIVE), await copies());
  const { errors } = await S('Page.getAppManifest');
  check('the manifest reads without errors', errors.length === 0, errors.map(e => e.message).join());
  const { installabilityErrors } = await S('Page.getInstallabilityErrors');
  check('Chrome would install it', installabilityErrors.length === 0, installabilityErrors.map(e => e.errorId).join());

  await down();
  run = await open();
  check('opens with the server gone', run.opened, run.ms + ' ms');
  await shot('offline-start');
  check('the hall is drawn offline', await until('document.getElementById("loader")===null', 15000));

  changed = later('two'); broken = 'Build/' + loaderName;
  await up();
  run = await open();
  check('a new build is out: the old one still opens', run.opened && (await which()) === 'one/one', await which());
  await sleep(4000);
  check('its download broke off: nothing waits, the old copy is active', (await state()) === '- - activated', await state());
  run = await open();
  check('the old one opens again', run.opened && (await which()) === 'one/one', await which());

  broken = '';
  run = await open();
  check('the server is well again: still the old build, whole', run.opened && (await which()) === 'one/one', await which());
  check('the new build waits, whole', await until('navigator.serviceWorker.getRegistration().then(r=>!!r.waiting)'), await state());
  run = await open();
  check('the next start is the new build, whole', run.opened && (await until('window.denPage==="two"&&window.denLoader==="two"', 20000)), await which());
  check('only its copy is left', (await copies()).split('|').length === 1 && (await copies()).includes('build two'), await copies());

  await down();
  run = await open();
  check('and it opens with the server gone', run.opened && (await which()) === 'two/two', await which());
  await shot('offline-second');

  await up();
  let mixed = [], stuck = 0;
  for (let i = 3; i < 13; i++) {
    changed = later('n' + i);
    await open();
    await until(`navigator.serviceWorker.getRegistration().then(r=>!!r.waiting||(!!r.active&&!r.installing&&caches.has(${JSON.stringify('gabalios-den / build n')}+${i})))`);
    for (let again = 0; again < 2; again++) {
      const { opened } = await open();
      if (!opened) stuck++;
      const [page, loader] = (await which()).split('/');
      if (page !== loader) mixed.push(page + '/' + loader);
    }
  }
  check('ten more builds, twenty starts: never two builds in one', mixed.length === 0, mixed.join(' '));
  check('and every start opened', stuck === 0, String(stuck));
  await open();
  check('the last of them is the one that plays', await until('window.denPage==="n12"&&window.denLoader==="n12"', 20000), await which());
} catch (e) { check('no error', false, e.message); }

chrome.kill();
await new Promise(r => chrome.on('exit', r));
fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5 });
console.log(bad ? bad + ' FAILED' : 'all good');
process.exit(bad ? 1 : 0);
