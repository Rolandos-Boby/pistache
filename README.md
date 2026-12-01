# 🐸 Pistache

Une petite grenouille en pixel art qui vit sur la barre des tâches de Windows, juste au-dessus de l'heure, et qui montre ce que fait Claude.

- **Claude travaille** → elle réfléchit (bulles, gouttes de sueur), puis chauffe jusqu'à devenir rouge si ça dure.
- **Claude a fini** → elle saute de joie.
- **Claude attend ta réponse** → elle t'appelle.
- **Une commande échoue** → elle panique.
- **Tu tapes ou tu dictes dans Claude** → elle t'écoute, intéressée.
- **Rien ne se passe** → elle s'endort.

Et pour jouer avec elle : on peut la prendre, la lancer (elle tourne, rebondit, roule pour se relever… et boude si on la jette trop fort), lui gratter le ventre (cœurs, fou rire, salto), ou l'embêter en tournant la souris autour d'elle jusqu'à ce que sa langue attrape le curseur (Échap pour le libérer). De temps en temps, une mouche passe.

**Mode Tamagotchi** (activé par défaut, désactivable) : au premier lancement on lui donne un nom et une apparence (peau, motif, yeux, ventre). Elle a quatre jauges (bonheur, ventre, propreté, énergie) qui ne baissent que quand Pistache tourne. On la nourrit (mouche, sauterelle, libellule, libellule dorée), on la douche (les petites taches partent), on joue à la balle, on la soigne si elle tombe malade. Elle ne meurt jamais : négligée, elle devient juste grise et grognonne. Les « petites pièces » gagnées (quand Claude finit une tâche, en jouant…) se dépensent dans la boutique ; le carnet de santé garde ses souvenirs et ses badges.

> 📘 Pour reprendre le développement (sur un autre ordinateur, avec ou sans Claude Code) : [docs/ETAT_DU_PROJET.md](docs/ETAT_DU_PROJET.md). Ce qui reste à faire : [TODO.md](TODO.md).

## Installation

1. Télécharge **PistacheSetup.exe** depuis la [dernière version](../../releases/latest).
2. Lance-le : choisis le dossier d'installation, l'icône sur le bureau, le menu Démarrer, le lancement avec Windows et la connexion à Claude Code.

Sans droits administrateur dans le dossier proposé par défaut. Pistache apparaît ensuite dans *Paramètres → Applications installées*, d'où on peut la désinstaller proprement (hooks Claude retirés, raccourcis supprimés). La connexion à Claude Code ajoute des *hooks* à `%USERPROFILE%\.claude\settings.json` (sauvegarde `.pistache.bak` avant). Ouvre ensuite une nouvelle session Claude Code.

## Utilisation

- **Clic** sur Pistache → ouvre Claude (petit saut de joie).
- **Clic droit** sur Pistache → menu en arc au-dessus d'elle (Manger, Jouer, Soins, Habillage, Réglages) avec ses jauges.
- **Icône à côté de l'heure** (icônes cachées) : clic gauche pour le menu, clic droit pour activer/désactiver ou ouvrir les réglages.
- **Réglages** (onglets) : Général, Comportement, Apparence, Tamagotchi, Claude, Mises à jour, Atelier.

## Mises à jour

Pistache vérifie (une fois par jour, ou via *Réglages → Vérifier*) la dernière *release* de ce dépôt. Si une version plus récente contient un fichier `Pistache.exe`, elle propose de l'installer et redémarre toute seule.

**Publier une nouvelle version :** changer `Version` dans `src/Pistache.cs`, lancer `build.ps1`, puis :

```
gh release create v0.X.Y dist/Pistache.exe dist/PistacheSetup.exe --title "Pistache 0.X.Y"
```

## Construire

Rien à installer à part [Node.js](https://nodejs.org) (pour générer les sprites) : le compilateur C# est fourni avec Windows.

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

- `art/gen3.js` : génère toutes les images de Pistache (expressions, couleurs, icône).
- `src/` : l'appli (C# / WinForms, .NET Framework 4).
- `setup/` : l'installateur graphique (PistacheSetup.exe).
- `art/proposals*.js` : planches de propositions visuelles (dossier `proposals/`).

Rien n'est envoyé en ligne : les hooks écrivent seulement de petits fichiers d'état dans `%LOCALAPPDATA%\Pistache`. L'écoute regarde uniquement *quand* une touche est pressée dans la fenêtre de Claude (jamais laquelle) et si Windows signale le micro comme utilisé.
