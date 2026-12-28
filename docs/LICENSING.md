# Licence et conformité

> Mis à jour le 28/12/2026. Le texte qui fait foi est [LICENSE](../LICENSE). Ce document aide à rester en
> règle ; ce n'est pas un avis juridique.

## 1. Licence de 36VLCReSkin

Propriétaire, tous droits réservés, depuis le 28/12/2026.

| | Permis sans demander | Demande un accord écrit |
|---|---|---|
| Versions publiées | les télécharger, les utiliser gratuitement pour soi | les modifier, les redistribuer, les vendre |
| Code source | le lire sur GitHub | le réutiliser, l'adapter, en tirer un autre logiciel |

Le dépôt est public : les conditions de GitHub permettent à ses utilisateurs de le voir et de le dupliquer
(« fork ») sur GitHub. Cela ne leur donne aucun autre droit.

## 2. Historique

| Versions | Licence |
|---|---|
| 1.0.0 et 1.1.0 | MIT, définitivement : ce droit ne se reprend pas |
| suivantes | propriétaire ([LICENSE](../LICENSE)) |

## 3. Composants tiers

Liste complète : [NOTICE.md](../NOTICE.md).

| Licence | Composants | Compatible avec une licence propriétaire ? | À respecter |
|---|---|---|---|
| LGPL 2.1 ou ultérieure | libVLC, appelée mais jamais distribuée | oui | ne pas inclure les fichiers de VLC dans le zip |

## 4. Avant chaque version

1. Vérifier que le zip ne contient que `36VLCReSkin.exe`, `LICENSE` et `LISEZ-MOI.md`.
2. Refuser toute nouvelle dépendance GPL ou AGPL ; une bibliothèque LGPL doit rester remplaçable par l'utilisateur.
