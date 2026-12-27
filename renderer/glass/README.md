# Liquid Glass control check

`Control.hlsl` adapts `PS_Control`, `ClearGlass`, the capsule distance
function and edge lighting from the owner's MacOS-Windows-Style
`assets/shaders/liquid_glass.hlsl`. The owner approved reuse in Loomgram.
Review redistribution rights before publication. This experiment excludes
desktop capture, title overlap, shell controls and the bar shader.

From the project root in an x64 Visual Studio developer shell:

```powershell
cl /nologo /EHsc /std:c++20 /utf-8 /W4 /WX /DNOMINMAX /Foartifacts\ControlCheck.obj /Feartifacts\ControlCheck.exe renderer\glass\ControlCheck.cpp d3d11.lib d3dcompiler.lib
.\artifacts\ControlCheck.exe
.\artifacts\ControlCheck.exe warp
```

For an optional pixel comparison, pass `hardware` or `warp` followed by
the owner's original `liquid_glass.hlsl` path. The check compiles only
its `PS_Control` entry point, with title and bar effects inactive. It
uses the original 128-byte layout and the same synthetic shader resource,
then compares all four channels within one 8-bit step. The reference
used on 2026-12-27 had SHA-256
`DA883ABAC877C73D6A9C7CB84FAB5A773EB4FA8311574DF2C02F614A6CDF4B88`.
Reference warnings are printed; the port treats warnings as errors.

Each run draws eight variations at 100%, 125%, 150% and 200% to separate
input and output textures. The input is an opaque synthetic RGB gradient
with blue stripes. The check reads back premultiplied RGBA and checks the
capsule boundary, both themes, hover, corner shape, three quality levels,
refraction (26 DIP) and dispersion (3 DIP). The constant buffer uses
physical pixels for bounds, radius and pointer coordinates. Corner reach
equals the radius in this test. Only positive scale and nonempty bounds
are valid. Native client appearance and motion remain unverified.

The WinUI renderer would need an app-owned, synchronized color texture
containing only layers below the control. `CreateBackdropBrush` returns
a Composition brush. `CreateVisualSurface` supplies a Composition surface
for shape masks. Neither gives this shader an `ID3D11ShaderResourceView`.
The offscreen Windows test harness captures a complete visual tree. Its
output includes the control and foreground. Do not feed it back into the
lens. Keep the experiment disconnected until the host supplies an isolated
background with defined resize, device-loss and frame lifetime handling.
