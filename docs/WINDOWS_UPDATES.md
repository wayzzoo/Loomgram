# Windows x64 alpha updates

Status: evaluation for [#42](https://github.com/wayzzoo/Loomgram/issues/42).
No updater, signing provider or distribution channel has been selected.

Test Velopack first in a disposable environment because the
[app](../src/Loomgram.App/Loomgram.csproj) is currently unpackaged and
self-contained. Require proof of package authenticity before applying an
update. If the selected Velopack version cannot enforce that check for the
entire payload, prefer signed MSIX with App Installer, subject to the
profile and deployment checks below. Both paths need owner approval.

## What ships

- Keep the app and shortcut named **Loomgram**. Package only Release x64
  binaries and required resources, including the native presenter, TDLib
  and compiled pages. Exclude development credentials, profiles, reload
  tools, test fixtures and debug entry points.
- Start with Windows 11 x64. The project's minimum is Windows 10 build
  19041; targeting SDK 26100 does not certify every intermediate OS.
  Check the selected updater, .NET and Windows App SDK support policies
  and test the oldest supported build before promising Windows 10 support.
- Derive the display version from [Version.props](../Version.props).
  Bind each version to one immutable tag, commit, architecture, channel
  and artifact digest. For MSIX maintain a strictly increasing four-part
  numeric package version, including for successive alphas of one version.
  For Velopack validate SemVer ordering, especially repeated prereleases.

## Delivery and trust

| | Velopack + GitHub Releases | MSIX + App Installer |
|---|---|---|
| Integration | Add [early startup handling](https://docs.velopack.io/getting-started/csharp) before WinUI or TDLib starts. Check asynchronously, stage a verified full package and apply on clean exit. Defer deltas until verified independently. | Package the WinUI app with a stable identity. Publish a stable HTTPS `.appinstaller` pointing at a versioned signed MSIX. Use [on-launch checks](https://learn.microsoft.com/en-us/windows/msix/app-installer/update-settings) without blocking offline startup. Test App Installer availability, policy and background checks on target machines. |
| Publisher | Timestamp Authenticode signatures on the installer, updater and owned executables. Verify expected publisher and chain. Require authenticated release metadata binding the entire package digest to version, channel and architecture before extraction. A checksum delivered alongside a replaced package cannot prove origin. | [Windows validates the package signature](https://learn.microsoft.com/en-us/windows/msix/package/signing-package-overview). Match manifest Publisher to the trusted signing subject, timestamp and retain package family identity across renewals. Restrict feed writes and preserve HTTPS trust. Disable `ForceUpdateFromAnyVersion`. |
| Storage | [Per-user setup](https://docs.velopack.io/packaging/operating-systems/windows) defaults to `%LOCALAPPDATA%\<packId>`. **Do not use `Loomgram` as the install directory**: it already contains both profiles. Choose a separate ID such as `Loomgram.Alpha.Client` and reject overlapping custom destinations. | Installed files are managed by Windows. Check [AppData virtualization](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-behind-the-scenes) for the actual manifest. Record the effective profile location on fresh install and upgrade. Block rollout if an existing profile becomes invisible or uninstall can erase it without warning. |
| Recovery | Retain a verified full installer and documented repair path; test replacement with the client stopped. | Prefer a higher-version repair package under the same identity. Avoid uninstall/reset as a rollback mechanism. |

Both routes need a publicly trusted code-signing identity for wide
distribution outside the Store, protected signing access, timestamping
and a tested certificate rotation plan. Use a test certificate only in an
isolated test VM. [Velopack's signing guide](https://docs.velopack.io/packaging/signing)
quotes USD 10/month for Azure Artifact Signing; confirm regional eligibility,
identity validation, [current pricing and quotas](https://azure.microsoft.com/en-us/pricing/details/artifact-signing/)
before budgeting. Other CAs may charge for a certificate and hardware or
hosted key custody. Include hosting, transfer and CI costs. No purchase
or trust-store change is authorized by this proposal.

## Publication gate

1. Prepare and verify signed files privately. Ordinary pushes, tags,
   successful CI runs and draft releases must never advance a feed.
2. Require explicit owner publication. Use the GitHub
   [release `published` event](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows#release)
   and recheck the published, non-draft release, tag, signed inventory
   and complete asset set before advancing the channel. Publish the
   App Installer descriptor last. With direct GitHub discovery the signed
   inventory must already be present when the release becomes public.
3. Allow only the requested channel and newer versions.
   [GithubSource](https://docs.velopack.io/reference/cs/Velopack.Sources/GithubSource)
   includes stable versions when prereleases are enabled. Filter the alpha
   channel explicitly. Use anonymous access, back off on rate limits and
   keep the installed version usable if discovery fails.

## Acceptance rehearsal (not yet run)

Use two explicitly published test alphas A and B in an isolated test
repository and feed after approval. Use a disposable Windows user and
synthetic TDLib state only. Take a VM snapshot before A and again after
A shuts down cleanly. Record versions and pass/fail results only.

1. Install A. Seed synthetic preferences, cached files and a fake
   authorization marker protected with the same user's DPAPI. Verify
   [profile](../src/Loomgram.App/Telegram/TelegramProfile.cs) isolation
   with a development sentinel. Confirm a push, a draft B, a wrong-channel
   release and an older valid release leave A unchanged.
2. Publish B. Interrupt the download, restart offline and confirm A still
   starts. Restore connectivity and verify a clean retry. In separate
   trials corrupt one package byte, replace the package and feed checksum
   together, or use an unexpected signer. Require rejection before any B
   code runs. Check that the normal shortcut still opens A.
3. Allow genuine B. Require orderly TDLib shutdown and no concurrent
   database owners. Verify one shortcut, version B, readable protected
   marker, preferences and files, unchanged development sentinel and a
   second successful offline launch. Synthetic checks cannot establish
   live Telegram authorization continuity.
4. Simulate failed first launch before and after a schema migration.
   Stop repeated activation, withdraw the broken feed entry and provide
   a signed higher-version repair build through an independent manual
   download. Verify signature and publisher before running it. Reuse A's
   binaries only if the stored schema is backward compatible. Otherwise
   roll forward with a compatible reader, or restore the complete offline
   VM snapshot in the lab. Never delete or regenerate a user's database
   key, silently reset authorization or copy a live database for recovery.
