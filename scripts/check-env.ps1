$ErrorActionPreference = 'Stop'
$os = Get-CimInstance Win32_OperatingSystem
$cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
$drive = Get-PSDrive -Name (Get-Item $PSScriptRoot).PSDrive.Name
Write-Host "$($os.Caption) $($os.Version) $env:PROCESSOR_ARCHITECTURE / $($cpu.Name)"
Write-Host ('RAM: {0:N0} MiB available of {1:N0} MiB visible; disk: {2:N1} GiB free' -f ($os.FreePhysicalMemory / 1024), ($os.TotalVisibleMemorySize / 1024), ($drive.Free / 1GB))
Write-Host "PowerShell $($PSVersionTable.PSVersion)"
$missing = @()
foreach ($tool in 'git','rustc','cargo','rustup','dotnet','cl','cppwinrt','msbuild','cmake','ninja','nuget','swift') {
    $cmd = Get-Command "$tool.exe" -ErrorAction SilentlyContinue
    if (!$cmd) {
        Write-Host "${tool}: not on PATH"
        if ($tool -in 'git','rustc','cargo') { $missing += $tool }
    } elseif ($tool -in 'git','rustc','cargo') {
        & $cmd.Source --version
        if ($LASTEXITCODE) { $missing += $tool }
    } else {
        Write-Host "${tool}: $($cmd.Source)"
    }
}
if (Get-Command rustup.exe -ErrorAction SilentlyContinue) { rustup show }
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (Test-Path $vswhere) {
    & $vswhere -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
} else { Write-Host 'Visual Studio installer discovery unavailable.' }
$sdk = $env:WindowsSdkDir
if (!$sdk) { $sdk = "${env:ProgramFiles(x86)}\Windows Kits\10" }
$winrt = Get-ChildItem "$sdk\bin\10.*\x64\cppwinrt.exe" -ErrorAction SilentlyContinue
if ($winrt) { $winrt.FullName } else { Write-Host 'Windows SDK: no x64 cppwinrt.exe found.' }
if ($missing.Count) { throw "Required tools unavailable: $missing" }
Write-Host 'Compiler prerequisites detected. Run build.ps1 -Test to verify the build.'
