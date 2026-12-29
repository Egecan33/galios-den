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

  // The canvas's height in CSS pixels: a phone on its side is under 500.
  GaliosDen_PageHeight: function () {
    var canvas = Module.canvas;
    return (canvas && canvas.clientHeight) || window.innerHeight || 0;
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

  // Samples of whatever framebuffer is bound now (the scene's target, right after the camera drew); -1 without a context.
  GaliosDen_BoundSamples: function () {
    try {
      var gl = typeof GLctx !== "undefined" ? GLctx : null;
      return gl ? gl.getParameter(gl.SAMPLES) | 0 : -1;
    } catch (e) {
      return -1;
    }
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
        // Vertex and fragment float precision as range/bits for low, medium, high: "127/23".
        var precision = function (stage) {
          return [gl.LOW_FLOAT, gl.MEDIUM_FLOAT, gl.HIGH_FLOAT].map(function (kind) {
            var f = gl.getShaderPrecisionFormat(stage, kind);
            return f ? f.rangeMax + "/" + f.precision : "?";
          }).join(" ");
        };
        parts.push("vprec=" + precision(gl.VERTEX_SHADER));
        parts.push("fprec=" + precision(gl.FRAGMENT_SHADER));
        // Depth and stencil bits of the screen's own framebuffer, read only while it is the one bound
        // (nothing here changes the game's bindings) and kept once known.
        if (!window.galiosDenScreenBits && !gl.getParameter(gl.FRAMEBUFFER_BINDING)) {
          window.galiosDenScreenBits = gl.getParameter(gl.DEPTH_BITS) + "/" + gl.getParameter(gl.STENCIL_BITS);
        }
        parts.push("screenbits=" + (window.galiosDenScreenBits || "?"));
        // The game's own target, when one is bound as this runs: its depth bits and samples.
        if (gl.getParameter(gl.FRAMEBUFFER_BINDING)) {
          try {
            var point = gl.DEPTH_STENCIL_ATTACHMENT;
            var type = gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER, point, gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE);
            if (type === gl.NONE) point = gl.DEPTH_ATTACHMENT;
            var depthBits = gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER, point, gl.FRAMEBUFFER_ATTACHMENT_DEPTH_SIZE);
            window.galiosDenTargetBits = depthBits + " bits, " + gl.getParameter(gl.SAMPLES) + " samples";
          } catch (e) {}
        }
        parts.push("targetbits=" + (window.galiosDenTargetBits || "none seen"));
        var fit = window.galiosDenCanvas;
        if (fit) {
          parts.push("canvas=" + fit.mode + " ratio " + Number(fit.ratio).toFixed(2) + (fit.stepped ? " (stepped down)" : ""));
          parts.push("fps=" + (fit.fps || "?"));
        }
        if (canvas) parts.push("size=" + canvas.width + "x" + canvas.height);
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
  // before the browser can drop them. The game stops drawing in a hidden page
  // but the browser would play its sound on, so the sound's clock stops too
  // and goes on when the page is back.
  GaliosDen_WatchPage: function (hidden, shown) {
    var away = false;   // the page is out of sight
    var silent = false; // the game was told so and not yet that it is back
    var watched = null;
    var tellShown = function () {
      if (away || !silent) return;
      silent = false;
      try {
        {{{ makeDynCall('v', 'shown') }}}();
      } catch (e) {}
    };
    // Unity's own audio context, once it has one.
    var audio = function () {
      try {
        var context = typeof WEBAudio !== "undefined" && WEBAudio.audioContext ? WEBAudio.audioContext : null;
        if (context && context !== watched && context.addEventListener) {
          watched = context;
          context.addEventListener("statechange", function () {
            if (context.state === "running") tellShown();
          });
        }
        return context;
      } catch (e) {
        return null;
      }
    };
    var hide = function () {
      away = true;
      silent = true;
      try {
        {{{ makeDynCall('v', 'hidden') }}}();
      } catch (e) {}
      try {
        var context = audio();
        if (context && context.state === "running") {
          var resting = context.suspend();
          if (resting && resting["catch"]) resting["catch"](function () {});
        }
      } catch (e) {}
      try {
        if (typeof FS !== "undefined" && FS.syncfs) FS.syncfs(false, function () {});
      } catch (e) {}
    };
    // The sound's clock first, then the game: a voice taken up before the clock runs would skip what it missed.
    var wake = function () {
      if (away || !silent) return;
      var context = audio();
      if (!context || context.state === "running" || context.state === "closed") {
        tellShown();
        return;
      }
      try {
        var waking = context.resume();
        if (waking && waking["catch"]) waking["catch"](function () {});
      } catch (e) {}
    };
    var show = function () {
      if (!away) return;
      away = false;
      wake();
    };
    document.addEventListener("visibilitychange", function () {
      if (document.visibilityState === "hidden") hide(); else show();
    });
    window.addEventListener("pagehide", hide);
    window.addEventListener("pageshow", function () {
      if (document.visibilityState !== "hidden") show();
    });
    // An iPhone gives the sound back only to a touch after a lock or a call.
    window.addEventListener("pointerup", wake, true);
    window.addEventListener("touchend", wake, true);
  },

  GaliosDen_RunEnded: function (json) {
    try {
      window.dispatchEvent(new CustomEvent("galiosden-run", { detail: JSON.parse(UTF8ToString(json)) }));
    } catch (e) {}
  },

  GaliosDen_Publish: function (json) {
    try {
      window.galiosDen = JSON.parse(UTF8ToString(json));
    } catch (e) {
      window.galiosDen = { error: String(e) };
    }
  }
});
