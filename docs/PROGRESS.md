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

Next: review desktop visuals against the Mac client. Check theme switching,
input, shutdown and additional DPI scales during interactive testing.
