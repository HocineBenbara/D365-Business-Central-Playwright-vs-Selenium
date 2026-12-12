using static ERA.D365.Tests.Selenium.Helpers.TestEnvironment;
using System.Text.RegularExpressions;
namespace ERA.D365.Tests.Selenium.Pages;

/// <summary>
/// Opens Business Central lists from the role center using localized captions.
/// </summary>
public sealed class RoleCenterPage(Ui ui)
{
    /// <summary>
    /// Checks that the write target is an explicit tenant URL for the Production
    /// environment.
    /// </summary>
    public static bool ExplicitTarget(string address)
    {
        var u = new Uri(address);
        var p = u.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return u.Host == "businesscentral.dynamics.com" && u.Scheme == "https" && u.IsDefaultPort &&
            u.UserInfo == "" && u.Query == "" && u.Fragment == "" && p.Length == 2 && Guid.TryParse(p[0], out _) &&
            p[1].Equals("Production", StringComparison.OrdinalIgnoreCase);
    }
    public void Company()
    {
        ui.App();
        var name = Required("D365_EXPECTED_COMPANY_NAME");
        if (name != "CRONUS Canada, Inc.") throw new InvalidOperationException("Only CRONUS Canada, Inc. is supported.");
        ui.Get("[role=menuitem]", Ui.Exactly(name));
    }
    /// <summary>
    /// Checks the demo company before opening a list by shortcut or localized search.
    /// </summary>
    public EntityPage Open(string list, string card)
    {
        Company();
        var entity = new EntityPage(ui, list, card);
        if (list is "Customers" or "Items" or "Vendors" &&
            ui.Find("nav [role=menuitem],[role=navigation] [role=menuitem]", Labels.Match(list)) is { } shortcut)
            ui.Click(shortcut);
        else
        {
            bool fr = ui.Find("[role=menuitem]", new Regex("^(Clients|Articles|Fournisseurs)")) != null;
            ui.Top();
            ui.Click(ui.Button(null, "Rechercher", "Search"));
            ui.App();
            var names = Labels.Names(list);
            var found = false;
            foreach (var n in fr ? names.Skip(1).Append(list) : names.AsEnumerable())
            {
                ui.Fill(ui.Get("input,[role=textbox]", new Regex("^(Tell me|Search, Tell Me|Dites-moi|Rechercher dans les pages)")), n);
                var pattern = new Regex("^" + Regex.Escape(n) + @"(?:$|\s+(Lists?|Listes?|Archives?|History|Historique)(\s|$))");
                IWebElement result;
                try { result = ui.Get(Ui.Cells, pattern, null, 5); }
                catch (WebDriverTimeoutException) { continue; }
                ui.Click(ui.Find("a,button,span", Ui.Exactly(n), result) ?? result);
                found = true;
                break;
            }
            if (!found) throw new NoSuchElementException(list);
        }
        _ = entity.List;
        ui.Dismiss();
        return entity;
    }
}
