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

Based on the pinned `docs/FEATURES.md` and local tests. Track Supported,
Partial, Missing, Native fallback, Pending upstream and Untested separately.
Swift `.loomb` and Rust `.loomp` interchange has not been verified.
