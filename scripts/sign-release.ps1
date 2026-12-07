# Signs a release with minisign on this PC and publishes it on downloads.pacelaps.com. The release workflow builds the
# zip and attaches it to the GitHub release; the signing key never leaves this PC, so a stolen CI or bucket secret
# can't sign a package. Operators check the signature against minisign.pub (also on pacelaps.com/download).
#
#   ./scripts/sign-release.ps1 -Version 0.16.0
#   ./scripts/sign-release.ps1 -Version 0.16.0 -Key D:\keys\pacelaps.key
#
# It downloads the zip and its checksum from the GitHub release, checks the checksum, signs the zip (minisign asks for
# the key's password), checks the signature against minisign.pub, attaches zip.minisig to the release and starts
# .github/workflows/downloads.yml, which publishes the release with its signature. Needs minisign
# (winget install jedisct1.minisign) and the GitHub CLI (signed in).
#
# Once: minisign -G -p minisign.pub -s $HOME\.minisign\pacelaps.key   (a password; keep the key file backed up, never
# in the repository), then commit minisign.pub.
param(
    [Parameter(Mandatory)] [string] $Version,
    [string] $Key = (Join-Path $HOME '.minisign\pacelaps.key')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'downloads-lib.ps1')

if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$') {
    throw "Version '$Version' is not like 1.2.3 or 1.2.3-rc.1"
}
$tag = "v$Version"
$public = Join-Path $root 'minisign.pub'
foreach ($tool in 'minisign', 'gh') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "$tool is not on the PATH"
    }
}
if (-not (Test-Path $public)) {
    throw "minisign.pub is missing: create the key pair once (see the top of this script)"
}
if (-not (Test-Path $Key)) {
    throw "The secret key $Key is missing (-Key names another file)"
}

$work = Join-Path $root "artifacts/sign-$Version"
if (Test-Path $work) {
    Remove-Item -Recurse -Force $work
}
New-Item -ItemType Directory $work | Out-Null
& gh release download $tag --pattern '*.zip' --pattern '*.zip.sha256' --dir $work
if ($LASTEXITCODE -ne 0) {
    throw "gh release download $tag failed"
}

$name = "pacelaps-agent-$Version-win-x64.zip"
$zip = Join-Path $work $name
Assert-Checksum -File $zip -Sum "$zip.sha256"

& minisign -S -s $Key -m $zip -t "$name"
if ($LASTEXITCODE -ne 0) {
    throw 'minisign could not sign (wrong password?)'
}
Assert-Signature -File $zip -PublicKey $public

& gh release upload $tag "$zip.minisig" --clobber
if ($LASTEXITCODE -ne 0) {
    throw "gh release upload $tag failed"
}
& gh workflow run downloads.yml -f "tag=$tag"
if ($LASTEXITCODE -ne 0) {
    throw 'Starting the Downloads workflow failed: run it by hand (Actions > Downloads, with the tag)'
}
Write-Host "Signed $name and started the Downloads workflow: gh run watch, then check https://downloads.pacelaps.com/agent/latest.json"
