# Telegram macOS sources

Source: [TelegramMessenger/telegram-macos](https://github.com/TelegramMessenger/telegram-macos/tree/63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63).
See the upstream [license](LICENSE). Changes by Loomgram, 2026-12-22:

- 2026-12-26: `../adapted/Menu.loom` extracts `Menu`, `MenuSeparator` and
  the ordinary `MenuItemEntry` branch from LoomTelegram `Resources/prelude.loom`.
  The separator omits unsupported `hardEdges`. Special rows are excluded.
  Windows binds hover on ordinary icon rows and places the menu inside
  the chat viewport with a scrollable height limit. The attachment-only
  adaptation bounds eager loops to four rows and five separator groups.
- 2026-12-26: `../adapted/MenuRow.loom` contains `menuIconGap`, `MenuRow`,
  `MenuRowFrame` and `MenuBadge` from LoomTelegram `Resources/prelude.loom`.
  The pinned compiler lacks `playback`, `smoothFonts` and `pixelCenter`;
  those modifiers are omitted. `menu/menu_{camera,file,music,shared_media}.tgs`
  are unchanged from `Resources/tgs/menu/`. The Windows host uses Skottie
  for the normal and hovered `Media` keys.
- 2026-12-26: `chat.input.attach.menu.logic.loom` is unchanged from
  `packages/ChatUI/Sources/ChatUI/Loom/`. `../chats.loom` maps TDLib
  permissions to its photo, video, file and music inputs.
- 2026-12-26: `../adapted/ChatInputMicrophoneGlyph.loom` translates both
  SVG paths from desktop-base `ChatInputMicrophoneGlyph` to Loom `Path`,
  retaining the coordinates, stroke width, round caps and trim range.
  `../chats.loom` switches between the empty and send states from ChatUI
  `chat.input.loom`. Recording remains unavailable.
- 2026-12-26: `../chats.loom` uses ChatUI `chat.input.motion.loom` for
  the plane and adapts `chat.input.sendcluster.view.loom` visibility timing.
  `../adapted/MessageBubbleMask.loom` uses the read check scale from
  `chat.history.drawn.bubble.loom`. The text arrival fade uses the opacity
  timing from `chat.history.list.drawn.loom`. Search, tabs and folders adapt
  desktop-base `SearchFieldFrame`, ChatListUI `main.tabbar.loom` and
  `chatlist.folders.loom` to Windows motion preferences.
- 2026-12-24: `../adapted/MediaBubble.loom` uses the `MediaVisualCell`
  player branch from `families/chat.loom`. `../chats.loom` connects the
  round video frame and tap action to the Windows playback host.
- 2026-12-24: `../adapted/ChatWallpaper.loom` specializes desktop-base
  `ChatWallpaper` for photos. Windows uses a clipped fill image for the
  wallpaper gradient's image input. `chats.loom` adapts ChatUI's
  `chat.screen.loom` wallpaper layer without slide motion or `hitThrough`.
- 2026-12-24: `../adapted/VideoMessageFrame.loom` uses the circular
  desktop-base frame and the `AudioDurationPill` from `families/chat.loom`.
  The timestamp uses the non-blurred `RoundStampPill` and `QuoteBox`
  branches with the original `audioRow` geometry.
  The static preview uses the existing service tint without blur or unread state.
- 2026-12-24: `../adapted/MediaBubble.loom` uses the non-blurred
  `MediaAccessory` background from desktop-base and the static label
  geometry from ChatUI `chat.history.video-accessory.loom`. WinUI measures
  the text. Transfer controls and animated counters are omitted.
- 2026-12-24: `tools/album-grid.mjs` ports the geometry and corner flags
  from `packages/ChatCore/Sources/ChatCore/ChatAlbumGrid.swift`.
  `tests/album-grid.mjs` adapts `ChatCoreTests/ChatAlbumGridTests.swift`.
  `tools/history-preview.mjs` extracts list-mode branches from ChatUI
  `chat.history.*`, LoomTelegram `families/chat.loom` and `prelude.loom`,
  desktop-base `VideoMessageFrame`, and TelegramTheme check and music SVGs.
  See [preview scope](../../../docs/HISTORY_PREVIEW.md) for omissions.
- 2026-12-23: `node tools/sidebar-icons.mjs` extracts the painted paths
  and clip silhouettes from `Icon_ChatListPinned`, `Icon_DialogMute`,
  `Icon_CallOutgoing` and `Icon_CreatePhoneCall` under `tabs/`, applying
  the original TelegramTheme SVG matrices. `sidebar-icons.loom` uses the
  resulting paths in the detailed chat list and recent calls.
- 2026-12-23: `../adapted/chatlist.list.loom` uses `ArchiveCollapsed`
  from ChatListUI `chatlist.list.loom` and desktop-base `ArchiveSummary`.
  The same generator applies the original TelegramTheme matrices to
  `tabs/Icon_FilterArchive.svg` and `tabs/Icon_Peer_Music_Chevron.svg`.
  The title uses local callout styling. Pixel snapping is unsupported;
  the original 30-point height, margins, border and corner radius remain.
- `../adapted/ReplyHeader.loom` specializes the text-only branches of
  desktop-base `ReplyHeader` and `ComposerAccessoryPreview`, with plain
  text and the single-color stripe from `chat.input.accessory.view`.
  The accessory dismisses on tap or Escape; menus, thumbnail, rich spans
  and cross-chat quotes are unavailable.

- 2026-12-23: `chat.history.media-layout.loom` and the functions in
  `../adapted/chat.history.text-layout.loom` come from
  `packages/ChatUI/Sources/ChatUI/Loom`. `chat.history.poll-layout.loom`
  is an unchanged dependency of `chat.history.status.loom`. `node
  tools/history.mjs` extracts the entire row record and pure planning
  functions from the pinned metrics and status pages in `tools/telegram`.
  It omits three unsupported localization and compact-number functions.
  The static metadata branch of `chat.history.drawn.bubble.loom` uses
  the original mark canvases in `../adapted/MessageBubbleMask.loom`.
- `../adapted/MediaBubble.loom` specializes the `c.still` branch of
  `skins/desktop-base/components/MediaBubble.loom` to one cell. Loom
  `Image` reads TDLib previews through the Windows presenter. The static
  `MediaVisualPill` branch uses the original `BubbleFill` with a translucent
  black fill, without blur or `aboveNatives`. Albums and playback are omitted.

- `../adapted/chatlist.list.loom` uses `ChatRowPortrait.loom` in the
  visible, unmasked state and `prelude.loom`'s `Avatar` circle branch.
  Windows uses `Media` for the TDLib thumbnail, with the existing initials
  underneath while the file is unavailable.

- `auth/` preserves the selected `auth.*` pages from
  `packages/AuthUI/Sources/AuthUI/Loom`, the `auth.loom` family from
  `packages/LoomTelegram/Sources/LoomTelegram/Resources/families` and
  `Auth*.loom` and `QrLoginCard.loom` from `skins/desktop-base/components`.
  `../adapted/auth.loading.loom` specializes the prelude's `BusyIndicator`
  to the standard variant requested by the loading page.
- `../auth.loom` mounts the ready QR branch of `auth.qr` and `QrLoginCard`,
  the password branch of `auth.password`, and the loading page at the root
  step width. It uses English strings from `Telegram-Mac/en.lproj`, WinUI
  media and secure text input, and omits unavailable transitions and actions.
  `auth/*.tgs` are from `Resources/tgs` and `auth/Icon_Eye_*.svg` from
  `packages/TelegramTheme/Sources/TelegramTheme/Icons`. The Windows media
  bindings follow `AuthUI/AuthLoomMedia.swift`. `AuthQrImage.cs` ports
  the cutout, marker geometry and corner rules from `QRCodeGeometry.swift`
  and `QRCode.swift` in `packages/TelegramHelpers/Sources/TelegramHelpers/QRCodeUtils`.
  QRCoder supplies the module matrix in place of Core Image.
- `tabs/` preserves `main.tabs`, `main.tabbar` and `contacts.list` from
  `packages/ChatListUI/Sources/ChatListUI/Loom`, `calls.recent` from
  `packages/CallsUI/Sources/CallsUI/Loom` and four `Resources/tgs/tab_*.tgs`.
  Run `node tools/tab-stills.mjs` to extract final vector frames into
  `tab-stills.loom`. No animation player is bundled.
- `../adapted/main.tabbar.loom` ports the four single-account slots and
  badge from `main.tabbar` and `LoomTelegram/Resources/families/chatList.loom`.
  Local bindings replace the Swift host. The selection uses the resting
  geometry and tint from Swift Loom `TabGroup.swift`. The capsule is opaque;
  the scrim, menus, gestures, drag reordering and animated counters are absent.
- `../adapted/contacts.list.loom` and `../adapted/calls.recent.loom` use
  the plain contact and recent history branches of the original pages and
  `LoomTelegram/Resources/prelude.loom`. The 2026-12-23 port binds Avatar,
  CallListStart and the unmarked, non-pending CallListRow to TDLib data.
  Calls appear individually. New calls, redial and deletion are unavailable;
  the disabled empty-state action uses the approved capsule radius.
- `tabs/settings*.loom` comes from `packages/SettingsUI/Sources/SettingsUI/Loom`.
  The local root uses the default nine preferences, header and row metrics
  from `settings.root`, `families/settings` and the prelude. Search filters
  local Russian titles; appearance toggles the host theme. On 2026-12-23
  the read-only header added desktop-base `ProfileAvatarFrame` and the
  plain branches of `AccountHeader`, `AccountCover` and `RowSurface`
  (summary). It omits the phone, chevron and unavailable actions. Account controls
  and detail pages are unavailable. `node tools/settings-icons.mjs` extracts
  the paired TelegramTheme SVG paths listed in `Appearance.swift`.
- `packages/TelegramTheme/Sources/TelegramTheme/Icons`: unchanged SVG files.
  `icons.loom` and `emoji.loom` extract paths and apply SVG matrices.
  The experimental `msg_emoji_*` icons are not used as reaction media.
  Colors and placement are local.
- `composer-icons.loom` applies the matrix from `Icon_ChatAttach.svg`.
  `../adapted/ComposerButtonGlyph.loom` uses that path and the circle,
  ellipses and mouth from `Icon_Entertainments.svg` for the shared picker
  control. `ChatInputStagedTile.loom` is unchanged from desktop-base.
  The single-file composer reuses the tile and the image branch of
  `chat.input.staged.view.loom` with the desktop-base `ChatInputStagedThumb`
  geometry. Windows supplies thumbnail pixels through `Image` and keeps
  the existing filename fallback. The Mac context menu is unavailable.
- `RoundedFill.loom` is unchanged from `skins/desktop-base/components`.
  The header and composer use it while glass is disabled.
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
  On 2026-12-23 the detailed row gained `ChatListOnlineDot` and the
  sent/read branches of `ChatListDelivery` from `families/chatList.loom`.
  The paths are already in screen coordinates, so the AppKit flip is absent.
- `packages/ChatUI/Sources/ChatUI/Loom`: unchanged bar, motion and date
  modules. `../adapted/chat.input.send.view.loom` substitutes local icon
  sizing and record merging.
- `tools/history.mjs` extracts the opaque branch of desktop-base
  `DatePill` for `../adapted/DatePill.loom` and maps the date metrics.
  The original `DatePill` and `chat.history.date-pill.loom` are in
  `tools/telegram`. WinUI measures the label for `dateLayout` and formats
  unscheduled Russian dates. The counter and motion are inactive.
- `tools/history.mjs` imports desktop-base `UnreadSeparator`, the fill
  branch of `ServiceMessage` and `unreadRow` from `chat.history.header-texts`.
  WinUI supplies the localized label and its size. The layer loop is bounded
  to the two entries returned by `unreadRow`. `chat.history.header.frames.loom`
  is unchanged. Original components are preserved in `tools/telegram`.
- `../adapted/MessageBubbleMask.loom` (2026-12-23) uses the static
  `Text(spans:)` branches of desktop-base `MessageText` and `MessageMetaText`
  for the body, captions, time and edit label from `chat.history.drawn.bubble`.
  Plain messages use `textRow` offsets; formatted text, replies and captions
  retain the stack layout. Text morphs are omitted.
- `skins/desktop-base/components`: `../adapted/ChatInputSend*.loom` adds
  explicit imports and a local Picture component, omits field blur and
  the sparkle time offset. The local chat page supplies state and actions.
- `SearchFieldFrame` uses a plain native editor and the transformed
  `Icon_SearchField.svg` path in `search-icon.loom`. `SidebarPanel` supplies
  the 20-point corner reference. `MessageBubbleMask` uses the standard
  16/8 radii from `TelegramTheme/ChatMessageBubbleImages.swift`. The original
  `skins/desktop-base/components/MessageBubbleMask.loom` is preserved in
  `tools/telegram` under the same license. `node tools/message-tail.mjs`
  resolves its standard iOS tail's `destinationOut` ellipse against the
  original path and rectangle at build preparation time. `message-tail.loom`
  contains the resulting arc and quadratic segments. Neighbors are inferred
  from sender, day and the original `groupWindow` cutoff.
