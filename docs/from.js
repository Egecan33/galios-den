// Gabalio's Den: hands on to the game where a visit to this page came from, so that a player who
// arrives here from LinkedIn is not counted as one from this site. Nothing is stored or sent from here:
// the links on the page get "?from=", and count.js on the game's page reads it.
(function () {
  "use strict";
  var from = new URLSearchParams(window.location.search).get("from") || "";
  if (!from) {
    var host = "";
    try { host = new URL(document.referrer).hostname; } catch (e) {}
    if (host === window.location.hostname) return;
    from = host || "direct";
  }

  document.querySelectorAll("a[href]").forEach(function (link) {
    var to = new URL(link.href);
    if (to.origin !== window.location.origin || !/\/(play|trailer)?\/?$/.test(to.pathname)) return;
    to.searchParams.set("from", from.slice(0, 40));
    link.href = to.href;
  });
})();
