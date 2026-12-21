param([string]$Tree,[string]$Original=$Tree)
$ErrorActionPreference='Stop'
$overlay=Join-Path (Split-Path $PSScriptRoot) 'src'
$target=Join-Path (Resolve-Path $Tree).Path 'target'
$diff=Join-Path $target 'controller.patch'
$base=Join-Path $target 'ds-original'
$stage=Join-Path $target ('ds-diff-'+[Guid]::NewGuid().ToString('N'))
$first=!(Test-Path $base)
$files=Get-ChildItem $overlay -File -Recurse -Filter '*.rs'
foreach ($file in $files) {
    $rel=$file.FullName.Substring($overlay.Length+1)
    $old=Join-Path $base $rel
    $originalFile=Join-Path $Original $rel
    if ($first -and (Test-Path -LiteralPath $originalFile)) {
        [IO.Directory]::CreateDirectory((Split-Path $old)) | Out-Null
        [IO.File]::Copy($originalFile,$old)
    }
    foreach ($side in 'a','b') {
        $src=if ($side -eq 'a') { $old } else { $file.FullName }
        if (Test-Path -LiteralPath $src) {
            $dest=Join-Path (Join-Path $stage $side) $rel
            [IO.Directory]::CreateDirectory((Split-Path $dest)) | Out-Null
            [IO.File]::WriteAllText($dest,[IO.File]::ReadAllText($src).Replace([string][char]13,''))
        }
    }
}
Push-Location $stage
try {
    git -c core.autocrlf=false diff --no-index --no-color --no-ext-diff --no-prefix --output=$diff a b
    if ($LASTEXITCODE -ne 1 -or !(Test-Path $diff)) { throw 'Cannot generate update patch' }
    Set-Location a
    git apply --check --whitespace=nowarn $diff
    if ($LASTEXITCODE) { throw 'Invalid update patch' }
} finally { Pop-Location }
