using Microsoft.Playwright;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Works with sales lines and order status inside the active sales order card.
/// </summary>
public sealed class SalesOrderPage(IPage page)
{
    private readonly EntityPage entity = new(page, "Sales Orders", "Sales Order");
    private ILocator Lines => entity.Card.GetByRole(AriaRole.Grid, new() { NameRegex = Ui.Exactly("Lines", "Lignes", "Sales Order Subform") });
    /// <summary>
    /// Locates the item number or quantity within the sales line grid.
    /// </summary>
    private ILocator LineField(string name)
    {
        var label = new System.Text.RegularExpressions.Regex(
            name == "Quantity" ? @"^(Quantity|Quantité)(?:\s|$)" : @"^(No\.|N°|Nº)(?:\s|$)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var cell = Lines.GetByRole(AriaRole.Gridcell, new() { NameRegex = label }).First;
        var control = cell.Locator("input:visible, [role=textbox]:visible, [role=combobox]:visible");
        return control.Or(Lines.GetByRole(AriaRole.Textbox, new() { NameRegex = label })).First;
    }

    internal static Task<string> ReadAsync(ILocator field) =>
        field.EvaluateAsync<string>("e => (e.value ?? e.textContent ?? '').trim()");

    /// <summary>
    /// Checks the value of an input or the displayed text of a read-only control.
    /// </summary>
    internal static async Task ExpectFieldAsync(ILocator field, System.Text.RegularExpressions.Regex pattern)
    {
        if (await field.EvaluateAsync<bool>("e => e.matches('input, textarea, select')"))
            await Assertions.Expect(field).ToHaveValueAsync(pattern);
        else
            await Assertions.Expect(field).ToHaveTextAsync(pattern);
    }

    /// <summary>
    /// Activates the grid editor before entering a value and commits it with Tab.
    /// </summary>
    private async Task EnterAsync(string name, string value)
    {
        var field = LineField(name);
        if (!await field.IsEditableAsync()) await field.ClickAsync();
        var editor = field.And(Lines.Locator("input:not([readonly]):visible, textarea:not([readonly]):visible, [contenteditable=true]:visible"));
        await editor.FillAsync(value);
        await editor.PressAsync("Tab");
    }

    public ILocator Status => entity.Field("Status");

    public async Task CreateOrderAsync(string customerName)
    {
        await entity.NewAsync();
        var customer = entity.Field("Customer Name", "Sell-to Customer Name");
        await customer.FillAsync(customerName);
        await customer.PressAsync("Tab");
    }

    /// <summary>
    /// Enters the item and quantity in a new sales line.
    /// </summary>
    public async Task AddLineAsync(string itemNo, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        // A newly created order contains one editable insertion row.
        await EnterAsync("No.", itemNo);
        await EnterAsync("Quantity", quantity.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Checks that the saved line contains the intended item and one unit.
    /// </summary>
    public async Task CheckLineAsync(string item)
    {
        await ExpectFieldAsync(LineField("No."), Ui.Exactly(item));
        await ExpectFieldAsync(LineField("Quantity"), new System.Text.RegularExpressions.Regex(@"^1([.,]0+)?$"));
    }

    /// <summary>
    /// Invokes the localized release action on the current sales order.
    /// </summary>
    public Task ReleaseAsync() =>
        new CardActions(page, entity).ClickHomeAsync("Release", "Libérer", "Lancer");
}
