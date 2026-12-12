using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Opens Business Central lists from the role center using localized captions.
/// </summary>
public sealed class RoleCenterPage(IPage page)
{
    public async Task<bool> IsLoadedAsync(int timeoutMs = 60_000)
    {
        try { await WaitUntilLoadedAsync(timeoutMs); return true; }
        catch (TimeoutException) { return false; }
    }

    public async Task WaitUntilLoadedAsync(int timeoutMs = 60_000)
    {
        var wait = new LocatorWaitForOptions { Timeout = timeoutMs };
        await Task.WhenAll(Ui.SearchButton(page).WaitForAsync(wait),
            Ui.AccountButton(page).WaitForAsync(wait),
            Ui.App(page).GetByRole(AriaRole.Navigation).First.WaitForAsync(wait));
    }

    /// <summary>
    /// Prefers a role center shortcut and falls back to localized Tell Me results.
    /// </summary>
    public async Task NavigateToAsync(string featureName)
    {
        var app = Ui.App(page);
        var french = await app.GetByRole(AriaRole.Menuitem, new()
        {
            NameRegex = new Regex("^(Clients|Articles|Fournisseurs)(,|$)")
        }).CountAsync() > 0;
        var names = Labels.Names(featureName);
        var candidates = french ? names.Skip(1).Append(featureName) : names.AsEnumerable();
        if (featureName is "Customers" or "Items" or "Vendors")
        {
            foreach (var label in candidates)
            {
                var shortcut = app.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Menuitem,
                    new() { NameRegex = new Regex("^" + Regex.Escape(label) + "(,|$)", RegexOptions.IgnoreCase) });
                if (await shortcut.CountAsync() != 1 || !await shortcut.IsVisibleAsync()) continue;
                await shortcut.ClickAsync();
                try { await app.GetByRole(AriaRole.Form, new() { NameRegex = Labels.Match(featureName) }).WaitForAsync(new() { Timeout = 8000 }); }
                catch (TimeoutException) { break; }
                await Ui.DismissHelpAsync(page);
                return;
            }
        }
        await Ui.SearchButton(page).ClickAsync();
        var input = app.GetByRole(AriaRole.Textbox, new()
        {
            NameRegex = new Regex("^(Tell me|Search, Tell Me|Dites-moi|Rechercher dans les pages)", RegexOptions.IgnoreCase)
        });
        foreach (var name in candidates)
        {
            await input.FillAsync(name);
            var result = app.GetByRole(AriaRole.Gridcell, new()
            {
                NameRegex = new Regex("^" + Regex.Escape(name).Replace(@"\ ", " ") +
                    (featureName.StartsWith("Posted Sales ", StringComparison.Ordinal)
                        ? @"(?:$|\s+(?:Lists?|Listes?|Historique|History|Archives?)(?:\s|$))"
                        : @"\s+(Lists?|Listes?)(\s|$)"), RegexOptions.IgnoreCase)
            });
            try { await result.WaitForAsync(new() { Timeout = 5000 }); }
            catch (TimeoutException) { continue; }
            var caption = result.GetByText(name, new() { Exact = true });
            if (await caption.CountAsync() == 1 && await caption.IsVisibleAsync())
                await caption.ClickAsync(new() { Timeout = 5000 });
            else
                await result.ClickAsync(new() { Timeout = 5000 });
            await app.GetByRole(AriaRole.Form, new() { NameRegex = Labels.Match(featureName) }).WaitForAsync();
            await Ui.DismissHelpAsync(page);
            return;
        }
        throw new InvalidOperationException("No matching list in Tell Me: " + string.Join(" / ", candidates));
    }
}
