# Business Central · Playwright vs Selenium

**Français** · [English](README.en.md)

Deux suites C# indépendantes pour Microsoft Dynamics 365 Business Central, avec NUnit et .NET 9. Le projet Playwright V5.10 fourni sert de référence. Le projet Selenium emploie ChromeDriver, des attentes explicites et les mêmes noms de scénarios. L’interface ciblée est celle de CRONUS Canada, Inc. en français canadien ou en anglais.

[Plan des scénarios](docs/Scenarios.md) · [Résultats de validation](docs/Validation.md) · [Playwright](Playwright/README.md) · [Selenium](Selenium/README.md)

## Démarrer sous Windows

Installer le SDK .NET 9 et Google Chrome. Selenium Manager cherche le pilote compatible au premier lancement. Un accès réseau est nécessaire pour restaurer les packages et récupérer le pilote. Sous PowerShell, partir du dossier qui contient ce README.

```powershell
Set-Location .\Selenium
dotnet build
dotnet test --settings selenium.runsettings --filter "TestCategory=Unit|TestCategory=UiContract"
```

Cette étape utilise uniquement des pages locales. Pour les vidéos, installer FFmpeg avec libx264 et le rendre accessible dans le PATH. Tester la vidéo séparément.

```powershell
ffmpeg -version
dotnet test --settings selenium.runsettings --filter "Name=VideoSmoke"
```

Le fichier de contrôle est Test_Results/smoke.mp4. Sans FFmpeg, définir D365_VIDEO=off dans le fichier .env pour les tests connectés.

## Premier test connecté

Depuis Selenium, copier le fichier privé déjà utilisé par Playwright. Adapter le chemin si nécessaire. Garder le fichier .env hors de Git.

```powershell
Copy-Item 'D:\Projet\Era\ERA-D365-V5-UI\.env' .\.env
$env:D365_ALLOW_MUTATION = 'false'
$env:D365_ALLOW_POSTING = 'false'
$env:D365_REUSE_AUTH = 'false'
dotnet test --settings selenium.runsettings --filter "Name=TC001_Login"
```

Sans fichier existant, copier .env.example vers .env puis compléter les identifiants localement. Les variables PowerShell ont priorité. Laisser la fenêtre Chrome ouverte si Microsoft demande une confirmation interactive. Ne pas partager les enregistrements bruts des connexions.

## Rapport comparatif

[Playwright vs Selenium sur Dynamics 365 Business Central](docs/Comparison.md)

## 🎬 Démonstrations vidéo

Découvrez les 14 scénarios de tests automatisés exécutés avec
Playwright dans Microsoft Dynamics 365 Business Central.

[▶ Consulter les vidéos d'exécution des tests Playwright](Playwright/Videos/)

## Comparer les deux suites

Depuis Selenium, donner aux deux projets la même configuration privée. Le script vérifie que les deux fichiers sont identiques. Des variables d’environnement seules conviennent aussi si les deux fichiers sont absents.

```powershell
Copy-Item .\.env ..\Playwright\.env
.\Compare.ps1 -Rounds 1 -SearchOnly
.\Compare.ps1 -Rounds 3
```

Pour garder le projet Playwright déjà installé, remplacer la dernière commande par la suivante.

```powershell
.\Compare.ps1 -Playwright 'D:\Projet\Era\ERA-D365-V5-UI' -Rounds 3
```

Le script utilise Chrome installé, en mode visible, en série. Il désactive les vidéos, les pauses de démonstration, la réutilisation de session et les écritures métier dans le processus, puis restaure les variables. Les paramètres originaux restent intacts. Il alterne l’ordre de passage à chaque tour. Chaque suite démarre une nouvelle connexion pour chaque scénario. Trois tours complets représentent 30 exécutions. Si Microsoft limite les connexions, interrompre la campagne.

Les résultats sont dans Selenium/Test_Results/Comparison, sous un dossier daté.

- runs.csv contient une ligne par test, moteur et tour.
- summary.csv donne les réussites, les totaux et les médianes en millisecondes. PW désigne Playwright et SE désigne Selenium.
- Pairs compte les tours réussis des deux côtés. Une médiane vide signifie qu’aucune paire exploitable n’existe.
- Les fichiers TRX permettent de diagnostiquer les écarts.

Les durées NUnit incluent la connexion, le navigateur, les captures et le nettoyage de chaque test. Le cycle de vie du navigateur diffère entre les frameworks. Le résultat mesure ces deux implémentations dans cet environnement. Pour le portfolio, indiquer machine, réseau, versions, langue, nombre de tours, résultats et limites. Éviter de généraliser à partir d’un seul passage.

## Périmètre et preuves

Consulter [le plan des scénarios](docs/Scenarios.md), [les vérifications locales](docs/Validation.md) et [le guide Selenium](Selenium/README.md). Aucun identifiant de connexion n’est inclus. Les fichiers Playwright historiques concernent des exécutions précédentes. Ne pas présenter ces résultats comme ceux du comparatif.
