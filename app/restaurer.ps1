# Retour a l'etat d'origine : ferme GlowUp, retire son demarrage automatique, remet l'ancien fond d'ecran, le curseur et l'ecran verrouille.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\commun.ps1"
Stop-GlowUp
if (Test-Path -LiteralPath $exe) { Start-Process $exe -ArgumentList '--taches' -Wait } # si GlowUp avait ete coupe net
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
$mot = Join-Path $ici 'perso\au-revoir.txt'
if (Test-Path -LiteralPath $mot) { Get-Content -LiteralPath $mot -Encoding utf8 }
