using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Matches a posted shipment to its source sales order.
/// </summary>
public sealed class PostedShipmentPage(EntityPage shipment)
{
    private ILocator Order => shipment.Field("Order No.", "Order Number", "N° commande",
        "Nº commande", "N° de commande", "Nº de commande");

    /// <summary>
    /// Checks the shipment identifier and its source order.
    /// </summary>
    public async Task VerifyAsync(string shipmentNo, string orderNo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNo);
        ArgumentException.ThrowIfNullOrWhiteSpace(shipmentNo);
        var actual = await shipment.NumberAsync();
        if (actual != shipmentNo)
            throw new InvalidOperationException($"Expected shipment {shipmentNo}, found {actual}");
        await SalesOrderPage.ExpectFieldAsync(Order, Ui.Exactly(orderNo));
    }

    // Inspect visible CRONUS shipments only. A customer match alone never passes.
    /// <summary>
    /// Checks up to ten visible shipment candidates against the exact source order.
    /// </summary>
    public async Task<string> FindAsync(string customer, string orderNo)
    {
        var rows = shipment.List.GetByRole(AriaRole.Row).Filter(new() { HasText = customer });
        await rows.First.WaitForAsync(new() { Timeout = 12000 });
        var numbers = (await rows.AllInnerTextsAsync())
            .SelectMany(text => Regex.Matches(text, @"\bS-SHPT\d+\b").Select(m => m.Value))
            .Distinct().Take(10).ToArray();
        foreach (var id in numbers)
        {
            var cell = shipment.Record(id);
            await cell.DblClickAsync();
            await shipment.Card.WaitForAsync();
            var source = await SalesOrderPage.ReadAsync(Order);
            if (source == orderNo)
            {
                await VerifyAsync(id, orderNo);
                return id;
            }
            await shipment.CloseCardAsync();
        }
        throw new InvalidOperationException($"No confirmed shipment for {orderNo} among {numbers.Length} visible candidates. Check existing shipments before any retry.");
    }
}
