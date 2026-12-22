# Loomgram

Start each session with this file, [progress](docs/PROGRESS.md), and the
[architecture decision](docs/ARCHITECTURE_DECISION.md). Speak Russian with
the owner. Keep README.md concise, in English and Russian, without first-person plural. Write other project
documentation, code and commit messages in English.

Build an unofficial Windows x64 Telegram client using official Loom.
The current stack is Rust GNU for compiler and runtime tests. The native
window is the next gate. WinUI 3, C# and TDLib are provisional.
No messenger implementation until the official renderer works.

- Work only in this project. Never access other projects or user sessions.
- Run `.\scripts\check-env.ps1`, `.\scripts\build.ps1 -Test` and
  `.\scripts\run.ps1 -Capture`. See
  [development](docs/DEVELOPMENT.md) for native build and run commands.
- Core i3-1215U, 8 GiB RAM, integrated graphics: use one incremental debug
  build at a time, one job by default, two at most. Check disk and available
  RAM. Avoid clean builds and large downloads. Measure release performance.
- Read [Loom guidance](https://github.com/TelegramMessenger/loom-rs/blob/main/manual/SKILL.md)
  and the pinned manual before editing pages. Compile every change and
  investigate diagnostics. Keep long lists lazy and keyed. Distinguish runtime
  tests from visible native behavior.
- Keep upstream clean. See [pins](docs/UPSTREAM.md), [compatibility](COMPATIBILITY.md)
  and [licenses](docs/LICENSING.md). Preserve original documents and isolate
  patches. Record reproducible issues before proposing upstream changes.
- Disable third-party pages. Never log messages, codes or credentials.
  Use the project's own API credentials and Windows-protected storage in
  separate development and release profiles. Never request login codes in chat.
- Get approval for installations, PATH or registry changes, large downloads,
  architecture changes, paid services, account use, publication and remote Git
  actions. Never discard user work. Keep changes atomic.
- Update progress after material changes, including failures and untested work.
