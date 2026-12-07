# Signs a release's zip with minisign in CI (.github/workflows/downloads.yml) and attaches the signature to the GitHub
# release. The key comes from the environment variable MINISIGN_KEY (the secret key file's text, made without a
# password: minisign -G -W); it is written to a temporary file only for the moment of signing. A zip that has its
# signature already keeps it. Either way the signature must verify against minisign.pub before the upload.
#
#   ./scripts/sign-release.ps1 -Version 0.16.0 -Artifacts artifacts
#   ./scripts/sign-release.ps1 -Version 0.0.1 -Artifacts DIR -PublicKey test.pub -NoUpload   # CI's check, a test key
param(
    [Parameter(Mandatory)] [string] $Version,
    [string] $Artifacts = "",
    [string] $PublicKey = "",
    [switch] $NoUpload
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'downloads-lib.ps1')
if ($Artifacts -eq '') {
    $Artifacts = Join-Path $root 'artifacts'
}
if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$') {
    throw "Version '$Version' is not like 1.2.3 or 1.2.3-rc.1"
}
$public = if ($PublicKey -ne '') { $PublicKey } else { Join-Path $root 'minisign.pub' }
if (-not (Test-Path $public)) {
    throw "$public is missing"
}

$name = "pacelaps-agent-$Version-win-x64.zip"
$zip = Join-Path $Artifacts $name
Assert-Checksum -File $zip -Sum "$zip.sha256"

if (-not (Test-Path "$zip.minisig")) {
    if (-not $env:MINISIGN_KEY) {
        throw 'MINISIGN_KEY is not set (the environment "release" holds it)'
    }
    $key = Join-Path ([IO.Path]::GetTempPath()) "minisign-$([guid]::NewGuid()).key"
    try {
        [IO.File]::WriteAllText($key, $env:MINISIGN_KEY.Trim() + "`n")
        & minisign -S -s $key -m $zip -t $name
        if ($LASTEXITCODE -ne 0) {
            throw 'minisign could not sign'
        }
    } finally {
        Remove-Item $key -ErrorAction SilentlyContinue
    }
    Assert-Signature -File $zip -PublicKey $public
    if (-not $NoUpload) {
        & gh release upload "v$Version" "$zip.minisig" --clobber
        if ($LASTEXITCODE -ne 0) {
            throw "gh release upload v$Version failed"
        }
    }
    Write-Host "Signed $name"
} else {
    Assert-Signature -File $zip -PublicKey $public
    Write-Host "$name was signed before"
}
