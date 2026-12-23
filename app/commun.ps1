$ici = $PSScriptRoot
$francais = (Get-UICulture).TwoLetterISOLanguageName -eq 'fr'
$exe = Join-Path $ici 'GlowUp.exe'
$etat = Join-Path $ici 'sauvegarde-origine\fond-origine.json'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$bureau = 'HKCU:\Control Panel\Desktop'
Add-Type -Namespace GlowUp -Name Fond -MemberDefinition '[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern bool SystemParametersInfo(int a, int b, string c, int d);'
function Set-FondEcran($chemin, $style, $tuile) {
    Set-ItemProperty $bureau WallpaperStyle $style
    Set-ItemProperty $bureau TileWallpaper $tuile
    if (-not [GlowUp.Fond]::SystemParametersInfo(20, 0, $chemin, 3)) { throw "Fond d'ecran non applique : $chemin" }
}
function Stop-GlowUp {
    $p = Get-Process GlowUp -ErrorAction SilentlyContinue
    if (-not $p) { return }
    Start-Process $exe -ArgumentList '--quitter' -Wait
    # Attend la vraie fin de GlowUp ; s'il ne repond pas, on l'arrete.
    foreach ($x in $p) { if (-not $x.WaitForExit(6000)) { Stop-Process -Id $x.Id -Force } }
}
$etatCurseur = Join-Path $ici 'sauvegarde-origine\curseur-origine.json'
$curseurs = 'HKCU:\Control Panel\Cursors'
function Set-Fleche($valeur) {
    Set-ItemProperty $curseurs Arrow $valeur -Type ExpandString
    [void][GlowUp.Fond]::SystemParametersInfo(0x57, 0, $null, 0)
}
$etatVerrou = Join-Path $ici 'sauvegarde-origine\verrou-origine.txt'
$copieVerrou = Join-Path $ici 'sauvegarde-origine\verrou-origine.jpg'
