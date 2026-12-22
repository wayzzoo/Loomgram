# Architecture

The bootstrap page is standalone. `loom-compile` produces a `.loomp` file
and a contract. Rust tests load those page bytes through `loom-page` and
exercise the view. The Windows harness compiles `.loom` source at startup.

For the application, evaluate `LoomPresenter` inside a WinUI 3 window.
The host owns navigation, native controls, localization, graphics resources
and application lifetime. Expose data sources and allowed actions to bundled
documents as required by each screen. Keep TDLib work off the UI thread.
Introduce adapters only when needed by real documents.

See [alternatives and decision gates](docs/ARCHITECTURE_DECISION.md).
