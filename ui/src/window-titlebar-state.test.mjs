import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { captionButtons, captionGlyphs, windowChromeState } from "./window-titlebar-state.mjs";

test("missing or malformed host state keeps the system caption", () => {
  for (const value of [undefined, null, "inline", 1, [], {}, { inline: "true" }, { inline: 1 }]) {
    assert.deepEqual(windowChromeState(value), { inline: false, maximized: false, active: true, title: "Cage" });
  }
});

test("host state is normalized for the inline title bar", () => {
  assert.deepEqual(
    windowChromeState({ inline: true, maximized: true, active: false, title: "  Cage（更新待完成）  " }),
    { inline: true, maximized: true, active: false, title: "Cage（更新待完成）" },
  );
  assert.equal(windowChromeState({ inline: true, title: "   " }).title, "Cage");
  assert.equal(windowChromeState({ inline: true, active: "no" }).active, true);
});

test("caption buttons follow the maximize state", () => {
  const tr = text => `[${text}]`;
  const restored = captionButtons({ maximized: false }, tr);
  assert.deepEqual(restored.map(button => button.operation), ["minimize", "toggleMaximize", "close"]);
  assert.deepEqual(restored.map(button => button.label), ["[最小化]", "[最大化]", "[关闭]"]);
  assert.equal(restored[1].glyph, captionGlyphs.maximize);
  const maximized = captionButtons({ maximized: true }, tr);
  assert.equal(maximized[1].label, "[向下还原]");
  assert.equal(maximized[1].glyph, captionGlyphs.restore);
  assert.equal(maximized.filter(button => button.close).length, 1);
});

test("window control operations match the Windows host", () => {
  const host = readFileSync(new URL("../../desktop/windows/MainWindow.cs", import.meta.url), "utf8");
  for (const operation of new Set(captionButtons({}).map(button => button.operation))) {
    assert.match(host, new RegExp(`case "${operation}":`), `host handles ${operation}`);
  }
  assert.match(host, /case "windowChrome":/);
  assert.match(host, /window\.cageWindowState = /);
  assert.match(host, /'cage-window-state'/);
});

test("inline title bar keeps fixed overlays and full-height screens below it", () => {
  // Top-level rule only: media queries indent their copies.
  const rule = (file, selector) => {
    const css = readFileSync(new URL(file, import.meta.url), "utf8");
    const escaped = selector.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
    return css.match(new RegExp(`^${escaped} \\{([^}]*)\\}`, "m"))?.[1] ?? "";
  };
  for (const [file, selector] of [["./style.css", ".modal-scrim"], ["./style.css", ".settings-page"], ["./host-approval-modal.css", ".host-approval-scrim"]]) {
    assert.match(rule(file, selector), /inset: var\(--window-titlebar-height, 0px\) 0 0;/, `${selector} starts below the title bar`);
  }
  for (const [file, selector] of [["./style.css", ".app"], ["./style.css", ".boot-screen"], ["./account.css", ".account-gate"], ["./remote-hosts.css", ".client-shell"]]) {
    assert.match(rule(file, selector), /calc\(100d?vh - var\(--window-titlebar-height, 0px\)\)/, `${selector} leaves room for the title bar`);
  }
});
