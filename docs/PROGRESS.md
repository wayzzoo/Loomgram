# Progress — 2026-12-22

Phase 0 baseline established; Phase 1 in progress. v0.0.1 is open.

- Initialized local Git on main. Fetched the official [pinned engine](UPSTREAM.md)
  without recursive clones. No system installations or account access.
- Windows 11 Pro 26300 x64, i3-1215U, 8 GiB installed, about 23 GiB free disk.
  Git 2.56.1, PowerShell 5.1, Rust and Cargo 1.100.1 GNU, rustup 1.29.4.
- `check-env.ps1`, `bootstrap.ps1`, `build.ps1` and `test.ps1` succeeded
  locally. Initial dev compiler build: 69 seconds, one job, debug symbols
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

Next: verify physical clicks, Escape, scrolling, animation, resizing and DPI
before marking v0.0.1 complete.
