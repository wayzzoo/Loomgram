# Development

Use Windows x64, Git with `clone --revision` and Rust 1.100.1.
From the project root, fetch the engine once:

```powershell
git clone --depth 1 --revision=7422edd8182332ec33641d7ab4eb4ad5cb127de1 https://github.com/TelegramMessenger/loom-rs.git external/loom-rs
```

## Compile and test without a window

The pages are compiled with the patched engine, not the clean upstream
checkout: prepare it once with `node tools/renderer.mjs prepare` (see
"Renderer development" below; an existing `artifacts/loom-renderer` is
reused as-is, so skip that step when it is already there). No Telegram
session is needed. Each page takes the compiler inputs the app build
uses: `bootstrap` and `auth` take no library, `chats` takes
`history.json`, `macMotion.json` and `app.json`.

```powershell
New-Item -ItemType Directory -Force artifacts | Out-Null
if (-not (Test-Path artifacts/loom-renderer)) { node tools/renderer.mjs prepare }
cargo build --manifest-path artifacts/loom-renderer/Cargo.toml --locked -j 1 --config profile.dev.debug=0 -p loom-compile -p loom-page
if ($LASTEXITCODE) { throw 'Engine build failed' }
$lib = 'artifacts/loom-renderer/target/debug'
$pages = @(
    @{ Name = 'bootstrap'; Libraries = @() },
    @{ Name = 'auth'; Libraries = @() },
    @{ Name = 'chats'; Libraries = @('history', 'macMotion', 'app') }
)
foreach ($page in $pages) {
    $libraries = $page.Libraries | ForEach-Object { '--library'; "ui/screens/$_.json" }
    & "$lib/loom-compile.exe" @libraries --contract -o "artifacts/$($page.Name).loomp" "ui/screens/$($page.Name).loom"
    if ($LASTEXITCODE) { throw "Compilation failed for $($page.Name)" }
    rustc --edition 2024 --test "tests/$($page.Name).rs" --extern "loom_page=$lib/libloom_page.rlib" -L "dependency=$lib/deps" -o "artifacts/$($page.Name)-test.exe"
    if ($LASTEXITCODE) { throw "Test build failed for $($page.Name)" }
    & "./artifacts/$($page.Name)-test.exe"
    if ($LASTEXITCODE) { throw "Test failed for $($page.Name)" }
}
```

## Native window

On a Windows x64 MSVC build machine with Windows SDK and C++20 tools,
from `external/loom-rs`:

```powershell
cargo build --locked -j 1 -p loom-windows --bin loom-window
```

Alternatively, download `loom-window-windows-x64` from [Actions](https://github.com/wayzzoo/Loomgram/actions).
Verify the archive digest against GitHub, then check `revision.txt` and
`sha256.txt`. Copy `target/debug/loom-window.exe` into `artifacts/` and
keep its license. The viewer lacks a module resolver. Flatten the current
chat modules for the viewer only, from the project root:

```powershell
$page = [IO.File]::ReadAllText("$pwd\ui\screens\chats.loom")
# The standalone viewer has no WinUI text measurement callback. Only
# the offline fixture uses this path; live history requires the app.
$page = $page.Replace('import history', '').Replace('history.measure(plain ? row.text : "", width, row.at, row.edited, row.sending)', 'nil')
$modules = (Get-ChildItem ui/screens/telegram/*.loom,ui/screens/adapted/*.loom | ForEach-Object { [IO.File]::ReadAllText($_.FullName) }) -join "`n"
$flat = ($page -replace 'import "[^"]+"','').Replace('state viewport', (($modules -replace 'import "[^"]+"','') + "`nstate viewport"))
[IO.File]::WriteAllText("$pwd\artifacts\chats-viewer.loom", $flat)
.\artifacts\loom-window.exe --capture artifacts\chats.png artifacts\chats-viewer.loom
.\artifacts\loom-window.exe artifacts\chats-viewer.loom
```

Check text, buttons, Escape, scrolling, animation and resize interactively.
Capture results separately from compiler tests.

## Renderer development

Keep `external/loom-rs` clean at the revision in `docs/UPSTREAM.md`.
From the Loomgram root, run `node tools/renderer.mjs prepare` once.
It clones the local pin into `artifacts/loom-renderer` without a remote
and applies `renderer/loom.patch` if present. An existing directory is
never overwritten. Keep this working copy until all edits are exported.

Edit engine sources in `artifacts/loom-renderer`. For each intended new
file, use `git -C artifacts/loom-renderer add -N -- <relative-path>`.
Do not commit inside that copy. Run `node tools/renderer.mjs export` to
replace the cumulative patch, then `node tools/renderer.mjs check` to
compare it with the working copy. Review the patch in Loomgram before
committing it. To change branches with different patches, preserve the
old working directory under another name and prepare a fresh one.

`Build Loomgram Renderer` runs on renderer-related pushes to
`feat/loomgram-renderer` and `main`, or by manual dispatch. The first
run without a patch builds the baseline. Each run builds the compiler
and WinUI presenter from the same sources without reusing binary caches.
It restores SDK metadata, compiles both pages and runs the chat tests.
The `Loomgram-renderer-windows-x64-debug` artifact expires after seven days.

Check the archive against the Actions artifact digest, then verify
`SHA256SUMS`, the Loomgram commit, upstream commit, patched tree and
optional patch hash in `revision.txt`. For a local Debug build, use
`-p:Engine=<absolute path to artifacts/loom-renderer>` with the verified
compiler in that copy's `target/debug` and `-p:PresenterDll=<absolute
path to the verified DLL>`. Keep the baseline binaries separate.
The renderer workflow does not update the application release workflow.

## Loomgram host

### Local edit loop

For x64 Debug builds, set `-p:PresenterDll=<absolute path to the verified
loom_presenter.dll>` to reuse a presenter from the same Loom revision.
Keep the pinned Loom sources, GNU `loom-compile.exe` and verified TDLib
files in place. Use `-p:LocalReload=true -o artifacts/dev-app` from the
repository root. The local helper and SDK stay outside Git:

```powershell
& .\artifacts\dev.ps1 restore  # first time or after dependency changes
& .\artifacts\dev.ps1 build    # close the development app first
& .\artifacts\dev.ps1 demo     # fixtures
& .\artifacts\dev.ps1 preview  # synthetic QR
```

The local helper currently uses `artifacts/dev-wheel` as the output.
Run `dotnet run --project tests/ChatStore` to check the TDLib message
state machine with synthetic JSON and no network client.
Run `dotnet run --project tests/Stickers` on Windows x64 to test static
WebP decoding with synthetic SkiaSharp samples in memory and on disk.
`StickerDecoder.DecodeFile` accepts direct children of `database/stickers`
or `files/stickers` for the supplied profile. TDLib classifies stickers as
[secure files](https://github.com/tdlib/td/blob/efc8bd090f5e26358dab9019714202c79ce5723e/td/telegram/files/FileType.cpp)
and [selects the root](https://github.com/tdlib/td/blob/efc8bd090f5e26358dab9019714202c79ce5723e/td/telegram/Global.h)
using `store_all_files_in_files_directory`. The store accepts only
the full sticker file for the current message, up to 512 KiB and 512 × 512
pixels (1 MiB of BGRA pixels). The decoder has no live UI consumer while
the [original frame](../COMPATIBILITY.md#stickerframe-compiler-check) is blocked.

Run `dotnet run --project tests/Voice` on Windows x64 with Ogg Opus
decoding available to Windows Media Player (tested with Microsoft Web
Media Extensions 2.1.51.0). It generates two seconds of silence locally,
checks directory and header rejection, plays, pauses, resumes and waits for
end of stream. It requires no microphone, TDLib session or external encoder.
TDLib stores ordinary voice notes under `files/voice` (`FileType.cpp:169–171`
at the [TDLib pin](UPSTREAM.md)). Video and round video retain their own
directory checks. The original `VoiceMessage` control is still unavailable.

The offline store test also checks the five-bit `voiceNote.waveform` field.
`VoiceWaveform` follows the Swift [bitstream reader](https://github.com/TelegramMessenger/Telegram-iOS/blob/4180b348f16d76f639d690a9ca828af393ff2088/submodules/AudioWaveform/Sources/AudioWaveform.swift).
The pinned macOS `ChatDrawnRows` sources pass samples and their maximum
as `wp` and `wm` (`ChatLoomDrawnAudio.swift:265–270`,
`ChatLoomDrawnAudioLive.swift:819–825`). Loomgram caps the packed data at
1 KiB per note. Larger or invalid inputs leave the waveform absent and
preserve the playback metadata. Silence retains a zero maximum.

Run `Loomgram.exe --playback-check` from the Debug output to exercise the
Windows playback host. It generates silent Opus and a three-second solid
color MP4 in a disposable profile. Windows must support MP4 encoding.
The check covers silent waveform metadata, end-of-stream cleanup,
replay, a late download, message deletion, chat changes,
switching between audio and video, video pause/resume and disposal.
It checks player states without inspecting video pixels or opening a
Telegram session.

Run `Loomgram.exe --avatar-preview` in Debug at a width that shows both
panes. The synthetic group has 60 messages. At three seconds the fixture
opens the attachment menu. At six seconds it releases a pending magenta
avatar for the sender and an online chat. At nine seconds it replaces
both with cyan. At twelve seconds the menu closes. Scroll the history
and check that the replacement persists and the online dot stays visible.
`--avatar-check` runs a shorter offscreen sequence and exits after checking
the menu bounds and avatar cache. This does not verify pixel order.

`Loomgram.exe --composer-check` uses the same offline group and the
packaged chat page. It checks WinUI hit targets at three points across
the editor before and after a history wheel event, first without sender
photos and then with a loaded PNG. It revokes text and attachment rights
and checks that the editor disappears. It requests WinUI pointer and
keyboard focus states and inserts synthetic text through `SelectedText`.
No login worker is attached. Actual mouse and Tab routing still require
an interactive check. On failure inspect `composer-check.txt` in the
output directory for the failing step from this run.

Run `Loomgram.exe --image-cache-check` in an unpackaged Debug output
directory. It uses a temporary synthetic profile, requests a corrupt
thumbnail repeatedly, replaces it with a small PNG and delivers a TDLib
file completion. The check covers retry suppression and the separate
limits for cached stills (16) and failed IDs (64). Exit zero means the
checks passed. The same check reads the published avatar IDs after loading
97 images, verifies the 96-entry LRU, coalesces duplicate requests,
replaces a corrupt avatar and delivers a delayed callback after disposal.
Avatar failures have their own 64-entry limit. An empty avatar path
does not delay a later request when the sender becomes eligible again.
The fixture never launches a TDLib client.
Failed stills and unreadable avatars retry on demand after 30 seconds.
A completed file update
can bypass the delay if its size or modification time changed. A same-size
replacement with an unchanged timestamp waits for the next retry.

F5 requests a manual reload in development windows with reload enabled.
The development app watches `ui/screens/**/*.loom` and the three library
manifests directly under `ui/screens`: `history.json`, `macMotion.json`
and `app.json`. Edits and atomic replacements compile the active document
using the same inputs as F5. Run `dotnet run --project tests/Reload` from
the repository root with the patched Debug compiler to check the watcher
and compiler against temporary copies of the manifests.
Each window writes a unique `artifacts/<page>-<pid>-<guid>.loomp`.
Closing the window removes only its own file after the compiler exits.
A reload compiler running longer than one minute is stopped. The same
test covers ordinary close and closing during a real compilation.
The app uses `loom_view_reload` for compatible state changes.
Compiler errors leave the last working page open. Restart after changing
state types or host contracts. Reload is disabled during real authentication.
Only the owner should launch `artifacts/Loomgram.lnk` for live chats.
This shortcut runs the Debug build with the development profile.
Close the other development client first: both use the same TDLib profile.

Run `Loomgram.exe --settings-check` in a Debug build with Windows animations
enabled to exercise three offscreen round trips between Chats and Settings
with native avatars. The check uses synthetic data and exits on completion.

### Full build

The Windows workflow builds a separate `Loomgram-windows-x64-debug` artifact.
Verify the archive against the run digest and extract the entire folder.
Keep `chats.loomp`, `loom_presenter.dll` and the runtime beside `Loomgram.exe`.
The app starts in the system theme. Toggle Light/Dark and confirm that the
colors change without resetting the draft or the list position.
The standalone harness hides the theme button and native text fields.
Expand the window to at least 680 logical pixels to see both panes.

For a local build, use .NET 10 SDK, Windows SDK and x64 MSVC Rust. Restore
NuGet packages before compiling the presenter: its build reads WinRT metadata
from the NuGet cache, including the WebView2 definitions required by WinUI.
The app does not instantiate a browser.

```powershell
dotnet restore src/Loomgram.App/Loomgram.csproj -p:Platform=x64
cargo build --manifest-path external/loom-rs/Cargo.toml --locked -j 1 -p loom-compile
cargo build --manifest-path external/loom-rs/Cargo.toml --locked -j 1 -p loom-presenter --no-default-features --features winui
dotnet build src/Loomgram.App/Loomgram.csproj --no-restore -c Debug -p:Platform=x64 -m:1 -o artifacts/app
```
