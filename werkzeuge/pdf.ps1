<#
.SYNOPSIS
    Speichert die Präsentationen unter docs\praesentation\<name>\<name>.pptx als PDF daneben (über PowerPoint).
.EXAMPLE
    .\werkzeuge\pdf.ps1                                  # alle Präsentationen
.EXAMPLE
    .\werkzeuge\pdf.ps1 sicherheit-datenschutz-betrieb
#>
param([string[]] $Namen = @())
$ErrorActionPreference = "Stop"
$wurzel = Resolve-Path (Join-Path $PSScriptRoot "..")
if (-not $Namen) { $Namen = Get-ChildItem -Directory (Join-Path $wurzel "docs\praesentation") | Where-Object { Test-Path (Join-Path $_.FullName "$($_.Name).pptx") } | ForEach-Object Name }
$pp = New-Object -ComObject PowerPoint.Application
foreach ($n in $Namen) {
    $quelle = Join-Path $wurzel "docs\praesentation\$n\$n.pptx"
    $ziel = [IO.Path]::ChangeExtension($quelle, ".pdf")
    $p = $pp.Presentations.Open($quelle, $true, $false, $false)   # schreibgeschützt, ohne Fenster
    try { $p.SaveAs($ziel, 32) } finally { $p.Close() }           # 32 = ppSaveAsPDF
    Write-Host "$ziel"
}
