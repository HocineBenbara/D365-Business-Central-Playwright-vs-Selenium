using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Runs card commands and checks test ownership before confirming a deletion.
/// </summary>
public sealed class CardActions(IPage page, EntityPage entity)
{
    public ILocator Action(params string[] names)
    {
        var match = Ui.Exactly(names);
        return entity.Card.GetByRole(AriaRole.Menuitem, new() { NameRegex = match })
            .Or(entity.Card.GetByRole(AriaRole.Button, new() { NameRegex = match }));
    }

    public async Task ClickHomeAsync(params string[] names)
    {
        var action = Action(names);
        if (await action.CountAsync() == 0)
            await entity.Card.GetByRole(AriaRole.Menuitem, new() { NameRegex = Ui.Exactly("Home", "Accueil") }).ClickAsync();
        var button = entity.Card.GetByRole(AriaRole.Button, new() { NameRegex = Ui.Exactly(names) });
        await action.First.WaitForAsync();
        if (await button.IsVisibleAsync()) await button.ClickAsync();
        else await action.ClickAsync();
    }

    internal const string TagPattern = @"QA_(?:[a-fA-F0-9]{16}|(?:Client|Vendor)_[a-fA-F0-9]{9}|Item_[a-fA-F0-9]{11}|ORDER_[A-F0-9]{10})";
    /// <summary>
    /// Accepts current record markers and the legacy hexadecimal format.
    /// </summary>
    internal static bool ValidTag(string tag) =>
        System.Text.RegularExpressions.Regex.IsMatch(tag, "^" + TagPattern + "$");

    /// <summary>
    /// Checks the marker and confirmation before deleting the test record.
    /// </summary>
    public async Task DeleteAsync(string field, string tag)
    {
        if (!ValidTag(tag))
            throw new InvalidOperationException("Refusing to delete an unmarked record.");
        await Expect(entity.Field(field)).ToHaveValueAsync(tag);
        var app = Ui.App(page);
        // The French Canadian card toolbar and the list have different accessible names.
        var toolbarDelete = entity.Card.GetByRole(AriaRole.Button,
            new() { NameRegex = Ui.Exactly("Supprimer les informations", "Delete the information",
                "Delete the information.", "Delete", "Supprimer") })
            .Or(entity.Card.Locator("button[title='Supprimer les informations']:visible, button[title='Delete the information']:visible"));
        var menuDelete = entity.Card.GetByRole(AriaRole.Menuitem,
            new() { NameRegex = Ui.Exactly("Delete", "Supprimer") });
        var manage = Action("Manage", "Gérer");
        await toolbarDelete.Or(menuDelete).Or(manage).First.WaitForAsync(new() { Timeout = 8000 });
        ILocator delete;
        if (await toolbarDelete.IsVisibleAsync()) delete = toolbarDelete;
        else if (await menuDelete.IsVisibleAsync()) delete = menuDelete;
        else
        {
            await manage.ClickAsync();
            delete = app.GetByRole(AriaRole.Menu).GetByRole(AriaRole.Menuitem,
                new() { NameRegex = Ui.Exactly("Delete", "Supprimer") });
        }
        await Expect(entity.Field(field)).ToHaveValueAsync(tag);
        await delete.ClickAsync();
        var dialog = app.GetByRole(AriaRole.Dialog).Or(app.GetByRole(AriaRole.Alertdialog))
            .Filter(new() { HasTextRegex = new System.Text.RegularExpressions.Regex(
                "delete|supprim|effacer", System.Text.RegularExpressions.RegexOptions.IgnoreCase) });
        var yes = dialog.GetByRole(AriaRole.Button, new() { NameRegex = Ui.Exactly("Yes", "Oui") });
        await yes.WaitForAsync(new() { Timeout = 10000 });
        var question = await dialog.InnerTextAsync();
        if (System.Text.RegularExpressions.Regex.Matches(question, @"QA_[A-Za-z0-9_]+")
            .Any(m => m.Value != tag))
            throw new InvalidOperationException("Cleanup stopped: confirmation identifies another QA record.");
        await yes.ClickAsync();
        await entity.Card.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
    }
}
