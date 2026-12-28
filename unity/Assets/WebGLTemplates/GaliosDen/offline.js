// The page's half of the offline copy (sw.js is the other). Only on https; on a local
// server ?offline=1 tries it. ?offline=0 takes the copy away again.
(function () {
  var workers = null;
  try { workers = navigator.serviceWorker || null; } catch (e) {}
  var ask = new URLSearchParams(window.location.search).get("offline");
  var local = /^(localhost|127\.0\.0\.1|\[::1\])$/.test(window.location.hostname);
  var saving = !!(navigator.connection && navigator.connection.saveData);
  var wanted = !!workers && ask !== "0" && !saving && (local ? ask === "1" : window.location.protocol === "https:");
  function nothing() {}

  function remove() {
    workers.getRegistration().then(function (r) { if (r) return r.unregister(); }).catch(nothing);
    var mine = "gabalios-den " + window.location.pathname.replace(/[^\/]*$/, "") + " ";
    if (window.caches) {
      window.caches.keys().then(function (names) {
        names.forEach(function (name) { if (name.indexOf(mine) === 0) window.caches.delete(name); });
      }).catch(nothing);
    }
  }

  window.galiosDenOffline = {
    /** Calls go when the game may load. A newer build that has fully arrived is let in first. */
    start: function (go) {
      if (workers && ask === "0") remove();
      if (!wanted || !workers.controller) { go(); return; }
      var gone = false;
      function once() { if (!gone) { gone = true; go(); } }
      // The files belong to another build from here on, so a page that is still loading starts again.
      workers.addEventListener("controllerchange", function () {
        if (!window.galiosDenInstance) { gone = true; window.location.reload(); }
      });
      workers.addEventListener("message", function (e) { if (e.data === "wait") once(); });
      setTimeout(once, 3000);
      workers.getRegistration().then(function (r) {
        if (r && r.waiting) r.waiting.postMessage("take over");
        else once();
      }).catch(once);
    },

    /** The game runs: fetch the copy, or look for a newer build, for the next start. */
    keep: function () {
      if (wanted) workers.register("sw.js", { updateViaCache: "none" }).catch(nothing);
    }
  };
})();
