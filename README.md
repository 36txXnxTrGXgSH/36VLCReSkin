# 36VLCReSkin

Une interface légère, transparente et tactile pour **VLC**, sous Windows 10 et 11.
36VLCReSkin utilise le moteur du VLC déjà installé sur votre PC : mêmes formats, autre allure.
VLC n'est ni modifié ni remplacé.

👉 **Page de présentation : https://36txxnxtrgxgsh.github.io/36VLCReSkin/**

![36VLCReSkin en fenêtre : barre fondue en bas de la vidéo](docs/images/01-fenetre.png)

> Projet indépendant, sans lien avec VideoLAN. VLC est une marque de VideoLAN.

## Installer

1. Installez [VLC 3 en 64 bits](https://www.videolan.org/vlc/), si ce n'est pas déjà fait.
2. Téléchargez `36VLCReSkin-<version>.zip` dans les [Releases](https://github.com/36txXnxTrGXgSH/36VLCReSkin/releases/latest) et décompressez-le où vous voulez.
3. Lancez `36VLCReSkin.exe`, puis glissez une vidéo dans la fenêtre.

L'exécutable n'est pas signé : au premier lancement, Windows peut afficher « Windows a protégé
votre ordinateur » → *Informations complémentaires* → *Exécuter quand même*.

### Et si VLC est installé ailleurs que dans « Program Files » ?

Il est retrouvé tout seul : l'installateur de VLC note son dossier dans le registre de Windows, et
36VLCReSkin le lit. Dans l'ordre, il regarde :

1. le dossier que vous avez choisi à la main une fois précédente ;
2. un dossier `vlc` placé à côté de `36VLCReSkin.exe` ;
3. le registre : dossier d'installation, chemin de `vlc.exe`, programme associé aux vidéos ;
4. `Program Files\VideoLAN\VLC`.

Un VLC **portable** ne s'inscrit nulle part. S'il est introuvable, une fenêtre vous demande où est
`vlc.exe`, et retient la réponse. Elle explique aussi si le VLC trouvé est en 32 bits ou d'une autre version.

## Utiliser

- **En fenêtre** : barre fondue en bas de la vidéo.
- **Agrandi ou plein écran** : barre flottante. Attrapez-la entre deux boutons pour la déplacer.
- **Alt** ou clic droit : le menu complet.
- **Plusieurs vidéos à la fois** : sélectionnez-les et ouvrez-les, la première démarre et les autres suivent dans la liste de lecture. Une vidéo ouverte plus tard rejoint la même fenêtre.
- **Molette** : volume sur la vidéo, avance et recul sur la barre du bas.
- **Ctrl+P** : boutons de chaque barre, ordre, couleur, opacité.
- **Ctrl+E** : égaliseur, image, décalage du son et des sous-titres.
- Tous les raccourcis : *Aide > Raccourcis clavier*.

### Écran tactile

| Geste | Effet |
|---|---|
| Glisser à droite ou à gauche | Avancer, reculer |
| Glisser en hauteur, côté droit | Volume |
| Glisser en hauteur, côté gauche | Luminosité de l'écran, ou de l'image si l'écran ne se règle pas depuis Windows |
| Toucher au centre | Lecture / pause |
| Toucher sur un côté | Afficher ou masquer la barre |
| Toucher 2 fois | Plein écran |
| Maintenir | Lecture 2× |
| Toucher à 2 doigts, côté droit / gauche | Sous-titres suivants / piste audio suivante |
| Écarter / pincer | Remplir l'écran / image entière |

### Ouvrir les vidéos par double-clic

Au premier lancement, ou dans *Outils > Paramètres*, 36VLCReSkin s'inscrit auprès de Windows et ouvre
la page où choisir chaque format. « Retirer 36VLCReSkin » annule l'inscription. Sans fenêtre :
`36VLCReSkin.exe --declarer` ou `--retirer`.

## Sécurité et vie privée

- **Pas de compte, pas de statistiques, pas de mise à jour automatique.** Le lecteur ne se connecte à internet que si vous ouvrez une adresse (Ctrl+N) ou une liste de lecture qui en contient une.
- **Sans droits administrateur.** Il n'écrit que `reglages.json` et, en cas d'erreur, `erreurs.log`, à côté de l'exe (ou dans `%APPDATA%\36VLCReSkin` si ce dossier est protégé), plus l'inscription des formats si vous la demandez.
- **Bibliothèques chargées par chemin complet** : une fausse DLL posée à côté d'une vidéo n'est pas chargée.
- **Adresses limitées aux flux courants** (http, https, rtsp, rtmp, ftp…). Celles qui filment l'écran ou la webcam sont refusées.
- **Scripts Lua de VLC désactivés** : ils servent surtout à lire des pages web comme YouTube, ce que 36VLCReSkin ne fait donc pas.

Le décodage des vidéos est fait par VLC : **gardez VLC à jour**, c'est là que se corrigent ses failles.

## Compiler

```powershell
.\compiler.ps1
```

Rien à installer : le script utilise le compilateur C# fourni avec Windows. Fermez le lecteur avant.

| Fichier | Rôle |
|---|---|
| `src\Vlc.cs` | recherche de VLC, moteur |
| `src\Fenetre.cs` | fenêtre, clavier, souris |
| `src\Instance.cs` | fenêtre unique : regroupe les vidéos ouvertes ensemble |
| `src\Calques.cs` | barres transparentes |
| `src\Tactile.cs` | gestes, luminosité |
| `src\Dialogues.cs` | menus, réglages |
| `src\Associations.cs` | formats par défaut |
| `src\styles.xaml` | apparence |

### Pièges rencontrés

- WPF ne peut rien dessiner par-dessus la surface de VLC : les barres sont des fenêtres transparentes qui suivent la principale.
- Arrêter une lecture depuis le fil de l'interface peut bloquer : les commandes passent par un fil séparé (`Moteur.Faire`).
- VLC doit ignorer la souris et le clavier (`set_mouse_input(0)`), sinon la fenêtre ne reçoit pas les clics.
- Dans une fenêtre transparente, un pixel d'opacité 0 laisse passer le clic : les zones cliquables ont une opacité de 1/255.
- Windows réserve à l'utilisateur le choix des applications par défaut : un programme peut s'inscrire dans la liste, pas se choisir lui-même.
- Le compilateur de Windows s'arrête à C# 5 : pas de `$"..."` ni de `?.`.

## Licence

**Logiciel propriétaire, tous droits réservés** : voir [LICENSE](LICENSE). L'utilisation personnelle et
gratuite des versions publiées est autorisée ; modifier, redistribuer ou vendre l'application ou son code
demande l'accord écrit de l'auteur. Les versions 1.0.0 et 1.1.0 restent sous licence MIT.

VLC n'est pas fourni avec ce projet ; libVLC est sous licence LGPL 2.1 ou ultérieure ([NOTICE.md](NOTICE.md)).

Réalisé avec Claude.
