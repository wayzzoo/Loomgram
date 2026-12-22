# Loomgram

**ONLY ORIGINAL TELEGRAM FOR MACOS UI COMPONENTS. NEVER BUILD, PREVIEW OR
SHIP A HOMEMADE SUBSTITUTE. IF THE ORIGINAL COMPONENT IS BLOCKED, REPORT
THE MISSING DEPENDENCY AND LEAVE THE FEATURE UNAVAILABLE.**

This applies to entire screens, popovers, menus, emoji and sticker pickers,
and their contents. Original icons on a custom layout do not qualify.
Keep Windows host adaptations and explicitly approved Loomgram details
within their agreed scope.

Start each session with this file, [progress](docs/PROGRESS.md), and the
[architecture decision](docs/ARCHITECTURE_DECISION.md). Speak Russian with
the owner. Keep README.md concise, in English and Russian, without first-person plural. Write other project
documentation, code and commit messages in English.

Build an unofficial Windows x64 Telegram client using official Loom.
The current stack is Rust GNU for compiler and runtime tests. The native
window is the next gate. WinUI 3, C# and TDLib are provisional.
No messenger implementation until the official renderer works.

## Versioning and change history

- Keep the application version in `Version.props`. Record user-facing changes
  in `CHANGELOG.md` under `Unreleased` as each iteration lands. Use English
  and Keep a Changelog categories. Keep verification details in `docs/PROGRESS.md`.
- When changing the version, move the pending entries to a dated section,
  keep older entries, and replace both README summaries with the current
  version and a few matching highlights in English and Russian. Keep both
  links to `CHANGELOG.md`.
- Make focused local Conventional Commits for completed work. Tag verified
  version checkpoints with annotated `v<version>` tags. Do not move existing
  tags. Remote operations and publication still require owner approval.

## Loomgram visual direction

- Prioritize assembling a working client from the original modules. Defer
  personal styling and new visual experiments until the client is assembled.
- Approved exception: use capsule shapes for action buttons across screens.
  Set the radius to half the button height. Preserve original list rows,
  message geometry and icon artwork.
- Use Telegram for macOS as the foundation for layout, proportions and
  navigation. Consult Telegram for iPhone for glass, motion and message
  interactions. Use Unigram for Windows input, accessibility and shell
  integration. Exclude Telegram Desktop for Windows as a visual reference.
- Keep Open Sans for now. Approved Loomgram details include an integrated
  title bar, a compact sidebar that expands on hover, microphone-to-send
  motion, and adjustable glass that picks up the chat wallpaper. Preserve
  readability and keyboard access. Keep messages and list rows free of glass.
  Agree on other original visual changes with the owner before implementing.
- Keep glass disabled for now. Use original opaque rounded surfaces and
  full capsule radii on the floating header and composer.
- The owner allows reading and reusing the Liquid Glass implementation from
  `C:\MacOS-Windows-Style` for Loomgram. Only access relevant files there,
  leave that project unchanged and sample only Loomgram content.

## Porting Telegram for macOS

- Start with complete original `.loom` screens and their dependencies from
  the pinned Telegram macOS `loom` branch. The owner authorizes reuse of
  all necessary upstream sources and assets, subject to their licenses.
- Trace each control to the resources the Mac client actually uses. Preserve
  layout, typography, themes, wallpapers, icons, Liquid Glass, animations and
  interactions. Never substitute unrelated Telegram icons or system emoji
  for reaction media.
- Resolve missing host bindings, native controls and renderer capabilities
  so the original documents can run. Keep unavoidable compatibility patches
  minimal, isolated and documented. If blocked, record the missing dependency
  and report it. Do not invent a replacement UI without explicit approval.
- After each screen port, compare a native Windows capture side by side
  with the corresponding Telegram macOS reference at comparable size,
  theme and UI state. Record visible differences and unverified behavior.
  Compilation or reuse of individual assets alone cannot establish fidelity.

## Project rules

- Work only in this project, subject to the read-only exception above.
  Never access user sessions.
- Follow [development](docs/DEVELOPMENT.md) for build, test and capture
  commands. Keep local PowerShell helpers out of Git.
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
