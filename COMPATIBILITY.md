# Loom compatibility

| Feature | Swift Loom | loom-rs | Loomgram | Notes |
|---|---|---|---|---|
| State and button actions | Supported | Supported | Supported | Headless taps and reset |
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
| `main.tabbar.loom` | Supported | Missing | Pending | Line 45 rejects `formatCompactNumber`. |
| `chatlist.list.loom` | Supported | Partial | Partial | `chatlist.banners.loom:1` cannot resolve `telegram:entities`. Detailed text rows use the original `ChatListRowContent` and `ListHighlight`; no full list bindings. |

Based on the pinned `docs/FEATURES.md` and local tests. Track Supported,
Partial, Missing, Native fallback, Pending upstream and Untested separately.
Swift `.loomb` and Rust `.loomp` interchange has not been verified.
