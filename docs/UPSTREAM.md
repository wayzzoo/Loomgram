# Upstream inventory — 2026-12-22

Only loom-rs is fetched by bootstrap. Other entries are research snapshots.

| Repository | Branch | SHA |
|---|---|---|
| [loom-rs](https://github.com/TelegramMessenger/loom-rs) | main | `7422edd8182332ec33641d7ab4eb4ad5cb127de1` |
| [Swift Loom](https://github.com/TelegramMessenger/Loom) | main | `73d6c601ce555ff62e4142da73d0f56e9ae95ed2` |
| [telegram-macos](https://github.com/TelegramMessenger/telegram-macos/tree/loom) | loom | `63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63` |
| telegram-macos | master | `46a3378ec05122a2adddd6ba32e0419f6c770a26` |
| [Unigram](https://github.com/TelegramMessenger/Unigram/tree/loom) | loom | `ee696d2ff25b71c7a00be4962ba20dc206df2154` |
| Unigram | develop | `eefe739e7dd05d3cc7eedad0ed78b52fdbb844c1` |
| [TDLib](https://github.com/tdlib/td) | master | `efc8bd090f5e26358dab9019714202c79ce5723e` |
| [Loom-demo](https://github.com/TelegramMessenger/Loom-demo) | main | `15e488a9fef9ebe4270af8bdd74bf64fa89505d4` |
| [tdesktop](https://github.com/telegramdesktop/tdesktop) | dev | `be80088b699f1e9e3f1a1c1f9cc7302d97978441` |

The macOS branch moved during research; earlier reads included
`708b381f1c7f34f78c93100d965c68f56c918d37`. Recheck its Loom gitlink and
each document at the chosen snapshot before importing. Follow the
[task board](https://github.com/TelegramMessenger/telegram-macos/blob/loom/docs/CROSS_PLATFORM_TASKS.md)
and issues #623–642. Maintainers own host view types, factories/hooks and
modal controllers. Review closed PRs #834, #1011, #1019 and #1043 for
portable text and compiler work. Merge status needs verification.

Unigram's loom branch uses loom-rs `4ff63e303aa9bcbcb4c347882ba26314a27dbf65`
and UWP `LoomLegacy`. Study `LoomHostedPage`, picture hosts and settings.
`tools/unigram-shortcuts.mjs` reads a local copy of the pinned
[`Telegram/Services/ShortcutsService.cs`](https://github.com/TelegramMessenger/Unigram/blob/ee696d2ff25b71c7a00be4962ba20dc206df2154/Telegram/Services/ShortcutsService.cs)
(Fela Ameghino, GPLv3) and extracts the 11 default key combinations for
supported chat navigation commands. Run `node tools/unigram-shortcuts.mjs
<path-to-ShortcutsService.cs>` to regenerate `ChatShortcuts.cs`. Only
the binding data is imported. WinUI registers accelerators and the chat
page handles selection in visible order, following `MainPage.xaml.cs`
`Scroll`, `ScrollFolder` and `ArchivedChats_Click`. The original UWP
service depends on `Telegram.Navigation`, `Telegram.Collections`, UWP
input, localized resources and settings. Custom recording and the recent
chat switcher are unavailable. Keep GPL compatibility under review before
distributing any combined sources.
For macOS, inventory `LoomScreensPlugin`, `TelegramLibraries.json`, prelude
dependencies and `LoomAppData` sources. Compare `settings.archive.guide`
with `settings.about` before choosing a first port.

Update one pin at a time. Review licenses and ABI changes, use shallow
checkouts or sparse snapshots, compare compiler diagnostics, rerun runtime
tests and native captures, then update the matrix. Keep minimal reproducers
separate from upstream. Publish nothing without approval.
