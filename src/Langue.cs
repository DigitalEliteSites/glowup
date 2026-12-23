// GlowUp, langue de l'interface : le francais est ecrit dans le code, cette table donne l'anglais. C# 5.
// UI language: French lives in the code, this table holds the English text. To add a language, add a table.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace GlowUp
{
    static class Tr
    {
        // « langue=fr » ou « langue=en » dans reglages.txt force la langue ; sinon c'est celle de Windows.
        public static readonly bool Francais = (Reglages.Texte("langue", "") + CultureInfo.CurrentUICulture.TwoLetterISOLanguageName).StartsWith("fr");
        public static readonly CultureInfo C = CultureInfo.GetCultureInfo(Francais ? "fr-FR" : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" && !CultureInfo.CurrentUICulture.IsNeutralCulture ? CultureInfo.CurrentUICulture.Name : "en-US");

        // « Texte\tRaccourci » : seul le texte est traduit, les touches changent de nom.
        public static string _(string t)
        {
            if (Francais) return t; int i = t.IndexOf('\t'); string a = i < 0 ? t : t.Substring(0, i), r;
            if (a.Length > 0 && !Mots.TryGetValue(a, out r)) { System.Diagnostics.Debug.WriteLine("sans traduction : " + a); return t; } r = a.Length > 0 ? Mots[a] : "";
            return i < 0 ? r : r + t.Substring(i).Replace("Échap", "Esc").Replace("Début", "Home").Replace("Espace", "Space");
        }
        public static string Pour(int n) { return n + (Francais ? " %" : "%"); }
        static bool Douze { get { return !Francais && CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("t"); } }
        public static string Horloge(DateTime m) { return Francais ? C.TextInfo.ToTitleCase(m.ToString("ddd", C).TrimEnd('.')) + " " + m.Day + " " + m.ToString("MMM", C).TrimEnd('.') + "  " + m.ToString("HH:mm") : m.ToString("ddd MMM d", C) + "  " + m.ToString(Douze ? "h:mm tt" : "HH:mm", CultureInfo.InvariantCulture); }
        public static string Heure(int h) { return Francais ? h.ToString("00") + " h" : Douze ? (h + 11) % 12 + 1 + (h < 12 ? " AM" : " PM") : h.ToString("00") + ":00"; }
        public static string Lettre(int j) { return C.DateTimeFormat.GetDayName((DayOfWeek)((j + 1) % 7)).Substring(0, 1).ToUpper(C); } // 0 = lundi
        static Dictionary<string, string> Table() { var d = new Dictionary<string, string>(); for (int i = 0; i < Anglais.Length; i += 2) d[Anglais[i]] = Anglais[i + 1]; return d; }

        static readonly string[] Anglais = Francais ? null : new[] {
            // barre de menus
            "Bureau", "Desktop", "Explorateur", "File Explorer", "Application", "App", "Fichier", "File", "Édition", "Edit", "Présentation", "View", "Aller", "Go", "Fenêtre", "Window", "Aide", "Help",
            "À propos de ce PC", "About This PC", "Réglages Système…", "System Settings…", "Store…", "Store…", "Forcer à quitter…", "Force Quit…", "Suspendre l’activité", "Sleep", "Redémarrer…", "Restart…", "Redémarrer l’ordinateur maintenant ?", "Restart the computer now?",
            "Éteindre…", "Shut Down…", "Éteindre l’ordinateur maintenant ?", "Shut down the computer now?", "\nPense à enregistrer ton travail.", "\nMake sure your work is saved.", "Verrouiller l’écran", "Lock Screen", "Fonds d’écran…", "Wallpaper…", "Réglages de GlowUp", "GlowUp Settings", "Quitter GlowUp", "Quit GlowUp",
            "Encoche", "Notch", "Pastilles rouge, jaune, verte", "Red, Yellow, Green Buttons", "Clic droit du bureau", "Desktop Right-Click Menu", "Coins actifs", "Hot Corners", "Fond animé", "Animated Wallpaper", "Widgets sur le bureau", "Desktop Widgets", "Dock toujours visible", "Always Show the Dock", "Écran verrouillé assorti", "Matching Lock Screen", "Revoir l’accueil", "Replay the Welcome",
            "Caméra", "Camera", "Micro", "Microphone", "Caméra : ", "Camera: ", "Micro : ", "Microphone: ", "Réglages de confidentialité…", "Privacy Settings…", "Affichage…", "Display…", "Masquer ", "Hide ", "Masquer les autres", "Hide Others", "Quitter ", "Quit ",
            "Nouvelle fenêtre", "New Window", "Nouvel onglet", "New Tab", "Ouvrir…", "Open…", "Fermer l’onglet", "Close Tab", "Enregistrer", "Save", "Enregistrer sous…", "Save As…", "Imprimer…", "Print…",
            "Annuler", "Undo", "Rétablir", "Redo", "Couper", "Cut", "Copier", "Copy", "Coller", "Paste", "Tout sélectionner", "Select All", "Rechercher…", "Find…", "Dictée…", "Dictation…", "Emoji et symboles", "Emoji & Symbols",
            "Taille réelle", "Actual Size", "Zoom avant", "Zoom In", "Zoom arrière", "Zoom Out", "Quitter le plein écran", "Exit Full Screen", "Plein écran", "Enter Full Screen", "Launchpad", "Launchpad", "Afficher le bureau", "Show Desktop",
            "Départ", "Home", "Documents", "Documents", "Téléchargements", "Downloads", "Images", "Pictures", "Ordinateur", "Computer", "Réseau", "Network", "Applications", "Applications", "Corbeille", "Trash",
            "Réduire", "Minimize", "Zoom", "Zoom", "Déplacer et redimensionner", "Move & Resize", "Gauche", "Left", "Droite", "Right", "Haut", "Top", "Bas", "Bottom", "Remplir", "Fill", "Centrer", "Center", "Deux fenêtres", "Two Windows", "Quatre fenêtres", "Four Windows", "Toutes les fenêtres", "All Windows",
            "Moitié gauche", "Left Half", "Moitié droite", "Right Half", "Moitié haute", "Top Half", "Moitié basse", "Bottom Half",
            "Rechercher partout", "Search Everything", "Centre de contrôle", "Control Center", "À savoir", "Good to Know", "Souris sur l’encoche : musique, minuteur, étagère", "Point at the notch: music, timer, shelf", "Souris sur la pastille verte : disposer les fenêtres", "Point at the green button: arrange windows",
            "Espace sur un fichier : Coup d’œil", "Space on a file: quick look", "Coin bas gauche : Launchpad", "Bottom-left corner: Launchpad", "Coin bas droit : toutes les fenêtres", "Bottom-right corner: all windows", "Bas de l’écran : le Dock", "Bottom of the screen: the Dock",
            "Clic droit sur une icône du Dock : options", "Right-click a Dock icon: options", "Maj + clic droit sur le bureau : menu de Windows", "Shift + right-click the desktop: Windows menu", "Touche Windows : barre des tâches d’origine", "Windows key: original taskbar",
            "Batterie", "Battery", "Batterie : ", "Battery: ", "Source : ", "Power source: ", "adaptateur secteur", "power adapter", "batterie", "battery", "Reste environ ", "About ", "Réglages Batterie…", "Battery Settings…", "Impossible d’ouvrir : ", "Could not open: ",
            // widgets
            "Retirer ce widget", "Remove This Widget", "Calendrier", "Calendar", "Horloges du monde", "World Clocks", "Météo", "Weather",
            "Widgets", "Widgets", "Clique pour l’ajouter, ou fais-le glisser sur le bureau", "Click to add, or drag it onto the desktop", "Remettre le widget retiré", "Undo Remove", "En couleurs", "Color", "Sombre", "Dark", "Transparent", "Clear", "Teinté", "Tinted", "Couleur", "Color", "Comme les autres", "Same as Others", "Petit", "Small", "Moyen", "Medium", "Grand", "Large",
            "Bleu", "Blue", "Violet", "Purple", "Rose", "Pink", "Rouge", "Red", "Orange", "Orange", "Jaune", "Yellow", "Vert", "Green", "Graphite", "Graphite", "Date du jour", "Date", "Musique", "Music", "Liste à cocher", "Checklist", "Note", "Note", "Compte à rebours", "Countdown", "Mon PC", "My PC", "Raccourcis", "Shortcuts", "Pile intelligente", "Smart Stack",
            "Semaine ", "Week ", "Remplacer ", "Replace ", "Ville pour l’horloge", "City for the clock", "Titre du morceau", "Song Title", "Artiste", "Artist", "Clic droit pour choisir", "Right-click to choose", "Photo suivante", "Next Photo", "Choisir une photo…", "Choose a Photo…", "Choisir un dossier de photos…", "Choose a Photo Folder…", "Dossier dont les photos défilent", "Folder whose photos are shown in turn",
            "Appeler maman", "Call Mom", "Faire les courses", "Buy groceries", "Payer internet", "Pay the internet bill", "Réviser une heure", "Study for an hour", "À faire", "To Do", "Titre", "Title", "Une ligne par chose à faire", "One line per item", "Modifier la liste…", "Edit List…", "Effacer les lignes cochées", "Clear Checked Items", "Clique pour écrire ta liste", "Click to write your list",
            "Écrire…", "Write…", "Copier le texte", "Copy Text", "Idées\nUne note toujours sous les yeux, sur le bureau.", "Ideas\nA note that stays in sight, right on the desktop.", "Note\nClique ici pour écrire.", "Note\nClick here to write.", "Nouvel An", "New Year", "Qu’est-ce que tu attends ?", "What are you waiting for?", "Date, par exemple ", "Date, for example ", "Je ne comprends pas cette date.", "This date is not readable.", "Changer le titre et la date…", "Change Title and Date…", "C’est aujourd’hui !", "It’s today!", "jours passés", "days ago", "jour", "day", "jours", "days",
            "Processeur", "CPU", "Disque", "Disk", "utilisé", "used", " sur ", " of ", " Go libres", " GB free", "Choisir les boutons", "Choose Buttons", "Capture", "Capture", "OK", "OK",
            "Aujourd’hui", "Today", "Demain", "Tomorrow", "Hier", "Yesterday", "Changer de ville…", "Change City…", "Ville pour la météo", "City for the weather", "Pas de connexion.", "No connection.", "Ville introuvable : ", "City not found: ",
            "Ensoleillé", "Sunny", "Ciel dégagé", "Clear", "Peu nuageux", "Mostly Clear", "Éclaircies", "Partly Cloudy", "Couvert", "Cloudy", "Brouillard", "Fog", "Bruine", "Drizzle", "Pluie", "Rain", "Neige", "Snow", "Averses", "Showers", "Averses de neige", "Snow Showers", "Orage", "Thunderstorm",
            "Chargement…", "Loading…", "Max ", "H:", "  Min ", "  L:", "Chargée", "Charged", "En charge", "Charging", "Reste ", "Left: ", "Sur batterie", "On Battery",
            // centre de controle
            "Aucune lecture", "Not Playing", "Apparence", "Appearance", "Calculatrice", "Calculator", "Minuteur", "Timer", "Capture d’écran", "Screenshot", "Éclairage nocturne", "Night Light", "Verrouiller", "Lock", "Réglages", "Settings",
            "Partage", "Sharing", "À proximité", "Nearby", "Recopie de l’écran", "Screen Mirroring", "Concentration", "Focus", "Écran", "Display", "Son", "Sound", "Sortie audio", "Sound Output", "Toutes les commandes sont affichées", "All controls are shown", "Ajouter une commande", "Add a Control", "Terminé", "Done", "Modifier les commandes", "Edit Controls",
            "Non connecté", "Not Connected", "Désactivé", "Off", "Absent", "Not Found", "Activé", "On", "Activer ou désactiver", "Turn on or off", "Activation…", "Turning on…", "Désactivation…", "Turning off…", "Refusé par Windows", "Refused by Windows",
            // coup d'oeil
            "Fermer", "Close", "Faire pivoter", "Rotate", "Montrer dans l’Explorateur", "Show in File Explorer", "Ouvrir", "Open", "Ouvrir avec ", "Open with ", " autres pages : ouvre le document pour les lire", " more pages: open the document to read them", " éléments", " items", " élément", " item", "Dossier", "Folder", "Document", "Document", "Modifié le ", "Modified ", "d MMMM yyyy 'à' HH:mm", "MMMM d, yyyy 'at' HH:mm",
            "octets", "bytes", "Ko", "KB", "Mo", "MB", "Go", "GB", "To", "TB",
            // dock
            "Toujours afficher le Dock", "Always Show the Dock", "Agrandissement", "Magnification", "Barre des tâches Windows", "Windows Taskbar", "Remettre le Dock d’origine", "Reset the Dock", "Fermer la fenêtre", "Close Window", "Vider la corbeille…", "Empty Trash…", "Ouvrir dans l’Explorateur", "Open in File Explorer", "Garder dans le Dock", "Keep in Dock", "Afficher dans l’Explorateur", "Show in File Explorer", "Masquer", "Hide", "Quitter", "Quit", "Dossier vide", "Empty Folder", "Tout afficher", "Show All",
            // encoche
            "Rien en lecture", "Nothing Playing", "Lance un morceau ou une vidéo : les commandes s’affichent ici.", "Play a song or a video: its controls show up here.", "Arrêter", "Stop", " min", " min", "Dépose des fichiers ici", "Drop Files Here", "Ils t’attendent, puis tu les fais glisser où tu veux.", "They wait for you, then drag them wherever you want.", "Vider", "Clear", "Retirer de l’étagère", "Remove from Shelf",
            // toutes les fenetres, a propos
            "Aucune fenêtre ouverte", "No Open Windows", "Puce", "Chip", "Graphismes", "Graphics", "Mémoire", "Memory", " Go", " GB", "Disque C:", "Disk C:", " Go libres sur ", " GB free of ", "Système", "System", "Plus d’infos…", "More Info…", "Ordinateur portable", "Laptop",
            // recherche
            "Rechercher", "Search", "Rechercher une appli, un fichier, un calcul…", "Search apps, files, or do the math…", "Fichiers", "Files", "Presse-papiers", "Clipboard", "Impossible d’ouvrir « ", "Could not open “", "Action", "Action", "Entrée pour copier", "Enter to copy", "Rechercher « ", "Search the web for “", " » sur le Web", "”", "Navigateur", "Browser",
            // fenetres et bureau
            "Remplir et organiser", "Fill & Arrange", "Réduire dans le Dock", "Minimize to Dock", "Nouveau dossier", "New Folder", "Coller l’élément", "Paste Item", "Modifier le fond d’écran…", "Change Wallpaper…", "Modifier les widgets…", "Edit Widgets…", "Afficher les icônes", "Show Desktop Icons", "Ouvrir le Terminal ici", "Open Terminal Here", "Réglages d’affichage…", "Display Settings…", "Autres options de Windows…", "More Windows Options…",
            // galerie
            "Fond d’écran", "Wallpaper", "Ouvrir le dossier", "Open Folder", "Ajouter une photo…", "Add Photo…", "Images|*.jpg;*.jpeg;*.png;*.bmp", "Pictures|*.jpg;*.jpeg;*.png;*.bmp", "Choisir une photo", "Choose a photo", "Vagues animées", "Animated Waves", "Automatique", "Automatic", "Aube", "Dawn", "Jour", "Day", "Soir", "Evening", "Nuit", "Night", "Photos", "Photos", "Fonds d'écran GlowUp", "GlowUp Wallpapers",
            "Ajoute tes photos : deux images nommées « Lac - jour » et « Lac - nuit » changent toutes seules avec l’heure.", "Add your photos: two pictures named “Lake - day” and “Lake - night” switch by themselves with the time of day."
        };
        static readonly Dictionary<string, string> Mots = Francais ? null : Table(); // apres « Anglais » : l'ordre d'ecriture est l'ordre d'initialisation
    }
}
