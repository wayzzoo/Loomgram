# Roadmap

Loomgram is in early alpha. The milestones below describe priorities,
not release dates. See the [changelog](CHANGELOG.md) for version history.

## In the development build

- Sign in, browse folders and archived chats, send messages and follow replies.
- Play videos and video notes in a conversation and display chat wallpapers.

## Next

- Finish Windows rendering for vector masks, including nested content.
- Add backdrop and variable blur support for the original macOS chat header
  and message composer.
- Verify scrolling, DPI scaling, keyboard navigation and memory use with
  long conversations.

## Later

- Add a media gallery and keep video notes playing across chats.
- Evaluate glass effects on integrated graphics.
- Complete the licensing, security and packaging review for distribution.

<details>
<summary>Original milestone plan</summary>

- Phase 0: baseline environment, source pins, compiler and runtime checks.
- Phase 1 / v0.0.1: verify the official native window, input, Unicode,
  animation, scrolling, DPI and resource usage.
- Phases 2–3 / v0.0.2: embed the presenter, then validate one original
  Telegram screen with its dependencies and license reviewed.
- Phase 4 / v0.0.3: messenger UI with isolated fixtures.
- Phase 5 / v0.1.0: approved TDLib account integration.
- Phases 6–7 / v0.2–0.3: messaging and media.
- Phases 8–9 / v1.0: Windows integration, security and stabilization.
- Phase 10: customization and sandboxed extensions subject to review.

</details>
