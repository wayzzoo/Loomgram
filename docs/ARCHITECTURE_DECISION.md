# Windows architecture

The current x64 client uses C# and WinUI 3 for the Windows shell.
The [Loom compiler](https://github.com/TelegramMessenger/loom-rs) turns
`.loom` screens into binary documents. The Rust runtime computes layout
and drawing updates. The C++ presenter renders them with Windows Composition
and Direct2D. TDLib handles communication with Telegram through its JSON API.

[Build instructions](DEVELOPMENT.md) · [Upstream revisions](UPSTREAM.md) · [Component sources](../ui/screens/telegram/NOTICE.md)

[Windows update options and recovery tests](WINDOWS_UPDATES.md) are under evaluation.

## Original host evaluation

Use the official harness to validate rendering before selecting a host.
Current assessments are qualitative; no comparative memory or speed
measurements exist.

| Candidate | Advantages | Risks and maintenance |
|---|---|---|
| A: C#, WinUI 3, loom-rs, TDLib | Official presenter and generator; native window services; limited custom glue | .NET deployment, SDK size, managed memory and native lifetime require testing |
| B: Rust, Win32, TDLib | Direct control of memory and deployment; official renderer | Additional native input, shell and accessibility work; C++ build still needed |
| C: Swift port | Potential reuse of feature logic and upstream behavior | AppKit, Xcode, Core Animation, XPC and Apple dependencies; full TelegramCore/Postbox portability unverified |
| D: hybrid | Selective reuse of portable Swift modules | Multiple toolchains, ABI and packaging burden on 8 GiB |
| E: Unigram fork | Existing TDLib, media, notifications and UWP Loom integration | GPLv3, UWP build complexity, divergence from macOS documents |

Prefer A pending native tests. Evaluate B if profiling justifies the cost.
Use Unigram as a reference. A, B and E can target Windows without Apple SDKs.
For TDLib compare the JSON C interface with the official C++/CLI example.
Validate dependency provenance before choosing binaries.

Gate: verify resize, DPI, input, clean shutdown, idle working set and
startup on this laptop. Revisit after compiling one upstream screen.
