// The game's offline copy. A build is kept whole or not at all: BuildScript writes
// the build's stamp and its files (with their hashes) into the line below, every build
// has a cache of its own, and a page only ever gets files of one build.
// Tests: node --test tools/offline/worker.test.mjs
const BUILD = { stamp: "", files: [] };

const ROOT = new URL(self.registration.scope).pathname;
const PREFIX = "gabalios-den " + ROOT + " ";
const NAME = PREFIX + BUILD.stamp;
const KEPT = new Set(BUILD.files.map(f => f.path));

const hex = buffer => Array.from(new Uint8Array(buffer), b => b.toString(16).padStart(2, "0")).join("");

/** One file as this build has it, or an error. The file names never change, so the hash decides. */
async function download(file) {
  for (const cache of ["default", "reload"]) {
    const response = await fetch(ROOT + file.path, { cache });
    if (!response.ok) continue;
    const body = await response.arrayBuffer();
    if (hex(await crypto.subtle.digest("SHA-256", body)) !== file.sha256) continue;
    // A plain response of its own: a redirected one may not answer a page.
    return new Response(body, { headers: { "content-type": response.headers.get("content-type") || "application/octet-stream" } });
  }

  throw new Error("Not this build's file: " + file.path);
}

async function fill() {
  if (!BUILD.stamp) throw new Error("This worker was not written by a build.");
  const cache = await caches.open(NAME);
  try {
    for (const file of BUILD.files) {
      // What an earlier try brought in is right already.
      if (!(await cache.match(ROOT + file.path))) await cache.put(ROOT + file.path, await download(file));
    }
  } catch (error) {
    // The room belongs to the player's house: a copy that does not fit leaves nothing behind.
    if (error && error.name === "QuotaExceededError") await caches.delete(NAME);
    throw error;
  }
}

async function dropOthers() {
  for (const name of await caches.keys()) {
    if (name.startsWith(PREFIX) && name !== NAME) await caches.delete(name);
  }
}

async function whole(cache) {
  const held = new Set((await cache.keys()).map(r => new URL(r.url).pathname));
  return BUILD.files.every(f => held.has(ROOT + f.path));
}

async function answer(path, request) {
  const cache = await caches.open(NAME);
  if (request.mode === "navigate" && !(await whole(cache))) {
    // Something took files out of the copy. The rest goes too, so the network answers for everything.
    await caches.delete(NAME);
    await self.registration.unregister();
    return fetch(request);
  }

  return (await cache.match(ROOT + path)) || fetch(request);
}

self.addEventListener("install", event => event.waitUntil(fill()));

self.addEventListener("activate", event => event.waitUntil(dropOthers()));

self.addEventListener("fetch", event => {
  const request = event.request;
  if (request.method !== "GET" || request.headers.has("range")) return;
  const url = new URL(request.url);
  if (url.origin !== self.location.origin || !url.pathname.startsWith(ROOT)) return;
  const path = url.pathname.slice(ROOT.length) || "index.html";
  if (KEPT.has(path)) event.respondWith(answer(path, request)); // the music is not kept: it plays from the network
});

/** The game's own windows, open now. */
async function playing() {
  const windows = await self.clients.matchAll({ type: "window", includeUncontrolled: true });
  return windows.filter(w => new URL(w.url).pathname.startsWith(ROOT)).length;
}

self.addEventListener("message", event => {
  // A page asks who answers it: a new build can step in while the page is still on its way.
  if (event.data === "which build") event.source.postMessage({ build: BUILD.stamp });
  // A page that has just opened asks this build in. Not while a second window plays the old one;
  // a window that is only closing is gone after a moment.
  if (event.data === "take over") event.waitUntil((async () => {
    for (let i = 0; i < 6; i++) {
      if (await playing() <= 1) return self.skipWaiting();
      await new Promise(r => setTimeout(r, 200));
    }

    event.source.postMessage("wait");
  })());
});
