# First native smoke test — 2026-12-22

Windows 11 Pro x64 build 26300, Core i3-1215U, 8 GiB RAM. Debug x64 MSVC
harness from Loomgram `fb977b6460922706bff0ca4e048ea6e2f6faa225`,
loom-rs `7422edd8182332ec33641d7ab4eb4ad5cb127de1`. Page: `ui/screens/bootstrap.loom`.

One sample about two seconds into a six-second `--exit-after 6` run with
no input: working set 74,317,824 bytes, private bytes 60,284,928,
cumulative process CPU time 0.15625 seconds. Windows reported a responsive
window. `WaitForInputIdle` raised an exception, so no startup time is reported.
The process exited normally. This sample covers only the test viewer.
Idle CPU, GPU, frame times, scroll performance and release benchmarks remain open.

## Loomgram WinUI host — 2026-12-22

Same machine, `b4a4d08`, self-contained Debug x64, 1100 × 750 at 96 DPI.
About four seconds after starting the local demo, the process reported
192,114,688 bytes working set and 122,372,096 private bytes. This is a
single startup sample. The ZIP is 73,266,731 bytes, extracted files total
191,738,567 bytes. No TDLib or live account was involved.
