mergeInto(LibraryManager.library, {
  // Two tabs, one save (see SaveTabs.cs). Each write stamps localStorage; a tab
  // that no longer knows the latest stamp holds an older family. Without
  // localStorage (a private window) nothing is watched and the game saves as before.
  GaliosDen_WatchSave: function (key) {
    var name = "galiosden.tab." + UTF8ToString(key);
    var first = !window.galiosDenTabs;
    var known = window.galiosDenTabs = window.galiosDenTabs || {};
    try {
      known[name] = window.localStorage.getItem(name) || "";
    } catch (e) {
      return;
    }
    if (!first) return;
    var back = function () {
      if (document.visibilityState === "hidden") return;
      try {
        for (var each in known) {
          var latest = window.localStorage.getItem(each);
          if (latest && latest !== known[each]) {
            window.location.reload();
            return;
          }
        }
      } catch (e) {}
    };
    document.addEventListener("visibilitychange", back);
    window.addEventListener("focus", back);
  },

  GaliosDen_SaveOutdated: function (key) {
    try {
      var name = "galiosden.tab." + UTF8ToString(key);
      var known = window.galiosDenTabs;
      var latest = window.localStorage.getItem(name);
      return known && name in known && latest && latest !== known[name] ? 1 : 0;
    } catch (e) {
      return 0;
    }
  },

  GaliosDen_ClaimSave: function (key) {
    try {
      var name = "galiosden.tab." + UTF8ToString(key);
      var stamp = Date.now() + "." + Math.floor(Math.random() * 1000000000);
      window.localStorage.setItem(name, stamp);
      if (window.galiosDenTabs) window.galiosDenTabs[name] = stamp;
    } catch (e) {}
  },

  // Notes that must be kept even while the page closes (see PageNotes.cs):
  // IndexedDB, where the save lives, writes too late for that.
  GaliosDen_ReadNote: function (key) {
    var text = "";
    try {
      text = window.localStorage.getItem(UTF8ToString(key)) || "";
    } catch (e) {}
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },

  GaliosDen_WriteNote: function (key, text) {
    try {
      var name = UTF8ToString(key), value = UTF8ToString(text);
      if (value) window.localStorage.setItem(name, value);
      else window.localStorage.removeItem(name);
    } catch (e) {}
  }
});
