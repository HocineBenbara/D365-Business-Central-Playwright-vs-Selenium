using Microsoft.Playwright;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Creates customer cards and changes the customer blocking setting.
/// </summary>
public sealed class CustomerPage(IPage page)
{
    public EntityPage Entity { get; } = new(page, "Customers", "Customer Card");

    /// <summary>
    /// Opens a new customer card and fills it. The card stays open: call
    /// Entity.CloseCardAsync().
    /// </summary>
    public async Task CreateAsync(string name, string city)
    {
        await Entity.NewAsync();
        await Entity.FillAsync("Name", name);
        await Entity.FillAsync("City", city);
    }

    /// <summary>
    /// Sets Blocked = All on the open customer card.
    /// </summary>
    public async Task BlockAsync()
    {
        var blocked = Entity.Field("Blocked");
        var option = blocked.GetByRole(AriaRole.Option, new() { NameRegex = Labels.Match("All") });
        await blocked.SelectOptionAsync(new SelectOptionValue { Label = (await option.TextContentAsync())!.Trim() });
        var yes = Ui.App(page).GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Button,
            new() { NameRegex = Ui.Exactly("Yes", "Oui") });
        try { await yes.WaitForAsync(new() { Timeout = 2000 }); }
        catch (TimeoutException) { return; }
        await yes.ClickAsync();
    }
}
