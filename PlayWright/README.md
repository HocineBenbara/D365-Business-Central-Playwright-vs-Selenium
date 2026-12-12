# V5.10 — Business Central / CRONUS Canada

**Français** · [English](README.en.md) · [Accueil](../README.md)

## Mise à jour de la V5

Décompresser dans un dossier distinct. Pour conserver le projet déjà installé, remplacer uniquement Pages et Tests par les dossiers fournis, en incluant Pages/Labels.cs. Garder les sauvegardes hors du projet pour éviter les doublons C#. Le fichier .env local reste privé. Remplacer D365_ITEM_NO=1000 par D365_ITEM_NO=1936-S. Le stock affiché lors du contrôle était de 81 unités. Vérifier sa disponibilité au magasin utilisé avant toute expédition.

En installation indépendante, copier .env.example en .env puis renseigner les identifiants localement. Le projet utilise .NET 9 et Playwright.NUnit 1.55.0. Exécuter dotnet build. Si Chromium 1187 est absent, exécuter depuis PowerShell la commande suivante.

~~~powershell
powershell.exe -File .\bin\Debug\net9.0\playwright.ps1 install chromium
~~~

## Vérifications conseillées

~~~powershell
dotnet test --settings playwright.runsettings --filter "Name=TC004_Search_Customer"
dotnet test --settings playwright.runsettings --filter "TestCategory=ReadOnly"
dotnet test --settings playwright.runsettings --filter "TestCategory=Authentication"
dotnet test --settings playwright.runsettings --filter "TestCategory=Unit|TestCategory=UiContract|TestCategory=PortfolioCheck"
~~~

## Couverture et limites

- TC001 et TC002 reprennent la connexion et le message « You signed out of your account ».
- TC004, TC013 et TC016 recherchent des lignes existantes. La navigation utilise les raccourcis du tableau de bord quand ils sont visibles. Sinon la recherche globale essaie la langue des menus métier, puis les autres noms possibles. Le formulaire utilise les mêmes alias.
- TC003, TC005, TC006, TC012, TC014 et TC015 passent par les fiches bilingues. Les codes des modèles restent inchangés. Les dialogues, les champs obligatoires et les droits peuvent dépendre du profil.
- TC007 à TC009 utilisent Documents de vente, Document de vente, Lignes, le titre de commande, le champ État et le menu Accueil. Les marqueurs QA_ et numéros sont consignés dans Test_Results. Une erreur avant le marquage peut laisser une fiche. Vérifier le journal avant toute reprise. Le nettoyage refuse les fiches dont le marqueur ne correspond pas.
- TC010 et TC011 sont explicites. Les libellés des pages après report et des boîtes de dialogue restent à confirmer dans CRONUS. TC011 crée une autre commande avec expédition et facture. Après une tentative de report, contrôler les documents même si le test échoue. Aucune annulation automatique.
- Les modifications nécessitent une URL explicite https://businesscentral.dynamics.com/TENANT_GUID/Production avec le véritable GUID, D365_ALLOW_MUTATION=true et la société de démonstration dédiée. Le report exige aussi D365_ALLOW_POSTING=true. L’exemple désactive ces deux options. Les variables PowerShell priment sur .env. Pour tester le nettoyage, commencer par le filtre Name=TC003_Create_Customer.
- Verification.txt distingue les tests locaux des scénarios simplement découverts par NUnit. Les vérifications dans Chrome se sont limitées à des consultations. Aucun lancement de la suite connectée sur le poste Windows.

[Guide de vérification de facture](CORRECTIF.md)
