using System.Text.RegularExpressions;

namespace ERA.D365.Tests.Selenium.Pages;

/// <summary>
/// Maps logical English names to the labels used by French and English clients.
/// </summary>
internal static class Labels
{
    private static readonly Dictionary<string, string[]> French = new()
    {
        ["Customers"] = ["Clients"],
        ["Customer Card"] = ["Fiche client"],
        ["Vendors"] = ["Fournisseurs"],
        ["Vendor Card"] = ["Fiche fournisseur"],
        ["Items"] = ["Articles"],
        ["Item Card"] = ["Fiche article", "Fiche d\u0027article", "Fiche d’article"],
        ["Sales Orders"] = ["Documents de vente", "Commandes vente", "Commandes de vente"],
        ["Sales Order"] = ["Document de vente", "Commande vente", "Commande de vente"],
        ["Posted Sales Shipments"] = ["Livraisons ventes reportées", "Livraisons de ventes reportées", "Livraisons de vente reportées", "Livraisons vente enregistrées", "Expéditions de vente reportées", "Expéditions vente enregistrées", "Livraisons vente reportées"],
        ["Posted Sales Shipment"] = ["Livraison ventes reportée", "Livraison de vente reportée", "Livraison de ventes reportée", "Livraison vente enregistrée", "Expédition de vente reportée", "Expédition vente enregistrée", "Livraison vente reportée"],
        ["Posted Sales Invoices"] = ["Factures ventes reportées", "Factures de ventes reportées", "Factures vente enregistrées", "Factures de vente reportées", "Factures vente reportées"],
        ["Posted Sales Invoice"] = ["Fact. vente reportée", "Facture de vente reportée", "Facture ventes reportée", "Facture vente enregistrée", "Facture de vente reportée", "Facture vente reportée"],
        ["Name"] = ["Nom"],
        ["City"] = ["Ville"],
        ["Blocked"] = ["Bloqué", "Bloquée"],
        ["Unit Price"] = ["Prix unitaire", "Prix unitaire HT"],
        ["Customer Name"] = ["Sell-to Customer Name", "Nom du client", "Nom du client (débiteur)", "Nom client"],
        ["External Document No."] = ["N° document externe", "Nº document externe"],
        ["Status"] = ["État", "Statut"],
        ["No."] = ["N°", "Nº"],
        ["Quantity"] = ["Quantité"],
        ["Released"] = ["Libéré", "Libérée", "Lancé", "Lancée"],
        ["Open"] = ["Ouvert", "Ouverte"],
        ["All"] = ["Tous", "Tout"]
    };

    /// <summary>
    /// Returns the logical name followed by the French alternatives in lookup order.
    /// </summary>
    public static string[] Names(string label) => [label, .. French.GetValueOrDefault(label, [])];
    /// <summary>
    /// Creates an exact match across all supported labels for the requested fields.
    /// </summary>
    public static Regex Match(params string[] labels) => Ui.Exactly(labels.SelectMany(Names).Distinct().ToArray());
}
