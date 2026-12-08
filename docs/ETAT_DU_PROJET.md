# Pistache : état du projet et reprise

Ce document résume tout ce qui existe, comment c'est construit, et comment reprendre le travail depuis un autre ordinateur (avec ou sans Claude Code). Il complète le [README](../README.md) (présentation pour les utilisateurs) et le [TODO](../TODO.md) (ce qui reste à faire et à rediscuter).

Version actuelle : **0.22.1** (décembre 2026).

---

## 1. Reprendre sur un nouvel ordinateur

1. Installer [Git](https://git-scm.com), [Node.js](https://nodejs.org) (pour générer les sprites) et, pour publier, [GitHub CLI](https://cli.github.com) (`gh auth login`, compte `Rolandos-Boby`).
2. Cloner :

   ```powershell
   git clone https://github.com/Rolandos-Boby/pistache.git
   ```

3. Construire (le compilateur C# est fourni avec Windows, rien d'autre à installer) :

   ```powershell
   powershell -ExecutionPolicy Bypass -File build.ps1
   ```

   → `dist\Pistache.exe` (l'appli, un seul fichier) et `dist\PistacheSetup.exe` (l'installateur, qui contient l'appli).
4. Pour tester la version compilée : quitter la Pistache installée (une seule instance à la fois), lancer `dist\Pistache.exe`, puis relancer celle installée (`%LOCALAPPDATA%\Programs\Pistache\Pistache.exe`).
5. Pour reprendre avec Claude Code : ouvrir le dossier du dépôt et lui demander de lire `docs/ETAT_DU_PROJET.md` et `TODO.md`.

---

## 2. Ce que fait Pistache aujourd'hui

### Sur le bureau
- Grenouille en pixel art (« Pistache XL », palette « vert prairie ») posée sur la barre des tâches au-dessus de l'heure ; tailles ×1 à ×5.
- Physique : on la prend, on la lance (rotation, rebonds, roulade pour se relever, déformation à l'impact), elle boude si on la jette trop fort. Elle traverse tous les écrans.
- Elle s'assoit sur le haut des fenêtres et les suit ; fenêtre secouée → mal de mer, puis elle tombe (tout de suite si la fenêtre est agrandie / plein écran).
- Lâchée sous la barre des tâches : elle glisse hors de l'écran et revient par le haut, grognonne.
- Tenue en l'air 2-3 s : elle s'accroche avec la langue (au haut d'une fenêtre ou de l'écran), se balance, remonte ou redescend grognonne.
- Yeux qui suivent la souris, clignements, dodo après un délai réglable (30 s par défaut).
- Câlins (souris sur le ventre) : cœurs après un petit moment, fou rire, salto.
- Trop embêtée : rouge, puis sa langue attrape le curseur (Échap pour le libérer).
- Mouches qui passent ; elle les gobe.
- On lui « donne à manger » un fichier en le glissant sur elle : énorme bouche, elle l'avale et le fichier est joint dans Claude (presse-papiers + Ctrl+V, jamais envoyé).
- Danse quand le PC joue du son, bulle batterie faible, se cache en plein écran (jeux, vidéos).
- Aucune notification Windows (Tray.Notify ne fait plus rien) ; plus de décorations au sol (seul le lit utilise encore DecoForm).
- Chapeaux (11 + « selon la saison » : Noël, sorcière, fête, paille), simplement posés sur ses yeux.

### Avec Claude Code (hooks)
- Claude travaille → elle réfléchit (bulle avec l'icône de l'outil en cours : terminal, fichier, recherche, édition, web, tâche), sueur, puis rougit si ça dure.
- Claude a fini → saut de joie (danse + confettis après une longue tâche).
- Claude attend une permission → elle toque à la vitre (« toc toc »).
- Commande échouée → panique ; tests ratés → pleure (grosses larmes) ; tests réussis → applaudit.
- Tu tapes ou dictes dans Claude → elle t'écoute (lettres / notes de musique).
- Menu de ses outils (clic gauche) → « Claude » ouvre la fenêtre de la session Claude qui attend (ou la dernière utilisée) : le hook retient la fenêtre qui héberge chaque session.
- Elle réfléchit sans outil connu → grosse bulle avec des petits points qui sautillent.

### Outils de travail (clic gauche, raccourcis globaux)
- Menu en arc : Claude, Capture, Texte, Pipette, Couleurs, Raccourcis (Réglages › Outils pour changer les raccourcis, le format de couleur et le dossier des captures).
- Capture (Alt+Maj+S) : écran figé assombri, cadre en pointillés avec ses yeux qui dépassent, elle tient un appareil photo, flash ; image copiée + enregistrée, bulle d'aperçu à côté d'elle (clic = dossier).
- Pipette (Alt+Maj+C) : loupe zoomée et langue dessinées dans la même fenêtre (le bout reste collé à la loupe), elle est rouge ; clic = couleur copiée (hex / rgb / hsl), elle prend la couleur 4 s.
- Mes couleurs (2 fois Alt+Maj+C, ou menu « Couleurs » ; raccourci séparé optionnel) : les 6 dernières en gros carrés au-dessus de sa tête, clic = recopier.
- Après une capture ou un texte : bulle de BD au-dessus d'elle (queue d'un seul trait) ; glissée, elle rétrécit vers sa bouche, et n'est mangée (jointe dans la dernière conversation Claude) que toute petite dans la bouche.
- Menu sous la souris (Alt+Maj+Espace) : tous les outils en cercle autour du curseur (au-dessus d'elle : 6 + « Plus d'outils »).
- Transe (Trance.cs, planches 11 à 13) : à l'ouverture d'un cercle sous la souris (`RadialMenu` avec `ring`), `FrogForm.TranceGo` (« ! » puis un nuage dans sa propre fenêtre, qui devient transparente) et le cercle la dessine au milieu (`DrawTrance` : calques en pixels de sprite alignés sur elle, rayons `TranceArt.Background` qui tournent, étoiles, ombre, image `trance_0..15` + chapeau, langue vers la souris ou collée à l'outil survolé, flash d'arrivée) ; `OnFormClosed` → `PuffForm.Pop` (nuage au centre, petite fenêtre à part) et `TranceBack` (nuage qui se dissipe sur elle, à sa place). Pas de texte dans les nuages. Réglage `trance` (Réglages › Outils).
- Molette sur elle : taille 1 à 5 ; forcée au-delà de 5 (3 crans en 0,7 s) : GiantForm (grenouille énorme dessinée en code, bave animée, roule à gauche), puis retour en taille 2 en roulant (rollTarget -720) et rire.
- Bulles (ToolBubble, TalkBubble, RemindBubble) en pixel art via PixDraw (police de PixelBase, coins en escalier, queue intégrée), bord à sa couleur.
- Rappels / Mes tâches (Organizer.cs) : Alt+Maj+A ou menu ; AgendaForm (pixel) ; Agenda.Due() vérifié chaque seconde ; toolMode "remind" (panneau « ! », sauts) ; rappels vus dans rappels-vus.txt.
- Agenda sur GitHub (GitSync) : %LOCALAPPDATA%Pistacheagenda est un clone du dépôt privé pistache-agenda (taches.md, agenda.md, README.md) ; création par gh, sinon git credential fill (Git Credential Manager) + API GitHub ; question au démarrage (AgendaSetupForm, réglage agendaMode) ; tuto dans Réglages › Outils.
- Presse-papiers (Alt+Maj+V) : ClipStore (AddClipboardFormatListener), ClipForm sans focus, collage par Ctrl+V simulé une fois Alt/Maj relâchés.
- Dossiers (Alt+Maj+D) : Folders lit les raccourcis de Windows « Récents » (dossiers ouverts + dossiers des fichiers récents), compte dans dossiers.txt.
- Fichiers récents (Alt+Maj+F), caractères (Alt+Maj+E), textes tout prêts (Alt+Maj+X), minuteur (Alt+Maj+M) : niveaux du cercle (Radial.cs, `ToggleRing(..., "files" / "chars" / "snippets" / "timer")`) ; code dans Quick.cs (`RecentFiles`, `Typer.Paste` qui colle puis remet l'ancien presse-papiers, `Snippets` dans textes.txt, `TimerForm` sablier dessiné en code).
- Cercle d'outils : `RadialMenu.ToolDefs` (15 outils) ; le réglage `ringTools` (ids séparés par des virgules, vide = tous) choisit lesquels et l'ordre ; fenêtre `ToolsRingForm`. Textes tout prêts : `SnippetsForm`.
- Pense-bête : `NoteForm` (post-it à côté d'elle, pense-bete.txt, restauré au démarrage ; se décale si le sablier est à gauche).
- Mes tâches : `AgendaForm` est une bulle de BD (échelle 2 au lieu de 3, fond transparent par TransparencyKey, queue vers sa bouche, suit la grenouille, se ferme quand elle perd le focus).
- Demander à Claude (Alt+Maj+Q, Ask.cs) : `Ask.Detect` devine la source (texte sélectionné par un Ctrl+C simulé puis presse-papiers remis, lien, fichier choisi dans l'Explorateur, sinon zone capturée via `StartShotFor`) ; cercle des demandes (`ToggleRing(..., "ask")`, demandes dans demandes.txt) ; `ClaudeCli` lance le claude.exe de Claude Code (`-p --output-format json`, `--resume` pour « Continuer ») ; réponse dans `AskBubble` ; fenêtre `AsksForm`. Il faut une connexion Claude Code (/login) une fois.
- Texte (Alt+Maj+T) : OCR de Windows (Windows.Media.Ocr via un petit script PowerShell écrit dans le dossier de données) ; elle tape à la machine à écrire ; texte copié.

### Bien-être
- Rappel « boire de l'eau » (toutes les 45 min de présence par défaut) : bulle avec un verre, elle insiste jusqu'à ce qu'on clique sur elle.
- Rappel « aller dormir » (23 h par défaut) : toc toc un peu fâchée avec un lit, puis chaque heure en plus de plus en plus rouge. Cycle court ; un clic la calme.
- Proposés à l'installation, réglables dans Réglages › Bien-être.

### Mode Tamagotchi (désactivable)
- Création au premier lancement : nom, peau (8 couleurs), motif (taches, rayures, points, poison) + couleur, yeux, ventre, personnalité (équilibrée, joueuse, câline, gourmande, dormeuse), âge de départ.
- Durée de vie réglable (1 jour, 1 semaine, 3 semaines, 1 mois, 1 an) : les 9 âges s'enchaînent sur cette durée (chaque âge a son dessin : queue de têtard, pattes, barbe, canne… ; on commence toujours en têtard). Exporter / importer sa grenouille (fichier .pistache) depuis Réglages › Tamagotchi. Modifiable ensuite (Réglages › Apparence). La recoloration se fait à la volée dans l'appli.
- 4 jauges : Bonheur, Ventre, Propreté, Énergie. Elles ne bougent que quand Pistache tourne ; l'énergie remonte pendant que le PC est éteint. Elle ne meurt jamais : négligée elle devient grise et grognonne ; très négligée elle tombe malade (thermomètre) → médicament.
- « Petites pièces » : gagnées quand Claude finit une tâche, en jouant, en marquant des paniers, avec la libellule dorée, en satisfaisant ses envies. Boutique (sauterelle, libellule, libellule dorée, médicament). Carnet de santé (jauges, souvenirs, badges).
- Nourriture : mouche (vole), sauterelle (sautille), libellule (fonce puis plane), libellule dorée (rare). Mouches automatiques de temps en temps ; envies ponctuelles (bulle).
- Douche : pommeau rond tenu par la souris, petites gouttes ; les taches de saleté partent ; brillances et cœurs à la fin.
- Balle : en main au départ (on la lâche ou on la lance), elle roule et rebondit. Pistache la repère de loin, saute vers elle (même très loin après 3-4 s), la gobe et la recrache loin. Balle tenue trop près : elle s'y accroche avec la langue → pendule au bout de la souris, vertige, elle lâche si on secoue trop. On range la balle depuis le menu (ou Échap).
- Trampoline (déplaçable) : rebonds sans fin si lâchée droite, sinon elle part sur le côté ; saltos et rebonds sur la tête.
- Grand panier de basket (déplaçable, collé au bord gauche ou droit de l'écran) : elle passe derrière le filet, rebondit sur l'arceau et la planche ; panier = confettis autour du panier + pièces.
- Petits cœurs quand elle est vraiment contente (nourrie par toi, après avoir joué, toute propre, panier).

### Interface
- Clic droit : menu en arc sans noms (Manger, Jouer, Soins, Dressing, Réglages ; sans Tamagotchi : Dormir, Dressing, Tâches, Réglages) + panneau des jauges. Un second clic droit referme. La boutique (Manger, Jouer, Soins) s'ouvre depuis les sous-menus.
- Dressing (Wardrobe.cs) : Couleurs, Yeux, Chapeaux, Tenues ; affaires possédées puis à acheter ; essai sur elle et « Acheter ».
- Icône dans la zone de notification (TrayMenu.cs) : menu pixel art Visible, Mes tâches, Réglages, Pause 1 h (`PauseHour`), Quitter.
- Réglages en pixel art (src/Settings.cs, classe PixelSettings sur la base PixelBase) en 6 onglets avec parties dépliables : Pistache, Prendre soin, Pour toi, Outils, Claude, Système (l'atelier d'animations est dans Système › Avancé).
- Lit : la nuit (heure du coucher → 8 h), après 30 s sans rien elle va chercher son lit (le pouf choisi dans la boutique) et dort dedans ; une action qui démarre (message, Claude au travail, clic) la fait sortir et repousser le lit. Aussi posable depuis Soins ; clic droit dessus = l’enlever.
- Plus de réaction à la musique de l’ordinateur.
- Mises à jour automatiques depuis les releases GitHub (une fois par jour ou bouton « Vérifier »).
- Installateur graphique (dossier au choix, droits admin seulement si nécessaire, icône bureau, menu Démarrer, lancement avec Windows, connexion Claude). Désinstallation propre depuis « Applications installées ».

---

## 3. Organisation du code

| Fichier | Rôle |
|---|---|
| `build.ps1` | Génère les sprites (Node), compile `Pistache.exe` puis `PistacheSetup.exe` avec `csc.exe` (.NET Framework 4). |
| `src/Pistache.cs` | `Program` (version, options en ligne de commande, désinstallation, outils de test), hooks Claude (`--hook`), appels Windows (`Native`), chargement des sprites (`Sprites`, recoloration `ApplyLook`), état de Claude (`ClaudeState`), micro / son (`Mic`, `Listener`), fenêtres superposées (langue, mouche). |
| `src/Frog.cs` | La grenouille : boucle principale (`Tick`), physique, comportements, choix de l'animation, rendu, langue, proies, douche. Classe `partial`. |
| `src/Toys.cs` | Suite de `FrogForm` : balle (et pendule), trampoline, panier de basket ; fenêtres `PropForm`, `BallForm`, `HoopFront`. |
| `src/Pet.cs` | Modèle Tamagotchi (jauges, pièces, objets, badges, croissance), sauvegardé dans `pet.ini`. |
| `src/TamaUi.cs` | Couleurs (`Looks`), pommeau de douche, carnet de santé, boutique, fenêtre d'apparence / création. |
| `src/Radial.cs` | Menus en arc (clic droit : soins / jeux ; clic gauche : outils) + panneau des jauges ; atelier d'animations (outil de dev). |
| `src/Trance.cs` | Transe au milieu du cercle sous la souris : téléportation (« ! », nuages, retour ; `PuffForm` pour le nuage au centre), dessin en pixels (`TranceArt` : rayons, étoiles, ombre, langue). |
| `src/Tools.cs` | Outils de travail : raccourcis globaux (`RegisterHotKey`), capture (`SelectForm`, `FlashForm`), pipette (`PickForm`, `PickTongue`, teinte de sa peau), OCR (`Ocr`), bulle et carrés de couleurs à côté d'elle (`ToolBubble`, `SwatchForm`). |
| `src/Ui.cs` | Thème, contrôles « mignons », icône de notification (`Tray`), choix du chapeau. |
| `src/TrayMenu.cs` | Menu pixel art de l'icône de notification et pause d'une heure (`PauseHour`). |
| `src/Ask.cs` | Demander à Claude : détection de la source, demandes, appel de Claude Code (`ClaudeCli`), bulle de réponse (`AskBubble`), fenêtre `AsksForm`. |
| `src/Settings.cs` | Fenêtre Réglages en pixel art (PixelSettings), 6 onglets, parties dépliables. |
| `src/Organizer.cs` | Rappels, Mes tâches (bulle `AgendaForm`, analyseur `NlDate`), agenda GitHub (`GitSync`), presse-papiers, dossiers récents. |
| `src/Quick.cs` | Outils rapides : fichiers récents, couleur / aperçu selon le contenu (`ContentLook`), caractères et textes tout prêts (`Typer`, `Snippets`), sablier-objet (`TimerForm`), pense-bête, fenêtres `ToolsRingForm` (glisser-déposer) et `SnippetsForm`. |
| `src/Services.cs` | Réglages (`settings.ini`), lancement avec Windows, raccourcis, connexion des hooks Claude, mises à jour. |
| `setup/Setup.cs` | Installateur graphique (contient `Pistache.exe` en ressource). |
| `assets/app.manifest` | Manifeste Windows des deux .exe (asInvoker + Windows 10/11 déclaré : pas d’Assistant Compatibilité des programmes). |
| `art/gen3.js` | Génère toutes les images (corps, yeux, bouches, 167 images × 5 niveaux de rougeur, dont les 16 images de la transe `trance_N`), l'icône et `assets/manifest.json`. |
| `art/extras.js` | Chapeaux et petites images (bulles, icônes, confettis…). |
| `art/props.js` | Jouets et icônes du menu (trampoline, panier, pommeau, manette, canard, jauges…). |
| `art/ages.js` | Les 9 âges : proportions et décorations (pattes, sourcils, barbes, mèche). `gen3.js` produit une planche par âge (`assets/stageN.png`). |
| `src/Deco.cs` | Tenues, décorations + mode déco, lit (pouf) et routine du coucher, bulles de savon, frisbee. |
| `src/Visitors.cs` | Visiteurs rares qui traversent le bas de l'écran (cadeau au clic). |
| `src/PixelUi.cs` | Base des fenêtres pixel art (police, cadres, boutons réduire / fermer, glisser). |
| `src/Book.cs` | Fiche de Pistache (santé, souvenirs, badges) en pixel art. |
| `src/Tub.cs` | Bassine d'eau. |
| `src/Shop.cs` | Boutique en pixel art (Manger, Jouer, Soins). |
| `src/Wardrobe.cs` | Dressing : Couleurs, Yeux, Chapeaux, Tenues ; ses affaires puis celles à acheter, essai sur elle, achat (`Wardrobe.Offer`). |
| `src/Convert.cs` | Outils Majuscules / minuscules (`TextTools`, Ctrl+C puis Ctrl+V) et Convertir (`UnitConv`, `Rates`, fenêtre `ConvertForm`). |
| `art/expressions.js` | Expressions ajoutées (toc toc, pleure, applaudit, yeux de chiot, mal de mer, fatiguée, douche, malade, toute propre). |
| `art/proposals*.js` → `proposals/` (planches 1, 2, 3) | Planches de propositions visuelles envoyées pour validation (croissance, peaux, motifs, jouets, derniers âges…). |
| `assets/` | Images générées (embarquées dans l'exe). Ne pas modifier à la main : relancer `build.ps1`. |

Données utilisateur : `%LOCALAPPDATA%\Pistache\` (`settings.ini`, `pet.ini`, `sessions\` pour les hooks, `debug.log` si `PISTACHE_DEBUG=1`).

### Points techniques à connaître
- C# 5 seulement (compilateur de Windows) : pas d'interpolation `$""`, pas de `?.`, pas de membres `=>`.
- Toutes les fenêtres sont « layered » (transparence par pixel, `Native.Present`). L'ordre devant/derrière (trampoline et arrière du panier derrière elle, avant du panier devant) est réaffirmé toutes les 300 ms.
- Les scripts PowerShell 5.1 lisent les fichiers sans BOM comme de l'ANSI : écrire les textes accentués avec Node, ou vérifier les accents après coup.
- Une seule instance (mutex `Local\PistacheFrogDesktopPet`).

---

## 4. Outils de test

- `Pistache.exe --render-ui <dossier>` : enregistre des images de toutes les fenêtres (réglages par onglet, boutique, carnet, apparence, chapeaux…).
- `Pistache.exe --diag <fichier>` : ce que Pistache voit (micro, fenêtre au premier plan, projets Claude).
- Variable `PISTACHE_DEVCMD` : joue des actions à des instants donnés, par ex. `PISTACHE_DEVCMD="tramp@1500;bounce@2500;radial@9000"`.
  Outils : `t_menu t_shot t_shotend t_ocr t_pick t_pickmove t_pickend t_swatch t_esc` (sélection et clic simulés).
  Actions : `water bed bed2 think intense done victory knock fail testfail testok listen voice sleep love laugh salto annoyed angry grumpy panic seasick battery music eat gulp fly hop drag gold shower ball balldrop ballfar tugsim tramp hoop bounce dunk bonk clean dirty sick hungry drop hang tongue idle`, plus `radial settings workshop shop carnet look`.
  Transe : `t_trancecur` (cercle avec une souris inventée), `t_trancehov` (un outil survolé), `t_tranceclose` (fermer).
- `PISTACHE_DEBUG=1` : journal des changements d'animation dans `debug.log`.
- `PISTACHE_NO_AUTOCONNECT=1` : ne touche pas aux hooks Claude au démarrage.
- Réglages › Atelier : toutes les animations, bulles, besoins, effets et âges, classés par catégories ; et n'importe quelle image.

---

## 5. Publier une version

1. Changer la version dans `src/Pistache.cs` (`Version` + les 3 attributs `Assembly…Version`).
2. `build.ps1`, tester.
3. Commit + push, puis :

   ```powershell
   gh release create v0.X.Y dist/Pistache.exe dist/PistacheSetup.exe --title "Pistache 0.X.Y" --notes "…"
   ```

Les Pistache installées proposent la mise à jour d'elles-mêmes (elles cherchent `Pistache.exe` dans la dernière release).

---

## 6. Historique rapide

- 0.6.x : appli de bureau, physique, hooks Claude, langue, mouches, chapeaux, mises à jour, gobe les fichiers.
- 0.7.0 : installateur graphique, menu en arc, atelier d'animations, toc toc, pleure / applaudit, plein écran, multi-écrans, batterie, musique, mal de mer, s'accrocher avec la langue.
- 0.8.0 : mode Tamagotchi (jauges, pièces, nourriture, douche, balle, boutique, carnet), création et apparence, réglages en onglets.
- 0.9.0 : balle en main + pendule, trampoline, panier, nouvelle douche, menu plus aéré.
- 0.9.1 : grand panier avec vraie physique, trampoline plus grand + saltos, chapeaux posés sur les yeux, jauges lisibles, cœurs.
- 0.9.2 : elle va chercher la balle même très loin après quelques secondes ; ce document.
- 0.9.3 : petite main au survol de Pistache et de ses jouets.
- 0.22.1 : nuage au centre du cercle quand il se ferme, plus de mot « POUF ».
- 0.22.0 : Pistache en transe au milieu du cercle sous la souris (`Trance.cs`) : téléportation, yeux cosmiques, très grande bouche, mains jointes, rayons dorés qui tournent, langue qui suit la souris ; images `trance_N` dans `gen3.js` (tous les âges et toutes les couleurs) ; réglage « Pistache en transe ».
- 0.21.0 : « Demander à Claude » (Alt+Maj+Q, `Ask.cs`, réponse dans une bulle avec Continuer / Copier / Remplacer, passe par Claude Code), Dressing unique (garde-robe + habits de la boutique), boutique réduite à Manger / Jouer / Soins, Réglages en 6 onglets dépliables, menu autour d'elle sans noms, menu pixel art de l'icône avec Pause 1 h (`TrayMenu.cs`).
- 0.20.0 : yeux « pupille de grenouille », sortie du lit quand Claude travaille la nuit, rappels en grande bulle (elle te montre du doigt), cercles dossiers / fichiers colorés selon le contenu (`ContentLook`), sablier-objet avec physique, police complétée, nouvelles fenêtres Textes tout prêts et Mon cercle d'outils (glisser-déposer), garde-robe (`Wardrobe.cs`) séparée de la boutique, outils Majuscules / minuscules et Convertir (`Convert.cs`, taux BCE via frankfurter mis en cache dans `taux.txt`).
- 0.19.0 : fichiers récents, dossier Captures, caractères spéciaux, minuteur sablier, textes tout prêts, cercle d'outils personnalisable, pense-bête, Mes tâches en bulle de BD (Quick.cs).
- 0.18.2 : nouvelle fenêtre Mes tâches (saisie en français naturel avec aperçu, liste par jour, calendrier à la demande ; classe NlDate dans Organizer.cs).
- 0.18.1 : désinstallation propre (accents, plus d’Assistant Compatibilité), installateur avec barre de progression qui se ferme seul, barre de progression pour GitHub, géante plus dure à déclencher, noms des dossiers visibles, menu autour de la souris qui se ferme au clic dehors.
- 0.18.0 : molette = taille, grenouille géante qui roule, bulles en pixel art, rappels avec panneau, mes tâches, agenda dans un dépôt GitHub privé (question au démarrage + tuto), historique du presse-papiers, dossiers récents en cercle.
- 0.17.0 : la bulle rétrécit vers sa bouche, queue sans couture, couleurs = 2 fois Alt+Maj+C, menu des outils autour de la souris (Alt+Maj+Espace).
- 0.16.0 : décorations au sol et notifications Windows supprimées, langue toujours collée à la loupe, elle est vraiment rouge, couleurs au-dessus de sa tête (Alt+Maj+V), bulle de BD à glisser dans sa bouche pour l'envoyer à Claude, cadre à ses couleurs, réinitialiser les raccourcis.
- 0.15.0 : outils de travail au clic gauche : capture d'écran (cadre pointillé, yeux qui dépassent, appareil photo + flash, bulle d'aperçu), pipette (langue + loupe, elle prend la couleur, couleurs récentes), texte de l'écran par OCR (machine à écrire), raccourcis globaux réglables (onglet Outils).
- 0.14.2 : plus de fenêtres d’erreur .NET (gestion globale des erreurs → crash.log dans le dossier de données, sortie par Environment.Exit), mise à jour et installateur qui réessaient la copie, réglages lisibles (PTextM : minuscules pixel proportionnelles), choix Tamagotchi en tête des réglages, démarrage Windows réactivable.
- 0.14.1 : chute de la bassine fluide ; routine du lit fiabilisée (sortie à droite garantie, lit qui arrive bien, saut précis au centre, poussée immédiate à la moindre action).
- 0.14.0 : réglages en pixel art, nouvelle routine du lit (30 s tranquille la nuit → elle va le chercher, une action → elle le repousse ; aussi dans Soins, clic droit = l’enlever), bassine corrigée (déplacement, bords, éclaboussures), plus de danse sur la musique.
- 0.13.0 : casque audio quand elle écoute au micro, bassine d'eau (elle nage, vagues, splash), trampoline qui tombe au sol, clic droit = ranger un jouet, fiche de Pistache en pixel art (base commune PixelBase), confirmation avant chaque achat, pouf uni offert et poufs dans Soins, pièces dans l'atelier ; maquette des réglages en pixel art.
- 0.12.2 : cabine d'essayage dans la boutique (Habits, Style : petite grenouille, essayer puis acheter/valider), balles et trampolines regroupés (couleurs de trampoline), pose de déco à la souris + mode « arranger » sans fenêtre, test du coucher qui marche toujours.
- 0.12.1 : visiteurs rares (escargot, coccinelle, papillon, grillon) avec cadeau au clic ; réactions par insecte (sauterelle : mâche en sautillant, libellule : pirouette, dorée : yeux en étoiles).
- 0.12.0 : tenues (smoking, salopette, collier de fleurs, masque), décorations au sol (herbe, fleurs, champignons, cailloux, poufs) avec mode déco, pouf où elle s'enfonce et s'endort, coucher de 23 h (elle va chercher son pouf, bonnet de nuit), bulles de savon, frisbee.
- 0.11.0 : tout se cache en plein écran / jeu (mouches, langue, jouets) et seulement en vrai plein écran ; bulle plus grande ; icônes eau / lit / boutique ; thermomètre ; confettis en explosion derrière elle ; râle après la colère ; évolution façon Pokémon ; menu Manger, Jouer, Soins, Boutique, Réglages ; boutique sans cadre avec rayon Style (couleurs à acheter), écharpes, nœuds, couronne de fleurs, balles stylées petite / normale / grosse, jet d'eau ; âge réglable dans les réglages ; bouton Réinitialiser dans l'atelier ; planche 5.
- 0.10.0 : les 9 âges dans le jeu (têtard → grande ancienne, avec fête de passage), boutique en pixel art (5 rayons, acheter = porter), lunettes, pommeau doré, faim en 3 niveaux et « joue avec moi », atelier classé par catégories ; planche de propositions 4.
- 0.9.5 : grosse bulle de réflexion, clic qui ouvre la bonne session Claude, rappels « boire de l'eau » et « aller dormir » (réglages + installateur), durée de vie réglable, personnalité, export / import de la grenouille ; planche de propositions 3 (boutique, habits, déco, coucher, visiteurs).
- 0.9.4 : curseurs main ouverte / main fermée (Pistache, jouets, balle, douche) ; idées pour la suite dans `docs/IDEES.md`.

## 7. Prochaine grosse étape

Les **âges dans le jeu** : têtard (A1, queue entière et vert plus foncé) → têtard à pattes (A2) → grenouillette (A3) → ado (A4) → adulte (A5) → mûre (J0) → ancienne longue barbe (J1) → barbe ronde + moustache (J2) → canne et mèche (J3). Dessins validés dans `proposals/propositions.html` (A) et `proposals/propositions2.html` (J). Vitesse de croissance à décider (idée : quelques jours à une semaine jusqu'au grand âge). Voir `TODO.md` pour le reste et `docs/IDEES.md` pour toutes les idées proposées.
