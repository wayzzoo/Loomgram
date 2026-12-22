# Loomgram

An independent, unofficial Telegram client project for Windows 10 and 11 x64.
The first milestone is an interactive native window powered by Telegram's
[loom-rs](https://github.com/TelegramMessenger/loom-rs).

The current build compiles a bilingual Loom page and tests it in the official
runtime without a window. There is no Telegram connection or account access.

```powershell
.\scripts\check-env.ps1
.\scripts\bootstrap.ps1
.\scripts\build.ps1
.\scripts\test.ps1
```

See [development](docs/DEVELOPMENT.md), [progress](docs/PROGRESS.md),
[architecture](ARCHITECTURE.md), [compatibility](COMPATIBILITY.md),
[licensing](docs/LICENSING.md) and the [roadmap](ROADMAP.md).
