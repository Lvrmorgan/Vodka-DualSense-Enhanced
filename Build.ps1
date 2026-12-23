param([string]$LocalRepository, [switch]$Offline)
$ErrorActionPreference='Stop'
$commit='b97d1a94dc5a3dd8f063efb51b03c734fbf9af59'
$root=$PSScriptRoot
$job=Join-Path $root ('build\'+[Guid]::NewGuid().ToString('N').Substring(0,8))
$tree=Join-Path $job 'vodka'
New-Item -ItemType Directory -Path $tree -Force | Out-Null
if ($LocalRepository) {
    $repo=(Resolve-Path -LiteralPath $LocalRepository).Path
} else {
    if ($Offline) { throw 'Offline builds require -LocalRepository.' }
    $repo=Join-Path $job 'base'
    git clone --no-checkout --depth 1 --branch v0.9.1 https://git.gtahub.st/skuza/vodka.git $repo
    if ($LASTEXITCODE) { throw 'Source download failed' }
}
$actual=git -C $repo rev-parse 'v0.9.1^{commit}'
if ($LASTEXITCODE -or $actual -ne $commit) { throw 'Unexpected Vodka revision' }
git -C $repo archive --format=tar -o "$job\source.tar" $commit
if ($LASTEXITCODE) { throw 'Cannot export the source tree' }
tar -xf "$job\source.tar" -C $tree
if ($LASTEXITCODE) { throw 'Cannot extract sources' }
& "$root\tools\diff.ps1" -Tree $tree
& "$root\tools\package.ps1" -Tree $tree -Out "$job\out"
Write-Host "Installer and checksum in $job\out"
