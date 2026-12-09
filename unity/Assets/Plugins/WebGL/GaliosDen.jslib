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

  // A phone or tablet: the main pointer is a finger and nothing hovers.
  GaliosDen_TouchFirst: function () {
    try {
      var coarse = window.matchMedia && window.matchMedia("(pointer: coarse)").matches;
      var hovers = window.matchMedia && window.matchMedia("(hover: hover)").matches;
      return coarse && !hovers && navigator.maxTouchPoints > 0 ? 1 : 0;
    } catch (e) {
      return 0;
    }
  },

  // The page's own text prompt, for typing on touch devices. Returns a null
  // string when the player cancels (the game then keeps what it had).
  GaliosDen_Prompt: function (title, current) {
    var answer = null;
    try {
      answer = window.prompt(UTF8ToString(title), UTF8ToString(current));
    } catch (e) {
      answer = null;
    }
    if (answer === null || answer === undefined) return 0;
    answer = String(answer).slice(0, 64);
    var size = lengthBytesUTF8(answer) + 1;
    var buffer = _malloc(size);
    stringToUTF8(answer, buffer, size);
    return buffer;
  },

  GaliosDen_Publish: function (json) {
    try {
      window.galiosDen = JSON.parse(UTF8ToString(json));
    } catch (e) {
      window.galiosDen = { error: String(e) };
    }
  }
});
