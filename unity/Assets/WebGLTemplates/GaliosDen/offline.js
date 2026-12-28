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

  function remove(then) {
    var mine = "gabalios-den " + window.location.pathname.replace(/[^\/]*$/, "") + " ";
    workers.getRegistration().then(function (r) { if (r) return r.unregister(); }).then(function () {
      return window.caches ? window.caches.keys() : [];
    }).then(function (names) {
      return Promise.all(names.filter(function (name) { return name.indexOf(mine) === 0; }).map(function (name) { return window.caches.delete(name); }));
    }).then(then, then);
  }

  // Which build this page is; BuildScript writes it.
  function build() {
    var tag = document.querySelector('meta[name="den-build"]');
    return tag ? tag.content : "";
  }

  window.galiosDenOffline = {
    // Calls go when the game may load: with the files of this page's own build, or not yet.
    start: function (go) {
      if (workers && ask === "0") remove(nothing);
      if (!wanted || !workers.controller) { go(); return; }
      var gone = false;
      function once() { if (!gone) { gone = true; go(); } }
      // Another build answers from here on: a page that is still loading starts again.
      function again() {
        if (window.galiosDenInstance) return;
        gone = true;
        window.location.reload();
      }

      function answered(theirs) {
        var pair = build() + " > " + theirs, tried = "";
        if (theirs === build()) { letIn(); return; }
        try { tried = window.sessionStorage.getItem("galiosden.build"); window.sessionStorage.setItem("galiosden.build", pair); } catch (e) { tried = pair; }
        // A second start did not mend it: without the copy the network answers for everything.
        if (tried === pair) remove(once);
        else again();
      }

      // A newer build that has fully arrived comes in before the game loads.
      function letIn() {
        workers.getRegistration().then(function (r) {
          if (r && r.waiting) r.waiting.postMessage("take over");
          else once();
        }).catch(once);
      }

      workers.addEventListener("controllerchange", again);
      workers.addEventListener("message", function (e) {
        if (e.data === "wait") once();
        else if (e.data && typeof e.data.build === "string") answered(e.data.build);
      });
      if (workers.startMessages) workers.startMessages();
      workers.controller.postMessage("which build");
      setTimeout(once, 3000);
    },

    // The game runs: fetch the copy, or look for a newer build, for the next start.
    keep: function () {
      if (wanted) workers.register("sw.js", { updateViaCache: "none" }).catch(nothing);
    }
  };
})();
