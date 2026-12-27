<p align="center">
  <img src="assets/icon-256.png" width="96" alt="Icône CapsAccents">
</p>

<h1 align="center">CapsAccents</h1>

<p align="center">
  <b>Verr. Maj + é → É</b> sur les claviers AZERTY sous Windows, comme sur Mac.<br>
  <a href="https://github.com/BinaryRulez/CapsAccents/actions/workflows/build.yml"><img src="https://github.com/BinaryRulez/CapsAccents/actions/workflows/build.yml/badge.svg" alt="Build"></a>
  <a href="https://github.com/BinaryRulez/CapsAccents/releases/latest"><img src="https://img.shields.io/github/v/release/BinaryRulez/CapsAccents" alt="Dernière version"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/BinaryRulez/CapsAccents" alt="Licence MIT"></a>
</p>

> **Alt+0201. Alt+0200. Alt+0199.** Si ces nombres vous disent quelque chose, vous avez déjà perdu
> trop de temps à écrire « ÉCOLE », « À BIENTÔT » ou « ÇA SUFFIT » en majuscules.
> CapsAccents rend votre pavé numérique à sa vocation première : la comptabilité.

*🇬🇧 Caps Lock + é → É on Windows AZERTY keyboards, like on a Mac. The app speaks English and French.*

Sur un clavier AZERTY, Windows a décidé que Verr. Maj servirait surtout à taper des chiffres. Résultat :
avec Verr. Maj, **é** donne **2**, et **É** reste un mythe. Les Mac, eux, savent faire ça depuis toujours,
et ils ne se privent pas de le rappeler.

CapsAccents corrige ce petit scandale national. C'est une minuscule application (~75 Ko, aucune
dépendance, aucun droit administrateur) qui se loge près de l'horloge et n'intervient que quand
Verr. Maj est enclenché. Le reste du temps, elle se fait oublier.

## Installation

**En une commande** (PowerShell, sans droits admin). C'est aussi comme ça qu'on met à jour :

```powershell
irm https://raw.githubusercontent.com/BinaryRulez/CapsAccents/main/install.ps1 | iex
```

**Ou** téléchargez `CapsAccents.exe` depuis la [dernière version](https://github.com/BinaryRulez/CapsAccents/releases/latest)
et double-cliquez dessus. Il s'installe tout seul pour votre compte, démarre avec Windows et apparaît
dans *Paramètres › Applications › Applications installées*. Le fichier téléchargé peut ensuite partir
à la corbeille, sa mission est accomplie.

> L'exe n'est pas signé (un certificat de signature coûte plus cher que tous les accents de la langue
> française réunis). Téléchargé depuis un navigateur, il peut donc déclencher SmartScreen :
> *Informations complémentaires › Exécuter quand même*. La commande PowerShell n'a pas ce problème.

## Ce que ça change

Avec **Verr. Maj enclenché** :

| Touche | Windows tout seul | Avec CapsAccents |
|---|---|---|
| `é` `è` `ç` `à` `ù` | `2` `7` `9` `0` `%` | **`É` `È` `Ç` `À` `Ù`** |
| `&` `"` `'` `(` `-` `_` `)` `=` | `1` `3` `4` `5` `6` `8` `°` `+` | inchangées ¹ |
| Maj + rangée du haut | `&` `é` `"` … | `1` `2` `3` … ¹ |
| `^` ou `¨` puis une lettre | `Ê` `Â` `Î` `Ô` `Û` `Ë` `Ï` `Ü` | pareil (ça marchait déjà, on n'y touche pas) |
| Lettres, raccourcis Ctrl / Alt / Win, AltGr | | aucun changement |

¹ *Rangée du haut façon Mac*, activée par défaut. Désactivez-la dans le menu si vous tenez à garder
les chiffres sur `&` `"` `'` `(`… et ne corriger que `é è ç à ù`.

CapsAccents demande à Windows ce que tape chaque touche plutôt que de deviner : il se comporte donc
correctement avec l'AZERTY belge et laisse les autres dispositions tranquilles.

## Le menu

Clic droit sur l'icône **É** près de l'horloge. Sous Windows 11, elle se cache d'abord derrière la petite
flèche `^` : faites-la glisser sur la barre des tâches, elle le mérite.

| Élément | |
|---|---|
| **Actif** / **Suspendu** | l'état actuel (l'icône devient translucide quand elle fait la sieste) |
| **Suspendre** / **Réactiver** | retrouver temporairement le comportement Windows d'origine |
| **Verr. Maj laisse & " ' ( inchangés (comme sur Mac)** | l'option ci-dessus |
| **Langue** | Automatique (langue de Windows), English, Français |
| **Rechercher une mise à jour** | si une version plus récente existe, un clic sur la notification la télécharge, la vérifie (SHA-256) et l'installe |
| **Installer la mise à jour x.y.z** | la même chose plus tard ; présent seulement quand une mise à jour a été trouvée |
| **CapsAccents x.y.z sur GitHub** | cette page |
| **Quitter** | arrête CapsAccents **et le retire du démarrage**. Relancez-le depuis le menu Démarrer pour le retrouver |

## Désinstallation

On ne vous retient pas (enfin, un peu quand même) : *Paramètres › Applications › Applications installées
› CapsAccents › Désinstaller*, ou :

```powershell
& "$env:LOCALAPPDATA\Programs\CapsAccents\CapsAccents.exe" --uninstall
```

Tout part : l'application, le démarrage automatique, le raccourci, les réglages et les fichiers.
Vos Alt+0201 vous attendent là où vous les aviez laissés.

## Bon à savoir

- **Vie privée** – CapsAccents utilise un crochet clavier, mais ne regarde que la rangée du haut et `ù`,
  seulement quand Verr. Maj est enclenché, et n'enregistre ni n'envoie rien. Il ne se connecte à Internet
  que quand vous cliquez sur *Rechercher une mise à jour*.
- **Fenêtres administrateur** – Windows interdit à une application normale de taper dans une fenêtre
  lancée en administrateur : là, Verr. Maj garde son comportement habituel.
- **Prérequis** – Windows 10 (1903 ou plus récent) ou Windows 11, avec le .NET Framework 4.8 déjà fourni
  par Windows. Rien d'autre à installer.
- **Diagnostic** – les étapes d'installation, de mise à jour et de désinstallation sont notées dans
  `%TEMP%\CapsAccents.log`. Jamais les frappes.
- **Ancienne version** – si le prototype PowerShell `MajAccents.ps1` tourne encore, il est arrêté et
  supprimé automatiquement à l'installation.

## Et les antivirus ?

Chaque release donne le lien vers son analyse **VirusTotal** (en bas des notes de version). Spoiler :
une poignée de moteurs sur près de 70 lèvent un sourcil, avec des noms aussi précis que `Backdoor.Gen`
ou `MSIL_Heur.A`.

Rien de personnel : un petit exe tout neuf, non signé, qui écoute le clavier et démarre avec Windows,
c'est exactement le portrait-robot que leurs heuristiques ont appris à soupçonner. CapsAccents coche
toutes les cases… pour la bonne cause. La version 1.0.1 a déjà retiré tout ce qui ressemblait de près
ou de loin à des manières de logiciel malveillant (WMI, auto-suppression via `cmd`, écriture du démarrage
automatique depuis Téléchargements) ; ce qui reste, c'est le cœur du métier, et on ne va pas maquiller
le code pour passer sous les radars.

La suite logique : faire signer l'exe (programme gratuit [SignPath Foundation](https://signpath.org) pour
les projets open source) et signaler les faux positifs aux éditeurs concernés. Et le code est entièrement
ici, lisible par n'importe qui, antivirus compris.

## Ligne de commande

| | |
|---|---|
| `CapsAccents.exe` | installe / met à jour (copie téléchargée) ou démarre (copie installée) |
| `CapsAccents.exe --install [--quiet]` | force l'installation ou la mise à jour, sans fenêtre avec `--quiet` |
| `CapsAccents.exe --register` | appelé par l'installation sur la copie installée (démarrage, menu Démarrer, Applications installées) |
| `CapsAccents.exe --uninstall [--quiet]` | désinstalle |
| `CapsAccents.exe --self-test rapport.txt` | lance les vérifications intégrées (utilisé par la CI) |

## Développement

```
src/CapsAccents/
├── Program.cs                  point d'entrée, ligne de commande
├── AppInfo.cs                  noms, chemins, clés de registre
├── Core/
│   ├── CapsLockTransformer.cs  ce qu'une touche doit taper avec Verr. Maj (logique pure, testable)
│   ├── KeyboardHook.cs         crochet clavier bas niveau + SendInput
│   ├── Settings.cs             HKCU\Software\BinaryRulez\CapsAccents
│   ├── SingleInstance.cs       une seule instance par session, signaux quitter / afficher
│   ├── SelfTest.cs             --self-test (tourne sur la vraie disposition AZERTY dans la CI)
│   └── Log.cs
├── UI/                         icône, menu, boîtes de dialogue
├── Setup/                      installation, désinstallation, mises à jour, nettoyage de l'ancienne version
├── Localization/Strings.cs     textes anglais et français
└── Native/                     déclarations Win32, raccourci du menu Démarrer
```

Compilation (Windows, SDK .NET 8 ou plus, rien d'autre) :

```powershell
dotnet build src/CapsAccents/CapsAccents.csproj -c Release
```

L'exe cible le .NET Framework 4.8, livré avec Windows : le résultat tient en un seul petit fichier.
`tools/generate-icon.py` régénère `assets/CapsAccents.ico`.

### Intégration continue et publication

[`.github/workflows/build.yml`](.github/workflows/build.yml) tourne à chaque push et pull request sur une
machine Windows : compilation (le moindre avertissement est une erreur), `--self-test` sur la vraie
disposition AZERTY, puis un cycle complet installation → réinstallation → désinstallation.

**Pour publier une version :** augmentez `<Version>` dans `src/CapsAccents/CapsAccents.csproj`, ajoutez
une section au [CHANGELOG.md](CHANGELOG.md) et poussez sur `main`. Si la compilation passe et que le tag
`v<version>` n'existe pas encore, le workflow crée le tag et la release GitHub (`CapsAccents.exe`,
`install.ps1`, `SHA256SUMS.txt`), avec la section du changelog comme notes de version.

## Licence

[MIT](LICENSE) © 2026 BinaryRulez. Faites-en ce que vous voulez, mais avec les accents.
