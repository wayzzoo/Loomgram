# Roadmap

**First public alpha: `0.1.0-alpha` · Windows 10 and 11, x64**

The goal is to spend a day messaging in Loomgram, from finding a contact
to replying with a voice note, then install an update without signing in
again. The milestones below describe priorities. Dates depend on testing.

[Build from source](docs/DEVELOPMENT.md) · [Changelog](CHANGELOG.md) ·
[Open issues](https://github.com/wayzzoo/Loomgram/issues) · [Known limitations](docs/KNOWN_ISSUES.md)

## Working in the development build

- Sign in, search for chats and contacts, and browse folders and the archive.
- Send text, follow replies, recover simple drafts and see read markers.
- See sender names and avatars in groups. Messages scroll behind the
  floating header and composer.
- Stage one attachment from the picker, clipboard or Explorer and send it
  with a caption. Play videos and video notes in chat and set photo wallpapers.

## Path to the first public alpha

| Target | What to verify before moving on |
| :--- | :--- |
| **0.0.7-alpha · Chat navigation** | Scroll long histories, switch chats and type by mouse or keyboard. Photos stay behind menus and online indicators at different display scales. |
| **0.0.8-alpha · Message actions** | Select and copy text, edit or delete eligible messages, and add or remove a standard reaction. Restricted actions stay unavailable. |
| **0.0.9-alpha · Media** | Open a photo, save a document, send a static sticker from the original picker, and record, cancel, send and play a voice note. |
| **0.0.10-alpha · Profiles and notifications** | Open a user or group profile from the header and return to the same message. Open the right chat from a Windows notification and respect mute and privacy settings. |
| **0.0.11-alpha · Distribution** | Install on a clean Windows machine, sign in, sign out, then verify a signed update and recovery from an interrupted install using disposable profiles. |
| **0.1.0-alpha · Public release** | Complete the everyday messaging checks below on the packaged build. Publish setup instructions, limitations and a recovery guide with the release. |

### Earlier feedback

Source builds can be tested today. A smaller **public preview** is under
consideration once core chat navigation and message actions are reliable.
Packaging, sign-out, update recovery, security and licensing checks apply
to any public binary, so distribution work can start alongside messaging.

### Release checks

- [ ] Exchange text and attachments in direct and group chats. Interrupt
  the connection during a send, reconnect and check for loss or duplicates.
- [ ] Test a long conversation at 100%, 125%, 150% and 200% scaling. Record
  memory use and scrolling behavior on integrated graphics in a Release build.
- [ ] Compare native Windows captures of each port with the original
  Telegram for macOS screen in the same theme and state. Document differences.
- [ ] Verify keyboard access, microphone permission denial, muted chats
  and notification privacy with synthetic data.
- [ ] Verify separate development and release profiles, protected credentials,
  redacted diagnostics and [redistribution rights](docs/LICENSING.md).
- [ ] Accept only verified packages from published releases. Reject a
  tampered package and recover from an interrupted update without losing
  the previous working build, authorization or settings.

## After the first alpha

Albums and multi-file sends, full media galleries, animated stickers,
custom emoji, richer profiles, multiple accounts, stories and calls.
Liquid Glass remains an experiment pending performance measurements.

## Where to contribute now

- **Testing:** [grouped messages](https://github.com/wayzzoo/Loomgram/issues/5),
  [attachment button hit testing](https://github.com/wayzzoo/Loomgram/issues/13)
  and [Settings navigation](https://github.com/wayzzoo/Loomgram/issues/12).
- **Messaging:** [caption limits](https://github.com/wayzzoo/Loomgram/issues/7)
  and [sender colors](https://github.com/wayzzoo/Loomgram/issues/4).
- **Rendering:** work from the [pinned sources](docs/UPSTREAM.md). If an
  original macOS component is blocked, report its missing dependency and
  leave the feature unavailable. Keep [renderer patches](docs/DEVELOPMENT.md#renderer-development)
  isolated and include a reproducible test.
