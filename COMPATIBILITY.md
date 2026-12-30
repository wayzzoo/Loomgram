# Loom compatibility

| Feature | Swift Loom | loom-rs | Loomgram | Notes |
|---|---|---|---|---|
| `auth.loom` host | AuthUI | Partial | Compiled | Ready QR and password branches only. No `CodeField`, phone login, passkeys, recovery, matrix loading effect or post-login chat view. Uses a secure presenter field, separate from the Mac `secretField` service. |
| `auth.loading.loom` | Supported | Partial | Compiled | Included only the standard `BusyIndicator` branch from the prelude. Native appearance unverified. |
| `auth.root`, `auth.phone`, `auth.code`, `auth.password` | Supported | Partial | Unavailable | `pixelCenter` fails at lines 254, 95, 95 and 61 respectively. Temporary probes also need `TextButton`, `AuthHeader`, `Label`, page hosting, localization, animation media and the Mac auth services. |
| `auth.qr` | Supported | Partial | Unavailable | After removing `pixelCenter` in temporary page and skin copies, `QrLoginCard.loom:13` requires `InfiniteProgress`. The `authQr:` image provider, `auth:qr-matrix` and `auth:qr-airplane` media are missing. |
| State and button actions | Supported | Supported | Supported | Headless taps and reset |
| Attachment menu with native Media | Supported | Partial | Adapted | On the pinned Windows presenter, `Overlay::Trail` can set `TransformMatrix` before `Overlay::Over` calls `GetElementVisual` on the same scroll lane. WinUI rejects this with `0x80070005`. Animate the ordinary Menu directly; clip and offset the same rows for overflow without a native scroll lane. Debug regression: `Loomgram.exe --attachment-check`. |
| Escape | Supported | Supported | Supported | Runtime key event only |
| Lazy list | Supported | Supported | Partial | 1,000 rows, simulated scroll |
| Cyrillic and text transition | Supported | Supported | Untested | Compiles; pixels and motion pending |
| Text fields and Media | Supported | Supported | Untested | Host controls required |
| pixelCenter | Supported | Missing | Pending upstream | Used by settings.about and prelude |
| Blur, backdrop, SVG | Supported | Missing | Untested | Evaluate native fallback per screen |
| `StickerFrame` masks | Supported | Missing | Blocked | The patched compiler accepts path masks but stops at a nested content mask in `QuoteBar`. [Reproduction](#stickerframe-compiler-check) |
| Message menu | Supported | Partial | Blocked | [Original menu probe](#message-menu-compiler-check): module resolution, `shortTime` and host integration |
| `VoiceMessage` | Supported | Partial | Blocked | `families/chat.loom:2381` requires `.flightTarget`. [Offline Windows audio check](docs/DEVELOPMENT.md) |
| VoiceBlob, Waveform, StoryRing, radial and infinite progress | Supported | Missing | Untested | Check Media before extending the engine |
| User and untrusted levels | Supported | Missing | Missing | No third-party documents |
| `chat.history.list.loom` | Supported | Missing | Native fallback pending | Compiler rejects `.rowHeight(row.h)` on the loop at line 13 |
| `chat.header.back.loom` | Supported | Untested | Partial | Resolves local imports; requires `HeaderGlyph` from the host prelude |
| `chat.history.date-pill.layout.loom` | Supported | Partial | Partial | Imported unchanged. The viewer rendered the date pill. |
| Chat input | Supported | Partial | Partial | [Source and adaptations](ui/screens/telegram/NOTICE.md). `imageSize` and `timeOffset` rejected by compiler. |
| `chatlist.folders.loom` | Supported | Partial | Partial | Line 6 rejects `telegram:entities`. Text-only adapter uses fixture widths and a local binding; no entity measurement, reorder or menus. |
| `main.tabbar.loom` | Supported | Partial | Partial | `formatCompactNumber`, `.counter()` and the native Swift tab group are unavailable. Bound local selection and rendered the four TGS resting frames. |
| `main.tabs.loom` | Supported | Partial | Partial | `HostedPane` requires embedded pages. The sidebar currently switches the mounted list directly. |
| `contacts.list.loom` | Supported | Partial | Partial | Cannot import `telegram:presence`. The local directory uses fixture names and statuses. |
| `calls.recent.loom` | Supported | Partial | Partial | Line 30 rejects `datePattern`. Only the empty history branch is mounted. |
| `settings.root.loom` | Supported | Partial | Partial | With `accountInfoLayout` from the prelude, `formatUnits` fails in `tonAmount`. Local preference rows, title filter and host theme toggle only. |
| `chatlist.list.loom` | Supported | Partial | Partial | `chatlist.banners.loom:1` cannot resolve `telegram:entities`. Detailed text rows use the original `ChatListRowContent` and `ListHighlight`; no full list bindings. |

Based on the pinned `docs/FEATURES.md` and local tests. Track Supported,
Partial, Missing, Native fallback, Pending upstream and Untested separately.
Swift `.loomb` and Rust `.loomp` interchange has not been verified.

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
* `LoomTelegram/Sources/LoomTelegram/Resources/modules/dates.loom`

Run `node tools/check-message-menu.mjs` at the repository root. It verifies
the four hashes and writes only to `artifacts/message-menu`. Expected results:

1. The separate presentation logic (`on format`) compiles.
2. The original menu fails at `original.loom:1:8` with
   `telegram:dates: expected a relative .loom module path or a built-in loom: module`.
3. Mapping that import to the original local module and adding the first
   upstream private-chat test input fails at `dates.loom:32:61` with
   `` `shortTime` isn't supported yet ``. The fixture cannot execute.

That example expects Reply, Translate, Copy Text, Pin, Forward, Select and
Delete in order, with separators. Windows still needs the original menu
host and resources, selected-message permissions, right-click targeting,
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
```

The script checks both source hashes, prints the source map for `StickerFrame`
(`families/chat.loom:914`) and 21 dependencies, and keeps generated files
under `artifacts/sticker-frame`. Exit zero means the following results match:

* Upstream rejects the path control at `control.loom:1:42` and `SelectionMarks`
  (`families/chat.loom:860`) at `frame.loom:58:66`: `` `mask` isn't supported yet ``.
* The patched compiler accepts the control. It stops in
  `StickerFrame` → `StickerDrawnStickerBox` → `QuoteBar` (`prelude.loom:999`)
  at `frame.loom:201:50`: `content masks aren't supported yet; use .mask(path:)`.

The frame also uses image masks and glass. Neither runtime nor presentation
was reached. The original frame remains unavailable.
