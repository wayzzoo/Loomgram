# Development

Use Windows x64, Git with `clone --revision` and Rust 1.100.1.
From the project root, fetch the engine once:

```powershell
git clone --depth 1 --revision=7422edd8182332ec33641d7ab4eb4ad5cb127de1 https://github.com/TelegramMessenger/loom-rs.git external/loom-rs
```

## Compile and test without a window

```powershell
New-Item -ItemType Directory -Force artifacts | Out-Null
cargo build --manifest-path external/loom-rs/Cargo.toml --locked -j 1 --config profile.dev.debug=0 -p loom-compile -p loom-page
$lib = 'external/loom-rs/target/debug'
& "$lib/loom-compile.exe" --contract -o artifacts/bootstrap.loomp ui/screens/bootstrap.loom
rustc --edition 2024 --test tests/bootstrap.rs --extern "loom_page=$lib/libloom_page.rlib" -L "dependency=$lib/deps" -o artifacts/bootstrap-test.exe
.\artifacts\bootstrap-test.exe
```

## Native window

On a Windows x64 MSVC build machine with Windows SDK and C++20 tools,
from `external/loom-rs`:

```powershell
cargo build --locked -j 1 -p loom-windows --bin loom-window
.\target\debug\loom-window.exe ..\..\ui\screens\bootstrap.loom
```

Alternatively, download `loom-window-windows-x64` from [Actions](https://github.com/wayzzoo/Loomgram/actions).
Verify the archive digest against GitHub, then check `revision.txt` and
`sha256.txt`. Copy `target/debug/loom-window.exe` into `artifacts/` and
keep its license. From the project root:

```powershell
.\artifacts\loom-window.exe --capture artifacts\bootstrap.png ui\screens\bootstrap.loom
.\artifacts\loom-window.exe ui\screens\bootstrap.loom
```

Check text, buttons, Escape, scrolling, animation and resize interactively.
Capture results separately from compiler tests.
