mergeInto(LibraryManager.library, {
  GaliosDen_Query: function () {
    var query = window.location.search || "";
    var size = lengthBytesUTF8(query) + 1;
    var buffer = _malloc(size);
    stringToUTF8(query, buffer, size);
    return buffer;
  },

  GaliosDen_PrefersReducedMotion: function () {
    return window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches ? 1 : 0;
  },

  GaliosDen_Publish: function (json) {
    try {
      window.galiosDen = JSON.parse(UTF8ToString(json));
    } catch (e) {
      window.galiosDen = { error: String(e) };
    }
  }
});
