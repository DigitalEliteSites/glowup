<div align="center">

# GlowUp

**Ton PC Windows 11, avec un tout nouveau visage.**<br>
Une barre de menus, un Dock, une encoche, des widgets et des animations fluides, inspirés du Mac.<br>
Ça reste ton Windows : mêmes applis, mêmes fichiers, rien n'est supprimé. Un double-clic pour revenir en arrière.

[![Avant et après : un PC portable Windows 11 ordinaire se transforme avec GlowUp, puis redevient comme avant](docs/glowup.webp)](docs/glowup.mp4)

*Filmé sur un vrai PC portable Windows 11. Clique dessus pour la [vidéo en pleine qualité](docs/glowup.mp4).*

[English](README.md) · [Installer](#installer) · [Ce qui change](#ce-qui-change) · [Revenir en arrière](#revenir-en-arrière) · [Questions](#questions)

</div>

## En bref

- **C'est quoi ?** Un petit programme gratuit qui change *l'apparence* de Windows 11. Il ne remplace pas Windows.
- **C'est pour qui ?** Pour tous ceux qui trouvent leur PC un peu triste, même ancien ou modeste. Il est né sur un simple PC portable de bureau (Core i3, écran 1366×768).
- **Est-ce que c'est lourd ?** Non. Le programme pèse moins de 500 Ko et utilise quelques pour cent d'un seul cœur du processeur.
- **Est-ce sans danger pour mon PC ?** Il ne demande pas les droits d'administrateur, n'installe aucun pilote et ne modifie aucun fichier de Windows. Tout le code est ici, chacun peut le lire.
- **Je peux revenir en arrière ?** Oui, quand tu veux, avec un double-clic.

![Avant : un bureau Windows 11 ordinaire. Après : le même PC avec GlowUp](docs/before-after.png)

## Installer

1. Télécharge [**GlowUp.zip**](https://github.com/DigitalEliteSites/glowup/releases/latest/download/GlowUp.zip).
2. Décompresse-le dans un dossier que tu garderas, par exemple `Documents\GlowUp`.
3. Double-clique sur **`install.cmd`**.

GlowUp démarre tout de suite, puis s'ouvrira tout seul avec Windows. Avant de changer quoi que ce soit, il sauvegarde ton fond d'écran, ton curseur et ton écran verrouillé.

> **Windows affiche un avertissement bleu ?** C'est normal pour un petit programme gratuit sans certificat payant. Clique sur *Informations complémentaires*, puis *Exécuter quand même*. Rien n'est caché : `install.cmd` fabrique le programme sur ton propre PC, en quelques secondes, à partir du code que tu peux lire ici.

**Il faut :** Windows 11, 64 bits.

## Ce qui change

| | |
|---|---|
| **Barre de menus** | En haut : le nom de l'appli que tu utilises, avec des menus qui agissent vraiment sur elle. Batterie, Wi-Fi, heure. |
| **Dock** | Tes applis préférées en bas. Les icônes grossissent sous la souris, et les fenêtres réduites t'y attendent en miniature. |
| **Encoche** | Pose la souris dessus : lecteur de musique, calendrier, minuteur, et une étagère où garder des fichiers pour plus tard. |
| **Boutons rouge, jaune, vert** | Sur tes fenêtres. Le rouge ferme, le jaune envoie la fenêtre dans le Dock, le vert passe en plein écran ou range tes fenêtres côte à côte. |
| **Widgets** | 13 au choix : météo, calendrier, horloges du monde, musique, photos, liste à cocher, notes, compte à rebours, batterie… Trois tailles, plusieurs couleurs. Clic droit sur le bureau → **Modifier les widgets…** |
| **Toutes les fenêtres** | Tout ce qui est ouvert, d'un coup : pousse la souris dans le coin en bas à droite, ou <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>↑</kbd>. |
| **Recherche** | <kbd>Alt</kbd> <kbd>Espace</kbd> : trouve une appli ou un fichier, ou fais un petit calcul. |
| **Coup d'œil** | <kbd>Espace</kbd> sur un fichier : regarde ce qu'il contient sans l'ouvrir. |
| **Centre de contrôle** | Wi-Fi, Bluetooth, luminosité, son, mode sombre, au même endroit. |
| **Fond d'écran** | Des vagues qui bougent doucement et suivent l'heure, ou tes propres photos. |

![La souris sur l'encoche : musique, calendrier et minuteur](docs/notch.png)

![Toutes les fenêtres ouvertes d'un coup](docs/windows.png)

![Choisir ses widgets](docs/widgets.png)

## Revenir en arrière

Double-clique sur **`uninstall.cmd`**. Ton fond d'écran, ton curseur, ton écran verrouillé et ta barre des tâches redeviennent comme avant. Tu peux ensuite effacer le dossier.

## Questions

<details>
<summary><b>Où est passée ma barre des tâches ?</b></summary>

GlowUp la range pour laisser la place au Dock, avec le réglage de Windows « masquer automatiquement la barre des tâches ». Appuie sur <kbd>Windows</kbd> <kbd>T</kbd> pour la voir. Elle revient quand GlowUp se ferme.
</details>

<details>
<summary><b>Est-ce qu'il récupère des informations sur moi ?</b></summary>

Non. Pas de compte, pas de publicité, pas de statistiques. GlowUp contacte un seul service, [Open-Meteo](https://open-meteo.com), pour la météo de la ville que tu choisis, ou pour trouver une ville que tu tapes pour une horloge. Retire le widget météo et plus rien n'est envoyé.
</details>

<details>
<summary><b>Est-ce que ça marchera sur mon PC ?</b></summary>

Pour l'instant, il a été testé sur un seul PC : Windows 11 Pro, 1366×768 à l'échelle 100 %, un écran. Avec une échelle plus grande, il devrait marcher mais paraître un peu flou, et il n'habille que l'écran principal. Si quelque chose s'affiche mal, [dis-le nous](https://github.com/DigitalEliteSites/glowup/issues) avec la taille de ton écran et une image.
</details>

<details>
<summary><b>Pourquoi les boutons de couleur sont-ils à droite ?</b></summary>

Parce que beaucoup d'applis Windows mettent leurs onglets ou leurs menus à gauche. <kbd>Alt</kbd> <kbd>Tab</kbd> et la touche <kbd>Windows</kbd> marchent aussi comme d'habitude.
</details>

<details>
<summary><b>Qu'est-ce que je peux régler ?</b></summary>

Presque tout est dans la barre de menus : menu GlowUp → **Réglages de GlowUp**. Quelques réglages de plus sont dans `app/reglages.txt`, une ligne `nom=valeur` chacun (ferme GlowUp avant de le modifier) :

| Ligne | Effet |
|---|---|
| `langue=fr` | La langue : `fr` ou `en`. Par défaut, celle de Windows. |
| `prenom=Alex` | Le prénom affiché sous « bonjour ». |
| `galerie=D:\Fonds` | Le dossier de la galerie de fonds d'écran. Deux images nommées `Lac - jour` et `Lac - nuit` changent toutes seules. |

Pour ton propre logo dans la barre de menus ou ta propre icône d'Explorateur, place `marque.txt` (un tracé SVG sur une grille de 24×24) ou `explorateur.png` (128×128) dans `app/perso/`.
</details>

## Participer

Les idées, les signalements et le code sont les bienvenus. Tu peux l'utiliser, le modifier et le partager. Le code est en C# 5 / WPF dans [`src/`](src), un fichier par partie du bureau, avec des noms et des commentaires en français ; `build.cmd` le compile avec le compilateur déjà présent dans Windows. Pour ajouter une langue, pars de [`src/Langue.cs`](src/Langue.cs).

Si GlowUp rend ton PC plus agréable à ouvrir, une ⭐ aide les autres à le trouver.

## Licence

[MIT](LICENSE). La police [Inter](https://rsms.me/inter/) est fournie sous [SIL Open Font License](app/polices/LICENCE-Inter.txt).

GlowUp est un projet indépendant, ni affilié à Apple ou Microsoft, ni approuvé par eux. Il ne contient aucune illustration d'Apple. Mac est une marque d'Apple Inc. ; Windows est une marque de Microsoft Corporation.
