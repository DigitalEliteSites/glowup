# Active GlowUp : fond d'ecran, curseur, barre de menus, accueil a l'ouverture de session. Ne supprime rien.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\commun.ps1"
[void](New-Item -ItemType Directory -Force (Join-Path $ici 'sauvegarde-origine'))
# Deja installe : le fond d'ecran choisi depuis reste en place. Reinstalle apres un retour en arriere : l'etat d'origine est celui d'aujourd'hui.
$b = Get-ItemProperty $bureau
if (-not (Test-Path $run)) { [void](New-Item $run) }
$deja = $null -ne (Get-Item $run).GetValue('GlowUp')
$notre = "$($b.WallPaper)".StartsWith((Join-Path $ici 'fond'), [StringComparison]::OrdinalIgnoreCase)
if (-not (Test-Path -LiteralPath $etat) -or (-not $deja -and -not $notre)) {
    @{ Chemin = $b.WallPaper; Style = $b.WallpaperStyle; Tuile = $b.TileWallpaper } | ConvertTo-Json | Set-Content -LiteralPath $etat -Encoding utf8
    if ($b.WallPaper -and (Test-Path -LiteralPath $b.WallPaper)) { Copy-Item -LiteralPath $b.WallPaper (Join-Path $ici ('sauvegarde-origine\fond-origine' + [IO.Path]::GetExtension($b.WallPaper))) -Force }
}
if (-not (Test-Path -LiteralPath $etatCurseur)) {
    $v = (Get-Item $curseurs).GetValue('Arrow', '', 'DoNotExpandEnvironmentNames')
    @{ Arrow = $v } | ConvertTo-Json | Set-Content -LiteralPath $etatCurseur -Encoding utf8
}
$h = (Get-Date).Hour
$nom = if ($h -lt 6 -or $h -ge 21) { 'nuit' } elseif ($h -lt 9) { 'aube' } elseif ($h -lt 17) { 'jour' } else { 'soir' }
$reglages = Join-Path $ici 'reglages.txt'
$photo = (Test-Path -LiteralPath $reglages) -and ((Get-Content -LiteralPath $reglages -Encoding utf8) -match '^fond=(?!vagues)')
if (-not $photo -and ($notre -or -not $deja)) { Set-FondEcran (Join-Path $ici "fond-$nom.png") '10' '0' } # une photo choisie dans la galerie reste en place
Set-Fleche (Join-Path $ici 'fleche.cur')
if (-not (Test-Path -LiteralPath $etatVerrou)) {
    Start-Process $exe -ArgumentList ('--verrou-lire "{0}"' -f $etatVerrou) -Wait
    $v = [IO.File]::ReadAllText($etatVerrou)
    if ($v -and (Test-Path -LiteralPath $v)) { Copy-Item -LiteralPath $v $copieVerrou }
}
Set-ItemProperty $run GlowUp ('"{0}" --demarrage' -f $exe)
if (-not (Get-Process GlowUp -ErrorAction SilentlyContinue)) { explorer.exe $exe }
if ($francais) { 'GlowUp est actif.' } else { 'GlowUp is on.' }
