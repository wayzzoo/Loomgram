# Telegram macOS sources

Source: [TelegramMessenger/telegram-macos](https://github.com/TelegramMessenger/telegram-macos/tree/63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63).
See the upstream [license](LICENSE). Changes by Loomgram, 2026-12-22:

- `packages/TelegramTheme/Sources/TelegramTheme/Icons`: unchanged SVG files.
  `icons.loom` and `emoji.loom` extract paths and apply SVG matrices.
  The experimental `msg_emoji_*` icons are not used as reaction media.
  Colors and placement are local.
- `packages/ChatListUI/Sources/ChatListUI/Loom/chatlist.folders.loom`:
  `../adapted/chatlist.folders.loom` ports the text-only tab layout, badge
  placement and indicator calculations. It takes local tab data and a selection
  binding. The Mac skin's button, text, indicator and badge use basic Loom
  primitives here; measured entities, glass badges, menus and drag are pending.
- `../adapted/chatlist.list.loom` extracts the detailed plain-message branch
  from the same package's `chatlist.list.loom` and `unreadBadge` from
  `chatlist.row-fields.loom`. `ChatListRowContent` and `ListHighlight` are
  unchanged desktop-base components. `ChatRowSummary`, `ChatRowPortrait`
  and `UnreadCount` omit masks and glass and use fixture text and colors.
- `packages/ChatUI/Sources/ChatUI/Loom`: unchanged bar, motion and date
  modules. `../adapted/chat.input.send.view.loom` substitutes local icon
  sizing and record merging.
- `skins/desktop-base/components`: `../adapted/ChatInputSend*.loom` adds
  explicit imports and a local Picture component, omits field blur and
  the sparkle time offset. The local chat page supplies state and actions.
- `SearchFieldFrame` uses a plain native editor and the transformed
  `Icon_SearchField.svg` path in `search-icon.loom`. `SidebarPanel` supplies
  the 20-point corner reference. `MessageBubbleMask` uses the standard
  16/8 radii from `TelegramTheme/ChatMessageBubbleImages.swift`. The tail
  approximates the original ellipse subtraction with a filled vector path;
  neighbors are inferred from the sender in the local fixture.
