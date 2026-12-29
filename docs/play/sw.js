// The game's offline copy. A build is kept whole or not at all: BuildScript writes
// the build's stamp and its files (with their hashes) into the line below, every build
// has a cache of its own, and a page only ever gets files of one build.
// Tests: node --test tools/offline/worker.test.mjs
const BUILD = { stamp: "de44ff1 2026-12-29 03:42Z", files: [
  { path: "Build/play.data.unityweb", sha256: "481bde19a14149909d3aea73b2be84e97b9e978ac578107187e4e86534cb3fee" },
  { path: "Build/play.framework.js.unityweb", sha256: "f644b046174c650014ee40f9872b448b542ca17dadfbb5ca62acf2e481dc04f9" },
  { path: "Build/play.loader.js", sha256: "b4d7cd6fd5f5886ea8f24f3bd583a5e030d37cba358fc46f461af54935744f15" },
  { path: "Build/play.wasm.unityweb", sha256: "a294a3953fe13e50dedffc4623ec84628d1a6a58559f21ad4a86b1387f883c14" },
  { path: "StreamingAssets/Music/tracks.txt", sha256: "79428542683193016cc687c7b5974f4d0f6c5cbd92f1cfa21082cd7c0d2dc194" },
  { path: "StreamingAssets/Voice/lines.txt", sha256: "0988e98573f151452ee9922a529a5a43a147063b57f528d53d73b1292a56416e" },
  { path: "icons/icon-180.png", sha256: "98d599921993adaeb99d9ccab19064fada6a09c3c96303c6f557953cae83c422" },
  { path: "icons/icon-192.png", sha256: "be39783812726149d06d16e92b9dd401b4710d19af46af914186f5d67526d3bd" },
  { path: "icons/icon-512.png", sha256: "cbfed8147e0ab851f3232513d682b39a06033121da990e53db583ed6da0ff728" },
  { path: "icons/maskable-512.png", sha256: "9b118386e290cfbd0588e54c39033a7a32df531474ec0c3dc2065258e6ead72b" },
  { path: "index.html", sha256: "ad318807bdac2c676add6d592a6155cbbdadf6c88a7eafa0dfe2258aeff3e6e4" },
  { path: "manifest.webmanifest", sha256: "38cdbbb51f518874f893e040e50f3d5559df5ead7b7a90a41e88f25ed17f91f5" },
  { path: "offline.js", sha256: "d59efbabc7975b7ca69b7fc00fb05ba9898b3afc3f3af635b5979ccad9ff3da9" },
] };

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
