$ErrorActionPreference = 'Stop'
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
if (-not $compiler) { throw "Windows .NET Framework 4.x csc.exe not found." }

$dir = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$exe = Join-Path $dir 'ExperimentOverlay.exe'
$source = Join-Path $PSScriptRoot 'RingOverlay.cs'
& $compiler /nologo /target:winexe /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll "/out:$exe" $source
if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)." }
Get-Item -LiteralPath $exe
