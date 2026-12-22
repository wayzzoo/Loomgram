# Progress — 2026-12-22

Phase 2 host implementation started. Phase 1 manual input and DPI checks remain open.

- Initialized local Git on main. Fetched the official [pinned engine](UPSTREAM.md)
  without recursive clones. No system installations or account access.
- Windows 11 Pro 26300 x64, i3-1215U, 8 GiB installed, about 23 GiB free disk.
  Git 2.56.1, PowerShell 5.1, Rust and Cargo 1.100.1 GNU, rustup 1.29.4.
- Local shell helpers are ignored. CI checks out the pinned engine directly.
- Initial dev compiler build: 69 seconds, one job, debug symbols
  disabled. `bootstrap.loom` produced a `.loomp` and contract.
- Two headless checks passed: counter taps/reset/Escape and changes to
  realized rows after a simulated scroll through a 1,000-row list.
- Local GNU native build failed; see [known issues](KNOWN_ISSUES.md).
- Provisional [host decision](ARCHITECTURE_DECISION.md). Configured
  [origin](https://github.com/wayzzoo/Loomgram) and a Windows build workflow.
  [Run 51059024622](https://github.com/wayzzoo/Loomgram/actions/runs/51059024622)
  succeeded and published the `loom-window-windows-x64` artifact.
- README now covers the project in English and Russian. Build commands live
  in the development guide.

- Downloaded artifact 17547422519 via nightly.link. Verified its digest
  against GitHub, its engine revision against the checkout and its EXE hash.
  The native window responded and exited with code 0 after six seconds.
  The renderer capture showed Russian and English text, both buttons, the
  initial counter and rows 1–12. See [measurements](PERFORMANCE.md).

- Added the [WinUI host](../src/Loomgram.App) and an optional theme action.
  Three headless tests passed, including the host state and event contract.
  The updated page also rendered in the standalone harness.

- `chats.loom` replaces the counter in the host. The five chats are local
  fixtures. Messages and drafts last only for the lifetime of the page.
  The viewer rendered the list and a detail preview. The runtime test
  verified navigation, unread state, search, draft restoration and local
  submission across a resize. Physical text entry requires the WinUI host.

- The WinUI window requests 1100 × 750 logical pixels, centered and
  constrained to the current monitor work area. Verify on physical displays.

- [Build 51066330897](https://github.com/wayzzoo/Loomgram/actions/runs/51066330897)
  succeeded at `b4a4d08`. Verified artifact 17551032794 against GitHub and
  checked the EXE, presenter and page against SHA256SUMS. The self-contained
  WinUI app launched locally. A window-only capture confirmed both panes,
  search, composer and Cyrillic text in dark mode at 1100 × 750, 96 DPI.

- Imported Telegram macOS composer metrics, motion, date geometry and SVGs.
  Adapted the send component. Chat compilation and the runtime test passed,
  including Unicode emoji insertion. A flattened viewer capture showed the
  date, send icon and emoji picker.
- Both pickers use six SVG paths from TelegramTheme. Click or right-click
  a bubble to choose a local reaction, double-click for a heart. One reaction
  per message is keyed by chat and append-only row index for this demo.
  The runtime test added and removed a heart. Viewer capture verified the
  icons, not physical mouse input. Animated reaction files remain unavailable.
- Added an unbuilt Win2D backdrop experiment with blur and affine scaling.
  The viewer shows a tinted fallback. No desktop capture or HLSL refraction.

- Withdrew the experimental emoji picker and message reactions. The Mac
  reaction bar requires account-provided media; the theme icons are unrelated.
- Ported the text-only folder strip from `chatlist.folders.loom`. Verified
  selection, unread filtering and local chat behavior in the runtime. Captured
  the new page in a separate copy of the `b4a4d08` host at 1100 × 750.
  Compared with the dark `images/tg.png` reference, inactive labels lack
  contrast and badges lack glass. The chat rows, wallpaper, header and
  composer still differ. The old host does not exercise the Win2D code.

- Ported the detailed text row from `chatlist.list.loom` for local chats.
  Verified the two unchanged skin components, 70-point layout, group sender,
  badges and separators in a window capture of the previous WinUI binary
  with the new page. The chat runtime check passed. Compared with the dark
  `images/tg.png` crop, fixture initials, theme colors, type and missing
  media previews still differ. The complete list stops at `telegram:entities`.
  The bottom bar still requires its original media and skin bindings.

- Captured a rounded sidebar, 30-point search capsule and grouped bubble
  corners in the existing Windows host and viewer. The runtime test passed.
  Windows 11 accepted the round-corner preference and dark title bar on the
  preview HWND. The capture confirms the caption color, not the outer window
  clip. The caption color query returned E_INVALIDARG. The new C# calls need
  a rebuild. The separate Windows caption remains unlike the Mac reference.

- Reviewed the owner's sidebar crop against a 96 DPI WinUI capture. Added
  5 points above the first row, increased the timestamp inset and adjusted
  the two-line summary spacing. Kept Segoe UI, reduced heading weight and
  text contrast, and removed overlapping active tab text. Verified the new
  page in the previous host and reran the chat runtime test. These are
  Windows adjustments; other DPI settings and light mode remain unchecked.

- Selected Open Sans from the official skins for Windows. Register the
  app-local collection before creating the presenter. DirectWrite identified
  weights 400 and 600; a WPF sample verified Cyrillic in both faces. Adjusted
  the sidebar to 324 logical pixels for Russian tabs. The page compiled and
  the chat test passed. The previous binary still uses Segoe UI. Verify the
  new host before judging text layout against the macOS screenshot.

- [Run 51079247181](https://github.com/wayzzoo/Loomgram/actions/runs/51079247181)
  built `d8df4d5`. Verified the archive digest and EXE, presenter, page and
  font hashes for artifact 17555908527. DirectWrite found weights 400 and
  600 in the shipped collection. The WinUI app launched, loaded Win2D and
  showed the dark caption, Russian tabs and distinct chat title and preview
  weights in a 1100 × 750 window. Compared with the prior Segoe UI capture.
  The static capture cannot confirm dynamic backdrop processing.

- Recorded the approved visual references and implemented an integrated
  WinUI title bar with a native drag region and DPI-aware caption insets.
  The page compiled. Both chat tests passed, including header clearance at
  five widths from 400 to 1100 with a simulated 138 × 32 caption at 125%.
- [Run 51083956524](https://github.com/wayzzoo/Loomgram/actions/runs/51083956524)
  built `d5d3a04`. Verified archive 17556319631 and all four manifest hashes.
  At 1100 × 750 the separate caption is gone. Compared with the dark Mac
  reference, the chat header is shorter horizontally and centered; Windows
  controls sit on the right. Native hit tests identified the drag region,
  client sidebar and all three buttons. A synthetic caption double-click
  maximized the window; restoring succeeded. Physical dragging, theme control
  access and monitor changes remain untested.

- Applied a 20-DIP Win32 window region to a separate preview of 17556319631
  and captured the updated composer. The blue corner wedge is gone at 96 DPI.
  Region edges are binary; shadow, resizing, DPI changes and automatic reset
  on maximize need a new host build. The native file picker is also unbuilt.
  The local attachment flow stores only a display name. Three chat tests passed.
- Removed the rejected picker and its Unicode fixture. The shared emoji and
  sticker button stays disabled pending the original Mac panel. With explicit
  skin imports, `PickerShell.loom:4` stops on unsupported `.glass`. Rewriting
  isolated skin tone literals as `fromCodepoints` in a scratch copy exposes
  missing `pickerFillInks` in `entertainment.emojies.loom:116` and the `app`
  library in `entertainment.stickers.loom:53`. The host must also supply
  `entertainment.page:` child pages and Telegram sticker media.

- Disabled glass at the owner's request. Removed the backdrop media and
  highlight gradient, disconnected `GlassContents`, and used the unchanged
  desktop-base `RoundedFill` with 24/20 DIP radii. All three chat tests passed.
  Captured `artifacts/opaque-rounded.png` in a copy of the previous WinUI
  host with the region applied externally. The host changes await a rebuild.

- Mounted the original tab bar's single-account layout, plain contact rows
  and empty calls branch in the sidebar. Four chat tests passed including
  narrow contact navigation and draft retention. Captured each tab using
  the previous WinUI binary. Compared with the Mac reference: the bar is
  opaque, icons use static final TGS frames and the badge uses local counts.
  Separate matching Mac captures for contacts and calls are still needed.
  The new call button uses the approved half-height radius. Calls, settings details,
  account data, Lottie playback, menus and reordering remain unavailable.
  See COMPATIBILITY.md for the full document diagnostics.

- Mounted the default settings preference rows and header. Captured the
  dark WinUI list; a matching Mac settings capture remains unavailable.
  The runtime test covers filtering and the appearance event. Set the first
  explicit development version to `0.0.1-alpha` for the next Windows build.

Next: resolve the settings prelude and host bindings. Verify window resizing
and file selection. Check theme switching,
input, shutdown and additional DPI scales during interactive testing.
