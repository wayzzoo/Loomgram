# Drawn history preview

The Debug preview runs in the Windows client with synthetic data. It does
not start TDLib. Normal launches continue to load `chats.loomp`.

Build Debug x64 into `artifacts/dev-history` using the local presenter
described in [DEVELOPMENT](DEVELOPMENT.md). From the repository root:

```powershell
node tools/history-preview.mjs artifacts/dev-history
.\artifacts\dev-history\Loomgram.exe --history-preview
```

Use `--history-check` to scroll to the oldest row, switch to a short chat
with overlapping message IDs and return to the long chat at two-second
intervals. The fourth step follows the reply in row 79 to row 12.
Check that the timestamps stay to the right of wrapped text,
the last two outgoing rows have two and one check marks respectively,
and the short chat contains only its six rows.

The long history crosses midnight and has an unread boundary at row 77.
`--group-preview` exercises the author column and the original avatar
and text branches of `BubbleChrome`. All senders use the same test PNG.
The host crops it to a circle before supplying it to the image slot.

`--media-preview` opens the image cases: no caption, caption above and
caption below. The fixture is the pinned Loom drawing test PNG, decoded
with SkiaSharp. `--video-preview` opens two muted MediaComposition
streams made of three one-second color clips. The native MediaPlayerElement
surfaces are hosted in the original `Media` slots. A WinUI clip follows
the circular frame because the Loom clip alone leaves native corners visible.
`--video-check` sends two round player taps two seconds apart, switches
to the image cases and then returns. The test does not download files or
exercise Telegram codecs, network playback, audio or recording.

The preview accepts only the plain list branches for a single image,
video or circular message. It omits protected content, spoilers, album
cells, the progress ring, transport overlays and non-circular mask shapes.
The host retains decoded fixture bitmaps until the window closes and drops
video players when the presenter releases their slots.

The generator reads the [pinned macOS](UPSTREAM.md) files from
`artifacts/mac-sources/<commit>/original/` with repository-relative paths.
It extracts branches of the original components. The generated document
and test resources stay in ignored directories. The macOS license and
redistribution requirements in [LICENSING](LICENSING.md) still apply.

## Integration order

1. Publish keys and revisions through `historyLoaded`, fetch visible rows
   through `app.rowData`, and verify scroll, chat changes and resizing.
2. Verify status geometry, dates, unread boundaries, authors and replies.
   Keep background masks unavailable until supported by the renderer.
3. Use original media rows for photos and captions. Check both caption
   positions and release media resources when rows leave the viewport.
4. Bind local video and round video sources to the Windows presenter.
   Check frame changes, pause, viewport changes and disposal separately.
5. Verify the original voice controls, waveform and scrubbing dependencies.
   Do not present inactive or replacement controls as working playback.
6. Resolve reactions, stickers, files, forwarding and service cards.
   Compare native captures with macOS before enabling any new default.
