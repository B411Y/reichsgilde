<#
Zeitfreigabe (Nutzer 09.12.2026): Die Außenstelle darf für die angegebene Zeit ohne Rückfrage arbeiten.
Aufruf: reichsgilde-freigabe [Minuten]   (Standard 60). Vorzeitig beenden: reichsgilde-freigabe 0.
Notschalter (STOPP) und KI-Prüfung gehen in frage.ps1 immer vor der Freigabe.
#>
param([int]$Minuten = 60)
if ($Minuten -lt 0) { $Minuten = 0 }
. (Join-Path $PSScriptRoot 'gemeinsam.ps1')
Stelle-OrdnerSicher
$bis = (Get-Date).AddMinutes($Minuten).ToString('yyyy-MM-ddTHH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)
Set-Content -LiteralPath (Join-Path $script:Ordner 'FREIGABE_BIS') -Value $bis -Encoding UTF8
Schreibe-Log "Zeitfreigabe bis $bis ($Minuten Min.)"
if ($Minuten -eq 0) { Write-Output 'Zeitfreigabe beendet. Die Außenstelle fragt wieder.' } else { Write-Output "Freigabe ohne Rückfrage bis $bis. Notschalter: reichsgilde-stopp." }
