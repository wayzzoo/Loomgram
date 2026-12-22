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

- [Run 51092378807](https://github.com/wayzzoo/Loomgram/actions/runs/51092378807)
  built `0.0.1-alpha+5fcc1db`. Verified artifact 17560768227 and its manifest,
  launched the EXE, and confirmed native caption hit tests, maximize and restore.
  PrintWindow shows light strips along the resize borders. Verify whether
  these appear on screen before judging the rounded window.

- Confirmed visible gray strips from the extra resize regions. Removed them
  and applied the new clip to a separate running alpha window. The strips
  disappeared; hit tests showed the previous resize targets lay outside the
  clip. Added internal 5-DIP WinUI border regions for the sides and bottom.
  Rebuild and verify resizing before shipping this change.

- The owner's desktop capture still showed an outer frame after clipping.
  Removed custom window regions and resize strips. Use Windows 11 rounding
  and no DWM border color. Only the sidebar's inner corners have a Loom radius.
  In a separate pre-region WinUI host, DWM excluded 7 pixels per side and
  bottom from the visible bounds and hit tests retained native resizing.
  Four chat tests passed. Rebuild the current host and check on the desktop;
  PrintWindow alone does not capture the outer composition.

- Imported pinned AuthUI pages and desktop skin sources. Only the loading
  page compiles with its standard prelude branch. See COMPATIBILITY.md.
  No login screen was mounted or previewed.
- Added an inactive TDLib JSON C API adapter and authorization state handler
  for phone, QR updates, Telegram/SMS codes and passwords. The modern C ABI
  avoids a C++/CLI bridge; JSON conversion costs remain unmeasured. Checked
  constructor names against `td_api.tl` at the TDLib pin. A single worker
  must pump `Receive` until closed, including after requesting shutdown.
  No worker, API credential provisioning or UI binding is active. The app
  still launches only local fixtures. No account or network login was used.
- Tested Windows current-user DPAPI database key persistence and missing-key
  rejection under a temporary project directory with Windows PowerShell.
  Development and release profiles have separate roots. This protects the
  database key only, not downloaded files. The .NET 10 SDK and a verified
  x64 `tdjson.dll` are absent locally. The new package restore, full C#
  compilation, TDLib lifecycle and live authorization remain unverified.

- Prepared a separate `tests/TdProbe` executable for a single pre-login
  `getCountryCode` request against production DCs in a disposable profile.
  The local DPAPI file uses the documented Telegram Desktop test sample;
  verified its round trip and Git exclusion. No credentials in the project
  or deployment package. The app still requires its own API registration.
  No probe compilation, network request to Telegram or account login yet.
  A successful pre-login response would not verify login eligibility.

- Started [TDLib probe run 51099860911](https://github.com/wayzzoo/Loomgram/actions/runs/51099860911)
  on the separate `td-probe` branch at `a8bff42`. CI builds the pinned
  Windows library and starts the standalone probe offline without credentials.
  Prepared an ignored PowerShell helper for the owner's existing API pair,
  tested with synthetic values only. Native build and connectivity pending.

- Run 51099860911 succeeded. Verified artifact `17568637004`, its TDLib pin
  and runtime checksums. The standalone probe passed offline startup and
  shutdown, then received a production `getCountryCode` response using the
  owner's local DPAPI configuration. This checks pre-login connectivity only.
  No account login, code request or chat access occurred. The WinUI app
  remains disconnected.

- Added a standalone login mode to the WinUI host. A single TDLib worker
  requests QR authentication and handles a password challenge. Successful
  authorization closes the login window and TDLib; no live chat UI yet.
  The adapted QR and password branches compile. A synthetic Loom test passed
  for navigation, field clearing and submission locking. Native build, QR
  decoding, visual comparison and the live account flow remain unverified.

- [Run 51118231421](https://github.com/wayzzoo/Loomgram/actions/runs/51118231421)
  targets the login-only commit `e2ee27b` on `auth-winui`. It does not
  contain the subsequent local chat integration. The WinUI build failed
  at `AuthMedia.cs:148` because `IBuffer.AsStream()` needs the
  `System.Runtime.InteropServices.WindowsRuntime` namespace. Added the import
  for the follow-up build.
- Local changes keep TDLib running after authorization and open the existing
  chat document in read-only mode. `updateChatFolders` supplies folder order,
  `loadChats` and position updates supply ordered rows in pages of 100, and
  `getChatHistory` requests up to 50 recent messages for the selected chat.
  The host handles text, captions, media labels, edits and deletion updates.
  No send, read receipts, full media, archive or older history yet. Search
  covers loaded titles. The fixture launch path stays separate.
- Compiled `chats.loom` and passed five local runtime checks, including a
  fourth folder, a negative chat ID and stale history rejection. The C#
  integration has not been exercised with an account. The owner approved a
  new Windows build on `auth-winui` with the chat integration and native
  Windows corners. Updating the compiled page alone cannot add the TDLib
  handlers to an existing executable.

Next: verify the WinUI login preview and resolve the remaining original
AuthUI dependencies. Verify window resizing
and file selection. Check theme switching,
input, shutdown and additional DPI scales during interactive testing.
