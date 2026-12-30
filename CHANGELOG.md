# Changelog

This log follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
Dates mark development milestones. Tags do not imply a public binary release.

## [Unreleased]

### Added

- Show the member count in group headers when Telegram provides it.
  Typing and other chat activity temporarily take precedence.
- Scroll messages behind the floating chat header and multiline composer
  with a blurred background that fades toward the conversation.
- Open the macOS attachment menu from the paperclip and navigate it
  with the mouse or keyboard. Stage one photo, video, audio track or
  document from the picker, clipboard or Explorer, then send it with
  an optional caption or reply. Pasted screenshots use PNG.
- Show the staged photo in its outgoing bubble while the matching
  message is pending, including its optional caption.
- Animate composer resizing, reply and attachment previews, and the switch
  between the microphone and Send. Restoring a draft skips the plane flight.
- Animate search, tab selection, folder badges, conversation opening,
  single new text messages at the bottom and read receipts. These transitions
  respect the Windows animation setting.
- Show the macOS microphone icon when the composer is empty. Voice recording
  is still unavailable.
- Let the multiline chat composer grow with the draft and shrink when cleared.
- Keep attachment, emoji and send buttons aligned at the bottom as the draft grows.
- Center the placeholder and single-line draft vertically in the composer.
- Disable Send when the draft contains only whitespace or is empty and no file is attached.
- Click a video or video note preview to download the full file and play
  it in the conversation. Click again to pause or resume.
- Display individual chat photo wallpapers with dark theme dimming for
  supported JPEG and PNG files up to 4 MiB without blur.
- Show circular previews for video notes with supported TDLib thumbnails.
- Show duration at the lower left of video note previews.
- Show timestamps and outgoing delivery checks on video notes even when
  their duration is unknown.
- Show video duration in the upper-left corner of video covers.
- Preview the macOS drawn text list with synthetic chats, edit labels
  and delivery checks in a separate Debug window.
- Test image captions and muted video playback in rectangular and
  circular media slots in the Debug history preview.
- Show date changes, unread boundaries, quoted replies and group
  senders in the drawn history preview.
- Preview a local audio track with playback bars, pause and a scripted
  seek in Debug builds.
- Show two- and four-image albums in the Debug history preview.
- Preview a local document thumbnail, filename and size in the drawn list.

- Show the Telegram macOS unread separator at the first unread incoming
  message once the history reaches the opening read boundary.
- Use Ctrl+E or Ctrl+Shift+F to search chats, Ctrl+9 to open the archive
  and Ctrl+Alt+Home/End to select the first or last loaded chat.

### Changed

- Load message details and quoted replies on demand through the same
  history provider in the client and the Debug preview.
- Use Mac date separator spacing and display the calendar date for
  earlier days, adding the year only when it differs from today.
- Ctrl+Page Up/Down now moves between chats. Ctrl+Shift+Up/Down moves
  between folders and stops at the ends, following Unigram.
- Measure text when the chat list builds a message row. Resizing no longer
  sends the entire history to Loom a second time.
- Split the chat header into a title and a separate group of call, search
  and menu icons. The icons are disabled until their actions are connected.
- Use Inter Regular at 12 DIP for messages and media captions. Keep
  Open Sans for timestamps and the chat list.

### Fixed

- Keep deleted messages and hidden media out of delayed history pages.
  Preserve edits, replacement files and reactions received while loading.
- Preserve the member count in the header when a supergroup summary
  omits it.
- Keep the latest slow-mode restriction on attachments when group details
  arrive out of order.
- Clean up temporary hot reload pages when development windows close,
  including while the compiler is still running.
- Reload the active development page when a compiler library manifest
  changes, including saves that replace the file atomically.
- Avoid repeatedly decoding unreadable avatars and message previews.
  Retry when Telegram supplies a replacement file.
- Stop playback when its message is removed or replaced, and discard
  downloads from an earlier version of the message.
- Keep message and call dates, last-seen labels and midnight refreshes in
  the same time zone across daylight-saving changes.
- Apply Telegram's current attachment caption limit and count supplementary
  characters such as 📷 once.
- Open the offline group and history previews from a fresh Debug build
  without manually copying a page.
- Load group sender avatars even when the sender is outside the contact
  list and has no separate chat.
- Keep online indicators and the attachment menu visible above avatars.
- Correct the headless page test recipe in the development guide: it now
  builds the patched engine, passes each page its compiler libraries and
  runs the bootstrap, auth and chats suites.
- Keep attachment slow mode active until its fractional deadline instead
  of releasing it at the preceding whole second.
- Fix a Windows crash when switching between Chats and Settings with
  animated transitions and native avatars.
- Keep outgoing photo previews flush with the bubble edges during upload,
  with or without a caption.
- Use the selected Loom compiler for Debug hot reload so edited pages
  can use the same modifiers as the initial build.
- Wrap local uploads in the media objects required by the pinned TDLib
  for photos, videos, documents and audio.
- Prevent a WinUI crash when opening the paperclip menu with animated
  icons, including after switching to a shorter window.
- Size video previews using the original video dimensions when available
  and show only the sender's caption below or above the preview.
- Restore the six-point tail inset and use the Telegram macOS curve at
  the end of each message group.
- Position timestamps, edit labels and delivery marks with Telegram
  macOS status frames, preserving both original 12-point icon canvases.
- Remove the extra frame around photo previews and show the time and
  read marks over photos without a caption below.
- Keep consistent padding within message groups and move timestamps below
  the last line when plain text leaves too little room.
- Measure folder titles with the bundled Open Sans font to prevent
  premature ellipses beside unread counts.
- Align the Calls title offset to whole physical pixels to avoid blurry text
  at common Windows display scales.

## [0.0.6-alpha] - 2026-12-23

### Added

- Browse archived chats from All Chats. Press Escape or select Chats again
  to return. Archive search is limited to known archived chats.
- Use Ctrl+Page Up/Down to switch folders and Alt+Up/Down to open adjacent
  chats in the current list or search results.
- Click a reply to load older history and center the original in the same
  chat. Press Escape or scroll with the mouse wheel to cancel the jump.
- Show video covers in conversation history, falling back to a JPEG or PNG
  thumbnail when a suitable cover is unavailable.
- Show bold, italic, underlined, strikethrough and monospaced text in
  messages and captions. Edited messages carry an indicator by the time.
- Restore plain, single-line Telegram drafts when opening writable chats.
  Local edits and clears take priority during the session. Cloud drafts
  remain read-only, including after sending a message.

### Fixed

- Reopen the same contact reliably and clear the previous conversation
  while the next history page is loading.
- Reduce memory allocations when presence changes in long group chats.
- Keep TDLib search ranking and show empty results correctly. Switching
  folders clears search without adding outside results to the folder.
- Choose another photo size when the preferred preview exceeds the 4 MiB
  limit. Skip previews in secret chats and for messages with an active
  auto-delete timer. Ignore late downloads after a preview is removed.
- Mask text spoilers in conversations, chat previews and replies. Spoilers
  stay hidden; revealing them is not available yet.

## [0.0.5-alpha] - 2026-12-23

### Added

- Separate conversation history by local calendar day and refresh dates at midnight.
- View your name, public username and avatar in Settings.
- See online dots and sent/read checks in the chat list.
- Use Ctrl+1 through Ctrl+4 for Contacts, Calls, Chats and Settings, Ctrl+F
  for chat search and Ctrl+End outside text fields for the latest message.
- Browse recent calls, including missed calls and durations, with older
  entries loaded on scroll. Calling and redial remain disabled.
- Show pinned chats, mute state, manual unread marks and text draft previews.
- Identify documents, audio tracks, polls and more service events in previews.

## [0.0.4-alpha] - 2026-12-23

### Added

- Browse Telegram contacts with avatars and presence, and open their private
  chats even when they are outside the current folder.
- Search up to 100 locally known chats through TDLib across folders.
- Show incoming typing, recording and upload activity in chat previews and
  headers. Refresh presence as time passes and identify bots.
- Show group authors in previews and replies. Tap a reply to jump to a
  message already loaded in the conversation.
- Show online and last-seen status in private conversations.

### Changed

- Show weekdays for recent chats, compact dates for older chats and only the
  time inside conversations. Center previews and round the chat hover highlight.

### Fixed

- Fetch up to 100 messages at a time, retry temporary server failures and
  retain the reading position when earlier history arrives.
- Open and close TDLib chats on selection changes and keep history on repeated clicks.
- Scroll the folder strip with the mouse wheel without showing a scrollbar.
- Restore mouse-wheel scrolling in the conversation history on Windows.

## [0.0.3-alpha] - 2026-12-22

### Added

- Send text and reply in writable private chats and groups without topics.
  Double-click a message to reply. Press Escape to cancel.
- Keep separate drafts in memory until the app exits. Failed sends retain the text.
- Load older messages in batches of 50 when scrolling up.
- Show outgoing read status. Mark messages read when the active conversation
  reaches the bottom and the latest message is an eligible incoming message.
- Show chat avatars, individual photos with captions and video thumbnails.
- Reload Loom pages in opt-in local debug builds automatically or with F5.
- Add offline chat checks, a media preview and build caches for Windows CI.

### Changed

- Use the available content width for short replies and place timestamps
  and checkmarks at the bottom right of the bubble.
- Share the application version across the Windows build and TDLib clients.

### Fixed

- Keep photos and avatars clear of the header, message field and bottom tabs.
- Expand the clickable area of the message field and hide the F5 tooltip.

## [0.0.2-alpha] - 2026-12-22

Retrospective milestone at `79216c8`. The original build reported `0.0.1-alpha`.

### Added

- Sign in with a QR code and a two-step verification password.
- Load Telegram folders, chat previews, unread counts and recent history via TDLib.
- Receive new messages, edits and deletions in the open conversation.

## [0.0.1-alpha] - 2026-12-22

### Added

- First versioned Windows x64 preview with a native WinUI window and Loom rendering.
- Sidebar tabs, local sample conversations and a settings preview.
