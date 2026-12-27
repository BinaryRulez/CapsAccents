# Changelog

All notable changes to CapsAccents are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).
The section matching a version becomes the notes of its GitHub release.

## [1.1.0] - 2026-12-27

- Les mises à jour marchent comme dans les autres utilitaires BinaryRulez. Quand il y en a une, un clic sur la notification l'installe.
- Pas eu le temps de cliquer ? « Installer la mise à jour x.y.z » reste dans le menu du clic droit, à côté de « Rechercher une mise à jour ».
- Si la mise à jour a été retirée entre-temps, un message le dit et l'entrée disparaît du menu.

## [1.0.1] - 2026-12-06

Moins de faux positifs antivirus : l'application ne fait plus rien qui ressemble, de loin, à ce que font les logiciels malveillants.

### Modifié
- Le démarrage automatique, le raccourci du menu Démarrer et l'entrée « Applications installées » sont écrits
  par la copie installée (`%LOCALAPPDATA%\Programs\CapsAccents`), et non plus par le fichier téléchargé
  resté dans Téléchargements ou `%TEMP%`.
- Plus aucun appel WMI : l'ancienne version PowerShell n'est plus recherchée parmi les processus. Son démarrage
  automatique et ses fichiers sont toujours supprimés ; si elle tourne encore, un message invite à la quitter.
- La désinstallation n'utilise plus d'invite de commandes cachée (`cmd /c … rmdir`) : l'exe en cours
  d'exécution est simplement déplacé dans `%TEMP%`, nettoyé par Windows ou par la prochaine installation.
- Chaque release indique désormais le lien vers son analyse VirusTotal.

## [1.0.0] - 2026-12-06

First release as a standalone Windows app (it replaces the `MajAccents.ps1` PowerShell prototype).

### Added
- With Caps Lock on, **é è ç à ù** type **É È Ç À Ù** on AZERTY keyboards, like on a Mac.
- Mac-style number row (default, can be turned off in the menu): Caps Lock no longer turns
  `& " ' ( - _ ) =` into digits; Shift + key types the digits.
- "É" icon in the notification area, adapting to light and dark taskbars, translucent when suspended.
- Menu: state (Active / Suspended), Suspend / Resume, Mac-style option, language, check for updates,
  link to the project, Quit (also removes CapsAccents from startup).
- English and French interface: Windows language by default, can be changed from the menu.
- Single self-installing `CapsAccents.exe`: per-user install (no admin rights), starts with Windows,
  Start menu shortcut, entry in Settings › Apps › Installed apps with a clean uninstaller.
- One-line install and update: `irm https://raw.githubusercontent.com/BinaryRulez/CapsAccents/main/install.ps1 | iex`.
- Update from the tray menu, with SHA-256 verification of the download.
- Automatic removal of the previous PowerShell version (startup entry, running instance, files).
