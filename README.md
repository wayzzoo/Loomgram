# Loomgram

[English](#english) · [Русский](#русский)

## English

Loomgram is an unofficial Telegram client in early development for Windows 10 and 11 (x64).
The idea is to bring the look and feel of Telegram for macOS to Windows by running
the same interface files on both platforms.

**There’s no app to download yet.** You can’t sign in or send messages.

### How much of the Mac interface can we reuse?

Telegram writes much of its [Mac interface](https://github.com/TelegramMessenger/telegram-macos/tree/loom)
in Loom, a language for describing screens and how they respond to input.
Telegram’s [Rust implementation of Loom](https://github.com/TelegramMessenger/loom-rs)
can render those screens using the Windows compositor.

Take the [archive settings screen](https://github.com/TelegramMessenger/telegram-macos/blob/loom/packages/SettingsUI/Sources/SettingsUI/Loom/settings.archive.loom).
The `.loom` file describes the switches and what happens when you click them.
It also asks the app for your current settings and whether you have Premium.
Loomgram needs to answer those requests on Windows. The goal is to keep the
original file intact so future design changes can carry over from Telegram.

### What works today

The [first test screen](ui/screens/bootstrap.loom) compiles and runs in Loom’s
runtime. [Automated tests](tests/bootstrap.rs) check button presses, the Escape
key and scrolling through 1,000 rows. They run without a window.

The [first Windows build](https://github.com/wayzzoo/Loomgram/actions/runs/51059024622)
produced `loom-window.exe`, Telegram’s test viewer for Loom pages.
Next we’ll check Cyrillic text, animations and scrolling in that window,
then try an original Telegram screen and [track what needs adapting](COMPATIBILITY.md).

[Build and test locally](docs/DEVELOPMENT.md) · [Roadmap](ROADMAP.md)

---

## Русский

Loomgram — неофициальный клиент Telegram для Windows 10 и 11 (x64) на ранней
стадии разработки. Мы хотим перенести на Windows внешний вид и поведение
Telegram для macOS, используя те же файлы интерфейса.

**Приложения для скачивания пока нет.** Войти в аккаунт и отправлять сообщения
ещё нельзя.

### Что можно перенести из версии для Mac?

Значительная часть [интерфейса Telegram для macOS](https://github.com/TelegramMessenger/telegram-macos/tree/loom)
написана на Loom. Этот язык описывает, как выглядит экран и как он реагирует
на действия пользователя. Telegram также разрабатывает [движок Loom на Rust](https://github.com/TelegramMessenger/loom-rs),
который умеет отрисовывать интерфейс средствами Windows.

Возьмём [настройки архива](https://github.com/TelegramMessenger/telegram-macos/blob/loom/packages/SettingsUI/Sources/SettingsUI/Loom/settings.archive.loom).
В файле `.loom` описаны переключатели и их поведение. Там же экран запрашивает
у приложения текущие настройки и проверяет, есть ли у пользователя Premium.
Задача Loomgram — отвечать на эти запросы в Windows. Если исходный файл удастся
сохранить без изменений, обновления дизайна можно будет переносить напрямую
из Telegram.

### Что уже работает

[Первый тестовый экран](ui/screens/bootstrap.loom) компилируется и выполняется
в движке Loom. [Автотесты](tests/bootstrap.rs) проверяют нажатия кнопок,
клавишу Escape и прокрутку списка из 1 000 строк. Эти проверки проходят без окна.

[Первая сборка для Windows](https://github.com/wayzzoo/Loomgram/actions/runs/51059024622)
прошла успешно. Мы собрали `loom-window.exe` — утилиту Telegram для просмотра
страниц Loom. В ней проверим кириллицу, анимации и прокрутку.
Затем попробуем запустить оригинальный экран Telegram и отметим
в [таблице совместимости](COMPATIBILITY.md), что придётся адаптировать.

[Сборка и тестирование](docs/DEVELOPMENT.md) · [Планы разработки](ROADMAP.md)
