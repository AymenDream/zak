# Zak

Jeu mobile 3D d'arcade, jouable à une main : on plie un avion en papier, on le lance, on se sert du vent pour le diriger et on essaie de battre son record.

Progression par ligues : papier, puis meilleur papier, puis d'autres matériaux, jusqu'à la ligue « Pro Max » (avion de ligne, fusée). Le classement décide de la montée de ligue. Mode hors ligne contre des bots et mode en ligne contre de vrais joueurs.

Plateforme visée : iOS (pour l'instant).

## Contenu

- `unity/` : le vrai jeu, projet Unity 6. Voir [unity/README.md](unity/README.md) pour l'ouvrir.
- `prototype/` : prototype jouable dans le navigateur (Three.js).
  - `index.html` : la page du jeu (lancer, vent, caméra, interface).
  - `fold.js` : le pliage de l'avion.
  - `league.js` : les ligues et la progression.
  - `sound.js` : les sons.

## Lancer le prototype

Ouvrir `prototype/index.html` dans un navigateur (une connexion internet est nécessaire pour charger Three.js).
Pour tester sur téléphone, servir le dossier avec un petit serveur local, par exemple :

```
cd prototype
python3 -m http.server 8000
```

puis ouvrir `http://<adresse-du-pc>:8000` sur le téléphone, sur le même Wi-Fi.
