# Progress — 2026-12-30

- For #34, added gradient image masks through the existing application
  modifier interface and Windows Composition. All 27 compiler checks
  and four native mask tests passed, including 16 image and DPI
  combinations. The original StickerFrame now reaches zIndex.
  Animated shimmer and complete sticker rendering remain unavailable.

- For #26, `--message-presentation-check` passed 83 assertions across
  40 inputs from the pinned macOS presentation tests. They cover forward
  destinations, pin options, media actions, HLS ordering, ringtone
  limits and confirmations. The shared Debug x64 host built without
  warnings and `--message-menu-check` also exited 0. Both probes use
  synthetic data and test strings. Native menus remain unavailable.

- For #37, a delayed history page reproduced a hidden voice note becoming
  playable again. Pending edits, content replacements and media suppression
  now merge with reactions before the store builds playback metadata.
  Deletion takes precedence over subsequent content updates. The offline
  store suite confirmed only the newest file was requested after two
  replacements, and all 16 chat tests passed.

- For #26, `--message-menu-check` passed all 47 original expectations
  with test English strings, including eleven full record comparisons
  and four date-title checks. Debug x64 built without warnings. The
  extraction count guard reproduced identical bytecode. This exercises
  the menu function directly; native presentation and actual translation
  resources remain unverified.

- For #20, Debug x64 built without warnings and `--image-cache-check`
  passed. Unreadable avatars and stills have separate 64-entry failure
  caches. After 65 corrupt avatars, 100 repeated reads caused no extra
  request. An unchanged completion skipped decoding; a replacement PNG
  restored the avatar without disturbing the still cache. The group
  `--avatar-check` also passed; pixel order remains unverified.

- For #39, a zero count in `updateSupergroup` reproduced a disappearing
  header count. A brief record with an unknown count now leaves cached
  and pending full information intact. A zero in full information still
  clears the label, as does a zero for a basic group. Both arrival orders
  passed in the offline store suite and all 16 chat tests passed.

- For #37, the store decodes bounded five-bit voice waveforms for the
  original `wp` and `wm` fields. The offline store and 16 chat tests
  passed, including byte crossings, padding, silence, old snapshots,
  malformed data and the 1 KiB packed limit. Debug x64 built without
  warnings. `--playback-check` exited 0 after silent Opus completion,
  player cleanup, replay and video transitions. The original controls remain
  unavailable pending `.flightTarget` and subsequent dependencies.

- For #26, the Windows probe now covers all 29 pinned menu inputs.
  Eleven structural comparisons and eighteen additional cases passed,
  including distinct HLS quality keys, compact actions, scheduled albums
  and the twenty-message rescheduling limit. Debug x64 built without
  warnings and `--message-menu-check` exited 0. English strings are
  test fixtures. The original date-title assertions and native menu
  presentation remain unverified.

- For #35, `tests/Stickers` passed with temporary WebP files in both
  TDLib sticker directories. The decoder preserved partial alpha and
  rejected photo, thumbnail, nested, alternate-stream, other-profile,
  relative, locked, missing, short and oversized inputs. Reparse-point
  rejection was not exercised. No live sticker rendering was enabled.

- For #25, reselecting a protected chat message reproduced a conflicting
  properties reply granting copy and save. Chat protection now vetoes
  both; message-level save restrictions veto local saving independently.
  TDLib `can_be_copied` covers forwarding with copy options. Clipboard
  access and menu actions remain unavailable. The offline store and all
  16 chat tests passed, including stale grants and chat replacement.

- For #26, `node tools/check-message-menu.mjs` compiled the original
  action logic with test-only Windows date bindings. The first offscreen
  run checked too early. Draining Loom events synchronously passed all
  eleven structural comparisons and the UTC date check in Debug x64
  (`--message-menu-check`, exit 0, no build warnings). Localized titles,
  nested menus, pointer targeting and presentation remain unverified.
  [Reproduction and scope](../COMPATIBILITY.md#message-menu-compiler-check).

- For #30, a delayed first history page reproduced a deleted message
  returning after a reaction update. The store now retains deletions and
  early reaction changes for the outstanding page only, including explicit
  empty reactions. Switching chats discards pending changes. The offline
  store suite and all 16 chat tests passed after the fix.

- For #39, a delayed full group response cleared a newer slow-mode
  restriction in the offline store test. Independent request tracking
  now preserves count-only and delay-only updates across both reply
  orders. The store suite and 16 chat tests passed, including expiry.

- For #37, `tests/Voice` and Debug `--playback-check` passed with a
  locally generated silent Ogg Opus and MP4. The Windows host dropped
  a delayed callback after navigation, stopped on deletion, navigation
  and disposal, switched players in both directions and paused/resumed
  video. The first build reported five previously seen PRI249 resource
  qualifier warnings. The incremental rebuild and both `--playback-check`
  and `--image-cache-check` passed without warnings after updating shared
  diagnostics. No video pixels or live voice controls were tested.

- For #34, the patched compiler now accepts the unmodified `QuoteBar`.
  The original `StickerFrame` reaches the shimmer image mask at
  `families/chat.loom:904` (`frame.loom:87:18`). The upstream compiler
  still rejects the path control and `QuoteBar`. A runtime test compared
  dynamic path masks at heights 12 and 24. The compiler corpus and all
  25 host tests passed, including six rejected variants. No native sticker rendering
  or macOS visual comparison was performed. See the [probe](../COMPATIBILITY.md#stickerframe-compiler-check).

- For #2, the native Debug `--composer-check` found the writable WinUI
  TextBox at all twelve sample points before and after history scrolling
  with and without sender photos. Pointer and keyboard focus requests,
  synthetic selection replacement and removal of the read-only group's
  editor passed. `--avatar-check` also passed. No global pointer or Tab
  input was injected. The original click failure remains unreproduced.

- For #1, `--avatar-preview` uses 60 synthetic rows, delayed and replaced
  PNGs, an online contact and the attachment menu. The first Debug build,
  Settings and attachment checks passed. Two `PrintWindow` attempts at
  96 DPI returned a black client area. A subsequent Settings run timed
  out. With a dispatcher queue timer, the rebuilt `--avatar-check` exited
  zero: the menu stayed open during both loads, both IDs reached the cache
  and dismissal succeeded. Menu layering, the online dot, scrolling and
  144 DPI remain unverified.

- For #42, compared [Windows update options](WINDOWS_UPDATES.md) against
  the unpackaged x64 project and DPAPI profile paths. Velopack's default
  install root would overlap both profiles with a `Loomgram` package ID.
  The proposal includes a publication gate and synthetic recovery tests.
  No installer, signing service, update or rollback was exercised.

- For #16, `node tools/check-compatibility.mjs` matched all 20 expected
  compiler outcomes across ten isolated inputs. The renderer matched
  the tracked patch. [Results](../COMPATIBILITY.md#compiler-comparison)
  cover compilation only; no runtime or native visual claims were added.

- For #11, `tests/Reload` disposed two reload sessions in sequence, one
  during compilation. Both temporary outputs disappeared. A second
  window's output, a packaged page and an unrelated file survived.
  Debug x64, Settings and attachment checks passed. The cleanup test
  exercised the actual compiler and output owner outside WinUI.

- For #10, `tests/Reload` passed invalid writes and atomic replacement
  for all three manifests, nested Loom changes and unrelated file checks.
  The compiler returned 2 for invalid JSON and preserved the last binary.
  Debug x64, Settings and attachment checks passed. Visible diagnostics
  and manual F5 input were not compared in a live window.

- For #20, `--image-cache-check` inspected the serialized Loom ready IDs.
  Touching ID 1 before loading ID 97 evicted ID 2. Two pending requests
  shared one download and a post-disposal reply published no new IDs.
  The separate 16-still budget, Settings and attachment checks passed.

- For #9, the native Debug `--image-cache-check` counted one decode for
  the initial corrupt still, 100 repeated requests and an unchanged file
  completion. A replacement PNG decoded on the next completion. The test
  also verified 64 failed entries and independent 16-image LRU eviction.
  ChatStore, Settings and attachment checks passed; no paths were logged.

- For #37, the dedicated Windows voice player passed `tests/Voice` with
  silent synthetic Ogg Opus, pause, resume, end of stream, a corrupt header
  and a file outside `voice`. The eight-component `VoiceMessage` closure
  failed at `.flightTarget` (`families/chat.loom:2381`, extracted line
  21:14). Store tests passed voice protection, deletion, replacement,
  chat switches and video request checks. Debug x64, Settings and
  attachment checks passed. No voice UI was enabled. Live audio and
  native video playback were not tested.

- For #26, `node tools/check-message-menu.mjs` matched both expected
  diagnostics: the `telegram:dates` import and then `shortTime` in the
  original dates module. The separate presentation logic compiled.
  [Source trace and reproduction](../COMPATIBILITY.md#message-menu-compiler-check).
  Native selection, positioning and dismissal remain unverified.

- For #30, the offline store checks passed initial and replaced standard
  reactions, selection changes, duplicate updates, empty totals, old
  snapshots, unrelated chats and removed messages. Paid, custom, unknown
  and tag entries are excluded. Debug x64, Settings and attachment checks
  passed. The history data has no reaction UI or mutation commands yet.

- For #25, one explicit message selection requests TDLib properties.
  The offline suite passed same-ID chat switches, reselecting a row,
  out-of-order and failed replies, missing flags, dismissal, edits and
  deletion. Local and shared deletion rights remain separate. Debug x64
  built without warnings; Settings and attachment checks passed. No menu
  calls this API yet and no account or destructive action was used.

- For #39, synthetic basic group and supergroup updates passed the offline
  store checks for Russian plurals, unknown totals, activity expiry, late
  results, separate ID spaces, channels, private chats and slow mode.
  Debug x64, Settings and attachment checks passed. A native capture of
  `--group-preview` in a 440-pixel window showed “1234 участника” under
  the title. All 16 chat tests passed, including a 400 DIP header with
  synthetic wide text at 100%, 125%, 150% and 200%. No matched macOS
  capture or live account was used.

- For #35, ChatStore now retains static WebP metadata only on eligible
  history rows. Offline tests cover the original file versus its thumbnail,
  photo access denial, TGS/WebM exclusion, oversized replies and stale
  completions after replacement, ephemeral content or navigation.
  The decoder fixture targets Windows x64 like the app; the initial generic
  .NET target requested uncached macOS native assets.
  The Windows tests passed with transparent, translucent and opaque pixels,
  mismatched dimensions, invalid data, an animation flag and size limits.
  The incremental Debug x64 build had no warnings or errors. Settings and
  attachment checks exited zero. No sticker rendering or scale comparison
  was possible while #34 blocks the original frame.

- For #34, both pinned compiler runs matched the [mask reproduction](../COMPATIBILITY.md#stickerframe-compiler-check).
  Only the patched compiler accepted the path control. The original frame
  remains blocked at compile time in `QuoteBar`; no native capture was possible.

- For #8, offline ChatStore checks passed with a synthetic time zone on
  23-, 24- and 25-hour days. They check message and call timestamps one
  second before midnight, the refresh deadline and the last-seen label
  across a date change. Windows time settings were unchanged.

- For #7, the old validator rejected 1,023 ASCII characters plus one
  supplementary character. The offline store suite now passes the 1,024
  fallback, numeric and string option updates, reset and overflow checks.
  The pinned TDLib `OptionManager.cpp:113` sets the default and
  `MessageContent.cpp:5820` uses `utf8_length` in its bot check. All 15
  chat page tests passed, including retention of a rejected caption and
  staged file followed by a successful retry. No live send was attempted.

- For #3, a Debug x64 build into an empty output directory produced
  `chats.loomp` and `auth.loomp` with five PRI249 warnings. Both
  `--group-preview` and `--history-preview` opened responsive windows
  and exited cleanly without a generated page. Settings and attachment
  checks passed. The optional drawn fixture generator was not tested.

- Reviewed the public alpha roadmap against `7c4d65e` and 14 open issues.
  An isolated extension of the offline ChatStore group fixture confirmed
  that sender 11 exposed `AuthorPhoto == 777` but `DownloadPhoto(777, ...)`
  returned null synchronously and queued no request. The sender was neither
  a contact nor a listed chat. Issues #1 and #2 still need their synthetic
  scale and pointer checks.
- The new #19 regression failed on the missing sender download before the
  fix. The offline ChatStore suite then passed with the current photo,
  replacement, deletion of one and all references, chat switch, unrelated
  users, contacts and self. Native loading for this case remains unverified.

- Switched avatars in the chat list, header, group history, contacts, calls
  and Settings to Loom images backed by the avatar cache. Removed the WinUI
  ellipse overlays. All 15 chat tests passed, including the 50 DIP row and
  32 DIP header checks. An isolated group test also verified image key
  changes on cache updates. Native Settings and attachment checks passed.
- The working build completed with five PRI249 warnings. Windows captures
  showed the online dot and attachment menu above avatars. The owner also
  confirmed mouse focus in the composer; the cause of the earlier focus
  failure remains unconfirmed. No side-by-side macOS comparison was made.

# Progress — 2026-12-27

- The pending photo test reproduced a horizontal shift from 772–1092 to
  761–1081 DIP when the remote image arrived. The mask could not call a
  page-local helper, so the shared photo predicate now lives in the mask
  module. All 15 chat tests passed, including edge alignment with and without
  a caption. A native offline capture confirmed flush photo edges. Debug
  x64 built with five PRI249 warnings and passed the native menu check.
  The shortcut now launches `artifacts/dev-main`. Live uploads were not tested.

The integrated chat uses the measured composer height for both the scroll
inset and the lower backdrop. It retains the header and composer measurement
bindings, attachment anchor and history animation. The initial reply jump
test failed: lazy content height changed from 5,236 to 5,233 while both
scroll offsets were 1,086.5. The test now compares the reply's screen
coordinates on both jumps with the same two-point tolerance. All 13 chat
tests passed. The patched x64 Debug build passed with five PRI249 warnings.
The presenter, compiler and chat document matched their inputs. The renderer
patch passed strict application checks. Live attachment handling remains
outside this merge; the integrated client was not launched.

## Attachments

- Integrated the macOS paperclip menu with the measured header, multiline
  composer, history insets and fading backdrops. Retained the header and
  menu title measurements. A pending photo uses the submitted caption,
  tracks the matching file separately from the history array and drops the
  preview on content or privacy changes. The synthetic store suite passed,
  including early and late events. Twenty upload updates over 2,081 rows
  allocated 65,120 bytes. All 15 chat tests passed, including menu opening
  from the attachment action. Debug x64 built with five PRI249 warnings
  and matching compiler, presenter and chat document hashes. The native
  `--attachment-check` passed in normal and compact modes. It opens the
  menu programmatically; live clicks and transfers remain unverified here.

- The pending photo runtime regression checks a 320 × 160 DIP history
  image separately from the 64 DIP composer tile, caption handling,
  mismatched tokens, incoming and non-pending rows, invalid dimensions
  and both remote image keys. The first test only inspected framed
  items and missed the nested image; walking the full tree resolved it.
  Store tests, native attachment check and Debug x64 build passed
  (five PRI249 warnings, matching page and presenter hashes).
  Native photo appearance remains unverified. The preview still depends
  on the staged thumbnail and draft. Content replacement and ephemeral
  updates must invalidate unsafe upload metadata before further rollout.

## Composer — 2026-12-26

- Pending outgoing photos now carry an upload token, dimensions and
  byte counts from the matching send request. Synthetic store tests
  checked progress bounds, acknowledgement cleanup and exclusion of
  incoming, spoiler, secret and auto-delete photos. All 15 runtime tests
  and the native menu check passed. Debug x64 built with five existing
  PRI249 warnings; page and presenter hashes matched. Rendering the
  pending thumbnail and tracking uploaded bytes remain pending.

- Photo and video dimensions now reach the nested TDLib media objects.
  ChatStore tests checked both dimensions, omitted incomplete pairs and
  excluded audio and documents. All 15 runtime checks and the native
  attachment check passed. Debug x64 built with five existing PRI249
  warnings. Page and presenter hashes matched; restarted via the shortcut.
  Pending history rows still need a link to the local thumbnail.

- Owner confirmed screenshot delivery. A new menu width assertion
  reproduced a 900 DIP panel in a 900 DIP viewport. Constraining the
  parent ZStack restored the 100 DIP minimum in the synthetic test.
  Staged files now retain size and photo/video dimensions. These values
  are not yet forwarded to TDLib. Pending photos can still show a text
  placeholder. All 15 runtime checks and the native attachment check
  passed. Debug x64 built with five existing PRI249 warnings; page and
  presenter hashes matched. Actual localized width needs visual review.

- A pasted screenshot reached staging but failed to send. The previous
  tests mirrored an incorrect flat file payload. Checked `td-revision.txt`
  and `td_api.tl` at `efc8bd090f5e26358dab9019714202c79ce5723e`: the
  message requires a typed media object containing the local file.
  Corrected all four payloads. ChatStore tests now verify both levels,
  including a photo with no caption. All 15 composer checks passed.
  `td_execute` cannot validate asynchronous delivery. Debug x64 built
  with five existing PRI249 warnings; page, presenter and TDLib revision
  matched. Actual delivery still needs an owner check.

- Reproduced the reported paperclip crash under WinUI with synthetic
  ChatPhotos and the actual menu icons. XAML reported `0x80070005` from
  `GetElementVisual` while `TransformMatrix` was in use. A stationary
  ScrollView still failed when switching from full to compact mode.
  Removed the menu scroll lane, retaining spring entry at natural size
  and using a clipped offset for wheel and arrow navigation on overflow.
  Debug `--attachment-check` opens both modes offscreen without TDLib.
  Three consecutive native runs and 15 runtime checks passed. The native
  test sets the open state; the runtime test taps the paperclip. Final
  Debug build had no warnings or errors. Real pointer input and visual
  comparison on the owner's desktop remain unverified.

- Mounted the original attachment Menu with WinUI title measurement,
  Russian strings, pointer hover, spring entry, keyboard selection and
  scrolling. The height fix below is now in the page. All seven geometry
  cases and eleven opening checks passed. The full page test exercised
  panel coordinates, hover, click, selection wrapping, dismissal, stale
  picker rejection, removal, explicit send and retry. A deactivation
  test caught that setting a slot does not trigger a source change;
  WinUI now sends a close action. All 15 chat/composer checks passed.
- Added single-file picker, camera, paste and Explorer drop handling.
  Only an opaque token, name, kind and thumbnail key enter Loom. The host
  keeps the path, rechecks the target and retains a failed upload for
  retry while that chat is selected. Changing chats discards staging.
  Clipboard PNGs are temporary; interruption during upload can leave a
  temporary file. Captions are capped at 1024 UTF-16 units. No albums.
  Synthetic ChatStore checks passed for four input types, captions, replies,
  permission changes, concurrent sends and supergroup slow-mode expiry.
- Resolved a DispatcherQueue ambiguity and bounded the attachment menu
  loops. Final incremental Debug x64 build: zero warnings and errors.
  Page, standard presenter and four TGS hashes matched; restarted via
  `artifacts/Loomgram.lnk`. Real picker, camera, clipboard, drag/drop,
  native keyboard routing, theme and overlay fidelity and Telegram delivery
  still require owner verification. No account data was inspected.

- Registered WinUI title measurement for attachment rows. All 14 chat
  and composer checks passed, including menu dismissal on chat, archive
  and shortcut navigation. Debug x64 built with five existing PRI249
  warnings; hashes matched and the restarted client responded.
  Synthetic title widths exposed a 24 DIP overflow at 400 × 130 with
  a 32 DIP caption. A temporary version limiting height to the larger
  available side passed seven geometry cases. The fix is pending in
  the page. Native title widths and popup presentation remain unverified.

- `openAttachmentMenu` resets selection and checks chat, composer, pending
  send, button geometry and available rows. The original width comparison
  admitted an empty geometry record. Defaulting both dimensions to zero
  fixed it. All 11 isolated opening cases and 14 chat/composer checks passed.
  Debug x64 built with five existing PRI249 warnings and matching page and
  presenter hashes. Opening is not wired to the live paperclip yet.

- Escape now closes the attachment menu and resets both row indices before
  other chat actions. The test initially seeded a jump before the first
  page update cleared it. After initializing the page first, two synthetic
  Escapes closed the menu then cancelled the jump, preserving the reply,
  search and chat. All 14 checks passed. Debug x64 built with five existing
  PRI249 warnings and matching page and presenter hashes. The menu state
  was set by the test; opening and native keyboard routing remain untested.

- The paperclip reports its frame through `attachmentGeometry`. A new
  runtime test compared the 40 × 40 DIP button with its reported position
  across narrow and wide layouts at 100–200% scaling. The temporary sizing
  probe also checked vertical alignment as the draft grew. All 13 checks
  passed. Debug x64 built with five existing PRI249 warnings and matching
  page and presenter hashes. Native popup positioning remains untested.

- Imported the adapted Mac Menu through `chats.loom`. Synthetic clicks in
  the isolated four-row menu emitted `menuPick` indices 0 through 3 in
  order. All 12 chat/composer checks passed. Debug x64 built with five
  existing PRI249 warnings. Page and presenter hashes matched. The menu
  is not mounted yet; positioning, native input and appearance are untested.

- Imported the verified MenuRow adaptation and packaged four pinned TGS
  assets. ChatPhotos handles the menu media keys using Skottie, applying
  Loom tint and playing once on hover when Windows animations are enabled.
  An isolated test needed a SceneGraph reference, then decoded all four
  packaged assets (60 fps, 0.5 s), checked changed frames, tint, rewind
  and rejected unknown keys. Nine planner checks and all 12 chat/composer
  checks passed. Debug x64 built with five existing PRI249 warnings.
  Verified page, presenter and asset hashes and restarted via the shortcut.
  The menu remains unavailable. Native hover, theme colors, DPI and
  visual fidelity have not been tested. A separate import probe of the
  Mac Menu with ordinary rows compiled with four eager-loop warnings;
  the current attachment planner produces at most four rows.

- `attachmentMenuItems` preserved IDs, titles, order and icon-to-Lottie
  mapping in nine synthetic cases. All 12 chat/composer checks passed.
  Debug x64 built with five existing PRI249 warnings; page and presenter
  hashes matched and the restarted client responded.
- Isolated `MenuRow`, `MenuRowFrame` and `MenuBadge` from the Mac prelude
  compiled after excluding unsupported `playback`, `pixelCenter` and
  `smoothFonts` modifiers in a temporary copy. A bare root row had zero
  child frames. Inside the menu's vertical stack the file icon slot was
  18 × 18 DIP, setting `hot` switched the media key, and a synthetic click
  emitted `menuPick(0)`. Native text metrics, TGS playback and popup
  presentation remain unverified. The live paperclip is still disabled.
- `attachmentPlan(slow)` passed nine isolated cases using the page
  functions, including lock, unlock and missing selection. All 11 chat
  tests and the composer sizing probe passed. Debug x64 built with five
  existing PRI249 warnings; page and presenter hashes matched, and the
  restarted client responded. The planner has no live caller yet.
- A separate compile probe hit unresolved skin placeholders in the raw
  prelude and `PageSection` in the expanded copy. The isolated menu family
  hit unsupported `hardEdges` in the separator, then `pixelCenter` in the
  slider after omitting `hardEdges` and including desktop-base `MenuSpeedRow`.
  Neither branch is needed for plain attachment rows. No menu was displayed.
- The imported attachment logic matches the pinned source byte for byte.
  A temporary harness copied the module into its source directory after
  the compiler rejected a parent-directory import. Seven cases using
  `currentChat()` and `attachmentFacts()` passed, including a missing chat.
  All 11 chat tests and the composer probe passed. Debug x64 built with
  five existing PRI249 warnings; page and presenter hashes matched.
  The live page does not call the planner yet. Slow mode is not bound.

- Attachment menu investigation: the pinned `chat.input.attach.menu.logic.loom`
  has no root view. Direct compilation reports `no views`; an isolated import
  passed seven synthetic plans (no permissions, four individual grants,
  combined grants and locked slow mode). Photos also produce `picture`
  for camera capture. Four original `Resources/tgs/menu` blobs matched
  the pinned Git object IDs in the local cache. No assets are shipped yet.
  The Mac prelude requests 18-point `Media` slots with `:menu` and
  `:menu:hot` suffixes. Windows still needs playback, localization and
  anchored menu presentation. No native menu was displayed.

- `ChatBindings.Row` now passes four attachment flags and their aggregate
  to Loom. Store tests and Debug x64 passed with five existing PRI249
  warnings. Page and presenter hashes matched; the restarted client responded.
  The pinned `ChatInputAttachView.swift` resolves `attachmentMenu` from
  `chat.input.attach.menu.logic.loom` and passes the rows to `LoomMenuHost`.
  The Windows host still needs menu presentation and `MenuAnimation` assets.
  The live paperclip stays disabled. Binding values were reviewed in source;
  the store tests do not exercise the WinUI bridge.

- ChatStore reads photo, video, document and audio permissions on chat
  creation and replaces them on permission updates. Synthetic tests cover
  grants, revocation, omitted flags and independent text permissions. The
  last assertion initially assumed one chat; selecting fixture 100 fixed it.
  The store suite and Debug x64 build passed (five existing PRI249 warnings).
  Page and presenter hashes matched. Live attachment UI and sending remain
  unavailable; no account-based permission checks were performed.

- Added composer, search, folder, tab and history motion. The pinned runtime
  starts the original plane tracks on insertion. Conditional controls and
  80 ms fades replace the Mac cluster's delayed unmount. The history page
  uses the tab fade timing. A single plain text append at the bottom uses
  only the 100 ms opacity phase; full text flight needs composer snapshots,
  baseline anchors and animated mask rectangles. Read checks scale for 200 ms.
- Eleven chat tests plus the temporary composer sizing probe passed.
  Tests cover rapid draft changes, restored drafts, reduced motion, pagination,
  appends and read updates. Debug x64 built with five existing PRI249 warnings.
  The alternate output matched the compiled page and pinned presenter hashes.
  Native field tracking, smoothness and visual parity still need owner review.

- The empty composer now shows a disabled microphone. Both path strings
  match the original SVGs. A temporary probe confirmed mutually exclusive
  voice/send controls for empty, whitespace and text drafts. The old
  double-tap test failed until it was updated to expect Send to disappear
  after clearing. All nine chat tests and the probe now pass. The first
  native capture showed each path scaled independently to 30 × 30.
  Using heights 17 and 23 with vertical offsets 6 and 4 restored the
  relative proportions in the owner's second capture. The component
  is static and recording is unavailable.

- The owner confirmed composer alignment. The send button now uses the
  same content check for opacity and disabled state. A temporary runtime
  probe verified disabled state for empty and whitespace-only drafts and
  enabled state for text. Nine chat tests passed. Debug x64 built with
  five PRI249 warnings and relaunched. Voice mode remains unavailable.

- Bottom-aligned both composer rows. External margins cleared the fixed-frame
  warning. WinUI now returns the measured text height without a 32 DIP
  minimum. Loom splits the remaining height equally. At 400 × 720,
  the synthetic probe measured all three buttons at y=668, height 40,
  across seven draft states including 30 lines and clearing. Insets were
  10 DIP for a simulated 20 DIP line and 4 DIP for multiline drafts.
  Nine chat tests passed. Debug x64 built with
  five PRI249 warnings and relaunched. Native alignment awaits review.

- Explicit width alone did not fix per-character growth on Windows.
  Replaced geometry feedback with `history.measureComposer` and a WinUI
  TextBlock. Nine chat tests and a temporary probe with a simulated
  callback passed for short drafts, newlines, the height cap and clearing.
  Debug x64 built with five PRI249 warnings and relaunched via the shortcut.
  The owner confirmed the per-character growth issue was resolved. A native
  screenshot shows a multiline draft with all three buttons vertically
  centered. Automatic wrapping, the height cap and keyboard shortcuts have
  not been independently verified in WinUI.

- The owner reported growth with each character and normal height after
  clearing. Tried an explicit editor width. At 400 DIP the probe still
  received 220 DIP, as with `fillWidth`. All nine chat tests and the
  synthetic probe passed. Rebuilt and relaunched; native retest pending.

- Native check failed: a short single-line draft expanded the Windows
  composer to several hundred pixels. The runtime probe supplies synthetic
  field measurements and cannot verify WinUI sizing. Cause still unconfirmed.

- Bound the composer and history spacer to the measured field height.
  At 400 × 720, a temporary runtime probe with synthetic line heights
  measured 32 → 80 → 410 → 32 DIP for the editor and 592 → 544 → 214 → 592
  for history. Nine chat tests passed. Debug x64 built with five PRI249
  warnings. Replaced a stale presenter in the alternate output, verified
  the pinned DLL and page hashes and launched via the shortcut. Native
  wrapping, clearing and keyboard behavior still need visual checks.

- Enabled multiline draft input and exposed its measured geometry. The
  height limit follows `chat.input.loom`'s `editorHeight` handler. The
  container still uses the initial 32 DIP editor height. Connecting the
  measured height and checking native wrapping, resizing, Enter and
  Shift+Enter remain pending. The chat contract compiled with `history`,
  `macMotion` and `app`. All nine existing chat runtime tests passed.

## Renderer — 2026-12-27

- Restored the missing `PlanOf` branch body after MSVC reported C4715.
  The x64 WinUI presenter built with one job. Path masks participate in
  plan comparison, clip the visual tree and reset when removed.
- `cargo test -p loom-windows --test loomgram_masks -- --test-threads=1`
  passed on x64 MSVC. Two offscreen Windows Composition tests sampled
  40 frames at 100%, 125%, 150% and 200% and compared incremental visual
  trees with fresh ones. Cases include path replacement, rounded clipping,
  child content, malformed input, nil, both fill rules and blur 0/4/8/0.
  The initial fixture used an unsupported Color view and then a spacer
  that produced a white sample. The final fixture uses filled rectangles.
  The capture harness uses Windows.UI.Composition; WinUI app pixels and
  continuous mask animation remain unverified.
- Exported the 30,608-byte cumulative patch with both tests. Reapplying
  it to the pinned tree reproduced the expected tree. Two whitespace-only
  lines were normalized in the export, leaving the working source intact.

## 2026-12-26

- Paused renderer work after the C++ path mask conversion and style
  storage changes. The WinUI presenter built in 6m16s with one job.
  The cumulative 22,145-byte patch matches the isolated working tree.
  Plan comparison, actual clipping and visual checks are still pending.

## 2026-12-25

- Captured light and dark chats, video previews and a photo wallpaper
  from the Windows Debug host at 1280 × 800. The local capture harness
  supplied synthetic snapshots and local images through the photo preview
  entry point. No TDLib connection or playback was required. The README
  links to the photos and documents their source.

- The isolated renderer compiles `.mask(path:fillRule:)` and passes path
  data through local ABI 25. All 60 Rust library tests passed. A temporary
  MSVC x64 C probe passed seven updates at 125% scale, including `nil`,
  malformed input and recovery. After correcting a misplaced parenthesis
  in the drawing fixture, all 10 MSVC x64 ABI tests passed, including
  the new path mask assertions. Formatting and patch verification passed
  (18,718 bytes against 7422edd8). Windows clipping, the presenter rebuild
  and visual verification remain pending.

## 2026-12-24

- Debug hot reload now runs the compiler copied from the selected engine.
  MSBuild evaluation included it only for Debug with LocalReload enabled,
  with publishing disabled. Debug x64 built in 29.62s with five PRI249
  warnings. Compiler and presenter hashes matched the local renderer.
  The shortcut launched `artifacts/dev-layout`. Touching the header source
  regenerated the running client's chat document without a restart.
  Nine chat tests passed. No visible UI change was tested during reload.

- Built the patched WinUI presenter locally using the GNU Rust 1.100.1
  host, the x86_64-pc-windows-msvc target, MSVC 14.44.35207 and Windows
  SDK 10.0.26100.0. The bundled GNU dlltool failed to create the import
  library for the host build dependency `getrandom` 0.4.4. A local rustc
  wrapper selects its `windows_legacy` backend for that dependency only.
  The single-job Debug build took 6m18s, then 0.25s with no edits.
  All 47 export names matched Actions run 51629673024.

- Replaced the per-radius factory map with one lazy Gaussian blur factory.
  MSVC built the updated presenter in 3m47s. All 47 export names matched.
  Debug x64 built with five PRI249 warnings. The shortcut launched
  `artifacts/dev-layout` and the process loaded the matching local DLL.
  Nine chat tests and the Rust blur fixture passed.
  Layer padding now uses the same 250 physical pixel cap as the brush.
  The incremental MSVC build took 13.07s. Debug x64 rebuilt in 17.69s
  with five PRI249 warnings. All nine chat tests and the Rust blur
  fixture passed. The shortcut now launches `artifacts/dev-round-check`;
  the responding window loaded the rebuilt DLL. Hot reload still uses
  the upstream compiler, which rejects `.blur()` on edited pages.
- With hot reload disabled, owner captures at `.blur(4)` and `.blur(12)`
  showed a blurred avatar background but a sharp WinUI photo overlay.
  Initials blurred at radius 12. Removed the diagnostic modifier, rebuilt
  the page, passed nine chat tests and restarted the client. Glass remains
  disabled. The owner's `PS_Control` shader needs a Loomgram-only backdrop
  texture; desktop capture is excluded.

- Exported `renderer/loom.patch` and applied it to a clean `7422edd`
  checkout. GNU Debug build, rustfmt, 57 compiler/page unit tests, both
  app contracts and nine chat tests passed. A temporary runtime check
  verified `Style.blur` at 125% scale, including fractional radii, zero
  reset and negative clamping. The compiler rejected missing, extra and
  named arguments. MSVC and Windows compositor output are unverified.
  This patch covers content blur only; backdrop and masks remain disabled.

- Added an isolated renderer workspace and a Windows x64 MSVC workflow
  for the pinned compiler and WinUI presenter. Verified the clean baseline,
  patch export and reapplication with a changed file and a new file, and
  refusal to overwrite a working copy or skip untracked files. Both page
  contracts and nine chat tests passed locally on GNU. The workflow shell
  blocks passed Bash syntax checks. The hosted MSVC build, artifact and
  native rendering remain unverified. No engine behavior changed.

- Live history now routes `playVideo` to ChatPhotos. Both Loom contracts,
  ChatStore and nine chat tests passed. Two temporary Loom runtime tests
  clicked the video and round preview before and after injecting active
  playback. Each click emitted one event with the expected chat and message
  IDs. Debug x64 built with five PRI249 warnings. The owner confirmed live
  playback of both formats and reported square corners on ordinary videos.
  The shared player now applies a 16 DIP radius to ordinary videos.
  `artifacts/history-preview/corners-2.png` confirms rounded video corners
  and circular video notes in the synthetic Windows preview. Live corner
  alignment, sound, overlay stacking, double-click replies and viewport
  changes still need verification. Grouped bubbles can use 8 DIP corners.

- Native player lifecycle hooks built with five PRI249 warnings. ChatStore
  passed. A temporary simulated player and dispatcher reproduced a stale
  end or failure event stopping a replacement player for the same request.
  The saved handlers now check the sender. Both stale events were ignored
  in the simulation, and current events still stopped playback. All nine
  chat tests passed. Native playback in live chats still needs Loom wiring
  and verification.

- ChatPhotos now tracks playback requests. A temporary harness using the
  extracted methods and a simulated UI queue verified rejection of inactive
  chats and late results after a newer request, a chat switch and return,
  or a stop. ChatStore passed. Debug x64 built with five PRI249 warnings.
  The live page does not request playback or attach a player yet.

- ChatPhotos receives the playback download callback. Temporary tests of
  the extracted IsPlaybackFile method accepted video and video note files
  in their respective folders and rejected swapped folders, unrelated
  paths, empty files, missing files and null. ChatStore, both Loom contracts
  and nine chat tests passed. Debug x64 reported CS9113 twice because live
  playback does not use the callback yet.

- ChatStore reads per-chat photo wallpaper metadata on `updateNewChat`
  and `updateChatBackground`. The existing suite and a temporary synthetic
  test passed for initial metadata, replacement, dimming limits, removal
  and an invalid file ID. Debug x64 built with five PRI249 warnings.
  LoginWorker and ChatStore now accept wallpaper download requests for
  the active chat. Temporary synthetic tests covered success, a mismatched
  file ID, the 4 MiB limit and stale replies after wallpaper or chat changes.
  The checked-in test suite passed and Debug x64 built with five PRI249
  warnings. The UI requests the selected photo and keeps one decoded
  bitmap. The original wallpaper gradient compiled but showed a solid
  background on cold start (`artifacts/history-preview/wallpaper-final.png`).
  The photo-only Image binding shows the synthetic PNG with 45% dimming
  (`wallpaper-photo.png`, `--photo-preview` with a fixture at
  `fixtures/Loomgram/development/files/wallpapers/fixture.png` under the build).
  Both Loom contracts, nine chat tests and ChatStore passed. The owner's
  Windows capture confirms a per-chat photo in a live conversation.
  Light theme and macOS comparison remain unverified. Blur, motion, patterns
  and default backgrounds are pending.

- Both page contracts and nine chat runtime tests passed for video note
  duration. `artifacts/history-preview/round-duration.png` shows `00:03`
  at the lower left of a synthetic outgoing video note in the main layout.
  `round-stamps-fixed.png` shows an incoming timestamp without a duration
  and an outgoing timestamp with one check and a separate duration.
  Both pages compiled and all nine chat tests passed after the fix.
  Live placement and the two-check state still need visual verification.

- Video covers now use `mediaVideo` with the original dimensions or the
  cover size as a fallback. Removed the synthetic video label from plain
  and formatted captions. Both Loom contracts, ChatStore and nine chat
  runtime tests passed. Debug x64 built in `artifacts/dev-round-check`
  without warnings. The local `Loomgram.lnk` now targets that build.
  The owner's Windows capture confirms a 180 × 320 portrait preview
  with the timestamp at bottom right and no synthetic caption.
  A separate Debug capture (`artifacts/history-preview/duration.png`)
  used the main page with a synthetic cover and the host duration label.
  It shows `00:03` at top left and `10:01` at bottom right. Both page
  contracts and nine chat runtime tests passed after the overlay change.
  Duration in live chats and live playback remain unverified.

- Live history uses the circular `VideoMessageFrame` branch for video
  notes with a thumbnail ID. Both Loom contracts, nine chat runtime tests
  and ChatStore passed. Debug x64 built with five PRI249 warnings. Only
  `chats.loomp` changed among the compared Dev binaries and was replaced
  with the verified build output. Live rendering remains unverified.
  The thumbnail branch omits playback, duration, timestamp and reply
  header. A failed image download can leave an empty frame.

- `LoginWorker` queues full media downloads through `ChatStore`. Synthetic
  tests passed for success, a TDLib error and a chat switch before completion.
  The shared `ChatVideoPlayer` compiled in isolated Debug x64 with no warnings.
  `HistoryPreview` now uses it for both muted synthetic streams. The
  preview build passed with five PRI249 warnings. In the 23 native captures
  `artifacts/history-preview/shared-frame*.png`, the circle stayed orange
  while the rectangle changed from green to blue (6–9), then resumed (10–13).
  Both streams advanced after switching to photos and back (19–23).
  Live downloads, playback in the main history and scrolling offscreen
  remain untested.

- Both history pages now use `HistoryRowProvider.Publish` and resolve
  message bodies through `app.rowData` with a snapshot revision. The
  isolated Debug x64 build and both page contracts passed, along with
  nine chat runtime tests, the synthetic ChatStore suite and 13 album
  cases. The main page rendered synthetic messages, a reply and the unread
  separator in `artifacts/history-preview/main-hrp-second.png`. The main
  page lacks the preview switch events, so the capture does not verify
  chat switching. Live TDLib history still needs owner verification.
- The local `AudioRow` paths for music, round playback and a document
  compiled in Debug x64 without warnings. `document.png` shows a 70 DIP
  thumbnail with the original 8 DIP radius after moving the clip after
  sizing, plus the filename and 471-byte size. No open or download action.
  The updated audio path reached 0:06 after the seek. The circular video
  stayed orange while the rectangular one changed to green, then resumed.
  The album descriptor change preserved both grids. Main page SHA-256
  remains `384D2BA837E2FF597B4F9811273DD94AD4A9A3BE94A92A30E276B4B71DB5C997`.
  The full service backdrop needs a contour mask. Reaction and sticker
  media are absent from this offline fixture. Gifts, forwarding and
  context actions remain pending.

- `node tests/album-grid.mjs` matched all 13 upstream grid cases including
  per-cell corner flags and pixel rounding. Debug x64 and the preview
  contract passed without warnings. `albums.png` shows two and four
  repeated synthetic images with aspect-fill crops and captions. This is
  generation-time geometry; no TDLib album grouping or live grid reflow.

- Debug x64 and the audio preview compiled without warnings. The native
  `audio.png` sequence shows the local `MusicFile` glyph, animated bars,
  a pause at 0:01, a scripted seek to 0:05 and playback through 0:07.
  Windows played silent PCM. Audible output, voice notes, actual pointer
  input and Telegram files remain unverified.

- Debug x64 and the drawn page compiled without warnings. Native
  `returned.png` shows the date change, unread boundary, and `DrawnReply`
  with row 12 quoted by row 79. `jump.png` shows row 12 centered after
  the scripted reply event. `group.png` shows eight rows with synthetic
  authors and circular test images after correcting the initial rectangular
  bitmap. Physical input, grouped runs, real avatars and Mac parity are open.

- Debug x64 and the media preview contract passed without warnings after
  correcting the WinUI color namespace, frame extraction and bounded loops.
  `pictures.png` shows a synthetic image with no caption and both caption
  positions. Switched stretched caption images to aspect-fill cropping.
  `--video-check` captured two moving MediaComposition streams. A native
  Grid clip fixed the square corners left by Loom on the round surface.
  Across `paused.png` and `stillpaused.png` the circular center stayed
  orange while the video changed to green; `resumed.png` shows the round
  center green. Both surfaces returned after switching chats. Debug working
  set was 297 MB after that sequence. Physical taps, viewport exit, release
  performance, real files, sound and parity with macOS remain unverified.

- Synthetic ChatStore checks passed for video, round video, voice and
  audio file IDs, durations, separation from photo downloads and removal
  of playback metadata on ephemeral updates. The nine existing chats
  runtime checks passed with the unchanged main page. The preview uses
  local test media only. Full voice controls remain blocked by missing
  `RadialProgress` and `Waveform` support in the pinned renderer.

- [Drawn history preview](HISTORY_PREVIEW.md): Debug x64 build and Loom
  contract passed. An earlier build reported five PRI249 warnings; the
  incremental rebuild reported none. Native captures in
  `artifacts/history-preview` show 80 synthetic rows scrolled to row 1,
  six distinct rows after switching chats with overlapping IDs, and row
  80 after returning. At 780×620 a long message initially overlapped its
  timestamp; applying the measured column width produced four clear lines.
  Edit labels and single/double checks are visible. ChatStore tests passed.
  No matching macOS list capture, account or manual wheel test. Masked
  backgrounds remain blocked by `.mask`; the default history is unchanged.

Phase 2 host implementation started. Phase 1 manual input and DPI checks remain open.

- Initialized local Git on main. Fetched the official [pinned engine](UPSTREAM.md)
  without recursive clones. No system installations or account access.
- Windows 11 Pro 26300 x64, i3-1215U, 8 GiB installed, about 23 GiB free disk.
  Git 2.56.1, PowerShell 5.1, Rust and Cargo 1.100.1 GNU, rustup 1.29.4.
- Local shell helpers are ignored. CI checks out the pinned engine directly.
- Initial dev compiler build: 69 seconds, one job, debug symbols
  disabled. `bootstrap.loom` produced a `.loomp` and contract.
- Two headless checks passed: counter taps/reset/Escape and changes to
  realized rows after a simulated scroll through a 1,000-row list.
- Local GNU native build failed; see [known issues](KNOWN_ISSUES.md).
- Provisional [host decision](ARCHITECTURE_DECISION.md). Configured
  [origin](https://github.com/wayzzoo/Loomgram) and a Windows build workflow.
  [Run 51059024622](https://github.com/wayzzoo/Loomgram/actions/runs/51059024622)
  succeeded and published the `loom-window-windows-x64` artifact.
- README now covers the project in English and Russian. Build commands live
  in the development guide.

- Downloaded artifact 17547422519 via nightly.link. Verified its digest
  against GitHub, its engine revision against the checkout and its EXE hash.
  The native window responded and exited with code 0 after six seconds.
  The renderer capture showed Russian and English text, both buttons, the
  initial counter and rows 1–12. See [measurements](PERFORMANCE.md).

- Added the [WinUI host](../src/Loomgram.App) and an optional theme action.
  Three headless tests passed, including the host state and event contract.
  The updated page also rendered in the standalone harness.

- `chats.loom` replaces the counter in the host. The five chats are local
  fixtures. Messages and drafts last only for the lifetime of the page.
  The viewer rendered the list and a detail preview. The runtime test
  verified navigation, unread state, search, draft restoration and local
  submission across a resize. Physical text entry requires the WinUI host.

- The WinUI window requests 1100 × 750 logical pixels, centered and
  constrained to the current monitor work area. Verify on physical displays.

- [Build 51066330897](https://github.com/wayzzoo/Loomgram/actions/runs/51066330897)
  succeeded at `b4a4d08`. Verified artifact 17551032794 against GitHub and
  checked the EXE, presenter and page against SHA256SUMS. The self-contained
  WinUI app launched locally. A window-only capture confirmed both panes,
  search, composer and Cyrillic text in dark mode at 1100 × 750, 96 DPI.

- Imported Telegram macOS composer metrics, motion, date geometry and SVGs.
  Adapted the send component. Chat compilation and the runtime test passed,
  including Unicode emoji insertion. A flattened viewer capture showed the
  date, send icon and emoji picker.
- Both pickers use six SVG paths from TelegramTheme. Click or right-click
  a bubble to choose a local reaction, double-click for a heart. One reaction
  per message is keyed by chat and append-only row index for this demo.
  The runtime test added and removed a heart. Viewer capture verified the
  icons, not physical mouse input. Animated reaction files remain unavailable.
- Added an unbuilt Win2D backdrop experiment with blur and affine scaling.
  The viewer shows a tinted fallback. No desktop capture or HLSL refraction.

- Withdrew the experimental emoji picker and message reactions. The Mac
  reaction bar requires account-provided media; the theme icons are unrelated.
- Ported the text-only folder strip from `chatlist.folders.loom`. Verified
  selection, unread filtering and local chat behavior in the runtime. Captured
  the new page in a separate copy of the `b4a4d08` host at 1100 × 750.
  Compared with the dark `images/tg.png` reference, inactive labels lack
  contrast and badges lack glass. The chat rows, wallpaper, header and
  composer still differ. The old host does not exercise the Win2D code.

- Ported the detailed text row from `chatlist.list.loom` for local chats.
  Verified the two unchanged skin components, 70-point layout, group sender,
  badges and separators in a window capture of the previous WinUI binary
  with the new page. The chat runtime check passed. Compared with the dark
  `images/tg.png` crop, fixture initials, theme colors, type and missing
  media previews still differ. The complete list stops at `telegram:entities`.
  The bottom bar still requires its original media and skin bindings.

- Captured a rounded sidebar, 30-point search capsule and grouped bubble
  corners in the existing Windows host and viewer. The runtime test passed.
  Windows 11 accepted the round-corner preference and dark title bar on the
  preview HWND. The capture confirms the caption color, not the outer window
  clip. The caption color query returned E_INVALIDARG. The new C# calls need
  a rebuild. The separate Windows caption remains unlike the Mac reference.

- Reviewed the owner's sidebar crop against a 96 DPI WinUI capture. Added
  5 points above the first row, increased the timestamp inset and adjusted
  the two-line summary spacing. Kept Segoe UI, reduced heading weight and
  text contrast, and removed overlapping active tab text. Verified the new
  page in the previous host and reran the chat runtime test. These are
  Windows adjustments; other DPI settings and light mode remain unchecked.

- Selected Open Sans from the official skins for Windows. Register the
  app-local collection before creating the presenter. DirectWrite identified
  weights 400 and 600; a WPF sample verified Cyrillic in both faces. Adjusted
  the sidebar to 324 logical pixels for Russian tabs. The page compiled and
  the chat test passed. The previous binary still uses Segoe UI. Verify the
  new host before judging text layout against the macOS screenshot.

- [Run 51079247181](https://github.com/wayzzoo/Loomgram/actions/runs/51079247181)
  built `d8df4d5`. Verified the archive digest and EXE, presenter, page and
  font hashes for artifact 17555908527. DirectWrite found weights 400 and
  600 in the shipped collection. The WinUI app launched, loaded Win2D and
  showed the dark caption, Russian tabs and distinct chat title and preview
  weights in a 1100 × 750 window. Compared with the prior Segoe UI capture.
  The static capture cannot confirm dynamic backdrop processing.

- Recorded the approved visual references and implemented an integrated
  WinUI title bar with a native drag region and DPI-aware caption insets.
  The page compiled. Both chat tests passed, including header clearance at
  five widths from 400 to 1100 with a simulated 138 × 32 caption at 125%.
- [Run 51083956524](https://github.com/wayzzoo/Loomgram/actions/runs/51083956524)
  built `d5d3a04`. Verified archive 17556319631 and all four manifest hashes.
  At 1100 × 750 the separate caption is gone. Compared with the dark Mac
  reference, the chat header is shorter horizontally and centered; Windows
  controls sit on the right. Native hit tests identified the drag region,
  client sidebar and all three buttons. A synthetic caption double-click
  maximized the window; restoring succeeded. Physical dragging, theme control
  access and monitor changes remain untested.

- Applied a 20-DIP Win32 window region to a separate preview of 17556319631
  and captured the updated composer. The blue corner wedge is gone at 96 DPI.
  Region edges are binary; shadow, resizing, DPI changes and automatic reset
  on maximize need a new host build. The native file picker is also unbuilt.
  The local attachment flow stores only a display name. Three chat tests passed.
- Removed the rejected picker and its Unicode fixture. The shared emoji and
  sticker button stays disabled pending the original Mac panel. With explicit
  skin imports, `PickerShell.loom:4` stops on unsupported `.glass`. Rewriting
  isolated skin tone literals as `fromCodepoints` in a scratch copy exposes
  missing `pickerFillInks` in `entertainment.emojies.loom:116` and the `app`
  library in `entertainment.stickers.loom:53`. The host must also supply
  `entertainment.page:` child pages and Telegram sticker media.

- Disabled glass at the owner's request. Removed the backdrop media and
  highlight gradient, disconnected `GlassContents`, and used the unchanged
  desktop-base `RoundedFill` with 24/20 DIP radii. All three chat tests passed.
  Captured `artifacts/opaque-rounded.png` in a copy of the previous WinUI
  host with the region applied externally. The host changes await a rebuild.

- Mounted the original tab bar's single-account layout, plain contact rows
  and empty calls branch in the sidebar. Four chat tests passed including
  narrow contact navigation and draft retention. Captured each tab using
  the previous WinUI binary. Compared with the Mac reference: the bar is
  opaque, icons use static final TGS frames and the badge uses local counts.
  Separate matching Mac captures for contacts and calls are still needed.
  The new call button uses the approved half-height radius. Calls, settings details,
  account data, Lottie playback, menus and reordering remain unavailable.
  See COMPATIBILITY.md for the full document diagnostics.

- Mounted the default settings preference rows and header. Captured the
  dark WinUI list; a matching Mac settings capture remains unavailable.
  The runtime test covers filtering and the appearance event. Set the first
  explicit development version to `0.0.1-alpha` for the next Windows build.

- [Run 51092378807](https://github.com/wayzzoo/Loomgram/actions/runs/51092378807)
  built `0.0.1-alpha+5fcc1db`. Verified artifact 17560768227 and its manifest,
  launched the EXE, and confirmed native caption hit tests, maximize and restore.
  PrintWindow shows light strips along the resize borders. Verify whether
  these appear on screen before judging the rounded window.

- Confirmed visible gray strips from the extra resize regions. Removed them
  and applied the new clip to a separate running alpha window. The strips
  disappeared; hit tests showed the previous resize targets lay outside the
  clip. Added internal 5-DIP WinUI border regions for the sides and bottom.
  Rebuild and verify resizing before shipping this change.

- The owner's desktop capture still showed an outer frame after clipping.
  Removed custom window regions and resize strips. Use Windows 11 rounding
  and no DWM border color. Only the sidebar's inner corners have a Loom radius.
  In a separate pre-region WinUI host, DWM excluded 7 pixels per side and
  bottom from the visible bounds and hit tests retained native resizing.
  Four chat tests passed. Rebuild the current host and check on the desktop;
  PrintWindow alone does not capture the outer composition.

- Imported pinned AuthUI pages and desktop skin sources. Only the loading
  page compiles with its standard prelude branch. See COMPATIBILITY.md.
  No login screen was mounted or previewed.
- Added an inactive TDLib JSON C API adapter and authorization state handler
  for phone, QR updates, Telegram/SMS codes and passwords. The modern C ABI
  avoids a C++/CLI bridge; JSON conversion costs remain unmeasured. Checked
  constructor names against `td_api.tl` at the TDLib pin. A single worker
  must pump `Receive` until closed, including after requesting shutdown.
  No worker, API credential provisioning or UI binding is active. The app
  still launches only local fixtures. No account or network login was used.
- Tested Windows current-user DPAPI database key persistence and missing-key
  rejection under a temporary project directory with Windows PowerShell.
  Development and release profiles have separate roots. This protects the
  database key only, not downloaded files. The .NET 10 SDK and a verified
  x64 `tdjson.dll` are absent locally. The new package restore, full C#
  compilation, TDLib lifecycle and live authorization remain unverified.

- Prepared a separate `tests/TdProbe` executable for a single pre-login
  `getCountryCode` request against production DCs in a disposable profile.
  The local DPAPI file uses the documented Telegram Desktop test sample;
  verified its round trip and Git exclusion. No credentials in the project
  or deployment package. The app still requires its own API registration.
  No probe compilation, network request to Telegram or account login yet.
  A successful pre-login response would not verify login eligibility.

- Started [TDLib probe run 51099860911](https://github.com/wayzzoo/Loomgram/actions/runs/51099860911)
  on the separate `td-probe` branch at `a8bff42`. CI builds the pinned
  Windows library and starts the standalone probe offline without credentials.
  Prepared an ignored PowerShell helper for the owner's existing API pair,
  tested with synthetic values only. Native build and connectivity pending.

- Run 51099860911 succeeded. Verified artifact `17568637004`, its TDLib pin
  and runtime checksums. The standalone probe passed offline startup and
  shutdown, then received a production `getCountryCode` response using the
  owner's local DPAPI configuration. This checks pre-login connectivity only.
  No account login, code request or chat access occurred. The WinUI app
  remains disconnected.

- Added a standalone login mode to the WinUI host. A single TDLib worker
  requests QR authentication and handles a password challenge. Successful
  authorization closes the login window and TDLib; no live chat UI yet.
  The adapted QR and password branches compile. A synthetic Loom test passed
  for navigation, field clearing and submission locking. Native build, QR
  decoding, visual comparison and the live account flow remain unverified.

- [Run 51118231421](https://github.com/wayzzoo/Loomgram/actions/runs/51118231421)
  targets the login-only commit `e2ee27b` on `auth-winui`. It does not
  contain the subsequent local chat integration. The WinUI build failed
  at `AuthMedia.cs:148` because `IBuffer.AsStream()` needs the
  `System.Runtime.InteropServices.WindowsRuntime` namespace. Added the import
  for the follow-up build.
- Local changes keep TDLib running after authorization and open the existing
  chat document in read-only mode. `updateChatFolders` supplies folder order,
  `loadChats` and position updates supply ordered rows in pages of 100, and
  `getChatHistory` requests up to 50 recent messages for the selected chat.
  The host handles text, captions, media labels, edits and deletion updates.
  No send, read receipts, full media, archive or older history yet. Search
  covers loaded titles. The fixture launch path stays separate.
- Compiled `chats.loom` and passed five local runtime checks, including a
  fourth folder, a negative chat ID and stale history rejection. The C#
  integration has not been exercised with an account. The owner approved a
  new Windows build on `auth-winui` with the chat integration and native
  Windows corners. Updating the compiled page alone cannot add the TDLib
  handlers to an existing executable.

- [Run 51120078833](https://github.com/wayzzoo/Loomgram/actions/runs/51120078833)
  built `79216c8` on `auth-winui` successfully. Windows x64 artifact:
  `17571479899`. The default launch still uses fixtures. `--auth-preview`
  uses a synthetic QR link; `--login` requires a local DPAPI file.

- Verified both downloaded copies of artifact `17571479899` against the
  GitHub digest. The offline preview rendered the QR card, airplane and
  English instructions at 540 x 680. Saved `artifacts/auth-preview.png`.
  The local login shortcut targets the verified `79216c8` executable.
  No live login or chat access. QR scanning, password input and the
  corresponding Mac visual comparison are still unverified.

- Both animated and static synthetic WinUI QR captures decoded to the expected
  preview URL in jsQR 1.4.0. No user QR was decoded. Restored the original
  animated card and verified the packaged page hash after the owner withdrew
  the scan issue. No new build.

- The owner confirmed live login and message history. The agent did not
  access the account. Folder label clipping and unread alignment remain open.
- Installed the verified .NET 10.0.405 SDK under `artifacts` and restored
  NuGet locally. Debug x64 with the verified presenter and TDLib took 37 s
  initially, 18 s unchanged and 28 s after a C# and project change. PRI249
  warnings refer to the two packaged upstream license names.
- Verified a visible fixture label change in one WinUI process and checked
  imported module recompilation in the final local build. Live state retention
  and auth preview reload remain untested. The development shortcut is
  separate from the verified login shortcut. Added CI cache definitions
  for pinned Loom outputs and NuGet; no push or hosted test yet.

- Stage 1 prioritizes the original macOS client modules before any personal
  redesign. Started with TDLib small chat photos for the list and header.
  The existing development process locked the first build output; redirected
  the local helper to `artifacts/dev-stage1`. Live downloads, clipping and
  comparison against the same macOS state remain unverified.
  The local build succeeded in 24 s with two PRI249 warnings. All five
  runtime checks passed after checking the row and header on their separate
  layout updates. The Dev shortcut points to this build.

- The owner reported initials only. TDLib at the pinned revision puts
  ProfilePhoto in the secure directory (`database/profile_photos` by
  default). The original path check excluded it. Allow the specific photo
  directories and use an elliptical WinUI image fill for the circle mask.
  Verified a synthetic TDLib reply and JPEG in `--photo-preview` before
  (square) and after (round) in a native capture. The Dev shortcut now
  points to `artifacts/dev-photos`. The owner confirmed live chat list
  photos in this build. Header photos and the F5 accelerator still need
  interactive confirmation. No account session was accessed by the agent.

- The owner confirmed real avatars. Added single photo and video thumbnail
  cells to history using the desktop `MediaBubble` still branch. Skip secret,
  self-destructing and spoiler media. Verified synthetic photo and caption
  in WinUI (`artifacts/photo-check.png`) and five Loom runtime tests.
  The Dev shortcut targets `artifacts/dev-media`. Live images, video
  thumbnails and matching Mac comparison are unverified. No full viewer,
  album layout, voice or video playback yet. Pinned compiler rejects
  `BarBlur.loom:3` (`backdrop`) and `VoiceMessage.loom:21` (`flightTarget`).
  The requested chat header edge blur needs variable backdrop support.

- Owner confirmed live photos in messages. Increased selected row side
  insets to 8 DIP each using list padding and restored the macOS summary
  top inset and spacing. Verified symmetric selection in a native fixture
  capture and passed five chat checks. Custom backdrop work is deferred.

- Aligned row selection to the search field at 10 DIP on each side.
  `artifacts/dev-text` enables text and same-chat replies for writable
  private chats and non-topic groups. Double-click a bubble to reply;
  Escape or tapping the preview cancels it. Drafts are in memory per chat.
  TDLib confirmation unlocks sending. Local draft text survives errors.
  View receipts require an active window at the bottom with an incoming
  non-ephemeral last message. Outgoing checks follow the outbox marker.
  Older history is requested in 50-message batches near the top.
- Local x64 build and five Loom checks passed. `tests/ChatStore` exercised
  two overlapping pages, read requests, reply IDs, pending replacement,
  failure and permission denial without an account. The capture helper
  initially picked a small secondary window. Selecting the preview process's
  largest window confirmed the composer and photo at 1100 x 750.
  Real sending, read updates, reply gestures and scroll anchoring still
  need owner verification. No cloud draft sync, formatting or media sending.

- `artifacts/dev-layout` reserves separate scroll viewports for chat rows
  and history, keeping native photo overlays clear of tabs, header and
  composer. Expanded the draft hit area and hid the automatic F5 tooltip.
  Five Loom checks passed. In the offline WinUI fixture with 20 chats
  and 8 photos, a mouse click moved focus from search to the draft and
  UI Automation inserted text. Verified clipping at 1100 x 750. The Dev
  shortcut targets this build. Live behavior remains unverified.

- Adjusted the history layout against `chat.history.text-layout.loom` and
  the night conversation in `references/tg.png`. Reply headers take their
  natural width, text starts at the leading edge and the stamp sits at the
  bottom trailing edge. WinUI fixture `artifacts/bubble-check.png` shows
  short and wrapped text and two replies. Five runtime checks passed.
  The pinned engine lacks the Mac last-line measurement here, so wrapped
  text still reserves a stamp line. Group author lookup remains incomplete.

- Recorded development milestones in `CHANGELOG.md` and added bilingual
  current-version notes to the README. `v0.0.2-alpha` is a retrospective
  label for `79216c8`; the build at that commit still used `0.0.1-alpha`.
  `Version.props` now supplies `0.0.3-alpha` to the app and TDLib probe.
  Both Debug builds passed. Verified the Windows EXE and DLL product versions
  and the generated `0.0.3.0` manifest. The WinUI build still reports PRI249
  for the two upstream license names. No account or hosted CI checks ran.

- 2026-12-23: Reproduced a stationary conversation on mouse-wheel input
  in the offline WinUI photo preview. Route unhandled vertical mouse wheel
  input within the history bounds to Loom, leaving touch manipulation alone.
  The `dev-wheel` Debug build passed. A native wheel notch moved history by
  72 DIP at 100% scale. Pointer movement interrupted the photo-specific
  check. Five runtime tests passed, with a temporary 50-row case confirming
  up/down scrolling and unchanged history over the sidebar and header.
  Precision touchpad and real-account behavior still need owner confirmation.

- 2026-12-23: Owner verified private presence, rounded hover and folder wheel
  scrolling. Debug build, Loom compilation and offline store checks passed.
  The pinned engine rejects `wheel: "horizontal"`; the adapted strip forwards
  the existing mouse event using `.geometry(geometry)` on the bound parameter.

- 2026-12-23: A live message overlapping the first result used to mark
  history exhausted. Use cursor progress and retry transient server errors
  after 1/2/4 seconds on the receiver. Offline store checks passed. The
  100-to-200-row runtime case reproduced a 1700 DIP jump; restoring distance
  after layout passed all five checks. Loom rejects a second `change`
  handler and nested timer actions. Mixed media and native scrolling still
  need verification. History snapshots still include all loaded messages.

- 2026-12-23: Offline clock checks passed for presence expiry, relative
  minutes, activity timeout/cancel and group preview names. The latest actor
  per non-topic chat is shown as text. No outgoing activity is sent. Five
  runtime checks passed; native reply jumps and live status updates unverified.

- 2026-12-23: Contacts request `getContacts` on tab selection and resolve a
  selected user via `createPrivateChat` with force disabled. The original
  ContactListFace uses the shared avatar again. Local TDLib `searchChats`
  results and the active conversation can live outside the current folder.
  Store checks cover self exclusion, creation, folder isolation and stale
  search responses. All five Loom tests and the local x64 Debug build passed
  (two PRI249 warnings). Contact trust marks and full macOS tab behavior
  remain unavailable. No native account or side-by-side verification.

- 2026-12-23: Verified 0.0.4-alpha product version, 0.0.4.0 manifest,
  packaged Loom page, Debug client and TDLib probe builds. The annotated
  v0.0.4-alpha tag and main reached df1ff56 on origin.
- 2026-12-23: Added per-folder pins, notification overrides and default
  scope updates, manual unread marks and read-only cloud draft previews.
  Corrected a C# switch guard parse error. Offline store checks and Loom
  compilation passed. Native icon alignment and live mute defaults unverified.

- 2026-12-23: `searchCallMessages` runs only on the Calls tab. Results are
  keyed by chat and message, cleared on exit and paginated by TDLib offset.
  Offline checks covered missed calls, duration, cancellation and lazy
  loading. Five Loom tests passed. No calling, grouping or delete actions.
  Native comparison and real-account checks are pending.

- 2026-12-23: Reused the detailed list's delivery and online indicators.
  Added WinUI keyboard accelerators. The animated jump missed the bottom
  in the runtime test; the immediate jump passed. All five checks and x64
  Debug build passed. Native keyboard focus and icon appearance unverified.

- 2026-12-23: Bound the read-only settings header to `my_id` and the
  corresponding user update. Verified the synthetic username in the framed
  Loom layout, all five runtime checks and the store suite. No phone number
  is forwarded. Editing, stories, trust marks and profile video remain off.
  Windows/macOS visual parity has not been checked.

- 2026-12-23: Added the non-glass DatePill branch with WinUI label
  measurement and local calendar boundaries. Day changes refresh history,
  chat dates and call dates. The x64 build and five Loom runtime tests
  passed. The packaged page matched the standalone compilation. Native
  measurements, midnight rollover and comparison with macOS remain pending.

- 2026-12-23: Restore eligible cloud text only when opening a writable
  conversation. Keep local edits, replies, failed sends and pending tickets
  across navigation. A local clear suppresses the same draft for the session.
  A newer draft arriving during a send remains available on reopen. Reject
  older dated events and avoid restoring conflicting same-second versions.
  Undated deletions rely on TDLib receive order. Exclude multiline, formatted,
  reply, media, effect, suggested post and custom preview drafts from the
  field. Hide spoilers in draft previews. The pinned `setChatDraftMessage`
  has no conditional update, so writes and automatic cloud clearing remain
  disabled. The original cloud copy can reappear after restarting.
  Synthetic store checks, six Loom tests and incremental x64 Debug build
  passed. Native text input and cross-device behavior remain unverified.

- 2026-12-23: Mapped TDLib UTF-16 ranges to message and caption spans.
  Redact spoilers before binding text, including poll questions and preview
  updates. Invalid spoiler boundaries mask the full text. Replies use the
  loaded original or a generic label to avoid stale excerpts. Edit dates
  come from both message snapshots and `updateMessageEdited`.
  Store tests covered overlapping styles, surrogate boundaries, captions,
  redaction and edits. Six Loom tests and the x64 Debug build passed;
  standalone and packaged pages matched. Native typography and macOS
  comparison remain unverified. No spoiler reveal or link activation.
  Group sender names inside bubbles still need the Mac host's sender-name
  layout and peer colors for the drawn row. No replacement was added.

- 2026-12-23: Kept the original MediaBubble still branch. Filter photo and
  video cover sizes before choosing the closest to 800 px. Fall back to
  static JPEG/PNG video thumbnails only. Limit TDLib preview requests
  (including avatars) to 4 MiB and recheck size and eligibility on completion.
  Exclude secret chats, spoilers, self-destructing and auto-deleting media
  and messages with ephemeral content. Synthetic ChatStore tests covered
  fallback, hidden media, late completions, size limits and rejection of
  document and video file IDs. The incremental Windows x64 Debug build
  passed. Native rendering and macOS comparison remain unverified.
  Inspected desktop-base `DocumentFile` and ChatUI `audioFilePresentation`
  in `chat.history.drawn.audio.loom`. Remote documents require RadialProgress
  (unsupported in pinned loom-rs), transfer state, icon and `chatAudio`
  bindings. Document cards, downloads and opening files remain unavailable.

- 2026-12-23: Inspected ChatUI `chat.message.menu.loom` and
  `ChatMessageMenuItems.swift`. The page imports `telegram:dates` and
  builds item records. The Windows host lacks the original `LoomMenuHost`,
  custom `ContextMenuItem` rows and protected-copy action bindings.
  Message menus and clipboard actions stay unavailable.
  ReplyHeader now requests contiguous older pages through the existing
  cursor when the original predates loaded history. Stop requesting after
  15 seconds or 297 additional rows (three normal batches); an in-flight
  batch may finish. Cancel navigation on chat change, Escape, wheel or
  Ctrl+End. Missing and distant originals can remain unavailable.
  The first synthetic test assumed a fixed scroll distance, then confused
  normal top-edge prefetch with a jump request. Verified the target's
  actual coordinates outside the prefetch zone, repeat jumps, cancellation
  and timeout. Seven Loom tests and incremental x64 Debug build passed.
  Live pagination and native input remain unverified.

- 2026-12-23: Added read-only archive navigation via the collapsed
  ArchiveSummary branch and a separate TDLib chatListArchive cursor.
  Archive presence comes from total_count or known positions. Preserve
  filter order and per-list pins. Filter the first 100 local search hits
  by known archive positions in archive mode. Normal search keeps TDLib
  order, including empty results. Added WinUI folder and chat shortcuts.
  The compiler rejected the block form of visibleChats in a view and
  unsupported pixelCenter; used an expression and omitted pixel snapping.
  ChatStore and eight Loom tests passed, including folder order, removal
  during archive search, stale responses, tab return and keyboard routing.
  Incremental x64 Debug build passed with the two known PRI249 warnings.
  Native key handling, live archive and macOS comparison remain unverified.
  The chatListBack artwork mapping is unconfirmed; return via Escape or
  Chats reselect. No archive mutations, expanded row or archive settings.

- 2026-12-23: Fixed repeated contact selection by comparing resolution
  tickets, and publish the cleared history on chat switches. Reuse an
  immutable history array until messages or relevant sender names change.
  In a synthetic 2,080-message group, 20 presence updates allocated
  8,081,808 bytes before and 69,392 after on the store thread. These are
  cumulative managed allocations, not process memory. Store tests covered
  21 overlapping pages, author refresh, deletion, retained snapshots and
  repeat contact selection. All eight Loom runtime checks passed.

- 2026-12-23: Verified 0.0.6-alpha x64 Debug, manifest 0.0.6.0,
  packaged Loom page, shortcut and TdProbe build. Two known PRI249
  warnings remain. The first demo close attempt ran before a window was
  available. A fresh no-argument demo reached a visible window, peaked at
  183,218,176 working-set bytes and exited with code 0 via CloseMainWindow.
  Authenticated shutdown, sustained memory use and live data remain untested.

- 2026-12-23: The macOS ColumnPage half-point offset was applied without
  pixelCenter on Windows. Quantized it toward zero in physical pixels,
  retaining the original offset at 200%. Native synthetic before/after
  captures show a sharper Calls title. Nine Loom checks passed, including
  title geometry at 100–200% in 25% steps. Only the local display was
  captured. The alternate dev-wheel x64 Debug build matched the compiled
  page and emitted two known PRI249 warnings. Compared Open Sans, Inter and
  Segoe UI Variable Text in an isolated demo; retained Open Sans. Other
  reported text softness remains unconfirmed.

- 2026-12-23: Owner selected the Inter Regular 18 DIP sample for a trial.
  Added a dedicated message font for history and captions. Verified the
  OpenCode font blob, bundled license and packaged page in dev-wheel.
  The x64 Debug build passed with two known PRI249 warnings. Nine Loom
  tests passed with the message theme. A native offline capture confirmed
  single-line and wrapped text with timestamps at the local display scale.
  Live captions, other scales and hosted packaging remain unverified.

- 2026-12-23: Folder title measurement now uses the packaged Open Sans
  collection at Loom's fixed 13 DIP with 1 DIP rounding allowance.
  Corrected a fixture encoding error and confirmed three intact labels
  with Cyrillic, Latin, emoji and three-digit badges in a synthetic WinUI
  capture. dev-layout built with two known PRI249 warnings. Other scales
  and real folders remain unverified.
  For the chat port, ChatUI/chat.header.part.title.loom defines HeaderTitle.
  The pinned prelude Wallpaper uses gradient type "wallpaper"; drawing.rs
  falls through to linear and ignores pattern data. Server backgrounds
  need TDLib chat/default background bindings and renderer support.

- 2026-12-23: Ported HeaderTitle and HeaderCluster with the pinned Mac
  call, search and menu paths. The controls are disabled. The header hides
  the group when space is limited and reserves the Windows caption area.
  The reported avatar offset did not reproduce in the synthetic photo preview.

- 2026-12-23: Connected the Windows presenter's existing image callback
  in an intermediate copy of the pinned C# binding. The C++ DLL and upstream
  checkout remain unchanged. Single still previews decode serially off the
  UI thread with a 4 MiB input limit, 800 px output cap and 16-entry cache.
  The presenter copies premultiplied BGRA on the UI thread. Avatar overlays
  remain native. The isolated x64 Debug build succeeded with four PRI249
  resource qualifier warnings (TEXT-LAYOUT, MEDIA-LAYOUT, TELEGRAM-MACOS,
  LOOM-RS). Both layout sources were present and the built-in synthetic
  photo preview displayed the images and captions.
- 2026-12-23: Bound Mac textColumn, textBody and textRow to Inter 12 DIP
  measurements cached by immutable row and last width. Grouping no longer
  reduces top padding. The ten-minute cutoff is a local assumption. For
  Hebrew and Arabic text the host conservatively reserves the measured
  width instead of trusting an end caret at x=0. Mixed bidi, additional DPI
  scales, long-history resize cost and actual account data remain untested.
  Replies, styled text and captions retain the stack layout.
- Isolated Windows captures at 760 and 1100 px and the Mac App Store
  reference show similar flush photo edges and overlay time placement.
  The fixtures differ. The Windows wallpaper, opaque surfaces and existing
  tail still differ; the original mask requires unsupported pixelSnap,
  blend and mask. The full-height scroll experiment put rows under the
  header. Restored the bounded viewport and retained the 5 DIP list gap
  after a 4 DIP gap caused a 2 DIP repeat-jump drift. All nine Rust
  scenarios passed, including three timestamp placement checks. Synthetic
  store tests passed (69,392 managed bytes for 20 presence updates over
  2,080 messages; this excludes view measurement and rendering).

- 2026-12-23: `node tools/message-tail.mjs` intersects the original mask's
  two quadratic curves with its rectangle and destination-out ellipse for
  the standard 16 DIP radius. Both inputs and the generated vector are
  tracked. The six-point tail slot is now outside the body instead of
  disappearing from the row. Nine runtime tests passed, including a new
  incoming body offset assertion (13 + 6 + 11 DIP). PrintWindow returned
  solid client areas for both this build and the preceding control page;
  final antialiasing and edge alignment still need a native comparison.
  The GNU-only Rust installation cannot rebuild the MSVC presenter here.

- 2026-12-23: Moved measurements into the window's `history.measure`
  library. The keyed list calls it synchronously. The window caches up
  to 256 results and clears them on chat changes. The compiler, CI and
  reload path take `ui/screens/history.json`. Nine runtime tests passed.
  An isolated Debug run with 2,080 synthetic rows took 497 ms for the old
  eager initial measurements and 397–431 ms per changed width. The new
  window requested 36 initial measurements, then 35, 35 and zero new ones
  across three resizes (15.4, 3.5, 5.3 and 0 ms inside cache misses).
  These are single-run measurement times, not end-to-end frame timings.
  The first temporary build included Unigram's UWP service by wildcard;
  excluding that reference and restoring a missing fixture variable fixed
  the harness. No user profile was opened.

- 2026-12-23: Imported the complete `row` metrics record (including the
  600-second group window), poll geometry dependency and 31 of 34 pure
  functions from the pinned Mac history status page. The unmodified page
  stops at `formatCompactNumber` on line 42. The generator excludes
  commentsOverlayLook, channelLabels and commentsTexts (localization and
  number formatting). Page event wrappers are unnecessary in the list.
  `bubbleStampLabels`, `editPart` and `bubbleStampFrames` now determine
  delivery, edit and time positions. The sending clock, animated mark
  transitions, channel metadata and full drawn-row host remain unavailable.
  Restored direct layout imports and a framed stamp root after compiler
  diagnostics. All nine runtime tests passed, including a 29 DIP time
  producing a 32 DIP incoming stamp. The synthetic WinUI run measured 36
  initial rows out of 2,080. The native capture still returned blank.

- 2026-12-23: Imported 11 navigation bindings from Unigram's pinned
  `InitializeDefault` data and mapped the supported chat and folder
  commands to the WinUI host. No UWP assembly or user shortcut file is
  loaded. The archive action shares the click path. All nine runtime
  scenarios passed, including ranked search order, boundary selection,
  folder bounds and archive navigation. Debug x64 built with five PRI249
  resource qualifier warnings including POLL-LAYOUT. The synthetic window
  responded but PrintWindow returned black. Hardware keys, IME handling
  and real-account behavior remain unverified.

- 2026-12-23: Imported the original opaque DatePill branch and date
  geometry. The standalone Mac page stops at `telegram:dates`; the host
  supplies local Russian unscheduled titles and measured label bounds.
  Floating counters, scheduled labels and calendar navigation are absent.
  The original history list rejects `.rowHeight(row.h)` at line 13;
  removing it in a probe exposes `unknown view EmbeddedScreenSlot` on
  line 12. The keyed Windows list remains in use. Debug x64 built with
  no diagnostics on the incremental run. Nine runtime tests and synthetic
  store checks including midnight and year rollover passed. Final native
  appearance is unverified.

- 2026-12-23: Imported the Mac unread separator, fill layer, header frames
  and unread row planner. WinUI measures the Russian label because Loom
  lacks `text.measure`. Bounded the original loop to its two layers after
  a compiler warning. The store captures the inbox marker on selection,
  excludes newer arrivals from the opening count when the last ID is known,
  and invalidates the snapshot when pagination ends. The separator breaks
  bubble grouping. Automatic opening at the divider remains pending; the
  Mac opening planner needs row heights from the unavailable list host.
  Nine runtime scenarios passed, including a single 32 DIP separator.
  Store tests passed across partial pages, read updates and edits. Debug
  x64 built with five PRI249 warnings. The isolated photo fixture responded
  but PrintWindow sampled a single color throughout the client area.
  Visual comparison and live TDLib behavior remain unverified.

- 2026-12-23: Added the motion manifest to incremental chat compilation
  inputs and checked both library arguments in development reload. Isolated
  Debug x64 build passed with five PRI249 warnings; MSBuild design-time
  Compile passed. The two VS Code diagnostics were not reproduced. The
  separate Mac history probe now reaches `formatNumber` in
  `chat.history.drawn.reactions.loom:20`. Motion playback is unverified.

- 2026-12-23: Verified 3,179 local reference files against Git blob IDs
  from the pinned macOS tree. The selected packages and desktop-base
  include 1,971 Loom files (including tests), 145 Swift files and 1,051
  SVGs. Indexed 2,201 distinct component names in the ignored snapshot.
  `ChatLoomTextBubble.swift:1241` returns null for ordinary rows with
  revision zero. The Rust prelude loader retains components and constants
  but omits types. Expanding the bar fades from `Prelude.swift` and copying
  five original type declarations into the isolated page bypassed the
  `PageSection` error. Compilation stops at `UnsupportedNotice.loom:14`
  (`pixelCenter`). No runtime or visual verification of the drawn list.

- 2026-12-24: Registered transcript measurement, motion functions and
  `app.rowData` on the chat view. Added the app manifest to chat builds
  and development reload. Isolated incremental Debug x64 build passed
  with no warnings. The provider has no published rows yet and returns
  null for all zero revisions, including unsupported rows. The separate
  drawn history probe stops at `BubbleFrame.loom:7` (`mask`). No native
  or runtime verification of the new bindings yet.

Next: resolve the remaining original
AuthUI dependencies. Verify window resizing
and file selection. Check theme switching,
input, shutdown and additional DPI scales during interactive testing.
