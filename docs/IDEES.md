# Pistache : idées et recommandations pour la suite

Propositions rangées par thème, avec mon ordre de priorité conseillé à la fin. Rien de tout ça n'est fait : c'est une base de discussion (les choix validés passent ensuite dans `TODO.md`).

---

## 1. Curseurs de souris (fait en 0.9.4)

Règle simple, partout pareille :

| Situation | Curseur |
|---|---|
| Sur Pistache, la balle, le trampoline, le panier (on peut prendre ou caresser) | **main ouverte** |
| On tient Pistache, un jouet, la balle (y compris « balle en main ») | **main fermée** |
| On tient le pommeau de douche | **main fermée** autour de la poignée |
| Bouton cliquable du menu | doigt (main qui pointe, comme un lien) |
| Bouton grisé, panneau des jauges, zone vide | flèche normale |

Cacher complètement le curseur n'est pas possible proprement sous Windows (ça le cacherait pour toutes les applis) ; la main fermée autour de la poignée donne le même effet « je tiens l'objet ».

À envisager plus tard : une main qui « gratte » (doigts qui bougent) pendant les câlins sur le ventre, et un curseur « mouche » quand on attrape une mouche soi-même.

---

## 2. Côté travail (avec Claude Code)

- **Plusieurs sessions Claude** : petit chiffre au-dessus d'elle (nombre de sessions qui travaillent) ; quand une session attend une permission, elle toque **et un clic sur elle ouvre directement la bonne fenêtre** (aujourd'hui elle ouvre Claude en général).
- **Bulle de fin de tâche** : « *mon-projet* : terminé en 12 min » ; clic → ramène la fenêtre de ce projet.
- **Fêter les commits / push / PR** : petit confetti quand Claude fait un `git commit` ou un `git push` (déjà possible avec les hooks existants).
- **Bilan du jour** (en fin de journée ou dans le carnet) : tâches de Claude, commits, temps de concentration, tests réussis / ratés. Sans rien envoyer en ligne.
- **Mode concentration / Pomodoro** : 25 min de calme (elle ne réclame rien, dort à moitié), puis elle s'étire et propose une pause (boire de l'eau, regarder au loin). Durées réglables.
- **Mode « réunion »** : si le micro ou la caméra sont utilisés par Teams, Zoom, Meet…, elle reste discrète (pas de bulles, pas de sons, pas de demandes).
- **Encouragements** : après plusieurs tests ratés d'affilée, elle apporte un café ou fait un câlin ; après une longue session sans pause, elle bâille et propose une pause.
- **Son optionnel** : un tout petit « croa » doux quand Claude attend une réponse (désactivé par défaut).

## 3. Côté Tamagotchi

- **Les âges** (déjà validés, prochaine étape) : têtard → … → ancienne à canne. Fête à chaque passage d'âge (confettis + page dans le carnet), choix de l'âge de départ à la création.
- **Personnalité** choisie à la création (gourmande, joueuse, paresseuse, câline) qui change un peu ses envies et ses réactions ; **humeur du jour** (elle préfère un jeu ou un aliment ce jour-là).
- **Mini-jeux** :
  - *Paniers* : compteur de paniers d'affilée + record dans le carnet ;
  - *Trampoline* : combo de saltos ;
  - *Attrape-mouches* : des mouches passent vite, on clique pour les attraper et les lui donner (yeux de chiot, puis merci) ;
  - *Cache-cache* : elle se cache derrière le bord d'une fenêtre, on doit la trouver.
- **Décoration au sol** (déjà notée) : petite mare, nénuphar, plante, coussin pour dormir, lampe… achetés avec les petites pièces, posés sur une grille le long de la barre des tâches. Donne une vraie raison de gagner des pièces.
- **Garde-robe** : nouveaux accessoires dans la boutique (lunettes de soleil, nœud, écharpe, cape), en plus des chapeaux.
- **Événements de l'année** : neige qui tombe sur la barre des tâches et bonhomme de neige en décembre, citrouille à Halloween, **anniversaire de Pistache** (date de création) avec un gâteau.
- **Jour / nuit** : bonnet de nuit après 23 h, elle bâille et te dit d'aller dormir (option bien-être).
- **Album photo** : les « premières fois » (premier salto, premier panier, premier âge) enregistrées dans le carnet.
- **Visiteurs rares** (déjà notés) : coccinelle, escargot facteur qui apporte une carte postale et quelques pièces.
- **Équilibrage** : régler les jauges pour qu'elle demande quelque chose 2 à 3 fois par journée de travail, pas plus.

## 4. Technique et confort

- **Sauvegarder / transférer sa grenouille** (important puisque tu changes d'ordinateur) : boutons « Exporter » / « Importer » dans les réglages, ou dossier de sauvegarde au choix (OneDrive…).
- **Avertissement Windows SmartScreen** : publier sur winget et / ou le Microsoft Store (gratuit en compte individuel) ; la réputation monte aussi avec les téléchargements.
- **Économie de batterie** : animations ralenties sur batterie, pause quand l'écran est verrouillé.
- **Accessibilité** : option « moins d'animations », taille du texte des fenêtres.
- **Anglais** : interface traduisible si tu veux la partager.
- **Tests automatiques** : rejouer les commandes de test (`PISTACHE_DEVCMD`) et comparer les captures pour éviter les régressions.

---

## 5. Ordre conseillé

1. **Les âges** (déjà dessinés et validés) + fête de passage d'âge.
2. **Exporter / importer sa grenouille** (petit, mais utile tout de suite avec deux ordinateurs).
3. **Côté travail** : clic qui ouvre la bonne session Claude, bulle de fin de tâche, fête des commits, mode réunion.
4. **Décoration au sol + garde-robe** (donne du sens aux petites pièces).
5. **Mini-jeux** : record de paniers et attrape-mouches d'abord (on a déjà tout le nécessaire).
6. Événements de l'année, jour / nuit, personnalité, album photo, visiteurs.
7. Publication (winget / Store), anglais.
