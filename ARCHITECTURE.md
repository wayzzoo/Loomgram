# Architecture

The bootstrap page is standalone. `loom-compile` produces a `.loomp` file
and a contract. Rust tests load those page bytes through `loom-page` and
exercise the view. The Windows harness compiles `.loom` source at startup.

The first host uses `LoomPresenter` inside a WinUI 3 window. It compiles
the upstream modern C# runtime directly and loads one bundled `.loomp`.
`ChatsView` enables native text fields, handles `toggleTheme` and updates `themeAction` through the
official view API. The presenter excludes the optional source compiler.
Evaluate generated bindings when introducing larger screen contracts.
The host owns navigation, native controls, localization, graphics resources
and application lifetime. Expose data sources and allowed actions to bundled
documents as required by each screen. Keep TDLib work off the UI thread.
Introduce adapters only when needed by real documents.

See [alternatives and decision gates](docs/ARCHITECTURE_DECISION.md).
