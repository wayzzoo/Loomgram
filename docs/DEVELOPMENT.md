# Development

Use Windows x64, Windows PowerShell 5.1, recent Git with `clone --revision`
and Rust 1.100.1 (tested GNU host). From the repository root:

```powershell
.\scripts\check-env.ps1
.\scripts\bootstrap.ps1
.\scripts\build.ps1
.\scripts\test.ps1
```

Bootstrap downloads one pinned checkout if missing and checks its origin,
revision and Git status. Build uses one Cargo job, the locked dependency
graph and the incremental dev profile without debug symbols. Test also
builds the page. Outputs live in `artifacts` and `external/loom-rs/target`.
The headless test uses the upstream default theme without Windows text metrics.

## Native window

The local launcher accepts the x64 executable from [run 51059024622](https://github.com/wayzzoo/Loomgram/actions/runs/51059024622).
Verify the `loom-window-windows-x64` ZIP against the SHA-256 shown on GitHub:
`96f226540fa31ac4ecb71d108cea00251bc7efe6193d46344074da3b40388d6c`.
Extract `target/debug/loom-window.exe` into `artifacts/` and keep its license.
The artifact expires after seven days. For a new build, verify the run,
archive digest, revision and executable before changing the launcher pin.

```powershell
.\scripts\run.ps1 -Capture
.\scripts\run.ps1
```

The first command saves `artifacts/bootstrap.png` and closes the window.
The second keeps the window open until you close it.

On a Windows x64 MSVC build machine with Windows SDK and C++20 tools,
from `external/loom-rs`:

```powershell
cargo build --locked -j 1 -p loom-windows --bin loom-window
.\target\debug\loom-window.exe ..\..\ui\screens\bootstrap.loom
```

The GitHub workflow builds the harness on a hosted machine on manual dispatch
or when the workflow, bootstrap script or bootstrap page changes on main.
It also checks that the Windows compiler accepts the page.
Get permission before publishing or running it. Check build origin, SHA
and artifact integrity before running any binary. Test on a clean Windows
machine for missing runtime DLLs. From the project root with a verified EXE:

```powershell
.\artifacts\loom-window.exe --capture artifacts\bootstrap.png ui\screens\bootstrap.loom
.\artifacts\loom-window.exe ui\screens\bootstrap.loom
```

Check text, buttons, Escape, scrolling, animation and resize interactively.
Capture results separately from compiler tests.
