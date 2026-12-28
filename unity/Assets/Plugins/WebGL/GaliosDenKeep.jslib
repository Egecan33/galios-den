// What leaves the game and comes back (DeviceFiles.cs, WebDevice.cs): the clipboard, files and the share sheet.
// Some browsers give these only to a tap on the page itself, and the game's buttons are drawn in a canvas. Then
// the page shows a small card with a real button. Nothing here runs without the player asking, and nothing is sent.
var GaliosDenKeepLibrary = {
  $GaliosDenKeep: {
    // The results of DeviceResult.
    FAILED: 0, CANCELLED: 1, DONE: 2, SHARED: 3,
    callback: 0,
    card: null,

    answer: function (call, result, text) {
      var buffer = 0;
      if (text) {
        var size = lengthBytesUTF8(text) + 1;
        buffer = _malloc(size);
        stringToUTF8(text, buffer, size);
      }
      var callback = GaliosDenKeep.callback;
      {{{ makeDynCall('viii', 'callback') }}}(call, result, buffer);
      if (buffer) _free(buffer);
    },

    // A picture can go to the system's share sheet.
    shares: function () {
      try {
        var probe = new File([new Uint8Array(1)], "a.jpg", { type: "image/jpeg" });
        return !!(navigator.share && navigator.canShare && navigator.canShare({ files: [probe] }));
      } catch (e) {
        return false;
      }
    },

    // Safari, and every browser on an iPhone or iPad (the same engine), clears a site's data after seven days
    // without a visit. A game on the home screen is not a site any more and keeps its own.
    forgets: function () {
      try {
        var ua = navigator.userAgent || "";
        var home = navigator.standalone === true || (window.matchMedia && window.matchMedia("(display-mode: standalone)").matches);
        if (home) return false;
        var chromium = /Chrome\/|Chromium|Android|Edg\/|OPR\//.test(ua); // on an iPhone these say CriOS, EdgiOS, OPT
        // An iPad calls itself a Mac; no Mac has a touch screen.
        var pad = /iPhone|iPad|iPod/.test(ua) || (!chromium && /Macintosh/.test(ua) && navigator.maxTouchPoints > 1);
        var safari = !chromium && /Safari\//.test(ua) && /Version\//.test(ua);
        return pad || safari;
      } catch (e) {
        return false;
      }
    },

    download: function (name, blob) {
      var link = document.createElement("a");
      var url = URL.createObjectURL(blob);
      link.href = url;
      link.download = name;
      link.style.display = "none";
      document.body.appendChild(link);
      link.click();
      setTimeout(function () {
        link.remove();
        URL.revokeObjectURL(url);
      }, 60000);
    },

    // The page's own card: a title, a line, an optional text field, one gold button and a way out.
    show: function (words, field, pressed, closed) {
      GaliosDenKeep.hide();
      var root = document.createElement("div");
      root.id = "galiosden-card";
      root.setAttribute("role", "dialog");
      root.setAttribute("aria-modal", "true");
      root.setAttribute("aria-label", words.title);
      root.style.cssText = "position:fixed;inset:0;z-index:50;display:flex;align-items:center;justify-content:center;padding:16px;" +
        "background:rgba(8,5,14,.82);touch-action:auto;font:17px/1.45 Georgia,'Times New Roman',serif;color:#f3e9d2;text-align:center";
      var panel = document.createElement("div");
      panel.style.cssText = "box-sizing:border-box;width:100%;max-width:400px;max-height:100%;overflow:auto;padding:22px 20px 20px;border:1px solid #a8781f;" +
        "border-radius:14px;background:linear-gradient(#2b2139,#0f0b16)";
      var title = document.createElement("div");
      title.textContent = words.title;
      title.style.cssText = "font-size:21px;letter-spacing:.06em;color:#e8c467;margin-bottom:10px";
      var body = document.createElement("div");
      body.textContent = words.body;
      body.style.cssText = "margin-bottom:14px";
      panel.appendChild(title);
      panel.appendChild(body);
      if (field) {
        field.setAttribute("aria-label", words.title);
        field.setAttribute("autocomplete", "off");
        field.setAttribute("autocapitalize", "off");
        field.spellcheck = false;
        field.rows = 4;
        field.style.cssText = "box-sizing:border-box;width:100%;padding:10px;margin-bottom:14px;border:1px solid #a8781f;border-radius:8px;resize:none;" +
          "background:#0b0711;color:#f3e9d2;font:16px/1.35 ui-monospace,Menlo,monospace;-webkit-user-select:text;user-select:text;touch-action:auto";
        panel.appendChild(field);
      }
      var button = function (text, gold, run) {
        var b = document.createElement("button");
        b.type = "button";
        b.textContent = text;
        b.style.cssText = "display:block;box-sizing:border-box;width:100%;min-height:48px;margin-top:10px;border-radius:24px;cursor:pointer;" +
          "font:600 17px Georgia,'Times New Roman',serif;letter-spacing:.05em;" +
          (gold ? "border:0;background:linear-gradient(#f2d78a,#b98a2e);color:#2b1a07" : "border:1px solid #a8781f;background:#221a2e;color:#f3e9d2");
        b.addEventListener("click", run);
        panel.appendChild(b);
        return b;
      };
      var main = button(words.yes, true, function () { pressed(); });
      button(words.no, false, function () {
        GaliosDenKeep.hide();
        closed();
      });
      root.appendChild(panel);
      // The keys pressed here belong to the card.
      ["keydown", "keyup", "keypress"].forEach(function (kind) {
        root.addEventListener(kind, function (e) {
          e.stopPropagation();
          if (kind === "keydown" && e.key === "Escape") {
            GaliosDenKeep.hide();
            closed();
          }
        });
      });
      document.body.appendChild(root);
      GaliosDenKeep.card = { root: root, closed: closed };
      (field || main).focus();
    },

    hide: function () {
      if (!GaliosDenKeep.card) return;
      GaliosDenKeep.card.root.remove();
      GaliosDenKeep.card = null;
      var canvas = document.querySelector("canvas");
      if (canvas) canvas.focus();
    },

    words: function (title, body, yes, no) {
      return { title: UTF8ToString(title), body: UTF8ToString(body), yes: UTF8ToString(yes), no: UTF8ToString(no) };
    },

    // Asks for one text file; must run in a tap the browser still counts.
    pick: function (call) {
      var input = document.createElement("input");
      input.type = "file";
      input.accept = ".txt,text/plain";
      input.id = "galiosden-file";
      input.style.display = "none";
      document.body.appendChild(input);
      input.addEventListener("cancel", function () {
        input.remove();
        GaliosDenKeep.answer(call, GaliosDenKeep.CANCELLED, "");
      });
      input.addEventListener("change", function () {
        var file = input.files && input.files[0];
        input.remove();
        // No house comes near this size: a film chosen by mistake is not read into memory.
        if (!file || file.size > 32 * 1024 * 1024) {
          GaliosDenKeep.answer(call, file ? GaliosDenKeep.DONE : GaliosDenKeep.CANCELLED, "");
          return;
        }
        var reader = new FileReader();
        reader.onload = function () { GaliosDenKeep.answer(call, GaliosDenKeep.DONE, String(reader.result || "")); };
        reader.onerror = function () { GaliosDenKeep.answer(call, GaliosDenKeep.FAILED, ""); };
        reader.readAsText(file);
      });
      input.click();
    }
  },

  // Returns what this browser does: 1 it shares pictures, 2 it forgets a site after a week.
  GaliosDen_DeviceStart: function (callback) {
    GaliosDenKeep.callback = callback;
    return (GaliosDenKeep.shares() ? 1 : 0) | (GaliosDenKeep.forgets() ? 2 : 0);
  },

  GaliosDen_DeviceCopy: function (call, textPtr, title, body, yes, no) {
    var text = UTF8ToString(textPtr);
    var words = GaliosDenKeep.words(title, body, yes, no);
    var byHand = function () {
      var field = document.createElement("textarea");
      field.readOnly = true;
      field.value = text;
      GaliosDenKeep.show(words, field, function () {
        field.focus();
        field.setSelectionRange(0, text.length);
        var finish = function (ok) {
          if (!ok) return; // the text stays marked: the player's own "copy" still works
          GaliosDenKeep.hide();
          GaliosDenKeep.answer(call, GaliosDenKeep.DONE, "");
        };
        var old = function () {
          try { finish(document.execCommand("copy")); } catch (e) {}
        };
        if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(text).then(function () { finish(true); }, old);
        else old();
      }, function () { GaliosDenKeep.answer(call, GaliosDenKeep.CANCELLED, ""); });
    };
    try {
      navigator.clipboard.writeText(text).then(function () { GaliosDenKeep.answer(call, GaliosDenKeep.DONE, ""); }, byHand);
    } catch (e) {
      byHand();
    }
  },

  GaliosDen_DevicePaste: function (call, title, body, yes, no) {
    var field = document.createElement("textarea");
    var over = false;
    var take = function (text) {
      if (over || !text || !text.trim()) return;
      over = true;
      GaliosDenKeep.hide();
      GaliosDenKeep.answer(call, GaliosDenKeep.DONE, text);
    };
    // A paste into the field is the whole answer; no second button to find.
    field.addEventListener("paste", function () { setTimeout(function () { take(field.value); }, 0); });
    GaliosDenKeep.show(GaliosDenKeep.words(title, body, yes, no), field, function () {
      if (field.value.trim()) {
        take(field.value);
        return;
      }
      field.focus();
      try { navigator.clipboard.readText().then(take, function () { field.focus(); }); } catch (e) {}
    }, function () {
      over = true;
      GaliosDenKeep.answer(call, GaliosDenKeep.CANCELLED, "");
    });
  },

  GaliosDen_DeviceSaveText: function (call, name, text) {
    try {
      GaliosDenKeep.download(UTF8ToString(name), new Blob([UTF8ToString(text)], { type: "text/plain;charset=utf-8" }));
      GaliosDenKeep.answer(call, GaliosDenKeep.DONE, "");
    } catch (e) {
      GaliosDenKeep.answer(call, GaliosDenKeep.FAILED, "");
    }
  },

  GaliosDen_DeviceOpenText: function (call, title, body, yes, no) {
    // Safari opens the file list only inside the tap itself; the others remember a tap for a moment.
    var apple = /AppleWebKit/.test(navigator.userAgent) && !/Chrome|Chromium|Android/.test(navigator.userAgent);
    if (!apple && navigator.userActivation && navigator.userActivation.isActive) {
      GaliosDenKeep.pick(call);
      return;
    }
    GaliosDenKeep.show(GaliosDenKeep.words(title, body, yes, no), null, function () {
      GaliosDenKeep.hide();
      GaliosDenKeep.pick(call);
    }, function () { GaliosDenKeep.answer(call, GaliosDenKeep.CANCELLED, ""); });
  },

  GaliosDen_DeviceSendPicture: function (call, namePtr, data, length, title, body, yes, no) {
    var name = UTF8ToString(namePtr);
    var file = new File([HEAPU8.slice(data, data + length)], name, { type: "image/jpeg" });
    var words = GaliosDenKeep.words(title, body, yes, no);
    var save = function () {
      try {
        GaliosDenKeep.download(name, file);
        GaliosDenKeep.answer(call, GaliosDenKeep.DONE, "");
      } catch (e) {
        GaliosDenKeep.answer(call, GaliosDenKeep.FAILED, "");
      }
    };
    if (!GaliosDenKeep.shares()) {
      save();
      return;
    }
    var share = function (again) {
      navigator.share({ files: [file] }).then(function () {
        GaliosDenKeep.answer(call, GaliosDenKeep.SHARED, "");
      }, function (e) {
        if (e && e.name === "AbortError") GaliosDenKeep.answer(call, GaliosDenKeep.CANCELLED, "");
        else if (e && e.name === "NotAllowedError" && !again) {
          GaliosDenKeep.show(words, null, function () {
            GaliosDenKeep.hide();
            share(true);
          }, function () { GaliosDenKeep.answer(call, GaliosDenKeep.CANCELLED, ""); });
        }
        else save();
      });
    };
    share(false);
  },

  GaliosDen_DeviceKeep: function () {
    try {
      var storage = navigator.storage;
      if (!storage || !storage.persist || !storage.persisted) return;
      storage.persisted().then(function (kept) {
        if (kept) return true;
        // Firefox asks the player: once is enough. The others decide by themselves, so asking again costs nothing.
        if (/Firefox/.test(navigator.userAgent)) {
          if (window.localStorage.getItem("galiosden.keep")) return false;
          window.localStorage.setItem("galiosden.keep", "asked");
        }
        return storage.persist();
      }).then(function (kept) {
        window.galiosDenKept = kept;
      }, function () {});
    } catch (e) {}
  }
};
autoAddDeps(GaliosDenKeepLibrary, "$GaliosDenKeep");
mergeInto(LibraryManager.library, GaliosDenKeepLibrary);
