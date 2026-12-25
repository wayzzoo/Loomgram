<h1 align="center">Loomgram</h1>

<p align="center">
  An unofficial native Telegram client for Windows, built with UI components from Telegram for macOS.
</p>

<p align="center">
  <code>Early alpha</code> &nbsp; <code>Windows 10 &amp; 11 · x64</code> &nbsp; <code>0.0.6-alpha</code>
</p>

<picture>
  <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/light.png">
  <img src="docs/screenshots/dark.png" alt="Loomgram on Windows showing a conversation about a weekend train trip and a photo of a mountain lake" width="100%">
</picture>

<p align="center">
  <a href="docs/DEVELOPMENT.md#loomgram-host">Build from source</a> ·
  <a href="ROADMAP.md">Roadmap</a> ·
  <a href="docs/ARCHITECTURE_DECISION.md">Architecture</a> ·
  <a href="#ru">По-русски</a>
</p>

## About

[Loom](https://github.com/TelegramMessenger/loom-rs) renders
[Telegram for macOS components](ui/screens/telegram/NOTICE.md) inside a WinUI 3 window.
The development build plays videos and video notes directly in chats
and supports per-chat photo wallpapers.

**0.0.6-alpha** added archived chats, single-line cloud draft recovery and navigation
from a reply to the original message. [Full changelog](CHANGELOG.md)

Loomgram is an independent project. It uses the Telegram API through TDLib
and is not affiliated with Telegram. [Known issues](docs/KNOWN_ISSUES.md) · [Licensing](docs/LICENSING.md)

### Technology

`Loom` `WinUI 3` `C#` `Rust` `C++` `TDLib`

### Screenshots

| Dark appearance | Light appearance |
| :---: | :---: |
| [![Chat in dark mode](docs/screenshots/dark.png)](docs/screenshots/dark.png) | [![Chat in light mode](docs/screenshots/light.png)](docs/screenshots/light.png) |
| **Video and video note previews** | **Custom chat wallpaper** |
| [![Video cover and circular video note](docs/screenshots/media.png)](docs/screenshots/media.png) | [![Photo wallpaper behind messages](docs/screenshots/wall.png)](docs/screenshots/wall.png) |

Captured on Windows with fictional chats. [Photo sources](docs/screenshots/README.md)

---

<a name="ru"></a>

## О проекте

Loomgram — неофициальный нативный клиент Telegram для Windows 10 и 11 (x64).
Движок [Loom](https://github.com/TelegramMessenger/loom-rs) отрисовывает
[компоненты Telegram для macOS](ui/screens/telegram/NOTICE.md) в окне WinUI 3.
В сборке для разработчиков уже можно смотреть видео и кружочки прямо
в переписке. Клиент поддерживает индивидуальные фотообои для чатов.

**В 0.0.6-alpha** появились архив чатов, восстановление однострочных облачных черновиков
и переход от ответа к исходному сообщению. [Полная история изменений](CHANGELOG.md)

Проект находится на ранней стадии разработки, использует Telegram API через
TDLib и не связан с командой Telegram. [Сборка из исходников](docs/DEVELOPMENT.md) · [Известные ограничения](docs/KNOWN_ISSUES.md)
