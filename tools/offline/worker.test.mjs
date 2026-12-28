// The offline copy's rules, with a stand-in browser: node --test tools/offline/worker.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import { createHash, webcrypto } from 'node:crypto';

const template = new URL('../../unity/Assets/WebGLTemplates/GaliosDen/', import.meta.url);
const workerCode = fs.readFileSync(new URL('sw.js', template), 'utf8');
const pageCode = fs.readFileSync(new URL('offline.js', template), 'utf8');
const ORIGIN = 'https://den.test';
const PLAY = '/galios-den/play/';
const sha = text => createHash('sha256').update(text).digest('hex');

/** One browser: its cache store, shared by every worker, and what the network answers now. */
function browser() {
  const stores = new Map();
  const key = r => (typeof r === 'string' ? new URL(r, ORIGIN + PLAY).href : r.url);
  const caches = {
    open: async name => {
      if (!stores.has(name)) stores.set(name, new Map());
      const held = stores.get(name);
      return {
        match: async r => held.get(key(r))?.clone(),
        put: async (r, response) => { if (world.full) throw Object.assign(new Error('full'), { name: 'QuotaExceededError' }); held.set(key(r), response); },
        keys: async () => [...held.keys()].map(url => ({ url })),
      };
    },
    has: async name => stores.has(name),
    keys: async () => [...stores.keys()],
    delete: async name => stores.delete(name),
  };
  const world = { stores, caches, site: {}, asked: [], online: true, full: false, windows: [ORIGIN + PLAY] };
  world.fetch = async (r, options = {}) => {
    const url = new URL(typeof r === 'string' ? r : r.url, ORIGIN + PLAY);
    world.asked.push({ path: url.pathname, cache: options.cache || 'default' });
    if (!world.online) throw new TypeError('no network');
    const file = url.pathname.replace(/^.*\/(play|next)\//, '');
    let body = world.site[file || 'index.html'];
    if (typeof body === 'function') body = body(options);
    return body === undefined ? new Response('', { status: 404 }) : new Response(body, { headers: { 'content-type': 'text/plain' } });
  };
  return world;
}

/** A site build: what stands on the server, and the worker that belongs to it. */
function build(stamp, wasm, more = {}) {
  const site = { 'index.html': 'page ' + stamp, 'Build/play.wasm.unityweb': wasm, 'Build/play.data.unityweb': 'data ' + stamp, ...more };
  const files = Object.keys(site).map(path => ({ path, size: site[path].length, sha256: sha(site[path]) }));
  return { site, code: workerCode.replace('{ stamp: "", files: [] }', JSON.stringify({ stamp, files })) };
}

function worker(world, code, scope = PLAY) {
  const heard = {};
  const self = {
    registration: { scope: ORIGIN + scope, unregister: async () => { self.gone = true; return true; } },
    clients: { matchAll: async () => world.windows.map(url => ({ url })) },
    addEventListener: (name, f) => { heard[name] = f; },
    skipWaiting: async () => { self.skipped = true; },
    location: new URL(ORIGIN + scope + 'sw.js'),
  };
  const context = vm.createContext({ self, caches: world.caches, fetch: (...a) => world.fetch(...a), crypto: webcrypto, URL, Response, Headers, Uint8Array, Set, Map, Promise, Error, console, setTimeout: f => setTimeout(f, 0), location: self.location });
  vm.runInContext(code, context);
  const wait = async (name, event = {}) => { const all = []; heard[name]({ waitUntil: p => all.push(p), ...event }); await Promise.all(all); };
  return {
    self,
    install: () => wait('install'),
    activate: () => wait('activate'),
    message: async (data, said) => wait('message', { data, source: { postMessage: m => said.push(m) } }),
    /** What the page gets: the text, or undefined when the worker leaves the request to the browser. */
    ask: async (path, { mode = 'no-cors', range } = {}) => {
      let answer;
      const headers = new Headers(range ? { range } : {});
      heard.fetch({ request: { method: 'GET', url: ORIGIN + scope + path, mode, headers }, respondWith: p => { answer = p; } });
      return answer === undefined ? undefined : (await answer).text();
    },
  };
}

async function installed(world, one) {
  world.site = one.site;
  const w = worker(world, one.code);
  await w.install();
  await w.activate();
  return w;
}

test('a build is kept whole and opens without a network', async () => {
  const world = browser();
  const w = await installed(world, build('one', 'wasm one'));
  world.online = false;
  assert.equal(await w.ask('', { mode: 'navigate' }), 'page one');
  assert.equal(await w.ask('?lang=tr&seed=5', { mode: 'navigate' }), 'page one');
  assert.equal(await w.ask('index.html', { mode: 'navigate' }), 'page one');
  assert.equal(await w.ask('Build/play.wasm.unityweb'), 'wasm one');
});

test('a new build waits, and the old one goes on answering with its own files only', async () => {
  const world = browser();
  const one = await installed(world, build('one', 'wasm one'));
  const next = build('two', 'wasm two');
  world.site = next.site;
  const two = worker(world, next.code);
  await two.install();
  assert.ok(!two.self.skipped, 'it must not push itself in');
  for (const [path, text] of [['', 'page one'], ['Build/play.wasm.unityweb', 'wasm one'], ['Build/play.data.unityweb', 'data one']]) assert.equal(await one.ask(path), text);
  await two.activate();
  for (const [path, text] of [['', 'page two'], ['Build/play.wasm.unityweb', 'wasm two'], ['Build/play.data.unityweb', 'data two']]) assert.equal(await two.ask(path), text);
  assert.equal(world.stores.size, 1, 'the old build is still on the device');
});

test('a download that breaks off leaves the old build working, and is finished later', async () => {
  const world = browser();
  const one = await installed(world, build('one', 'wasm one'));
  const next = build('two', 'wasm two');
  world.site = { ...next.site, 'Build/play.data.unityweb': undefined };
  await assert.rejects(worker(world, next.code).install());
  assert.equal(await one.ask('Build/play.data.unityweb'), 'data one');
  assert.equal(await one.ask(''), 'page one');
  world.site = next.site;
  world.asked.length = 0;
  const again = worker(world, next.code);
  await again.install();
  await again.activate();
  assert.equal(await again.ask('Build/play.data.unityweb'), 'data two');
  assert.deepEqual(world.asked.map(a => a.path), [PLAY + 'Build/play.data.unityweb'], 'what had arrived is not fetched twice');
});

test('a file of another build is never taken: asked again past the browser cache, then refused', async () => {
  const world = browser();
  const next = build('two', 'wasm two');
  world.site = { ...next.site, 'Build/play.wasm.unityweb': options => (options.cache === 'reload' ? 'wasm two' : 'wasm one') };
  const two = worker(world, next.code);
  await two.install();
  assert.equal(await two.ask('Build/play.wasm.unityweb'), 'wasm two');

  const stale = browser();
  stale.site = { ...next.site, 'Build/play.wasm.unityweb': 'wasm one' };
  await assert.rejects(worker(stale, next.code).install(), /play\.wasm/);
});

test('no room: nothing half filled is left behind', async () => {
  const world = browser();
  const one = await installed(world, build('one', 'wasm one'));
  const next = build('two', 'wasm two');
  world.site = next.site;
  world.full = true;
  await assert.rejects(worker(world, next.code).install());
  assert.equal(world.stores.size, 1);
  assert.equal(await one.ask(''), 'page one');
});

test('music, ranges and other places are left to the browser', async () => {
  const world = browser();
  const w = await installed(world, build('one', 'wasm one'));
  assert.equal(await w.ask('StreamingAssets/Music/hall.mp3'), undefined);
  assert.equal(await w.ask('StreamingAssets/Music/hall.mp3', { range: 'bytes=0-1' }), undefined);
  assert.equal(await w.ask('Build/play.wasm.unityweb', { range: 'bytes=0-1' }), undefined);
  assert.equal(await w.ask('../privacy.html', { mode: 'navigate' }), undefined);
});

test('two games on one site do not throw each other out', async () => {
  const world = browser();
  await installed(world, build('one', 'wasm one'));
  const trial = build('trial', 'wasm trial');
  world.site = trial.site;
  const next = worker(world, trial.code, '/galios-den/next/');
  await next.install();
  await next.activate();
  assert.equal(world.stores.size, 2);
});

test('a copy with a hole in it is dropped whole, not patched from a newer build', async () => {
  const world = browser();
  const w = await installed(world, build('one', 'wasm one'));
  [...world.stores.values()][0].delete(ORIGIN + PLAY + 'Build/play.data.unityweb');
  world.site = build('two', 'wasm two').site;
  assert.equal(await w.ask('', { mode: 'navigate' }), 'page two');
  assert.equal(await w.ask('Build/play.wasm.unityweb'), 'wasm two');
  assert.ok(w.self.gone);
});

test('a worker without a list keeps nothing', async () => {
  await assert.rejects(worker(browser(), workerCode).install());
});

test('it takes over when asked, unless a second window is playing', async () => {
  const world = browser();
  const w = worker(world, build('one', 'wasm one').code);
  const said = [];
  world.windows = [ORIGIN + PLAY, ORIGIN + PLAY + '?lang=tr'];
  await w.message('take over', said);
  assert.ok(!w.self.skipped);
  assert.deepEqual(said, ['wait']);
  world.windows = [ORIGIN + PLAY, ORIGIN + '/galios-den/privacy.html'];
  await w.message('take over', said);
  assert.ok(w.self.skipped);
});

test('a window that is just closing does not hold the new build back', async () => {
  const world = browser();
  const w = worker(world, build('one', 'wasm one').code);
  let asked = 0;
  w.self.clients.matchAll = async () => (++asked < 3 ? [{ url: ORIGIN + PLAY }, { url: ORIGIN + PLAY }] : [{ url: ORIGIN + PLAY }]);
  const said = [];
  await w.message('take over', said);
  assert.ok(w.self.skipped);
  assert.deepEqual(said, []);
});

test('a worker says which build it answers with', async () => {
  const w = worker(browser(), build('one', 'wasm one').code);
  const said = [];
  await w.message('which build', said);
  assert.equal(said.length, 1);
  assert.equal(said[0].build, 'one');
});

/** The page's half, with a stand-in navigator. "worker" is the build that answers it, "mine" the page's own. */
function page({ href = ORIGIN + PLAY, controlled = false, waiting = false, support = true, saveData = false, mine = 'one', worker = 'one', session = new Map() } = {}) {
  const told = { registered: [], messages: [], reloads: 0, went: 0, removed: 0, heard: {}, deleted: [], asked: [] };
  const registration = { scope: ORIGIN + PLAY, waiting: waiting ? { postMessage: m => told.messages.push(m) } : null, unregister: async () => { told.removed++; } };
  const container = {
    controller: controlled ? { postMessage: m => { told.asked.push(m); if (worker) setTimeout(() => told.heard.message({ data: { build: worker } }), 0); } } : null,
    addEventListener: (name, f) => { told.heard[name] = f; },
    getRegistration: async () => (controlled || waiting ? registration : undefined),
    register: async (url, options) => { told.registered.push([url, options.updateViaCache]); return registration; },
  };
  const url = new URL(href);
  const window = { navigator: support ? { serviceWorker: container, connection: { saveData } } : {}, location: { protocol: url.protocol, hostname: url.hostname, search: url.search, pathname: url.pathname, reload: () => { told.reloads++; } } };
  window.window = window;
  window.document = { querySelector: () => ({ content: mine }) };
  window.sessionStorage = { getItem: k => session.get(k) ?? null, setItem: (k, v) => session.set(k, v) };
  const store = ['gabalios-den /galios-den/play/ one', 'gabalios-den /galios-den/next/ one'];
  window.caches = { keys: async () => store, delete: async name => { told.deleted.push(name); } };
  vm.runInContext(pageCode, vm.createContext(Object.assign(window, { URLSearchParams, URL, Promise, setTimeout, clearTimeout })));
  const settle = () => new Promise(r => setTimeout(r, 5));
  return { told, window, start: async () => { window.galiosDenOffline.start(() => { told.went++; }); await settle(); }, keep: async () => { window.galiosDenOffline.keep(); await settle(); } };
}

test('the page: first visit starts at once and keeps a copy afterwards', async () => {
  const p = page();
  await p.start();
  assert.equal(p.told.went, 1);
  assert.deepEqual(p.told.registered, []);
  await p.keep();
  assert.deepEqual(p.told.registered, [['sw.js', 'none']]);
});

test('the page: a build that waits is let in before the game loads, once', async () => {
  const p = page({ controlled: true, waiting: true });
  await p.start();
  assert.deepEqual(p.told.messages, ['take over']);
  assert.equal(p.told.went, 0, 'the old files must not start loading');
  p.told.heard.controllerchange();
  assert.equal(p.told.reloads, 1);
  assert.equal(p.told.went, 0);
});

test('the page: files of another build are never loaded into it', async () => {
  // The new worker stepped in while this page was on its way: too early for the page to hear of it.
  const session = new Map();
  const p = page({ controlled: true, mine: 'one', worker: 'two', session });
  await p.start();
  assert.deepEqual(p.told.asked, ['which build']);
  assert.equal(p.told.went, 0, 'the old page loaded the new files');
  assert.equal(p.told.reloads, 1);

  const second = page({ controlled: true, mine: 'two', worker: 'two', session });
  await second.start();
  assert.equal(second.told.went, 1);
  assert.equal(second.told.reloads, 0);
});

test('the page: a mismatch that a new start does not mend does not go round for ever', async () => {
  const session = new Map();
  await page({ controlled: true, mine: 'one', worker: 'two', session }).start();
  const again = page({ controlled: true, mine: 'one', worker: 'two', session });
  await again.start();
  assert.equal(again.told.reloads, 0);
  assert.equal(again.told.went, 1);
  assert.equal(again.told.removed, 1, 'the copy goes, the network answers');
});

test('the page: with a second window open the old build plays on', async () => {
  const p = page({ controlled: true, waiting: true });
  await p.start();
  p.told.heard.message({ data: 'wait' });
  assert.equal(p.told.went, 1);
  p.window.galiosDenInstance = {};
  p.told.heard.controllerchange();
  assert.equal(p.told.reloads, 0, 'a game that runs is never thrown out');
});

test('the page: nothing is kept from a file, a local server, a saving phone or an old browser', async () => {
  for (const it of [{ href: 'file:///den/index.html' }, { href: 'http://localhost:8080/' }, { href: 'http://127.0.0.1:8080/' }, { saveData: true }, { support: false }]) {
    const p = page(it);
    await p.start();
    await p.keep();
    assert.equal(p.told.went, 1, JSON.stringify(it));
    assert.deepEqual(p.told.registered, [], JSON.stringify(it));
  }
  const tried = page({ href: 'http://127.0.0.1:8080/?offline=1' });
  await tried.keep();
  assert.equal(tried.told.registered.length, 1);
});

test('the page: ?offline=0 takes the copy away', async () => {
  const p = page({ href: ORIGIN + PLAY + '?offline=0', controlled: true });
  await p.start();
  await p.keep();
  assert.equal(p.told.went, 1);
  assert.equal(p.told.removed, 1);
  assert.deepEqual(p.told.deleted, ['gabalios-den /galios-den/play/ one']);
  assert.deepEqual(p.told.registered, []);
});
