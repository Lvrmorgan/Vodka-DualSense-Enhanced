param([Parameter(Mandatory=$true)][string]$Tree,[switch]$Offline)
$ErrorActionPreference = 'Stop'
$treePath = (Resolve-Path -LiteralPath $Tree).Path
$root = Split-Path $PSScriptRoot
$overlay = Join-Path $root 'src'
& "$PSScriptRoot\diff.ps1" -Tree $treePath
Get-ChildItem $overlay -File -Recurse -Filter '*.rs' | ForEach-Object {
    $dest = Join-Path $treePath $_.FullName.Substring($overlay.Length+1)
    [IO.Directory]::CreateDirectory((Split-Path $dest)) | Out-Null
    [IO.File]::Copy($_.FullName,$dest,$true)
}
Push-Location $treePath
try {
    $env:CARGO_PROFILE_RELEASE_DEBUG='0'
    $env:CARGO_PROFILE_RELEASE_STRIP='debuginfo'
    $env:CARGO_TARGET_DIR=Join-Path $treePath 'target'
    $flags=@("--remap-path-prefix=$treePath=/vodka","--remap-path-prefix=$env:USERPROFILE=/home/build")
    if ($env:CARGO_HOME) { $flags += "--remap-path-prefix=$env:CARGO_HOME=/cargo" }
    $env:CARGO_ENCODED_RUSTFLAGS=$flags -join [char]31
    $options=@('build','--locked','--release','-p','larp')
    if ($Offline) { $options+='--offline' }
    & cargo @options
    if ($LASTEXITCODE) { throw 'Cargo build failed' }
} finally { Pop-Location }
