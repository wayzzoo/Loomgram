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
| Blur, backdrop, mask, SVG | Supported | Missing | Untested | Evaluate native fallback per screen |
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
