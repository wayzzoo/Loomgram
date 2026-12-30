# Loom compatibility

`loom-rs` means the unmodified [pinned engine](docs/UPSTREAM.md).
Loomgram uses that engine plus `renderer/loom.patch`. See the
[compiler comparison](#compiler-comparison) for isolated results.

| Feature | Swift Loom | loom-rs | Loomgram | Notes |
|---|---|---|---|---|
| `auth.loom` host | AuthUI | Partial | Compiled | Ready QR and password branches only. No `CodeField`, phone login, passkeys, recovery, matrix loading effect or post-login chat view. Uses a secure presenter field, separate from the Mac `secretField` service. |
| `auth.loading.loom` | Supported | Partial | Compiled | Included only the standard `BusyIndicator` branch from the prelude. Native appearance unverified. |
| `auth.root`, `auth.phone`, `auth.code`, `auth.password` | Supported | Partial | Unavailable | [Pixel centering](#compiler-comparison) compiles with the patch. Full original pages still need verification of page hosting, localization, animation media and auth services. |
| `auth.qr` | Supported | Partial | Partial | The app has a QR login flow. [Pixel centering](#compiler-comparison) alone does not establish support for the complete original page and its animated media. |
| State and button actions | Supported | Supported | Supported | Headless taps and reset |
| Attachment menu with native Media | Supported | Partial | Adapted | On the pinned Windows presenter, `Overlay::Trail` can set `TransformMatrix` before `Overlay::Over` calls `GetElementVisual` on the same scroll lane. WinUI rejects this with `0x80070005`. Animate the ordinary Menu directly; clip and offset the same rows for overflow without a native scroll lane. Debug regression: `Loomgram.exe --attachment-check`. |
| Escape | Supported | Supported | Supported | Runtime key event only |
| Lazy list | Supported | Supported | Partial | 1,000 rows, simulated scroll |
| Cyrillic and text transition | Supported | Supported | Untested | Compiles; pixels and motion pending |
| Text fields and Media | Supported | Supported | Untested | Host controls required |
| pixelCenter | Supported | Missing | Compiled | [Zero arguments or one mode](#compiler-comparison) |
| Blur, backdrop, SVG | Supported | Missing | Untested | Evaluate native fallback per screen |
| `StickerFrame` masks | Supported | Partial | Blocked | Gradient image masks and the original `QuoteBar` work. `StickerDrawnStickerPill` requires `zIndex`. [Reproduction](#stickerframe-compiler-check) |
| Message menu | Supported | Partial | Blocked | [Windows logic probes](#message-menu-compiler-check): 29 action inputs and 40 presentation inputs passed with test bindings. Native menu presentation is unavailable. |
| `VoiceMessage` | Supported | Partial | Blocked | `families/chat.loom:2381` requires `.flightTarget`. [Offline Windows audio check](docs/DEVELOPMENT.md) |
| VoiceBlob, Waveform, StoryRing, radial and infinite progress | Supported | Missing | Untested | Check Media before extending the engine |
| User and untrusted levels | Supported | Missing | Missing | No third-party documents |
| `chat.history.list.loom` | Supported | Missing | Native fallback pending | Compiler rejects `.rowHeight(row.h)` on the loop at line 13 |
| `chat.header.back.loom` | Supported | Untested | Partial | Resolves local imports; requires `HeaderGlyph` from the host prelude |
| `chat.history.date-pill.layout.loom` | Supported | Partial | Partial | Imported unchanged. The viewer rendered the date pill. |
| Chat input | Supported | Partial | Partial | [Source and adaptations](ui/screens/telegram/NOTICE.md). [Image size lookup](#compiler-comparison) compiles with the patch. `timeOffset` was not retested. |
| `chatlist.folders.loom` | Supported | Partial | Partial | Line 6 rejects `telegram:entities`. Text-only adapter uses fixture widths and a local binding; no entity measurement, reorder or menus. |
| `main.tabbar.loom` | Supported | Partial | Partial | [Plain counters compile; compact number formatting fails](#compiler-comparison). Bound local selection and rendered the four TGS resting frames. |
| `main.tabs.loom` | Supported | Partial | Partial | `HostedPane` requires embedded pages. The sidebar currently switches the mounted list directly. |
| `contacts.list.loom` | Supported | Partial | Partial | Cannot import `telegram:presence`. The local directory uses fixture names and statuses. |
| `calls.recent.loom` | Supported | Partial | Partial | Line 30 rejects `datePattern`. Only the empty history branch is mounted. |
| `settings.root.loom` | Supported | Partial | Partial | [The six-argument form](#compiler-comparison) used by `tonAmount` compiles. Full Settings support remains unverified. |
| `chatlist.list.loom` | Supported | Partial | Partial | `chatlist.banners.loom:1` cannot resolve `telegram:entities`. Detailed text rows use the original `ChatListRowContent` and `ListHighlight`; no full list bindings. |

Based on the pinned `docs/FEATURES.md` and local tests. Track Supported,
Partial, Missing, Native fallback, Pending upstream and Untested separately.
Swift `.loomb` and Rust `.loomp` interchange has not been verified.

## Compiler comparison

On Windows x64, build both compilers as in the
[sticker check](#stickerframe-compiler-check), then run
`node tools/check-compatibility.mjs`. It writes small probes under
`artifacts/compatibility` and fails if the expected exit statuses change.
Both builds use `7422edd8182332ec33641d7ab4eb4ad5cb127de1`.
The 2026-12-30 run used the 286,295-byte patch at `93bbe05`.

| Probe | Upstream | Patched compiler |
|---|---|---|
| `pixel`, `pixelRound`, `pixelExtra` | Rejects `pixelCenter` | Accepts `.pixelCenter()` and `.pixelCenter("round")`; rejects two modes |
| `units`, `unitsShort` | Rejects `formatUnits` | Accepts `formatUnits(1234567890, 9, 2, 0, ".", ",")`; requires six arguments including explicit decimal and grouping separators |
| `size` | Rejects `imageSize` | Accepts `imageSize("fixture")`; actual dimensions depend on the host |
| `counter`, `counterShape` | Rejects `counter` | Accepts `Text("12").counter()`; rejects `Rect().counter()` |
| `compact`, `shortTime` | Rejects both | Still rejects `formatCompactNumber(1234, "en_US")` and `shortTime(12, 34)` |

These are compilation results. The script does not execute expressions,
measure rendered text, compare native pixels or verify complete screens.

## Message menu compiler check

At macOS revision `63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63`,
[ChatMessageMenuItems.swift:331](https://github.com/TelegramMessenger/telegram-macos/blob/63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63/packages/ChatUI/Sources/ChatUI/ChatMessageMenuItems.swift#L331)
collects the target, selection and text layout. `buildChatMenuItems` builds
facts and action handlers; line 619 passes them to `LoomMenuHost.items`.
The page's `menu(m)` updates `items` via `messageMenu(m)`. The Swift host
resolves localized strings, icon names, custom rows and action IDs.

Use the patched compiler built below. Under `artifacts/mac-sources/<revision>/original/packages/`
place the following unmodified sources at their repository paths:

* `ChatUI/Sources/ChatUI/Loom/chat.message.menu.loom`
* `ChatUI/Sources/ChatUI/Loom/chat.message.menu.test.loom`
* `ChatUI/Sources/ChatUI/Loom/chat.message.menu.presentation.loom`
* `ChatUI/Sources/ChatUI/Loom/chat.message.menu.presentation.test.loom`
* `LoomTelegram/Sources/LoomTelegram/Resources/modules/dates.loom`

Run `node tools/check-message-menu.mjs` at the repository root. It verifies
the five hashes and writes only to `artifacts/message-menu`. Expected results:

1. The separate presentation logic (`on format`) compiles.
2. The original menu fails at `original.loom:1:8` with
   `telegram:dates: expected a relative .loom module path or a built-in loom: module`.
3. Mapping that import to the original local module and adding the first
   upstream private-chat test input fails at `dates.loom:32:61` with
   `` `shortTime` isn't supported yet ``.
4. The `hosted` fixture routes `shortTime`, `formatDate` and four date
   localization keys through the [menuDates library](tests/MessageMenu/menuDates.json)
   in temporary copies. The default Windows localization callback exposes
   only a key and an optional integer; the titles require string arguments.
   The unmodified dates module remains unsupported.

Copy `artifacts/message-menu/hosted.loomp` to `message-menu-check.loomp`
beside a Debug `Loomgram.exe` and run `Loomgram.exe --message-menu-check`.
The probe calls `messageMenu` directly for 29 inputs and checks that it
includes all 47 assertions from the pinned test file. The first eleven
compare full menu records, including titles and nested items. Other cases
cover HLS quality keys, compact actions, selection, scheduling limits and
four sent-time and added-by title assertions. The host uses a test-only
English dictionary with `ru-RU` and UTC for time formatting. The
test bindings support integer hours/minutes and Unix seconds with the
`dateTimeSeconds` style. They do not establish macOS locale parity.
The exit code is a bit mask: bits 0–28 identify mismatched inputs,
bit 29 flags the date check and bit 30 flags an unexpected event count.

For the separate presentation logic, copy `artifacts/message-menu/formatted.loomp`
beside the same executable as `message-presentation-check.loomp` and run
`Loomgram.exe --message-presentation-check`. The fixture selects each
original input by index, runs the `format` handler body and emits the
83 original assertions in order. Three localization calls with string
arguments use the test library. The dictionary covers selected English
strings and returns keys for missing entries. Exit codes 1–83 identify
the first failed assertion; 84 means the event count differed. This check
does not forward, pin, download or change any actual messages.

The first example expects Reply, Translate, Copy Text, Pin, Forward, Select and
Delete in order, with separators. Windows still needs the original menu
host and resources, wiring to selected-message permissions, right-click targeting,
anchor placement, Escape and dismissal on row removal or scrolling.
These interactions are unavailable and untested.

## StickerFrame compiler check

Use the [pinned sources](docs/UPSTREAM.md) and the prepared renderer.
Place the unmodified macOS `packages/LoomTelegram/Sources/LoomTelegram/Resources`
tree under `artifacts/mac-sources/63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63/original/`
with that relative path. From the repository root on Windows x64:

```powershell
node tools/renderer.mjs check
cargo build --locked --manifest-path artifacts/loom-renderer/Cargo.toml -p loom-compile -j 1
cargo build --locked --manifest-path external/loom-rs/Cargo.toml --target-dir artifacts/sticker-frame/upstream --config profile.dev.debug=0 -p loom-compile -j 1
node tools/check-sticker-frame.mjs
cargo test --locked --manifest-path artifacts/loom-renderer/Cargo.toml -j 1 -p loom-compiler --test host matching_opaque_path_content
```

The script checks both source hashes, prints the source map for `StickerFrame`
(`families/chat.loom:914`) and 21 dependencies, and keeps generated files
under `artifacts/sticker-frame`. Exit zero means the following results match:

* Upstream rejects the path control at `control.loom:1:42` and `SelectionMarks`
  (`families/chat.loom:860`) at `frame.loom:58:66`: `` `mask` isn't supported yet ``.
* Upstream also rejects the original `QuoteBar` at `quote.loom:16:50`
  (`prelude.loom:999`). The patched compiler accepts both the control
  and `QuoteBar`. For a `ZStack` with a width/height frame followed by
  a mask containing just `Path(edge).fill("white")` with the same frame,
  it emits the existing path mask. The host test compares the drawing
  mask at two heights and checks six unsupported variants.
* The patched compiler accepts `.mask(image:)` on gradient rectangles.
  Windows Composition applies the image alpha through a mask brush.
  Native tests cover replacement, missing images and four DPI scales.
* Compilation now stops in `StickerDrawnStickerPill` at
  `frame.loom:112:40` (`families/chat.loom:877`): `.zIndex(1)` is unsupported.

General content masks and glass remain unresolved. The complete original
frame has not reached runtime or native visual comparison.
