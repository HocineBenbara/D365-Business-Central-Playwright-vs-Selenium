using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Scopes searches to a list and edits to its record card in the Business Central
/// frame.
/// </summary>
public sealed class EntityPage(IPage page, string listName, string cardName)
{
    private IFrameLocator App => Ui.App(page);
    public ILocator List => App.GetByRole(AriaRole.Form, new() { NameRegex = Labels.Match(listName) });
    public ILocator Card
    {
        get
        {
            var aliases = Labels.Names(cardName);
            var pattern = new Regex(@"^(?:(?:New|Nouveau|Nouvelle|Créer|Création|Edit|Modifier)\s*[:\-–]?\s*)?(?:" +
                string.Join("|", aliases.Select(n => Regex.Escape(n).Replace(@"\ ", " "))) +
                @")(?:\s*[:∙·•–\-].*|\s+\(.+\))?$", RegexOptions.IgnoreCase);
            var named = App.GetByRole(AriaRole.Form, new() { NameRegex = pattern })
                .Or(App.GetByRole(AriaRole.Dialog, new() { NameRegex = pattern }));
            // Creation dialogs can have only the generated number as accessible name.
            // Anchor to the visible card title, never to the list or to a generic first dialog.
            var titled = App.GetByText(Labels.Match(cardName)).Filter(new() { Visible = true })
                .Locator("xpath=ancestor::*[@role='form' or @role='dialog' or self::form or self::dialog][1]");
            return named.Or(titled)
                .And(App.Locator(":not(.ms-TeachingBubble-content):not([aria-labelledby^='teaching-bubble-title'])"))
                .Filter(new() { Visible = true });
        }
    }

    /// <summary>
    /// Expands the pricing section only when it is collapsed.
    /// </summary>
    public async Task ExpandPriceAsync()
    {
        var section = Card.GetByRole(AriaRole.Button, new()
        {
            NameRegex = Ui.Exactly("Prix et vente", "Prix et ventes", "Prices & Sales", "Prices and Sales"),
            Expanded = false
        });
        if (await section.IsVisibleAsync()) await section.ClickAsync();
    }

    /// <summary>
    /// Waits for a visible record card and reports candidate forms on timeout.
    /// </summary>
    private async Task WaitForCardAsync()
    {
        await Ui.DismissHelpAsync(page);
        try { await Card.WaitForAsync(); }
        catch (TimeoutException ex)
        {
            var roles = await App.Locator("[role=form]:visible,[role=dialog]:visible,form:visible,dialog:visible")
                .EvaluateAllAsync<string[]>("els => els.map(e => (e.getAttribute('role') || e.tagName) + ' ' + (e.getAttribute('aria-label') || e.querySelector('h1,[role=heading]')?.innerText || '').slice(0,75))");
            throw new TimeoutException($"Expected {cardName}. Visible forms/dialogs: {string.Join(" | ", roles)}", ex);
        }
    }

    /// <summary>
    /// Finds a field by its localized label within the current card.
    /// </summary>
    public ILocator Field(params string[] labels)
    {
        var name = Labels.Match(labels);
        return Card.GetByRole(AriaRole.Textbox, new() { NameRegex = name })
            .Or(Card.GetByRole(AriaRole.Combobox, new() { NameRegex = name }))
            .Or(Card.GetByRole(AriaRole.Spinbutton, new() { NameRegex = name }));
    }

    /// <summary>
    /// Reads the card identifier while avoiding item numbers in the line grid.
    /// </summary>
    public async Task<string> NumberAsync()
    {
        // In fr-CA the order number is in the title. Line numbers share the label N°.
        var title = Card.GetByRole(AriaRole.Heading, new() { NameRegex = new Regex(@"^.+\s[∙·•]\s") });
        var input = Card.Locator("input:not([role=grid] input)").And(Field("No."));
        await title.Or(input).First.WaitForAsync();
        if (await title.IsVisibleAsync())
            return Regex.Split(await title.InnerTextAsync(), @"\s[∙·•]\s")[0].Trim();
        return (await input.InputValueAsync()).Trim();
    }

    /// <summary>
    /// Starts a new record and selects the configured template if a chooser appears.
    /// </summary>
    public async Task NewAsync()
    {
        await List.GetByRole(AriaRole.Menuitem, new() { NameRegex = Ui.Exactly("New", "Nouveau") }).ClickAsync();
        await Ui.DismissHelpAsync(page);
        var template = App.GetByRole(AriaRole.Form, new() { NameRegex = new Regex("Template|Modèle|Gabarit", RegexOptions.IgnoreCase) })
            .Or(App.GetByRole(AriaRole.Dialog, new() { NameRegex = new Regex("Template|Modèle|Gabarit", RegexOptions.IgnoreCase) }));
        try { await template.Filter(new() { Visible = true }).Or(Card).First.WaitForAsync(new() { Timeout = 6000 }); }
        catch (TimeoutException) { await Ui.DismissHelpAsync(page); }
        if (await template.IsVisibleAsync())
        {
            var key = "D365_" +
            listName.TrimEnd('s')
                .Replace(" ", "_")
                .ToUpperInvariant() +
            "_TEMPLATE";
            var code = Helpers.TestEnvironment.Required(key);
            await template.GetByText(code, new() { Exact = true }).DblClickAsync();
        }
        await WaitForCardAsync();
    }

    public async Task FillAsync(string label, string value)
    {
        var field = Field(label);
        await field.FillAsync(value);
        await field.PressAsync("Tab");
    }

    public async Task CloseCardAsync()
    {
        await Card.GetByRole(AriaRole.Button, new() { NameRegex = Ui.Exactly("Back", "Précédent", "Retour") }).ClickAsync();
        await Card.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
        await List.WaitForAsync();
    }

    /// <summary>
    /// Opens the list search control without invoking the separate Find Entries action.
    /// </summary>
    public async Task FilterAsync(string value)
    {
        var input = List.GetByRole(AriaRole.Searchbox);
        if (!await input.IsVisibleAsync())
        {
            var names = Labels.Names(listName).SelectMany(n => new[] { "Search " + n, "Rechercher " + n })
                .Concat(new[] { "Search", "Rechercher" }).Distinct().ToArray();
            var match = Ui.Exactly(names);
            var search = List.GetByRole(AriaRole.Menuitem, new() { NameRegex = match })
                .Or(List.GetByRole(AriaRole.Menuitem).And(List.GetByTitle(match)));
            await search.ClickAsync();
        }
        await input.FillAsync(value);
        await input.PressAsync("Enter");
    }

    /// <summary>
    /// Applies the list filter and waits for the requested record to appear.
    /// </summary>
    public async Task SearchAsync(string value)
    {
        // Enter toggles the existing search on some BC clients. Reuse a visible match.
        var box = List.GetByRole(AriaRole.Searchbox);
        if (await box.IsVisibleAsync() && await box.InputValueAsync() == value &&
            await Record(value).CountAsync() == 1 && await Record(value).IsVisibleAsync()) return;
        await FilterAsync(value);
        await Record(value).WaitForAsync();
    }

    /// <summary>
    /// Matches a complete identifier in a grid cell or tile to avoid partial matches.
    /// </summary>
    public ILocator Record(string value)
    {
        var text = Regex.Escape(value).Replace(@"\ ", " ");
        var exact = new Regex(@"(?<![\w-])" + text + @"(?![\w-])", RegexOptions.IgnoreCase);
        // Tiles expose their contents via an accessible name, while editable grids
        // can render the value only in a button or in the text of a cell.
        return List.GetByRole(AriaRole.Gridcell, new() { NameRegex = exact })
            .Or(List.GetByRole(AriaRole.Gridcell).Filter(new() { HasTextRegex = exact }));
    }

    /// <summary>
    /// Uses the assigned item number in the row identified by the test description.
    /// </summary>
    public async Task OpenItemAsync(string number, string tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        await SearchAsync(tag);
        var row = Record(tag).Locator("xpath=ancestor::*[@role='row' or self::tr][1]");
        var key = new Regex(@"(^|[\s:])" + Regex.Escape(number) + @"(\.?$|\s)");
        var link = row.GetByRole(AriaRole.Button, new() { NameRegex = key })
            .Or(row.GetByRole(AriaRole.Link, new() { NameRegex = key }));
        var numberCell = row.GetByRole(AriaRole.Gridcell, new() { NameRegex = key });
        if (await link.CountAsync() == 1)
            await link.ClickAsync();
        else
            await numberCell.DblClickAsync();
        await WaitForCardAsync();
        await Assertions.Expect(Field("No.")).ToHaveValueAsync(number);
        await Assertions.Expect(Field("Description")).ToHaveValueAsync(tag);
    }

    /// <summary>
    /// Opens a matching record from the filtered list and waits for its card.
    /// </summary>
    public async Task OpenAsync(string value)
    {
        await SearchAsync(value);
        var cell = Record(value);
        if (await cell.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(Regex.Escape(value).Replace(@"\ ", " ")) }).CountAsync() == 1)
            await cell.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(Regex.Escape(value).Replace(@"\ ", " ")) }).ClickAsync();
        else
            await cell.DblClickAsync();
        await WaitForCardAsync();
    }
}
