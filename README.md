<h1 align="center">
  <img src="docs/loomgram.png" width="128" height="128" alt=""><br>
  Loomgram
</h1>

<p align="center">
  An unofficial Telegram client for Windows built with Telegram for macOS components.
</p>

<p align="center">
  <code>Windows 10 &amp; 11 · x64</code> &nbsp; <code>0.0.6-alpha</code>
</p>

<p align="center">
  <strong><a href="docs/DEVELOPMENT.md#loomgram-host">Build from source</a></strong> &nbsp; · &nbsp;
  <a href="ROADMAP.md">Roadmap</a> &nbsp; · &nbsp;
  <a href="docs/ARCHITECTURE_DECISION.md">Architecture</a> &nbsp; · &nbsp;
  <a href="#ru">По-русски</a>
</p>

<picture>
  <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/light.png">
  <img src="docs/screenshots/dark.png" alt="Loomgram on Windows showing a conversation about a weekend train trip and a photo of a mountain lake" width="100%">
</picture>

<p align="center">
  <a href="docs/screenshots/dark.png">Dark</a> &nbsp; / &nbsp;
  <a href="docs/screenshots/light.png">Light</a>
</p>

## Inside Loomgram

[Loom](https://github.com/TelegramMessenger/loom-rs) renders original
[Telegram for macOS components](ui/screens/telegram/NOTICE.md) in a WinUI 3 window.
Loomgram is an independent project in early alpha. It uses the Telegram API
through TDLib and is not affiliated with Telegram.

**0.0.6-alpha** added the chat archive, recovery of single-line cloud drafts
and a shortcut from a reply to the original message. [Full changelog →](CHANGELOG.md)

**In the development build**, send photos and files, play videos and video
notes in the conversation, and choose a different wallpaper for each chat.
Messages scroll behind the floating header and composer.

| Video and video note previews | Custom chat wallpaper |
| :---: | :---: |
| [![Video cover and circular video note](docs/screenshots/media.png)](docs/screenshots/media.png) | [![Photo wallpaper behind messages](docs/screenshots/wall.png)](docs/screenshots/wall.png) |

<p align="center">
  <sub>Captured on Windows with fictional chats · <a href="docs/screenshots/README.md">Photo credits</a></sub>
</p>

**For developers** &nbsp; `C#` `Rust` `C++` &nbsp; · &nbsp;
[Known issues](docs/KNOWN_ISSUES.md) · [Licensing](docs/LICENSING.md)

---

<a name="ru"></a>

## Loomgram для Windows

Loomgram — неофициальный клиент Telegram для Windows 10 и 11 (x64).
Движок [Loom](https://github.com/TelegramMessenger/loom-rs) отрисовывает
[оригинальные компоненты Telegram для macOS](ui/screens/telegram/NOTICE.md) в окне WinUI 3.
Проект на ранней стадии разработки, использует Telegram API через TDLib
и не связан с командой Telegram.

**В 0.0.6-alpha** появились архив чатов, восстановление однострочных облачных
черновиков и переход от ответа к исходному сообщению. [История изменений →](CHANGELOG.md)

**В сборке для разработчиков** можно отправлять фото и файлы, смотреть видео
и кружочки прямо в переписке и выбирать обои для каждого чата. При прокрутке
сообщения уходят под плавающую шапку и поле ввода.

[Сборка из исходников](docs/DEVELOPMENT.md#loomgram-host) · [Планы](ROADMAP.md) · [Известные ограничения](docs/KNOWN_ISSUES.md)
