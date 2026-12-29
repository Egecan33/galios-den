// Gabalio's Den: counts players as daily totals. No cookie, no id, no third party (see privacy.html).
// "?from=linkedin" on the play link names where a visit came from; from.js hands it on from the site's other pages.
// "?count=off" stops counting in this browser for good, "?count=on" starts it again.
(function () {
  "use strict";
  var SERVER = "https://gabalios-den-count.aktanegecan.workers.dev/count";
  var KEY = "gabaliosden.count.";
  var IDLE = 120;            // seconds without input before play time stops
  var PLAYER_AFTER = 60;     // seconds of play that make a visitor a player
  var REPORT_EVERY = 5;      // minutes

  function read(k) { try { return window.localStorage.getItem(KEY + k); } catch (e) { return null; } }
  function write(k, v) { try { window.localStorage.setItem(KEY + k, v); return window.localStorage.getItem(KEY + k) === v; } catch (e) { return false; } }
  function today() { return new Date(Date.now() + 3 * 3600e3).toISOString().slice(0, 10); }

  var query = new URLSearchParams(window.location.search);
  if (query.get("count") === "off") write("off", "1");
  if (query.get("count") === "on") write("off", "0");
  var test = window.__denCountTest;
  if (read("off") === "1" || (!test && (navigator.webdriver || (window.location.hostname + window.location.pathname).indexOf("egecan33.github.io/galios-den/play/") !== 0))) return;
  if (test) { SERVER = test.server; PLAYER_AFTER = test.playerAfter; }

  function source() {
    var from = (query.get("from") || "").toLowerCase(), host = from;
    if (from && from.indexOf(".") < 0) return from.slice(0, 20);
    if (!host) try { host = new URL(document.referrer).hostname; } catch (e) {}
    if (/LinkedInApp/i.test(navigator.userAgent)) return "linkedin"; // its own browser often names no page
    if (!host) return "direct";
    if (host === window.location.hostname || /(^|\.)github\.com$/.test(host)) return "github";
    var known = [[/(^|\.)(linkedin\.com|lnkd\.in)$|^com\.linkedin\.android$/, "linkedin"], [/(^|\.)google\./, "google"], [/(^|\.)(x\.com|twitter\.com|t\.co)$/, "x"],
      [/(^|\.)reddit\.com$/, "reddit"], [/(^|\.)youtube\.com$/, "youtube"], [/(^|\.)whatsapp\.com$/, "whatsapp"], [/(^|\.)instagram\.com$/, "instagram"], [/(^|\.)itch\.io$/, "itch"]];
    for (var i = 0; i < known.length; i++) if (known[i][0].test(host)) return known[i][1];
    return "other";
  }

  var visit = source();
  var device = window.matchMedia && window.matchMedia("(pointer: coarse)").matches ? "phone" : "desktop";

  function send(body, src) {
    body.src = src;
    body.dev = device;
    return fetch(SERVER, { method: "POST", body: JSON.stringify(body), keepalive: true, credentials: "omit", referrerPolicy: "no-referrer" })
      .then(function (r) { return r.ok; }, function () { return false; });
  }

  send({ e: "open" }, visit);
  // The first source that brought this browser stays its source.
  var home = read("src");
  if (!home) {
    home = visit;
    if (write("src", visit)) send({ e: "new" }, visit);
  }

  var lastInput = -1e9, played = 0, unsent = 0, told = false, asking = false;
  function touch() { lastInput = performance.now(); }
  ["pointerdown", "keydown", "touchstart"].forEach(function (name) { window.addEventListener(name, touch, { capture: true, passive: true }); });
  function pad() {
    var pads = navigator.getGamepads ? navigator.getGamepads() : [];
    for (var i = 0; i < pads.length; i++) if (pads[i] && pads[i].buttons.some(function (b) { return b.pressed; })) touch();
  }

  // Counted once a day per browser. If the server cannot be reached it is asked again a minute later.
  function player() {
    var day = today();
    if (asking || read("day") === day) return;
    if (!read("first") && !write("first", day)) return; // no storage: never risk counting one person twice
    var age = Math.max(0, Math.round((Date.parse(day) - Date.parse(read("first"))) / 864e5));
    asking = true;
    send({ e: "player", age: age }, home).then(function (ok) {
      if (ok) write("day", day);
      else setTimeout(function () { asking = false; }, 6e4);
      if (ok) asking = false;
    });
  }

  function report() {
    var whole = Math.min(10, Math.floor(unsent / 60));
    if (whole < 1) return;
    unsent -= whole * 60;
    send({ e: "minutes", n: whole }, home).then(function (ok) { if (!ok) unsent += whole * 60; });
  }

  setInterval(function () {
    if (!told) {
      var loader = document.getElementById("loader");
      if (window.galiosDenInstance) { told = true; send({ e: "ready" }, home); }
      else if (loader && loader.classList.contains("failed")) { told = true; send({ e: "fail" }, home); }
      return;
    }
    pad();
    if (!window.galiosDenInstance || document.hidden || performance.now() - lastInput > IDLE * 1000) return;
    played++;
    unsent++;
    if (played >= PLAYER_AFTER) player();
    if (unsent >= REPORT_EVERY * 60) report();
  }, 1000);
  // The game says how a descent ended (class, floor, ending, mode); it joins the day's total for that floor.
  window.addEventListener("galiosden-run", function (e) {
    var run = e && e.detail;
    if (!run) return;
    fetch(SERVER, { method: "POST", body: JSON.stringify({ e: "run", c: run.c, f: run.f, o: run.o, m: run.m }), keepalive: true, credentials: "omit", referrerPolicy: "no-referrer" })
      .catch(function () {});
  });
  document.addEventListener("visibilitychange", function () { if (document.hidden) report(); });
  window.addEventListener("pagehide", report);
})();
