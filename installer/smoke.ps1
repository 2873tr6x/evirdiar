param([Parameter(Mandatory)][string] $Version)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$setup = Join-Path $PSScriptRoot "../artifacts/installer/evirdiar-$Version-windows-x64.exe"
$installation = Start-Process -FilePath $setup -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
if ($installation.ExitCode -ne 0) { throw "Installer exited with code $($installation.ExitCode)." }

$rclone = Join-Path $env:ProgramFiles 'evirdiar/rclone/rclone.exe'
& $rclone version
if (-not (Test-Path (Join-Path $env:ProgramFiles 'evirdiar/evirdiar.exe'))) {
    throw 'The desktop executable was not installed.'
}

$testRoot = Join-Path $env:RUNNER_TEMP 'evirdiar-smoke'
$fixture = New-Item -ItemType Directory -Path (Join-Path $testRoot 'fixture') -Force
$config = Join-Path $testRoot 'rclone.conf'
$log = Join-Path $testRoot 'mount.log'
Set-Content -LiteralPath (Join-Path $fixture.FullName 'hello.txt') -Value 'evirdiar mount smoke test'
Set-Content -LiteralPath $config -Value @('[smoke]', 'type = local')

$drive = 90..68 | ForEach-Object { "$([char]$_):" } |
    Where-Object { "$_\" -notin [Environment]::GetLogicalDrives() } |
    Select-Object -First 1
if (-not $drive) { throw 'No free drive letter for the smoke test.' }

$command = [Diagnostics.ProcessStartInfo]::new($rclone)
$command.UseShellExecute = $false
$command.CreateNoWindow = $true
$arguments = @('mount', ('smoke:' + $fixture.FullName.Replace('\', '/')), $drive, '--config', $config,
    '--vfs-cache-mode', 'off', '--read-only', '--log-file', $log)
foreach ($argument in $arguments) { $command.ArgumentList.Add($argument) }

$process = [Diagnostics.Process]::Start($command)
try {
    $mountedFile = "$drive\hello.txt"
    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    while (-not (Test-Path -LiteralPath $mountedFile)) {
        if ($process.HasExited -or [DateTime]::UtcNow -ge $deadline) {
            throw 'The local fixture did not appear through the WinFsp drive.'
        }
        Start-Sleep -Milliseconds 500
    }
    if ((Get-Content -LiteralPath $mountedFile) -ne 'evirdiar mount smoke test') {
        throw 'The mounted file did not match the fixture.'
    }
} finally {
    if (-not $process.HasExited) {
        $process.Kill()
        $process.WaitForExit()
    }
    $process.Dispose()
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log }
}
