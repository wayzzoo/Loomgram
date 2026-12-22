# Licensing review

No project license selected. Swift Loom and loom-rs are MIT with separate
copyright notices. Preserve notices when redistributing. TDLib uses BSL-1.0.
Telegram macOS ships GPLv2 text; Unigram ships GPLv3. Check per-file grants,
including any later-version permission, before mixing sources. Review
screens, icons, fonts, demo assets and transitive dependencies separately.
The [Telegram macOS sources](../ui/screens/telegram/NOTICE.md) include
GPLv2 code and assets. Keep the upstream license and corresponding source
with builds. Review GPL compatibility and distribution terms before publishing.

`src/Loomgram.App/Fonts/OpenSans.ttc` packages Regular and SemiBold from
[OfficialSkins/Fonts](https://github.com/TelegramMessenger/telegram-macos/tree/63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63/skins/OfficialSkins/Fonts)
in a TrueType collection. Glyphs are unchanged. Keep the included
`Fonts/OFL.txt` (SIL Open Font License 1.1) with the fonts.

Before distribution check the name and [Telegram API terms](https://core.telegram.org/api/terms):
identify the app as independent, disclose Telegram API use, obtain our own
credentials, avoid the official logo and support required sponsored messages.
