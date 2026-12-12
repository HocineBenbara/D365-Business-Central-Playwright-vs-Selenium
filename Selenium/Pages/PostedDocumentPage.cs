using System.Text.RegularExpressions;
namespace ERA.D365.Tests.Selenium.Pages;

/// <summary>
/// Checks the document number and source order on posted invoices and shipments.
/// </summary>
public sealed class PostedDocumentPage(Ui ui, EntityPage page, bool invoice)
{
    private string Order() => Ui.Read(page.Field("Order No.", "Order Number", "N° commande", "Nº commande", "N° de commande"));
    /// <summary>
    /// Checks both the posted document number and the original sales order.
    /// </summary>
    public void Verify(string id, string order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(order);
        Assert.That(page.Number(), Is.EqualTo(id));
        Assert.That(Order(), Is.EqualTo(order));
    }
    /// <summary>
    /// Inspects up to ten visible documents for a matching source order.
    /// </summary>
    public string Find(string order)
    {
        var pattern = new Regex(invoice ? @"\bPS-INV\d+\b" : @"\bS-SHPT\d+\b");
        _ = ui.Get(Ui.ActionsCss, pattern, page.List);
        var rendered = ((IJavaScriptExecutor)ui.Driver).ExecuteScript(
            "return arguments[0].innerText;", page.List)?.ToString() ?? "";
        var ids = pattern.Matches(rendered).Select(m => m.Value).Distinct().Take(10).ToArray();
        foreach (var id in ids)
        {
            ui.Click(ui.Get(Ui.ActionsCss, EntityPage.Token(id), page.List));
            _ = page.Card;
            ui.Dismiss();
            if (Order() == order) { Verify(id, order); return id; }
            page.Close();
        }
        throw new InvalidOperationException($"No confirmed document in {ids.Length} candidates for {order}. Check before retrying.");
    }
}
