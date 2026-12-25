# Retour a l'etat d'origine : ferme GlowUp, retire son demarrage automatique, remet l'ancien fond d'ecran, le curseur et l'ecran verrouille.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\commun.ps1"
Stop-GlowUp
if (Test-Path -LiteralPath $exe) { Start-Process $exe -ArgumentList '--taches' -Wait } # si GlowUp avait ete coupe net
if (Test-Path -LiteralPath $exe) { Start-Process $exe -ArgumentList '--rendre' -Wait } # les gestes a trois doigts reviennent a Windows, la tache d'ouverture s'en va
if ((Test-Path $run) -and $null -ne (Get-Item $run).GetValue('GlowUp')) { Remove-ItemProperty $run GlowUp }
if (Test-Path -LiteralPath $etat) {
    $o = Get-Content -LiteralPath $etat -Raw | ConvertFrom-Json
    $f = $o.Chemin
    if (-not ($f -and (Test-Path -LiteralPath $f))) {
        $c = Get-ChildItem (Join-Path $ici 'sauvegarde-origine') -Filter 'fond-origine.*' | Where-Object Extension -ne '.json' | Select-Object -First 1
        $f = if ($c) { $c.FullName } else { '' }
    }
    Set-FondEcran $f $o.Style $o.Tuile
}
if (Test-Path -LiteralPath $etatCurseur) { Set-Fleche (Get-Content -LiteralPath $etatCurseur -Raw | ConvertFrom-Json).Arrow }
if (Test-Path -LiteralPath $etatVerrou) {
    $v = [IO.File]::ReadAllText($etatVerrou)
    if (-not ($v -and (Test-Path -LiteralPath $v))) { $v = $copieVerrou }
    if (Test-Path -LiteralPath $v) { Start-Process $exe -ArgumentList ('--verrou "{0}"' -f $v) -Wait }
}
if ($francais) { "C'est remis comme avant." } else { 'Everything is back to how it was.' }
netsh advfirewall firewall show rule name="GlowUp iPhone" | Out-Null
if ($LASTEXITCODE -eq 0) { # la porte ouverte dans le pare-feu pour l'iPhone
    try { Start-Process netsh -Verb RunAs -WindowStyle Hidden -Wait -ArgumentList 'advfirewall firewall delete rule name="GlowUp iPhone"' }
    catch { if ($francais) { 'Il reste une autorisation du pare-feu, sans effet une fois GlowUp ferme : relance et accepte la demande de Windows pour la retirer.' } else { 'One firewall rule is left (harmless once GlowUp is closed): run this again and accept the Windows prompt to remove it.' } }
}
$reg = Join-Path $ici 'reglages.txt'
$nom = if (Test-Path -LiteralPath $reg) { Get-Content -LiteralPath $reg -Encoding utf8 | Where-Object { $_ -match '^nomwindows=.' } }
if ($nom) { # le nom affiche sur la page du code
    $avant = (Get-Content -LiteralPath $reg -Encoding utf8 | Where-Object { $_ -like 'nomavant=*' } | Select-Object -First 1) -replace '^nomavant=', '' -replace '"', ''
    try { Start-Process net -Verb RunAs -WindowStyle Hidden -Wait -ArgumentList ('user "{0}" /fullname:"{1}"' -f $env:USERNAME, $avant) }
    catch { if ($francais) { 'Le nom de la page du code est reste : relance et accepte la demande de Windows pour le remettre.' } else { 'The PIN page name was kept: run this again and accept the Windows prompt to restore it.' } }
}
$mot = Join-Path $ici 'perso\au-revoir.txt'
if (Test-Path -LiteralPath $mot) { Get-Content -LiteralPath $mot -Encoding utf8 }
