<div align="center">

# GlowUp

**Ton PC Windows 11, avec un tout nouveau visage.**<br>
Une barre de menus, un Dock, une île qui réagit, du verre liquide, des widgets, tes écouteurs et ton iPhone reliés, inspirés du Mac.<br>
Ça reste ton Windows : mêmes applis, mêmes fichiers, rien n'est supprimé. Un double-clic pour revenir en arrière.

<a href="docs/glowup-3.mp4?raw=true"><img src="docs/glowup-3.webp" width="360" alt="GlowUp 3 en 22 secondes : la Dynamic Island, les cartes des écouteurs et du casque, une photo envoyée depuis un iPhone, un minuteur lancé à la voix, et les fonds d'écran"></a>

*GlowUp 3 en 22 secondes. Clique dessus pour télécharger la [vidéo avec le son](docs/glowup-3.mp4?raw=true) (8 Mo).*<br>
*Jarvis, l'assistant qu'on y voit, est le mien : il n'est [pas dans le téléchargement](#et-lia-).*

[English](README.md) · [Installer](#installer) · [Ce qui change](#ce-qui-change) · [Et l'IA ?](#et-lia-) · [Fonds d'écran](docs/wallpapers.fr.md) · [Revenir en arrière](#revenir-en-arrière) · [Questions](#questions)

</div>

## En bref

- **C'est quoi ?** Un petit programme gratuit qui change *l'apparence* de Windows 11. Il ne remplace pas Windows.
- **C'est pour qui ?** Pour tous ceux qui trouvent leur PC un peu triste, même ancien ou modeste.
- **Est-ce que c'est lourd ?** Le programme pèse moins de 3 Mo. Compte environ 300 Mo de mémoire quand il tourne.
- **Est-ce sans danger pour mon PC ?** Il n'installe aucun pilote et ne modifie aucun fichier de Windows. Il ne demande pas les droits d'administrateur, sauf si tu relies un téléphone (une autorisation du pare-feu) ou si tu changes le nom de la page du code. Tout le code est ici, chacun peut le lire.
- **Je peux revenir en arrière ?** Oui, quand tu veux, avec un double-clic.

![Avant : un bureau Windows 11 ordinaire. Après : le même PC avec GlowUp](docs/before-after.png)

<div align="center">

**Le même changement, en vidéo**

[![Avant et après : un PC portable Windows 11 ordinaire se transforme avec GlowUp, puis redevient comme avant](docs/glowup.webp)](docs/glowup.mp4?raw=true)

*Filmé sur un vrai PC portable Windows 11, avec la première version. Clique dessus pour télécharger la [vidéo en pleine qualité](docs/glowup.mp4?raw=true) (3 Mo).*

</div>

## Installer

1. Télécharge [**GlowUp.zip**](https://github.com/DigitalEliteSites/glowup/releases/latest/download/GlowUp.zip).
2. Décompresse-le dans un dossier que tu garderas, par exemple `Documents\GlowUp`.
3. Double-clique sur **`install.cmd`**.

GlowUp démarre tout de suite, puis s'ouvrira tout seul avec Windows. Avant de changer quoi que ce soit, il sauvegarde ton fond d'écran, ton curseur et ton écran verrouillé.

> **Windows affiche un avertissement bleu ?** C'est normal pour un petit programme gratuit sans certificat payant. Clique sur *Informations complémentaires*, puis *Exécuter quand même*. Rien n'est caché : `install.cmd` fabrique le programme sur ton propre PC, en quelques secondes, à partir du code que tu peux lire ici.

**Tu as déjà GlowUp ?** Décompresse la nouvelle version dans le même dossier, remplace les fichiers, puis double-clique sur `install.cmd`. Tes réglages restent.

**Il faut :** Windows 11, 64 bits.

## Ce qui change

![Le bureau avec GlowUp : barre de menus, Dynamic Island, widgets, centre de contrôle et Dock](docs/fr/desktop.webp)

| | |
|---|---|
| **Barre de menus** | En haut : le nom de l'appli que tu utilises, avec des menus qui agissent vraiment sur elle. |
| **Dock** | Tes applis préférées en bas. Les icônes grossissent sous la souris, et les fenêtres réduites t'y attendent en miniature. |
| **Boutons rouge, jaune, vert** | Sur tes fenêtres, Explorateur compris. Le rouge ferme, le jaune réduit, le vert passe en plein écran. |
| **Liquid Glass** | Les panneaux sont en verre : leurs bords plient ce qu'il y a derrière, en direct. Tu règles la teinte, du transparent au teinté. |

### La Dynamic Island, ou l'encoche

La musique, un minuteur, une photo qui arrive, un appel, la charge : elle grandit quand quelque chose se passe, puis se range. Tire-la sur le côté pour changer de morceau. Clic droit dessus pour passer de l'île à l'encoche.

![La Dynamic Island avec la musique, le minuteur, le volume et les notifications, et l'encoche](docs/fr/island.webp)

### Tes écouteurs s'annoncent

Quand ils se connectent, une petite carte de verre arrive avec leur image et leur batterie. Pour les relier ou les couper, un clic suffit, et tu peux leur donner le nom que tu veux.

Dans **Réglages Système…** → **Bluetooth**, choisis l'image qui ressemble aux tiens : écouteurs avec ou sans embouts, casque noir ou blanc.

![La carte des écouteurs avec la batterie de chaque côté et du boîtier, celles d'un casque noir et d'un casque blanc, et la liste Bluetooth](docs/fr/earbuds.webp)

La batterie de chaque oreillette s'affiche quand les écouteurs la donnent (les AirPods le font). Pour les autres, une seule batterie, ou aucune.

### Ton iPhone et ton PC se parlent

Une photo prise avec l'iPhone arrive sur le PC. Un texte copié d'un côté se colle de l'autre. Aucune appli à installer sur le téléphone.

![Relier un iPhone en trois étapes : viser le code, comparer le nombre, recevoir](docs/fr/iphone.webp)

Menu GlowUp → **Réglages Système…** → **Général** → **Partage avec l'iPhone**. Chaque PC fabrique son propre code au hasard, et chaque téléphone reçoit sa propre clé : personne d'autre ne voit tes photos.

### Des réglages refaits de zéro

Wi-Fi, Bluetooth, batterie, écran, son, souris, stockage, mises à jour… Tout est rangé au même endroit, avec une recherche, sans passer par les Paramètres de Windows. Une seule exception : l'autorisation de lire les notifications, que Windows ne donne que chez lui.

![Les réglages de GlowUp, en clair et en sombre](docs/fr/settings.webp)

### Le centre de contrôle, l'agenda et le moniteur d'activité

Compose ton centre de contrôle : ajoute, déplace et agrandis les commandes. Clique sur l'heure pour voir le calendrier et tes notifications. Une appli est bloquée ? Le moniteur d'activité te montre laquelle, et te laisse la fermer.

![Trois panneaux en verre : le centre de contrôle, l'agenda avec les notifications, et le moniteur d'activité](docs/fr/panels.webp)

### Chercher et cliquer

<kbd>Alt</kbd> <kbd>Espace</kbd> ouvre Spotlight : applis, fichiers, actions et petits calculs. Le clic droit est transparent et bien rangé. *Autres options de Windows…* rouvre le menu d'origine.

![Spotlight, et les menus du clic droit sur un fichier et dans un dossier](docs/fr/menus.webp)

### Les widgets

Météo, calendrier, horloges, musique, photos, liste à cocher, notes, compte à rebours, batterie… Trois tailles, quatre styles. Clic droit sur le bureau → **Modifier les widgets…**

![Choisir ses widgets](docs/fr/widgets.webp)

### Les fonds d'écran

GlowUp en dessine lui-même, à la taille de ton écran. **Surprends-moi** en crée un que personne n'a jamais vu, et un petit code permet de le partager. [**Voir tous les fonds, et où trouver ceux du Mac**](docs/wallpapers.fr.md)

![Douze fonds dessinés par GlowUp : tubes, soie, anneaux de verre, montagnes](docs/fr/wallpapers.webp)

### L'ouverture

![Bonsoir à l'ouverture, et l'écran verrouillé avec un nom](docs/fr/hello.webp)

L'heure de l'écran verrouillé et la page du code restent celles de Windows.

### Toutes les fenêtres d'un coup

Pousse la souris dans le coin en bas à droite, ou <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>↑</kbd>.

![Toutes les fenêtres ouvertes d'un coup](docs/fr/windows.webp)

## Et l'IA ?

J'ai fabriqué la mienne : un agent personnel, branché dans mon GlowUp à moi. Je l'appelle Jarvis, parfois Sara. Je dis son nom, il me répond à voix haute, ouvre mes applis, écrit, cherche, et me demande avant d'envoyer quoi que ce soit.

![Mon agent personnel : une conversation, un minuteur lancé à la voix, et un message qui attend un oui avant de partir](docs/fr/ai.webp)

**Il n'est pas dans le téléchargement.** Il est fait pour moi et il marche avec mes clés, alors il reste chez moi. GlowUp est livré sans IA : rien ne t'écoute, et rien n'est envoyé.

**Mais tu peux faire la tienne**, et sa place est déjà prête :

1. Ouvre [`src/IA.cs`](src/IA.cs) et donne-lui un nom.
2. Remplis les deux fonctions : `Appeler`, quand on l'appelle, et `Demander`, quand on lui pose une question dans Spotlight. Branche ce que tu veux : une IA qui tourne sur ton PC, un service avec ta clé, ou un simple programme.
3. Mets `Prete` à `true`, puis double-clique sur `install.cmd`.

Son icône arrive dans la barre de menus, et deux petits coups sur <kbd>Ctrl</kbd> l'appellent. Garde ta clé dans un fichier à part, jamais dans le code que tu partages.

Tu n'as jamais programmé ? Donne `src/IA.cs` à une IA qui sait coder, et explique-lui ce que tu veux.

## Et ce qui n'est pas sur les images

| | |
|---|---|
| **Gestes du pavé tactile** | Trois doigts vers le haut : toutes les fenêtres. Vers le bas : celles de l'appli. Sur le côté : le bureau voisin. Quatre doigts pincés : toutes les applis ; écartés : le bureau. À allumer dans **Réglages Système…** → **Trackpad**, puis rouvre ta session. |
| **Captures d'écran** | <kbd>Impr écran</kbd> : une zone, une fenêtre avec ses coins ronds, ou tout l'écran. La vignette se pose en bas à droite. |
| **Changer d'appli** | <kbd>Alt</kbd> <kbd>Tab</kbd> montre une rangée d'applis, une icône pour chacune. |
| **Coup d'œil** | <kbd>Espace</kbd> sur un fichier : regarde ce qu'il contient sans l'ouvrir. |
| **Emojis** | Une palette avec une recherche. Tu cliques, l'emoji arrive là où tu écrivais. |
| **Paroles des chansons** | Une ligne à la fois, au rythme de la musique, quand tu ouvres le lecteur en haut de l'écran. Éteintes au départ. |
| **Presse-papiers** | Tes 25 dernières copies, à retrouver dans Spotlight. À allumer dans **Réglages Système…** → **Spotlight**. |
| **Icônes** | Claires, sombres, transparentes ou teintées. Elles suivent le mode sombre. |
| **Points vert et orange** | Une appli se sert de ta caméra (vert) ou de ton micro (orange) : tu le vois tout de suite. |
| **Applis discrètes** | Pour une messagerie privée : la notification s'affiche, jamais le nom ni le message. |
| **Coins actifs** | Pousse la souris dans un coin de l'écran : toutes les applis, toutes les fenêtres… C'est toi qui choisis. |

Presque tout s'allume et s'éteint dans la barre de menus : menu GlowUp → **Réglages Système…**

## Revenir en arrière

Double-clique sur **`uninstall.cmd`**. Ton fond d'écran, ton curseur, ton écran verrouillé et ta barre des tâches redeviennent comme avant. Tu peux ensuite effacer le dossier.

Tu veux juste une pause ? Menu GlowUp → **Quitter GlowUp** te rend Windows comme avant. <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>G</kbd> le ramène.

## Questions

<details>
<summary><b>Où est passée ma barre des tâches ?</b></summary>

GlowUp la range pour laisser la place au Dock, avec le réglage de Windows « masquer automatiquement la barre des tâches ». Appuie sur <kbd>Windows</kbd> <kbd>T</kbd> pour la voir. Elle revient quand GlowUp se ferme.
</details>

<details>
<summary><b>Est-ce qu'il récupère des informations sur moi ?</b></summary>

Non. Pas de compte, pas de publicité, pas de statistiques.

- **Internet :** GlowUp contacte [Open-Meteo](https://open-meteo.com) pour la météo de la ville que tu choisis, ou pour trouver une ville que tu tapes. Si tu allumes les paroles des chansons, le titre et l'artiste partent à [lrclib.net](https://lrclib.net). C'est tout. Si tu lances une recherche sur le web, ton navigateur ouvre Google.
- **Notifications :** elles sont lues sur ton PC pour être affichées, et ne partent nulle part.
- **Ton nom :** rien n'est pris dans Windows. Il ne s'affiche que si tu l'écris toi-même.
- **Ton dossier :** `app` contient tes réglages et les clés de tes téléphones. Ne le partage pas ; pour montrer GlowUp à un ami, donne-lui le lien de cette page.
</details>

<details>
<summary><b>Quelqu'un peut-il prendre mes photos avec le code de l'iPhone ?</b></summary>

- Le code est tiré au hasard sur chaque PC. Il sert une fois et expire au bout de 15 minutes.
- Le téléphone et le PC affichent le même nombre, et c'est toi qui dis oui sur le PC.
- Chaque téléphone reçoit sa propre clé, qui ne marche que sur lui. Tu peux l'oublier d'un clic.
- Tout passe par ton Wi-Fi, rien par Internet. Sur un Wi-Fi inconnu, la porte reste fermée.

**À savoir :** sur ton Wi-Fi, l'échange n'est pas chiffré. Sers-t'en chez toi, pas sur le Wi-Fi d'un café.
</details>

<details>
<summary><b>Est-ce que ça marchera sur mon PC ?</b></summary>

Pour l'instant, il a été testé sur un seul PC portable sous Windows 11, avec un écran à l'échelle 100 %. Avec une échelle plus grande, il devrait marcher mais paraître un peu flou, et les captures d'écran passent par l'outil de Windows. Il n'habille que l'écran principal. Le lien avec le téléphone a été essayé avec un iPhone, pas avec un Android. Si quelque chose s'affiche mal, [dis-le nous](https://github.com/DigitalEliteSites/glowup/issues) avec la taille de ton écran et une image.
</details>

<details>
<summary><b>Mon antivirus bloque GlowUp, que faire ?</b></summary>

C'est arrivé une fois, avec une version d'essai : Windows Defender l'avait jugée suspecte tout seul, sans rien reconnaître de précis. Le programme est fabriqué sur ton PC et n'a pas de certificat payant, donc un antivirus ne le connaît pas. Ne désactive pas le tien : [écris-nous](https://github.com/DigitalEliteSites/glowup/issues) avec le nom de l'alerte, on regardera.
</details>

<details>
<summary><b>Pourquoi les boutons de couleur sont-ils à droite ?</b></summary>

Parce que beaucoup d'applis Windows mettent leurs onglets ou leurs menus à gauche. Quelques applis dessinent elles-mêmes leur barre de titre ou leurs menus (le clic droit de Chrome, par exemple) : là, GlowUp ne peut rien changer.
</details>

<details>
<summary><b>Qu'est-ce que je peux régler ?</b></summary>

Presque tout est dans la barre de menus : menu GlowUp → **Réglages Système…** Quelques réglages de plus sont dans `app/reglages.txt`, une ligne `nom=valeur` chacun (ferme GlowUp avant de le modifier) :

| Ligne | Effet |
|---|---|
| `langue=fr` | La langue : `fr` ou `en`. Par défaut, celle de Windows. |
| `prenom=Alex` | Le nom affiché sous « bonjour » et sur l'écran verrouillé. |
| `galerie=D:\Fonds` | Le dossier de la galerie de fonds d'écran. Deux images nommées `Lac - jour` et `Lac - nuit` changent toutes seules. |

Pour ton propre logo dans la barre de menus ou ta propre icône d'Explorateur, place `marque.txt` (un tracé SVG sur une grille de 24×24) ou `explorateur.png` (128×128) dans `app/perso/`. Tes propres photos d'écouteurs ou de casque marchent aussi, en PNG à fond transparent : `ecouteurs-embouts.png`, `ecouteurs-sans.png`, `casque-noir.png`, `casque-blanc.png`.
</details>

## Participer

Les idées, les signalements et le code sont les bienvenus. Tu peux l'utiliser, le modifier et le partager. Tu as branché ta propre IA ? [Montre-la nous](https://github.com/DigitalEliteSites/glowup/issues).

Le code est en C# 5 / WPF dans [`src/`](src), un fichier par partie du bureau, avec des noms et des commentaires en français ; `build.cmd` le compile avec le compilateur déjà présent dans Windows. Pour ajouter une langue, pars de [`src/Langue.cs`](src/Langue.cs).

Si GlowUp rend ton PC plus agréable à ouvrir, une ⭐ aide les autres à le trouver.

## Licence

[MIT](LICENSE). La police [Inter](https://rsms.me/inter/) est fournie sous [SIL Open Font License](app/polices/LICENCE-Inter.txt).

GlowUp est un projet indépendant, ni affilié à Apple ou Microsoft, ni approuvé par eux. Il ne contient aucune illustration d'Apple : les images des écouteurs et des casques, par exemple, ont été créées pour GlowUp. Mac, iPhone, AirPods et Dynamic Island sont des marques d'Apple Inc. ; Windows est une marque de Microsoft Corporation.
