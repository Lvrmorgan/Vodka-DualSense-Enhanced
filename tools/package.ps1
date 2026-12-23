param([Parameter(Mandatory=$true)][string]$Tree,[Parameter(Mandatory=$true)][string]$Out)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
function Test-PublicBinary([string]$File) {
    $bytes=[IO.File]::ReadAllBytes($File)
    $text=[Text.Encoding]::ASCII.GetString($bytes).Replace([string][char]0,'')
    if ($text -match '(?i)[a-z]:[\\/]users[\\/]|github_pat_|gh[pousr]_[\w]{30,}|-----BEGIN [A-Z ]*PRIVATE KEY' -or
        $text.IndexOf($env:USERPROFILE,[StringComparison]::OrdinalIgnoreCase) -ge 0) {
        throw 'Possible local path or secret in binary. Do not publish.'
    }
    if (!$text.Contains('DualSense USB 1.7.3')) { throw 'Missing DualSense build marker' }
}
$dest=[IO.Directory]::CreateDirectory($Out).FullName
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$code=Join-Path $root 'installer\Component.cs'
$patch=Join-Path (Resolve-Path $Tree).Path 'target\controller.patch'
$assets=@("/resource:$root\art\controller.zlib,controller.zlib","/resource:$patch,controller.patch")
$update=Join-Path $root 'installer\Update.cs'
$assets+=@("/resource:$root\art\vice.ico,pad.ico","/resource:$root\art\vice.png,pad.png","/resource:$root\art\gta.png,gta.png","/win32icon:$root\art\vice.ico")
$flags=@('/nologo','/optimize+','/debug-','/platform:x64','/codepage:65001','/reference:System.Runtime.Serialization.dll','/reference:Microsoft.CSharp.dll')
& $csc @flags @assets /target:winexe "/out:$dest\DualSense-Auto.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll $code $update "$root\installer\ReleaseRoute.cs" "$root\installer\ReleasePatch.cs" "$root\installer\Profile.cs" "$root\installer\Dashboard.cs" "$root\installer\Tray.cs"
if ($LASTEXITCODE) { throw 'Helper compile failed' }
Test-PublicBinary "$dest\DualSense-Auto.exe"
& $csc @flags @assets "/resource:$root\art\preview.png,preview.png" "/resource:$dest\DualSense-Auto.exe,auto.exe" /target:winexe "/out:$dest\DualSense-Setup.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll $code $update "$root\installer\ReleaseRoute.cs" "$root\installer\ReleasePatch.cs" "$root\installer\Profile.cs" "$root\installer\Prerequisites.cs" "$root\installer\Setup.cs"
if ($LASTEXITCODE) { throw 'Installer compile failed' }
Test-PublicBinary "$dest\DualSense-Setup.exe"
& $csc @flags @assets /reference:System.Windows.Forms.dll /define:TEST /target:exe "/out:$dest\Test.exe" $code $update "$root\installer\ReleaseRoute.cs" "$root\installer\ReleasePatch.cs" "$root\installer\Profile.cs" "$root\installer\Prerequisites.cs" "$root\tests\Test.cs"
if ($LASTEXITCODE) { throw 'Test compile failed' }
& "$dest\Test.exe"
if ($LASTEXITCODE) { throw 'Self-test failed' }
$hasher=[Security.Cryptography.SHA256]::Create()
try {
    $hash=[BitConverter]::ToString($hasher.ComputeHash([IO.File]::ReadAllBytes("$dest\DualSense-Setup.exe"))).Replace('-','').ToLowerInvariant()
    [IO.File]::WriteAllText("$dest\SHA256SUMS.txt","$hash  DualSense-Setup.exe"+[Environment]::NewLine)
} finally { $hasher.Dispose() }
