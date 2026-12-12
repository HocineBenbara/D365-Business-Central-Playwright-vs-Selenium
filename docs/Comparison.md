# Playwright ou Selenium pour Business Central ?

**Français** · [English](Comparison.en.md) · [Accueil](../README.md)

**Pour cette suite, je privilégie Playwright.** Les formulaires de Business Central se chargent dans une iframe et certaines cellules changent de type au clic. Les locators de Playwright facilitent le suivi de ces changements. Avec Selenium, j’ai centralisé les attentes et le changement de contexte dans une classe commune. Ce choix repose sur la lisibilité du code et l’effort d’intégration. Les temps d’exécution restent à mesurer.

## Ce que les tests ont révélé

Les deux suites couvrent les [16 mêmes scénarios](Scenarios.md) en C# avec NUnit et le modèle Page Object. Trois situations rencontrées dans CRONUS Canada, Inc. illustrent les décisions prises.

| Situation | Playwright | Selenium |
|---|---|---|
| TC004 · Rechercher un client | Le locator du formulaire conserve le contexte de l’iframe avec `FrameLocator`. | Le pilote revient à la page principale puis entre dans l’iframe avec `SwitchTo().Frame()`. |
| TC008 · Saisir une ligne de vente | Le test clique sur la cellule en lecture seule, puis cible le champ modifiable avec un locator. | Le test clique sur la cellule et attend que le champ de la ligne devienne actif avec `WebDriverWait`. |
| TC010 et TC011 · Retrouver un document reporté | Deux objets de page distincts vérifient la livraison et la facture à partir du numéro de commande. | Un objet de page commun vérifie les deux types de documents. Ce regroupement réduit la duplication dans cette partie du projet. |

## Le cas le plus instructif

Lors de TC011, le test Playwright a échoué après la demande de facturation. La recherche par référence QA ne renvoyait aucune ligne. En ouvrant la facture dans Business Central, j’ai retrouvé le numéro de commande attendu. Relancer le scénario aurait pu créer une deuxième facture.

J’ai donc séparé la comptabilisation du contrôle. Les deux suites proposent `VerifyExistingInvoice` et `VerifyExistingShipment`. Ces tests en lecture seule vérifient le numéro du document et celui de sa commande source. Ils permettent de reprendre le diagnostic sans recréer la transaction. Les montants et les taxes restent hors du périmètre de ce contrôle.

## Résultats et limites

- **Playwright** — La suite standard a réussi dans CRONUS. Les contrôles séparés ont confirmé la livraison et la facture. Le parcours complet de TC010 et TC011 après correction reste à confirmer.
- **Selenium** — Les 31 tests techniques locaux et le contrôle vidéo ont réussi. La validation des scénarios sur CRONUS reste à documenter. [Détail des vérifications](Validation.md)
- **Vidéo** — Playwright enregistre directement en WebM. La version Selenium produit un MP4 via Chrome et FFmpeg, ce qui ajoute une dépendance à installer.

### Comment mesurer les performances

Depuis le dossier Selenium, lancer `./Compare.ps1 -Rounds 3` dans PowerShell avec la même configuration privée dans les deux projets. Le script alterne l’ordre de passage et désactive la vidéo, les pauses de démonstration et la réutilisation de session.

La comparaison porte sur la connexion, la déconnexion et les recherches de client, d’article et de fournisseur. Pour chaque scénario, conserver le taux de réussite de chaque outil et comparer les durées médianes des tours réussis des deux côtés. Les durées incluent la connexion et la préparation du navigateur. Aucune mesure comparative réelle n’est publiée à ce stade.
