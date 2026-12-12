using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Matches a posted invoice to its source sales order.
/// </summary>
public sealed class PostedInvoicePage(EntityPage invoice)
{
    private ILocator Order => invoice.Field("Order No.", "Order Number", "N° commande", "Nº commande", "N° de commande");

    /// <summary>
    /// Checks the invoice identifier and its source order.
    /// </summary>
    public async Task VerifyAsync(string id, string order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(order);
        var actual = await invoice.NumberAsync();
        if (actual != id) throw new InvalidOperationException($"Expected invoice {id}, found {actual}");
        await SalesOrderPage.ExpectFieldAsync(Order, Ui.Exactly(order));
    }

    /// <summary>
    /// Checks up to ten visible invoice numbers against the exact source order.
    /// </summary>
    public async Task<string> FindAsync(string order)
    {
        // The selected row can omit the customer name. Use the invoice number link.
        var links = invoice.List.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(@"\bPS-INV\d+\b") });
        await links.First.WaitForAsync(new() { Timeout = 15000 });
        var ids = (await links.AllInnerTextsAsync()).Select(t => Regex.Match(t, @"\bPS-INV\d+\b").Value)
            .Where(id => id.Length > 0).Distinct().Take(10).ToArray();
        foreach (var id in ids)
        {
            await invoice.List.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(@"\b" + id + @"\b") }).ClickAsync();
            await invoice.Card.WaitForAsync();
            if (await SalesOrderPage.ReadAsync(Order) == order)
            {
                await VerifyAsync(id, order);
                return id;
            }
            await invoice.CloseCardAsync();
        }
        throw new InvalidOperationException($"No match for {order} among {ids.Length} visible invoices. Check posted invoices before retrying.");
    }
}
