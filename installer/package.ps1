param(
    [string] $Version = '0.1.0',
    [string] $Dotnet = 'dotnet',
    [string] $Iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Push-Location (Split-Path $PSScriptRoot)
try {
    function Get-VerifiedFile($Uri, $Path, $Sha256) {
        Invoke-WebRequest $Uri -OutFile $Path
        if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Sha256) {
            throw "SHA-256 mismatch for $Uri"
        }
    }

    New-Item -Force -ItemType Directory artifacts | Out-Null
    Get-VerifiedFile 'https://github.com/winfsp/winfsp/releases/download/v2.2/winfsp-2.2.26323.msi' 'artifacts/winfsp.msi' '36ce01f9eedbbe6842b7fb4bedc79d7d4f71983e8aceb6877b46a07b331c7e19'
    Get-VerifiedFile 'https://github.com/rclone/rclone/releases/download/v1.76.0/rclone-v1.76.0-windows-amd64.zip' 'artifacts/rclone.zip' '8b4fd2737ade4e70c057ef4a49deb7cffe94b0fb9d7587c189d149823f21a1dc'
    Expand-Archive -LiteralPath artifacts/rclone.zip -DestinationPath artifacts/upstream -Force
    & $Dotnet publish src/evirdiar -c Release -r win-x64 --self-contained true -p:Version=$Version -o artifacts/app -warnaserror
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
    New-Item -Force -ItemType Directory artifacts/app/rclone | Out-Null
    Copy-Item -Path 'artifacts/upstream/rclone-v1.76.0-windows-amd64/*' -Destination artifacts/app/rclone -Recurse -Force
    Copy-Item -LiteralPath LICENSE,THIRD-PARTY.md -Destination artifacts/app
    & $Iscc "/DAppVersion=$Version" installer/evirdiar.iss
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed.' }
    $installer = Get-Item "artifacts/installer/evirdiar-$Version-windows-x64.exe"
    $hash = (Get-FileHash -LiteralPath $installer.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($installer.Name)" | Set-Content -Encoding ascii (Join-Path $installer.Directory.FullName SHA256SUMS.txt)
} finally {
    Pop-Location
}
