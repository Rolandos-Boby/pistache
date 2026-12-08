# Pistache : choses à faire et à revoir

Liste vivante des idées validées, des réglages à affiner et des sujets à reprendre plus tard.
Légende : ✅ fait · 🚧 en cours · ⏳ à faire · 💭 à rediscuter

## ⏸️ Où reprendre (mis à jour le 8 décembre 2026)
- Dernière version publiée : **0.22.1** (tout est sur GitHub)
- Planche 10 faite (points 1 et 2 validés, menus « je te fais confiance »)
- À faire une seule fois : connecter Claude Code (Réglages › Claude › « Me connecter », puis taper /login) pour que « Demander à Claude » réponde
- À vérifier en vrai : « Demander à Claude » sur un vrai texte sélectionné, un lien, un fichier de l'Explorateur ; Remplacer ; outil Majuscules / minuscules
- Proposé, en attente de ta réponse : « Me connecter » sans fenêtre noire (lancer `claude auth login --claudeai` caché : le navigateur s'ouvre, tu cliques Autoriser, Pistache dit « Connectée ! » ; vérifier avec `claude auth status --json` au lieu du fichier .credentials.json)
- Planches 11 à 13 : la transe est validée et faite en 0.22.0 (à regarder en vrai : Alt+Maj+Espace, puis survoler les outils)
- Pas fait (mis de côté) : la petite promo
## Fait en 0.22.1
- ✅ Quand le cercle se ferme, un petit nuage apparaît au centre, là où elle était, pendant qu'elle revient à sa place
- ✅ Plus de mot « POUF » écrit dans les nuages (à l'aller comme au retour)
## Fait en 0.22.0 : Pistache en transe au milieu du cercle (planches 11 à 13)
- ✅ Quand un cercle s'ouvre sous la souris (Alt+Maj+Espace, Demander à Claude, Dossiers, Fichiers, Caractères, Textes, Minuteur…), elle se **téléporte** au milieu : « ! » à sa place, petit nuage, petite étoile puis flash de lumière avec une onde au centre
- ✅ Sa transe : **yeux un quart plus gros**, intérieur **nuit étoilée** (bleu nuit, petites étoiles qui bougent à peine et scintillent chacune à son tour), **très grande bouche**, **mains jointes** sous la bouche, bras fondus dans le corps (bord vert foncé, plus de trait noir sur elle)
- ✅ Derrière elle : les **rayons dorés en étoile qui tournent** et des **petites étoiles qui scintillent** ; elle **flotte** tout doucement de haut en bas avec sa petite ombre
- ✅ Sa **langue suit la souris** et se **colle à l'outil** survolé ; le nom de l'outil (et ce qu'elle a compris pour Demander à Claude) s'affiche sous elle
- ✅ Le cercle se ferme (clic sur un outil, Échap, clic ailleurs) : elle **revient à sa place** aussi vite, dans un petit nuage ; les captures d'écran ne la montrent jamais
- ✅ Garde ses couleurs (peau, taches, ventre), son âge et son chapeau ; le têtard n'a pas de bras, donc pas de mains jointes
- ✅ Réglages › Outils › Mon cercle d'outils : « Pistache en transe » (activé par défaut) pour l'arrêter
## Fait en 0.21.0 : Demander à Claude, Dressing unique, Réglages en 6 onglets (planche 10)
- ✅ **Demander à Claude** (Alt+Maj+Q, car Alt+Maj+A est déjà le rappel rapide) : elle devine ce que tu montres (texte sélectionné, lien, fichier choisi dans l'Explorateur, sinon une zone à capturer), dit ce qu'elle a compris au centre du cercle, puis tes demandes autour (Résumer, Corriger l'orthographe, Traduire en anglais, Expliquer simplement, Répondre poliment)
- ✅ Réponse dans une grande bulle : « Continuer avec Claude » en grand (on continue dans la bulle, même conversation), Copier, Remplacer (ou Coller), « ou dans l'appli Claude » en petit ; elle réfléchit pendant que Claude travaille
- ✅ Bouton « Demander à Claude » dans la bulle d'une capture
- ✅ Fenêtre « Mes demandes à Claude » : nom, ce que Claude doit faire, réponse en bulle ou remplacement du texte, icône ; état de Claude Code et bouton « Me connecter »
- ✅ Passe par Claude Code (claude -p, ton abonnement) ; rien n'est envoyé sans ta demande
- ✅ **Dressing** unique (remplace la garde-robe et les rayons Habits / Style de la boutique) : Couleurs (peau, taches, teinte, ventre) et Yeux d'abord, puis Chapeaux et Tenues ; tes affaires en haut, celles à acheter en dessous ; clic = essai sur elle avec « Acheter » sous elle ; pièces dans l'en-tête
- ✅ Boutique réduite à Manger, Jouer, Soins (ouverte depuis ces sous-menus)
- ✅ **Réglages** en 6 onglets (Pistache, Prendre soin, Pour toi, Outils, Claude, Système) avec des parties qui se déplient (résumé gris quand elles sont fermées) ; raccourcis groupés Écran / Écrire / Retrouver / Temps
- ✅ Menu autour d'elle sans noms : Manger, Jouer, Soins, Dressing, Réglages (Tamagotchi) ou Dormir, Dressing, Tâches, Réglages
- ✅ Menu de l'icône près de l'heure en pixel art (clic gauche ou droit) : Visible, Mes tâches, Réglages, Pause 1 h (elle part une heure et revient toute seule), Quitter
- ✅ Les fenêtres de Pistache passent devant même quand une autre appli est active
## Tamagotchi (v0.8.0)
- ✅ Jauges : bonheur, énergie, faim, propreté (visibles seulement avec le menu clic droit, panneau à gauche ou à droite selon la place)
- ✅ Les jauges ne baissent pas quand le PC est éteint (seulement quand Pistache tourne)
- ✅ Monnaie : « petites pièces » (Claude finit une tâche, balle attrapée, libellule dorée, envies satisfaites)
- ✅ Manger : mouche (vole), sauterelle (sautille), libellule (vole autrement), libellule dorée (rare, gros bonus)
- ✅ Des mouches arrivent toutes seules de temps en temps ; parfois elle réclame plus que ce qui vient tout seul
- ✅ Envies précises (bulle « sauterelle ? ») → bonus si on lui fait plaisir
- ✅ Douche (pommeau tenu par la souris) qui enlève les petites taches de saleté ; contente sous la douche
- ✅ Balle (v0.9.0) : on l'a en main au départ, on la lâche ou on la lance ; elle roule et rebondit ; elle la voit dans un rayon de 2-3 fois sa taille, saute vers elle, la gobe et la recrache loin (avec un délai avant de la reprendre)
- ✅ Balle loin d'elle : après 3-4 s elle y va toute seule en petits sauts (pour arrêter de jouer, on range la balle)
- ✅ Balle tenue trop près : elle s'y accroche avec la langue → pendule au bout de la souris, vertige si on la fait tourner, elle lâche si on secoue trop
- ✅ Trampoline rond K1 (2 pieds, 2× plus large), déplaçable où on veut ; lâchée bien droite elle rebondit sans fin en rigolant, avec un angle elle part sur le côté ; un saut sur 3 : salto ou rebond sur la tête
- ✅ Grand panier de basket activable, déplaçable, collé au bord gauche ou droit (se retourne) ; elle passe derrière le filet ; vraie physique (rebonds sur l'arceau et la planche) ; panier marqué = confettis autour du panier + pièces
- ✅ Chapeaux simplement posés sur ses yeux (sans remplissage derrière) — esthétique à revoir plus tard peut-être
- ✅ Jauges du menu plus grandes et nommées (Bonheur, Ventre, Propreté, Énergie), taille lisible même en x2
- ✅ Petits cœurs quand elle est vraiment contente (nourrie par toi, après avoir joué, toute propre, panier)
- ✅ Énergie : baisse moins vite et remonte pendant que le PC est éteint
- ✅ Douche : pommeau rond, plein de petites gouttes séparées ; toute propre avec des brillances à la fin
- ✅ Menu en arc : pastilles espacées sans contour vert, nouvelles icônes (manette = Jouer, canard = Soins), re-clic droit = referme
- ✅ Malade si très négligée : thermomètre dans la bouche ; médicament dans Soins
- ✅ Ne meurt jamais : négligée → grognonne et grise
- ✅ Carnet de santé (nom, âge, stade, jauges, souvenirs, badges)
- ✅ Boutique (sauterelle, libellule, libellule dorée, médicament)
- ✅ Fenêtre de création au premier lancement : nom, couleur de peau, motif + couleur du motif, yeux, ventre (modifiable ensuite dans Réglages › Apparence)
- ✅ Fenêtre Réglages refaite : onglets à gauche, contenu qui défile, taille raisonnable
- ⏳ Croissance en âges : dessiner les planches de chaque âge dans le jeu (A1 têtard → A5 adulte validés ; A1/A2 : queue entière et vert plus foncé) + choix de l'âge de départ à la création
- ⏳ Taches de saleté : remplacer les petites croix par des taches rondes (L4/L5) — à confirmer

## Fait en 0.9.5
- ✅ Grosse bulle de réflexion quand il n'y a pas d'icône
- ✅ Clic sur elle → la fenêtre de la session Claude qui attend
- ✅ Rappels eau / coucher (réglages + installateur)
- ✅ Durée de vie réglable, personnalité, âge de départ, export / import

## Fait en 0.10.0
- ✅ Les 9 âges dans le jeu (on commence toujours en têtard), fête de passage d'âge
- ✅ Boutique en pixel art : Manger, Jouer, Soins, Habits, Déco ; acheter = porter tout de suite ; cliquer sur un objet acheté = le porter ; bouton panier dans chaque sous-menu
- ✅ Chapeaux achetables, lunettes (rondes, rouges, soleil), pommeau doré (plus d'eau, lave 2× plus vite)
- ✅ Faim en 3 niveaux (yeux mignons, triste, fâchée) et « joue avec moi » avec bulles
- ✅ Atelier classé par catégories (Claude, besoins, bien-être, humeurs, manger, jouets, corps, effets, âges)

## Fait en 0.11.0
- ✅ Tout se cache (mouches, langue, jouets…) quand elle est cachée ou en vrai plein écran (jeu, vidéo) ; reste visible sur une fenêtre agrandie
- ✅ Bulle de pensée plus grande, icônes centrées ; nouvelles icônes eau, lit, boutique (pièce €)
- ✅ Thermomètre plus lisible ; envie de câlin / nourriture avec yeux qui supplient
- ✅ Confettis qui explosent derrière elle ; petit râle avant de se calmer ; évolution façon Pokémon
- ✅ Menu : Manger, Jouer, Soins, Boutique, Réglages ; boutique sans cadre (croix, glisser par le haut) ; rayon Style (peau, motif, yeux, ventre à acheter)
- ✅ Écharpes (5), nœuds (5), couronne de fleurs (chapeau), balles stylées + petite/grosse, jet d'eau
- ✅ Têtard à pattes sans les pattes sur les côtés ; âge choisi dans Réglages › Tamagotchi ; bouton Réinitialiser dans l'atelier

## Fait en 0.12.0
- ✅ Tenues : smoking, salopette, collier de fleurs, masque
- ✅ Déco au sol (herbe, fleurs, champignons, cailloux) + poufs : achetées dans la boutique, posées en bas de l'écran ; mode déco pour les déplacer (clic droit = ranger) ; en dehors, la souris passe au travers ; elle passe derrière
- ✅ Pouf : elle s'enfonce dedans et s'endort ; à partir de l'heure du coucher (mode Tamagotchi) elle sort de l'écran, revient avec son pouf et son bonnet de nuit, et dort dedans (le pouf repart le matin)
- ✅ Bulles de savon (elle les éclate avec la langue) et frisbee (gauche-droite, rebondit sur les bords, elle le recrache d'un côté puis de l'autre)

## Fait en 0.13.0
- ✅ Casque audio + tête sérieuse quand elle écoute au micro (pas quand on tape)
- ✅ Bassine d'eau (Jouer) : on la jette dedans, splash, elle nage à moitié, vagues ; clic sur elle = la sortir ; clic droit = ranger
- ✅ Le trampoline (et la bassine) tombent au sol ; clic droit sur un jouet = le ranger (balle, frisbee, trampoline, panier, bassine)
- ✅ Fiche de Pistache en pixel art sans cadre (santé, souvenirs, badges)
- ✅ Boutique : confirmation avant chaque achat ; bouton Acheter qui clignote dans la cabine ; boutons réduire / fermer
- ✅ Pouf uni offert ; poufs rangés dans Soins
- ✅ Atelier : +10 / +100 / +1000 pièces, pièces illimitées

## Fait en 0.18.0
- ✅ Molette sur elle : plus grande / plus petite (tailles 1 à 5) ; forcée au-delà de la taille 5 (3 crans d'un coup) : elle devient énorme, grosse et sale (petits yeux méchants, grande bouche pleine de bave, gros ventre, mouches), 2 s, roule hors de l'écran à gauche et revient par la droite en taille 2, en roulant, puis rigole
- ✅ Bulle à manger : taille finale 3 fois plus grande avant d'être mangée
- ✅ Bulles en pixel art : coins en escalier, police pixel, bord à sa couleur, queue d'un seul trait ; texte copié = 2 premières lignes ; « Rien à lire ici... » avec une petite croix, elle boude
- ✅ Rappels : Alt+Maj+A (Alt+Maj+R était pris par une autre appli), durée au choix (15 min, 30 min, 1 h, ce soir, demain 9 h, ou jour et heure exacts) ; à l'heure, elle sautille avec son panneau « ! » et une bulle OK / +10 min
- ✅ Mes tâches : fenêtre pixel (tâches, rendez-vous, fait), rappel 10 min avant un rendez-vous
- ✅ Agenda sur GitHub : question au premier démarrage (avec GitHub / juste sur ce PC / plus tard), elle crée elle-même un dépôt privé « pistache-agenda » (GitHub CLI connecté, ou Git + page de connexion GitHub), sinon mini-tuto (compte, Git, créer le dépôt, coller l'adresse) ; fichiers taches.md, agenda.md, README.md bien rangés ; synchro auto (envoi à chaque changement, récupération toutes les 5 min)
- ✅ Historique du presse-papiers : Alt+Maj+V, liste pixel à côté de la souris, 1-9 ou clic = collé où tu étais, clic droit = épinglé ; 2 jours / 25 max ; jamais ce que les gestionnaires de mots de passe marquent
- ✅ Dossiers : Alt+Maj+D, cercle autour de la souris avec les 3 derniers ouverts (horloge) et les plus utilisés (étoile)
- ✅ Menu outils : tout dans le cercle autour de la souris ; au-dessus d'elle, page « Plus d'outils »

## Fait en 0.17.0
- ✅ Bulle glissée vers sa bouche : elle rétrécit en approchant (on voit sa grande bouche ouverte) ; mangée seulement si elle est toute petite et dans la bouche, sinon elle revient au-dessus d'elle
- ✅ Queue de la bulle d'un seul trait avec le rectangle (plus de ligne entre les deux)
- ✅ Mes couleurs : appuyer 2 fois sur Alt+Maj+C (pipette puis couleurs) ; Alt+Maj+V retiré, raccourci séparé optionnel
- ✅ Menu des outils en cercle autour de la souris, n'importe où : Alt+Maj+Espace (réglable dans Réglages › Outils)

## Idées à venir
- Coller en texte brut
- 🚧 Demander à Claude : tes propres pré-prompts (titre, texte, icône) en cercle, appliqués au texte sélectionné, à une zone capturée ou au texte lu à l'écran (résumer, corriger, traduire…) — à concevoir ensemble (planche 9)
- 💭 Mes applis en cercle : pas pour l'instant
- Rappels récurrents (boire, pause)
- Rappel depuis un texte sélectionné
- Capture épinglée au-dessus de tout, fenêtre active toujours au premier plan
- Bulle du matin avec la journée (tâches + rendez-vous)

## Fait en 0.20.0 : garde-robe, nouveaux yeux, sablier-objet (planche 8)
- ✅ Nouveaux yeux « pupille de grenouille » : tout l'œil de la couleur choisie, fente horizontale ; plus de suivi de la souris ; paupières à moitié fermées corrigées
- ✅ La nuit : si Claude se met à travailler pendant qu'elle dort, elle sort du lit, le pousse et travaille ; une fois calme (30 s après la fin) et toujours après l'heure du coucher, elle va rechercher son lit
- ✅ Rappels eau / coucher : grande bulle de dialogue, elle te montre du doigt ; verre avec paille, lit avec couette ; disparaît seule après 4 s
- ✅ Cercles des dossiers (Alt+Maj+D) et des fichiers (Alt+Maj+F) : plus de rond blanc, icône seule + nom dans une petite étiquette ; couleur selon le contenu (photos en aperçu qui dépasse, musique violet, vidéos rouge, documents bleu, téléchargements vert, mélange = jaune) ; fichiers : miniature pour les images, PDF rouge, Word bleu, Excel vert…
- ✅ Le sablier devient un objet : il tombe à côté d'elle, rebondit et se pose sur la barre des tâches ; on le prend, on le lance ; clic = pause ; clic droit = croix dans un rond pendant 1 s, clic dessus = supprimé
- ✅ Police : @ # & * = _ ' " ; [ ] { } |  $ £ ¥ ~ ^ ² « » ×, ü ö ä ñ á í ó ú ò et les majuscules accentuées
- ✅ Textes tout prêts (Alt+Maj+X) : nouvelle fenêtre (liste à gauche, une chose par ligne, icônes, couleurs, aperçu de la pastille)
- ✅ Mon cercle d'outils : on glisse les outils dans le cercle, les autres se poussent ; « En réserve » pour les enlever ; le cercle s'adapte au nombre d'outils
- ✅ Garde-robe (menu clic droit) séparée de la boutique : onglets Chapeaux / Tenues / Couleurs / Yeux, grande Pistache, clic = porter / enlever, objets pas encore achetés grisés avec leur prix (clic = boutique, déjà essayé) ; la boutique ne fait plus qu'acheter puis propose « Le mettre maintenant ? »
- ✅ Nouveaux outils du cercle : Majuscules / minuscules (sur le texte sélectionné : MAJUSCULES, minuscules, Chaque Mot, Phrase) et Convertir (longueurs, poids, volumes, vitesses, températures, devises au taux BCE du jour)

## Fait en 0.19.0 : outils du quotidien
- ✅ Fichiers récents (Alt+Maj+F) : 4 derniers téléchargements (flèche verte) + derniers fichiers ouverts ; clic = dossier ouvert avec le fichier sélectionné
- ✅ Dossier « Captures » avec son icône, toujours dans le cercle des dossiers
- ✅ Caractères spéciaux (Alt+Maj+E) : É È À — € … œ ° → ; clic = tapé là où on écrit
- ✅ Minuteur (Alt+Maj+M) : 5 / 10 / 15 / 25 / 45 min, petit sablier en pixel art à côté de sa tête (clic = pause, clic droit = arrêt) ; à la fin : son, sauts, bulle
- ✅ Textes tout prêts (Alt+Maj+X) : adresse, signature, mails… avec titre, icône et couleur ; réglés dans Réglages › Outils ; gardés sur ce PC seulement (textes.txt)
- ✅ Cercle d'outils personnalisable (Réglages › Outils › Mon cercle d'outils) : cocher, ranger avec < >, aperçu en direct
- ✅ Pense-bête : post-it jaune à côté d'elle (clic = écrire, X = effacer), revient au démarrage
- ✅ Mes tâches devient une bulle de BD qui sort d'elle : plus petite, suit la grenouille, se ferme au clic ailleurs ou sur le X

## Fait en 0.18.2 : nouvelle fenêtre Mes tâches
- ✅ Une seule ligne de saisie qui comprend le français : « Dentiste demain 15h », « dans 20 min », « lundi 9h30 », « le 14 », « 14/12 », « ce soir », « après-demain à midi »… (mots compris surlignés)
- ✅ Aperçu « Elle a compris » : jour, heure, Tâche / RDV (RDV automatique avec une heure précise), heure du rappel
- ✅ Boutons Aujourd’hui / Demain / Date... / Heure... ; calendrier du mois + heures rapides + −/+ 15 min, seulement si on le demande
- ✅ Liste rangée par jour : En retard, Aujourd’hui, Demain, Plus tard, Sans date, Fait (replié) ; étiquette à droite (heure, RDV 14:30, ven. 11, hier) ; croix de suppression au survol
- ✅ Rappel rapide : durées 15 min / 30 min / 1 h / Ce soir / Demain 9h, et on peut aussi écrire « dans 2h »

## Fait en 0.18.1
- ✅ Désinstallation : textes avec les bons accents ; plus de fenêtre « Assistant Compatibilité des programmes » à la fin (manifeste Windows 10/11 dans les deux .exe) ; le dossier est supprimé après le dernier message
- ✅ Installateur : petite barre de progression, se ferme tout seul une fois installé, puis lance Pistache (le clic sur « Terminé » relançait l’installation et fermait la fenêtre de bienvenue)
- ✅ Création du dépôt GitHub : barre de progression ; page de fin « Super ! » (ne pousse plus à ouvrir les tâches)
- ✅ Grenouille géante : il faut environ 15 crans de molette d’affilée à la taille max
- ✅ Cercle des dossiers : nom visible sous chaque dossier (3 mots max, coupé si trop long)
- ✅ Menu autour de la souris : un clic hors des boutons le referme
- ✅ Dépôt déjà lié mais réglage perdu : elle le reprend toute seule au démarrage, sans reposer la question

## Fait en 0.16.0
- ✅ Décorations au sol supprimées (herbe, fleurs, champignons, cailloux, mode déco, rayon DÉCO de la boutique) ; le lit reste
- ✅ Plus aucune notification Windows venant d'elle (évolution, visiteurs, connexion, mise à jour)
- ✅ Pipette : langue et loupe dessinées ensemble, le bout de la langue reste toujours collé à la loupe (seul le milieu se balance), plus de boule au bout ; langue et loupe d'un rose plus clair ; elle est vraiment rouge (comme quand on la lance) avec une seule marque de colère
- ✅ Mes couleurs : gros carrés au-dessus de sa tête, elle lève les yeux, contente ; raccourci Alt+Maj+V (Maj+C seul empêcherait d'écrire un C majuscule)
- ✅ Capture et texte : bulle de BD au-dessus d'elle, du côté où il y a de la place (l'image seule, ou le début du texte lu), 4 s ; clic = dossier ; glisser la bulle dans sa bouche = elle la mange et c'est joint dans la dernière conversation Claude (rien n'est envoyé)
- ✅ Cadre de sélection et étiquette de taille aux couleurs de sa peau (blanc + sa couleur)
- ✅ Texte : elle tape à la machine du début à la fin
- ✅ Réglages › Outils : bouton « Réinitialiser » pour tous les raccourcis

## Fait en 0.15.0 : ses outils de travail
- ✅ Clic gauche sur elle = menu en arc de ses outils (Claude, Capture, Texte, Pipette, Couleurs, Raccourcis), nom de l'outil au survol ; l'arc glisse pour rester dans l'écran
- ✅ Raccourcis globaux modifiables dans Réglages › Outils (Alt+Maj+S, Alt+Maj+C, Alt+Maj+T par défaut, « déjà pris » si une autre appli les a)
- ✅ Capture (Alt+Maj+S) : écran figé et assombri, cadre en pointillés qui défilent, ses yeux qui dépassent du haut du cadre et suivent le coin, taille affichée ; elle tient son appareil photo, gros flash, puis contente ; image copiée (Ctrl+V) et rangée ; bulle à côté d'elle (jamais dessus) avec aperçu, taille et « Copiée », clic = ouvre le dossier
- ✅ Dossier des captures : Images\Pistache, ou « Captures Pistache » dans le dossier perso si Windows protège Images (accès contrôlé aux dossiers) ; modifiable dans les réglages
- ✅ Pipette (Alt+Maj+C) : grosse loupe à bord rose zoomée sur le pixel, sa langue un peu molle qui suit et se balance, elle est rouge et fâchée (marque de colère) ; clic = couleur copiée (HEX, RGB ou HSL au choix), elle rit et prend la couleur 4 s puis revient doucement à la sienne ; flèches = pixel par pixel, Échap / clic droit = annuler
- ✅ Couleurs récentes : 6 petits carrés à côté d'elle quelques secondes (pendant la pipette, après, et depuis le menu « Couleurs ») ; clic sur un carré = recopié
- ✅ Texte de l'écran (Alt+Maj+T) : même cadre avec l'icône texte ; elle tape sur sa machine à écrire pendant la lecture (OCR de Windows, hors ligne) ; texte copié, bulle « Texte copié · N lignes »
- 💭 Idées d'autres outils proposées (voir la réponse de la 0.15.0) : à choisir

## Fait en 0.14.2
- ✅ Plus de fenêtre d’erreur « Microsoft .NET Framework » : filet de sécurité global (erreurs écrites dans crash.log), fermeture propre quand on quitte, hooks Claude protégés
- ✅ Mise à jour : la copie réessaie tant que Pistache.exe est utilisé par un hook Claude ; l’installateur ne demande plus les droits admin pour un simple fichier occupé
- ✅ Réglages plus lisibles : police pixel avec minuscules et espacement proportionnel, fenêtre plus grande, plus d’espace entre les lignes, gris plus foncés
- ✅ Choix « Je m’occupe d’elle » (Tamagotchi) en tête de l’onglet Général ; désactivé = grenouille adulte sans besoins
- ✅ Lancement avec Windows : détecte et réactive aussi le cas où Windows l’a désactivé (Gestionnaire des tâches)

## Fait en 0.14.1
- ✅ Bassine : chute fluide (on déplace juste les fenêtres, dessin beaucoup plus léger)
- ✅ Lit : elle sort vraiment de l’écran pour aller le chercher (jamais bloquée, trampoline et bassine ignorés pendant le trajet), le lit arrive bien sur l’écran, un saut précis au milieu puis elle se cale au centre ; message à Claude → un saut à gauche du lit, une poussée, le lit part, elle réfléchit

## Fait en 0.14.0
- ✅ Réglages en pixel art (sans cadre, onglets Général, Humeur, Bien-être, Tamagotchi, Claude, Mises à jour, Atelier ; défilement à la molette)
- ✅ Lit (le pouf) : la nuit (heure du coucher → 8 h, 22 h par défaut), après 30 s tranquille elle va chercher son lit et dort dedans avec son bonnet ; elle reste au lit quand on tape ou parle ; dès qu’une action démarre (message à Claude, Claude se met au travail, clic pour ouvrir Claude) elle sort, va à gauche du lit et le repousse hors de l’écran
- ✅ Lit aussi dans Soins (à côté de la douche et du jet) : elle va faire la sieste dedans ; clic droit sur le lit = l’enlever ; on peut la sortir du lit ; mieux calée (plus haut, centrée) ; les poufs de la boutique = le choix du lit
- ✅ Bassine : plus de décalage quand on la déplace, elle reste dans la bassine, petites éclaboussures régulières sur les bords
- ✅ Plus de danse sur la musique de l’ordinateur (cachait l’état de Claude pendant une vidéo)

## Fait en 0.12.2
- ✅ Boutique : cabine d'essayage pour Habits et Style (petite grenouille à côté, on essaie sans acheter, total, Annuler / Acheter-Valider)
- ✅ Jouer : balles et trampolines regroupés (« Choisir »), couleurs de trampoline
- ✅ Déco : l'objet acheté suit la souris, un clic le pose en bas de l'écran (clic droit / Échap : annuler) ; « Arranger » : les objets s'allument et se déplacent, un clic ailleurs termine
- ✅ Atelier : « Coucher sur le pouf » fonctionne toujours (même quand Claude travaille)

## Fait en 0.12.1
- ✅ Visiteurs rares (1 à 2 par jour) : escargot, coccinelle, papillon, grillon ; elle les regarde passer ; un clic = un petit cadeau
- ✅ Réactions par insecte : sauterelle (mâche en sautillant), libellule (pirouette), libellule dorée (yeux en étoiles + brillances)

## Anciennes propositions (proposals/propositions5.html)
- ⏳ Tenues sur tout le bas du corps (smoking, salopette, collier de fleurs arrondi, masque, cape)
- ⏳ Petites touffes de déco (elle passe derrière) + mode décoration
- ⏳ Poufs ronds à motifs → puis le coucher de 23 h
- ⏳ Nouveaux jouets (bulles, ballon, plume, voiture, cerf-volant, frisbee, toupie, yo-yo)

## Anciennes propositions (proposals/propositions4.html)
- ⏳ Écharpes épaisses (T), noeuds de couleurs (U), tenues (V : smoking, super-héroïne, salopette, collier de fleurs, pull de Noël, couronne de fleurs, casque)
- ⏳ Tapis d'herbe + champignons rouge/jaune (W), avec un mode décoration (en dehors : la déco ne se clique pas)
- ⏳ Coussins moelleux où elle s'enfonce (X) → puis le coucher de 23 h (bonnet de nuit, elle va chercher son coussin)
- ⏳ Balles avec un vrai style (Y : plage, tennis, basket, foot, étoile, tête de grenouille ; petite / grosse)

## Validé, à faire ensuite
- ⏳ Jet d'eau, visiteurs rares (escargot, coccinelle, papillon, grillon), réactions par insecte (yeux en étoiles pour la dorée)

## Anciennes propositions (proposals/propositions3.html)
- ⏳ Page boutique en pixel art (rayons Manger, Jouer, Soins, Habits, Déco ; bouton panier dans chaque sous-menu)
- ⏳ Habits : lunettes, écharpes, noeud, bonnet de nuit ; réaction contente quand on lui met un habit
- ⏳ Déco au sol (champignon, herbe, fleur, cailloux, mare, lampe, coussins) ; coussin = elle s'y endort
- ⏳ Coucher à 23 h (mode Tamagotchi) : elle sort de l'écran, revient avec son coussin et son bonnet de nuit
- ⏳ Boutique : balles de couleurs / petite / grosse, pommeau pluie dorée, jet d'eau
- ⏳ Visiteurs rares (escargot, coccinelle, papillon, grillon) avec petit cadeau
- ⏳ Réactions différentes selon l'insecte (yeux en étoiles pour la dorée…)
- ⏳ Les âges dans le jeu (dessins validés A1-A5 + J0-J3)

## À rediscuter / reprendre plus tard
- 💭 Toutes les idées proposées (travail, Tamagotchi, technique) et l'ordre conseillé : voir `docs/IDEES.md`
- 💭 Vitesse de croissance : idée actuelle = rapide (2-3 jours… une semaine jusqu'au grand âge). À régler plus tard.
- ⏳ Derniers âges validés : J0 (mûre) → J1 (longue barbe) → J2 (barbe ronde + moustache) → J3 (canne et mèche), à la suite de A1-A5
- 💭 Décoration au sol sur la barre des tâches (≤ 1/3 de sa taille, placée sur une grille) — garder en tête, pas maintenant
- 💭 Humeur du jour (préfère certains jeux certains jours) + autres idées de jeux
- 💭 Revoir toutes les animations une par une un jour (atelier d'animations prévu pour ça)
- 💭 Visiteurs rares (coccinelle, escargot, grillon, papillon) : marchent sur la barre des tâches, clic = petit cadeau, animations logiques, pas trop fréquents
- 💭 Attraper une mouche soi-même → yeux de chiot (« ma mouche ! ») jusqu'à ce qu'on la lui donne, puis merci
- 💭 Avertissement Windows SmartScreen (exécutable non signé) : pistes gratuites (réputation qui monte avec les téléchargements, Microsoft Store, winget)

## Pas pour l'instant
- ❌ Besoins / crottes à ramasser

## Fait récemment
- ✅ Installateur graphique (dossier au choix, droits admin seulement si le dossier l'exige, icône bureau, menu Démarrer, démarrage Windows, connexion Claude, désinstallation propre) ; ancien installeur en scripts supprimé
- ✅ Cachée dans les réglages → plus rien ne s'affiche (insectes compris)
- ✅ Langue quand elle s'accroche : sort de sa bouche, devant elle ; rouge et fâchée, redescend grognonne
- ✅ Câlins : les cœurs arrivent après un petit moment
- ✅ Fenêtre secouée : elle tombe après une dizaine de secousses (tout de suite si la fenêtre est agrandie)
- ✅ Lâchée sous la barre des tâches : glisse hors de l'écran, revient par le haut, grognonne
- ✅ Menu en arc : peu de boutons (Manger, Jouer, Soins, Habillage, Réglages) + sous-menus, les bulles sortent de derrière elle
- ✅ Expressions validées : toc toc, pleure (grosses larmes animées), applaudit, yeux de chiot, mal de mer, fatiguée, grise
- ✅ Peaux (8 couleurs) et motifs validés (poison pour toutes les couleurs)
