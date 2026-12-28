mergeInto(LibraryManager.library, {
  // The pad in use, through the browser's Gamepad API: fills six floats (the buttons as a bit mask in the
  // standard order, the left stick, the right stick, the make) and returns 1, or returns 0 with no pad.
  // With more than one, the one touched last is in use. A browser shows a pad only after a button on it was pressed.
  GaliosDen_ReadPad: function (into) {
    var pads;
    try {
      pads = navigator.getGamepads ? navigator.getGamepads() : null;
    } catch (e) {
      return 0; // the page is in a frame that may not use pads
    }
    if (!pads) return 0;
    var best = null;
    for (var i = 0; i < pads.length; i++) {
      var pad = pads[i];
      if (!pad || !pad.connected || !pad.buttons || pad.buttons.length < 10) continue;
      if (pad.mapping !== "standard" && best) continue;
      if (!best || (best.mapping !== "standard" && pad.mapping === "standard") || pad.timestamp > best.timestamp) best = pad;
    }
    if (!best) return 0;
    var mask = 0;
    for (var b = 0; b < 16 && b < best.buttons.length; b++) {
      var button = best.buttons[b];
      if (button && (button.pressed || button.value > 0.5)) mask |= 1 << b;
    }
    var axes = best.axes || [];
    var id = String(best.id || "").toLowerCase();
    var make = 0;
    if (/054c|dualshock|dualsense|playstation|sony/.test(id) || (/wireless controller/.test(id) && !/xbox/.test(id))) make = 1;
    else if (/057e|nintendo|pro controller|joy-con/.test(id)) make = 2;
    var at = into >> 2;
    HEAPF32[at] = mask;
    HEAPF32[at + 1] = axes[0] || 0;
    HEAPF32[at + 2] = axes[1] || 0;
    HEAPF32[at + 3] = axes[2] || 0;
    HEAPF32[at + 4] = axes[3] || 0;
    HEAPF32[at + 5] = make;
    return 1;
  },
});
