# Selenium WebDriver · CRONUS Canada

**Français** · [English](README.en.md) · [Accueil](../README.md)

Le fichier [README principal](../README.md) décrit l’installation et la comparaison. Toutes les commandes suivantes sont à lancer depuis le dossier Selenium.

## Architecture

- Tests/BaseTest.cs crée une session Chrome, collecte les preuves et gère le nettoyage.
- Pages/Ui.cs centralise les attentes WebDriverWait, les contextes iframe et les interactions Selenium. Un script DOM lit les libellés des contrôles en une seule requête. Les saisies et clics utilisent WebDriver.
- Pages/LoginPage.cs gère les pages Microsoft et vérifie l’origine avant la saisie.
- Pages/RoleCenterPage.cs contrôle la société et ouvre les listes. EntityPage gère les fiches.
- SalesOrderPage et PostedDocumentPage s’occupent des lignes, du report et du rapprochement.
- Helpers/Video.cs échantillonne la fenêtre Chrome via son protocole de débogage local et envoie les images à FFmpeg. Ce procédé diffère de la vidéo native Playwright.

## Réglages

selenium.runsettings active la fenêtre Chrome et une pause de 500 ms avant les principales interactions. La capture du navigateur cible 1920 × 1080. Les sorties HTML, PNG, MP4 et records.txt se trouvent dans Test_Results. D365_VIDEO accepte always, failures ou off. En mode failures, l’enregistrement des succès est supprimé après le test. Pour un chemin personnalisé, définir FFMPEG_PATH avec le chemin de ffmpeg.exe. CHROME_BINARY et CHROMEDRIVER_DIR permettent de préciser le navigateur et le dossier du pilote. Ne pas utiliser un navigateur différent de Chrome stable pour la comparaison.

D365_REUSE_AUTH=true emploie un profil Chrome dédié dans .auth pour les tests métier. Garder false pour les mesures. Les tests d’authentification ouvrent un profil neuf. Conserver les profils et les preuves brutes en privé.

## Exécution ciblée

```powershell
dotnet test --settings selenium.runsettings --filter "TestCategory=Authentication"
dotnet test --settings selenium.runsettings --filter "Name=TC004_Search_Customer|Name=TC013_Search_Item|Name=TC016_Search_Vendor"
```

Les tests d’écriture nécessitent D365_ALLOW_MUTATION=true et une adresse explicite de la forme https://businesscentral.dynamics.com/GUID-DU-TENANT/Production sans paramètres. La société doit être CRONUS Canada, Inc. Garder D365_ALLOW_POSTING=false pour les créations et modifications ordinaires. Commencer par TC003 sur les données de démonstration uniquement.

```powershell
dotnet test --settings selenium.runsettings --filter "Name=TC003_Create_Customer"
```

Contrôler le journal de suppression avant de poursuivre. Le nettoyage refuse une fiche dont le marqueur ne correspond pas. Une erreur avant marquage ou une confirmation ambiguë peut laisser une fiche. Il faut alors contrôler manuellement son identité dans le journal et dans CRONUS.

TC010 et TC011 sont explicites et nécessitent aussi D365_ALLOW_POSTING=true. Chaque lancement peut créer des documents permanents. TC011 crée sa propre commande, l’expédie et la facture. Dès la demande de report, le test ne supprime plus la commande. En cas d’échec, vérifier le document existant avant toute nouvelle tentative. La recherche automatique inspecte au maximum dix documents visibles aux formats S-SHPT ou PS-INV.

## Vérifier des documents existants sans nouvelle comptabilisation

Définir D365_SHIPMENT_NO et D365_SHIPMENT_ORDER_NO pour la livraison, ou D365_INVOICE_NO et D365_INVOICE_ORDER_NO pour la facture. Le contrôle vérifie le rattachement à la commande et le numéro du document. Les taxes et montants ne sont pas contrôlés.

```powershell
dotnet test --settings selenium.runsettings --filter "Name=VerifyExistingShipment"
dotnet test --settings selenium.runsettings --filter "Name=VerifyExistingInvoice"
```
