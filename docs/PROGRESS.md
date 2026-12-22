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
- Local GNU native build failed; see [known issues](KNOWN_ISSUES.md). No native
  capture, physical input test, FPS, startup or app memory measurements.
- Provisional [host decision](ARCHITECTURE_DECISION.md). Configured
  [origin](https://github.com/wayzzoo/Loomgram) and a Windows build workflow.
  [Run 51059024622](https://github.com/wayzzoo/Loomgram/actions/runs/51059024622)
  succeeded and published the `loom-window-windows-x64` artifact.
- README now covers the project in English and Russian. Build commands live
  in the development guide.

Next: verify the downloaded harness against its revision and checksum
and run the [native checks](DEVELOPMENT.md).
