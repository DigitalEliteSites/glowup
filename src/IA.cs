// GlowUp, la place d'une IA. Il n'y en a pas dans cette version : celle du createur est personnelle, avec ses propres cles.
// Ici, tu peux brancher la tienne : une IA locale, un service avec ta cle, ou un simple programme. C# 5.
// Plug your own AI in here. GlowUp ships without one: write Appeler (it is called) and Demander (a question typed in Spotlight), then set Prete to true.
// Never write your key in this file if you share it: read it from a file kept out of the repository. / Ne mets jamais ta cle dans ce fichier.
using System;

namespace GlowUp
{
    static class IA
    {
        // Vrai : son icone arrive dans la barre des menus, deux petits coups sur Ctrl l'appellent, et Spotlight propose de lui demander.
        // True: its icon joins the menu bar, a double tap on Ctrl calls it, and Spotlight offers to ask it.
        public static readonly bool Prete = false;

        // Le nom que tu lui donnes. / The name you give it.
        public static readonly string Nom = "IA";

        // On l'appelle : un clic sur son icone, ou Ctrl deux fois. Par exemple : ouvrir une fenetre, ecouter le micro, lancer un programme.
        // It is called: a click on its icon, or Ctrl twice. For example: open a window, listen, start a program.
        public static void Appeler() { }

        // Une question ecrite dans Spotlight. Le travail long se fait a part (Task.Run), sinon l'ecran se fige. Pour repondre : Alerte.Dire(titre, texte).
        // A question typed in Spotlight. Do slow work in a Task, or the screen freezes. To answer: Alerte.Dire(title, text).
        public static void Demander(string question) { }
    }
}
