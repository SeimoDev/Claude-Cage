import React, { Component, useEffect, useState } from "react";
import { native, nativeAvailable } from "./api";
import { isWindows } from "./platform.mjs";
import { useTranslation } from "./interface-language.mjs";
import { captionButtons, windowChromeState } from "./window-titlebar-state.mjs";
import "./window-titlebar.css";

const readState = () => windowChromeState(globalThis.window?.cageWindowState);

// Windows draws no caption once the workbench asks for an inline title bar.
// This strip takes its place in the workbench colors: it moves the window
// (app-region: drag), shows the system menu on right click and maximizes on
// double click, while the caption buttons call back into the host.
function InlineTitleBar() {
  const tr = useTranslation();
  const [state, setState] = useState(readState);
  useEffect(() => {
    if (!isWindows || !nativeAvailable()) return undefined;
    let live = true;
    const sync = () => { if (live) setState(readState()); };
    window.addEventListener("cage-window-state", sync);
    native("windowChrome", { inline: true })
      .then(value => { if (live) setState(windowChromeState(value)); })
      .catch(() => { /* An older host keeps its system caption. */ });
    return () => {
      live = false;
      window.removeEventListener("cage-window-state", sync);
    };
  }, []);
  useEffect(() => {
    const root = document.documentElement;
    root.classList.toggle("cage-inline-titlebar", state.inline);
    return () => root.classList.remove("cage-inline-titlebar");
  }, [state.inline]);
  if (!state.inline) return null;
  const control = operation => native("windowControl", { operation }).catch(() => {});
  return (
    <div className="window-titlebar" data-active={state.active} data-maximized={state.maximized}>
      <span className="window-titlebar-title">{state.title}</span>
      <div className="window-controls">
        {captionButtons(state, tr).map(button => (
          <button
            key={button.operation}
            type="button"
            className={button.close ? "window-control window-control-close" : "window-control"}
            aria-label={button.label}
            title={button.label}
            tabIndex={-1}
            onClick={() => control(button.operation)}
          >
            <span aria-hidden="true">{button.glyph}</span>
          </button>
        ))}
      </div>
    </div>
  );
}

// Without the strip the window would have neither caption nor buttons, so a
// rendering failure hands the caption back to Windows.
export class WindowTitleBar extends Component {
  state = { failed: false };
  static getDerivedStateFromError() { return { failed: true }; }
  componentDidCatch() {
    if (nativeAvailable()) native("windowChrome", { inline: false }).catch(() => {});
  }
  render() { return this.state.failed ? null : <InlineTitleBar />; }
}
