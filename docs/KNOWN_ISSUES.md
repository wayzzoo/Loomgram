# Known issues

- On the GNU host `cargo build --locked -j 1 -p loom-windows --bin loom-window`
  stopped at `getrandom` with `dlltool.exe: program not found`.
  Pointing rustc `-C dlltool` to the bundled self-contained tool reached
  `dlltool.exe: CreateProcess`. No GNU assembler was found. The child
  process identity is unconfirmed. MSVC-specific C++ flags and WinRT headers
  remain additional obstacles. No global PATH changes were made.
- No published loom-rs GitHub releases were found. The upstream workflow
  uploads failure images. API rate limiting prevented a full artifact audit.
- `pixelCenter` appears in the macOS prelude and `settings.about`; Rust
  marks it unsupported. Reproduce with a minimal document before proposing
  a change. No issue or PR submitted.
