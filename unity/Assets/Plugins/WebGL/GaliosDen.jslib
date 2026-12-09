mergeInto(LibraryManager.library, {
  // The text language, for the next loading screen (the page reads galiosden.lang before the game starts).
  GaliosDen_RememberLanguage: function (code) {
    try { window.localStorage.setItem("galiosden.lang", UTF8ToString(code)); } catch (e) {}
  },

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

  // Facts about the page's WebGL context for the ?gfx=info line, as "key=value;..." text:
  // the fragment shader's float precision bits, the pixel ratios, the context's antialias and samples.
  GaliosDen_GfxInfo: function () {
    var parts = [];
    try {
      var gl = typeof GLctx !== "undefined" ? GLctx : null;
      var canvas = Module.canvas;
      parts.push("dpr=" + (window.devicePixelRatio || 1).toFixed(2));
      if (canvas && canvas.clientWidth > 0) parts.push("backing=" + (canvas.width / canvas.clientWidth).toFixed(2));
      if (gl) {
        var bits = function (kind) {
          var f = gl.getShaderPrecisionFormat(gl.FRAGMENT_SHADER, kind);
          return f ? String(f.precision) : "?";
        };
        parts.push("low=" + bits(gl.LOW_FLOAT));
        parts.push("med=" + bits(gl.MEDIUM_FLOAT));
        parts.push("high=" + bits(gl.HIGH_FLOAT));
        var attributes = gl.getContextAttributes();
        parts.push("aa=" + (attributes && attributes.antialias ? "on" : "off"));
        parts.push("samples=" + gl.getParameter(gl.SAMPLES));
        var debug = gl.getExtension("WEBGL_debug_renderer_info");
        if (debug) parts.push("renderer=" + String(gl.getParameter(debug.UNMASKED_RENDERER_WEBGL)).replace(/[;=]/g, " "));
      }
    } catch (e) {
      parts.push("error=" + String(e).replace(/[;=]/g, " "));
    }
    var text = parts.join(";");
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },

  // The tab is hidden or the page is going away (a phone may never give it
  // back): the game writes what it holds, then the saves go to IndexedDB
  // before the browser can drop them.
  GaliosDen_WatchPage: function (callback) {
    var flush = function () {
      try {
        {{{ makeDynCall('v', 'callback') }}}();
      } catch (e) {}
      try {
        if (typeof FS !== "undefined" && FS.syncfs) FS.syncfs(false, function () {});
      } catch (e) {}
    };
    document.addEventListener("visibilitychange", function () {
      if (document.visibilityState === "hidden") flush();
    });
    window.addEventListener("pagehide", flush);
  },

  GaliosDen_Publish: function (json) {
    try {
      window.galiosDen = JSON.parse(UTF8ToString(json));
    } catch (e) {
      window.galiosDen = { error: String(e) };
    }
  }
});
