// The Windows host publishes window.cageWindowState and fires
// "cage-window-state" whenever the inline title bar, maximize state, focus or
// title changes. Anything missing keeps the system caption.
export function windowChromeState(value) {
  const state = value && typeof value === "object" ? value : {};
  const title = typeof state.title === "string" && state.title.trim() ? state.title.trim() : "Cage";
  return {
    inline: state.inline === true,
    maximized: state.maximized === true,
    active: state.active !== false,
    title,
  };
}

// Segoe Fluent Icons (Windows 11) and Segoe MDL2 Assets (Windows 10) share
// these caption glyphs.
export const captionGlyphs = Object.freeze({
  minimize: "",
  maximize: "",
  restore: "",
  close: "",
});

export function captionButtons(state, tr = text => text) {
  return [
    { operation: "minimize", label: tr("最小化"), glyph: captionGlyphs.minimize },
    state.maximized
      ? { operation: "toggleMaximize", label: tr("向下还原"), glyph: captionGlyphs.restore }
      : { operation: "toggleMaximize", label: tr("最大化"), glyph: captionGlyphs.maximize },
    { operation: "close", label: tr("关闭"), glyph: captionGlyphs.close, close: true },
  ];
}
