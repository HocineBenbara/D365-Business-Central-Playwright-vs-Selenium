# Scénarios communs

**Français** · [English](Scenarios.en.md) · [Accueil](../README.md)

| Identifiant NUnit | Vérification principale | Comparatif automatique |
|---|---|---|
| `TC001_Login` | Connexion interactive et chargement des boutons de recherche et de compte | Oui |
| `TC002_Logout` | Déconnexion et confirmation Microsoft | Oui |
| `TC003_Create_Customer` | Création et recherche du client QA | Non |
| `TC004_Search_Customer` | Recherche du client configuré | Oui |
| `TC005_Edit_Customer` | Persistance de la nouvelle ville | Non |
| `TC006_Block_Customer` | Blocage du client QA sur Tous | Non |
| `TC007_Create_Sales_Order` | Création et réouverture de la commande | Non |
| `TC008_Add_Sales_Order_Line` | Article et quantité 1 après réouverture | Non |
| `TC009_Release_Sales_Order` | Libération puis réouverture au nettoyage | Non |
| `TC010_Ship_Order` | Report de la livraison et rapprochement de la commande | Non |
| `TC011_Invoice_Order` | Report de la livraison et de la facture, puis rapprochement de la facture | Non |
| `TC012_Create_Item` | Création de la fiche article | Non |
| `TC013_Search_Item` | Recherche du numéro article | Oui |
| `TC014_Edit_Item_Price` | Persistance du prix de vente 42 | Non |
| `TC015_Create_Vendor` | Création du fournisseur | Non |
| `TC016_Search_Vendor` | Recherche du fournisseur | Oui |

Les deux suites offrent aussi VerifyExistingShipment et VerifyExistingInvoice en lecture seule. Le nombre de tests techniques locaux diffère selon le moteur. Ils sont exclus du chronométrage.
