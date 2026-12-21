param([string]$LocalRepository, [switch]$Offline)
$ErrorActionPreference='Stop'
$commit='da4549a766325faecbd58d7c0b830b1614d2b44b'
$root=$PSScriptRoot
$job=Join-Path $root ('build\'+[Guid]::NewGuid().ToString('N').Substring(0,8))
$tree=Join-Path $job 'vodka'
New-Item -ItemType Directory -Path $tree -Force | Out-Null
if ($LocalRepository) {
    $repo=(Resolve-Path -LiteralPath $LocalRepository).Path
} else {
    if ($Offline) { throw 'Offline builds require -LocalRepository.' }
    $repo=Join-Path $job 'base'
    git clone --no-checkout --depth 1 --branch v0.8.1 https://github.com/skuza-oss/vodka.git $repo
    if ($LASTEXITCODE) { throw 'Source download failed' }
}
$actual=git -C $repo rev-parse 'v0.8.1^{commit}'
if ($LASTEXITCODE -or $actual -ne $commit) { throw 'Unexpected Vodka revision' }
git -C $repo archive --format=tar -o "$job\source.tar" $commit
if ($LASTEXITCODE) { throw 'Cannot export the source tree' }
tar -xf "$job\source.tar" -C $tree
if ($LASTEXITCODE) { throw 'Cannot extract sources' }
& "$root\tools\diff.ps1" -Tree $tree
& "$root\tools\package.ps1" -Tree $tree -Out "$job\out"
Write-Host "Installer and checksum in $job\out"
