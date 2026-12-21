# Zak — projet Unity

Version Unity visée : **Unity 6 (LTS)**, licence Personal (gratuite).

## Ouvrir le projet

1. Dans Unity Hub, onglet **Projects**, bouton **Add** puis **Add project from disk**.
2. Choisis le dossier `unity` de ce dépôt (celui qui contient `Assets` et `ProjectSettings`).
3. Si le Hub signale une autre version d'éditeur, choisis celle que tu as installée.
4. Au premier lancement, Unity prépare le projet (quelques minutes), puis la scène `Assets/Scenes/Zak.unity` se crée et s'ouvre toute seule.
5. Appuie sur **Play** (le triangle en haut).

Si la scène ne s'ouvre pas : menu **Zak > Créer ou réparer la scène du jeu**.

## Jouer dans l'éditeur

- Menu principal : **Distance libre** (les autres modes arrivent), **Paramètres** (volumes, sensibilité, graphismes, trajectoire prévue).
- Lancer : clique et tire vers le bas (comme une fronde), relâche. Tirer sur le côté oriente le lancer.
- Pilotage : pendant le vol, clique et glisse : gauche/droite pour tourner, vers le bas pour cabrer, vers le haut pour piquer. Les flèches du clavier marchent aussi.
- Les anneaux jaunes donnent un boost, les colonnes dorées font monter.

Pour essayer en format téléphone, dans l'onglet **Game**, choisis une résolution portrait (par exemple 1170x2532).

## Organisation du code (`Assets/Zak/Scripts`)

- `FlightPhysics.cs` : la physique du vol (portance, traînée, vent, colonnes d'air), reprise du prototype.
- `ZakGame.cs` : le déroulé (menu, lancer, vol, atterrissage, record), la caméra et l'interface.
- `WorldBuilder.cs` : formes et matériaux créés par code (sol, anneaux, avion).
- `GameSettings.cs` : réglages du joueur.
- `PointerInput.cs` : doigt, souris et clavier.

Les réglages principaux (vent maximum, nombre d'anneaux, caractéristiques de l'avion) se modifient dans l'Inspector, sur l'objet **Zak** de la scène.
