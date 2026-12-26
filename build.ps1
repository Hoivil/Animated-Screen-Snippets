$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw   = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc  = Join-Path $fw 'csc.exe'

$refs = @(
  (Join-Path $fw 'System.dll'),
  (Join-Path $fw 'System.Core.dll'),
  (Join-Path $fw 'System.Drawing.dll'),
  (Join-Path $fw 'System.Windows.Forms.dll')
)

foreach ($r in $refs) { if (-not (Test-Path -LiteralPath $r)) { throw "missing reference: $r" } }

$exe  = Join-Path $here 'AnimatedScreenSnippets.exe'
$ico  = Join-Path $here 'AnimatedScreenSnippets.ico'
$src  = @(Get-ChildItem -LiteralPath $here -Filter *.cs | ForEach-Object { $_.FullName })
if ($src.Count -eq 0) { throw "no .cs files found in $here" }

$argv = @('/nologo', '/target:winexe', '/optimize+', ('/out:' + $exe))
if (Test-Path -LiteralPath $ico) { $argv += ('/win32icon:' + $ico) }
$argv += $src
foreach ($r in $refs) { $argv += ('/r:' + $r) }

& $csc $argv
if ($LASTEXITCODE -ne 0) { throw "csc failed with $LASTEXITCODE" }
"BUILD OK -> $exe"
