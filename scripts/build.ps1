param(
    [string]$OutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'HideTrayIcons.exe'),
    [switch]$StopRunning
)

$ErrorActionPreference = 'Stop'

$RootDir = Split-Path -Parent $PSScriptRoot
$SrcMain = Join-Path $RootDir 'src\HideTrayIcons.cs'
$SrcAssembly = Join-Path $RootDir 'src\AssemblyInfo.cs'
$CscPath = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $CscPath)) {
    throw "csc.exe not found at: $CscPath"
}
if (-not (Test-Path $SrcMain)) {
    throw "Source file not found: $SrcMain"
}
if (-not (Test-Path $SrcAssembly)) {
    throw "AssemblyInfo file not found: $SrcAssembly"
}

if ($StopRunning) {
    $running = Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue
    if ($running) {
        if (Test-Path $OutputPath) {
            & $OutputPath --stop | Out-Null
            for ($i = 0; $i -lt 30; $i++) {
                Start-Sleep -Milliseconds 100
                if (-not (Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue)) {
                    break
                }
            }
        }
        Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    }
}

$outDir = Split-Path -Parent $OutputPath
if ($outDir -and -not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
}

$compileOutput = & $CscPath /nologo /target:winexe /optimize+ /platform:x64 `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    "/out:$OutputPath" $SrcMain $SrcAssembly 2>&1

if ($LASTEXITCODE -ne 0) {
    $compileOutput | ForEach-Object { Write-Output $_ }
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

$hash = (Get-FileHash -Path $OutputPath -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Output "Built: $OutputPath"
Write-Output "SHA256: $hash"
