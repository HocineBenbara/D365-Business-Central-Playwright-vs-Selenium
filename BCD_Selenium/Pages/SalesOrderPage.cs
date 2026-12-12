using System.Text.RegularExpressions;
namespace ERA.D365.Tests.Selenium.Pages;

/// <summary>
/// Works with sales lines and order status inside the active sales order card.
/// </summary>
public sealed class SalesOrderPage(Ui ui, EntityPage page)
{
    private IWebElement Lines => ui.Get("[role=grid],table", Ui.Exactly("Lines", "Lignes", "Sales Order Subform"), page.Card);
    /// <summary>
    /// Locates the item number or quantity within the sales line grid.
    /// </summary>
    private IWebElement LineField(bool qty)
    {
        var pattern = new Regex(qty ? @"^(Quantity|Quantité)(\s|$)" : @"^(No\.|N°|Nº)(\s|$)");
        return ui.Wait(() =>
        {
            var grid = Lines;
            var cell = ui.Find(Ui.Cells, pattern, grid);
            return (cell == null ? null : ui.Find(Ui.Fields, null, cell)) ?? ui.Find(Ui.Fields, pattern, grid) ?? cell;
        }, "Sales line field");
    }
    /// <summary>
    /// Activates the grid editor before entering a value and commits it with Tab.
    /// </summary>
    private void Enter(bool qty, string value)
    {
        var field = LineField(qty);
        if (field.TagName != "input" || field.GetDomAttribute("readonly") != null) ui.Click(field);
        var input = ui.Wait(() =>
        {
            var active = ui.Driver.SwitchTo().ActiveElement();
            var current = LineField(qty);
            if (current.TagName == "input" && current.GetDomAttribute("readonly") == null) return current;
            return active.TagName == "input" && Lines.FindElements(By.CssSelector("input")).Contains(active) ? active : null;
        }, "Editable sales cell");
        ui.Fill(input, value, Keys.Tab);
    }
    public void Add(string item) { Enter(false, item); Enter(true, "1"); }
    /// <summary>
    /// Checks the item and accepts a quantity of one in either decimal format.
    /// </summary>
    public void Check(string item)
    {
        ui.Until(() => Ui.Read(LineField(false)) == item && Regex.IsMatch(Ui.Read(LineField(true)), @"^1([.,]0+)?$"),
            "Expected item and quantity 1");
    }
    /// <summary>
    /// Invokes the localized release action on the current sales order.
    /// </summary>
    public void Release()
    {
        page.Action("Release", "Libérer", "Lancer");
        ui.Until(() => Labels.Match("Released").IsMatch(Ui.Read(page.Field("Status"))), "Order released");
    }
    /// <summary>
    /// Checks the posting choice and runs the reconciliation callback before
    /// confirming.
    /// </summary>
    public void Post(bool invoice, Action beforeConfirm)
    {
        page.Action("Post", "Post...", "Post…", "Valider", "Valider…", "Reporter...", "Reporter…");
        var choice = invoice ? Ui.Exactly("Ship and Invoice", "Expédier et facturer", "Livrer et facturer") :
            Ui.Exactly("Ship", "Expédier", "Livrer");
        var dialog = ui.Wait(() => ui.Find("[role=dialog],dialog", null, null, true), "Unique posting dialog");
        var radio = ui.Wait(() => ui.Find("[role=radio],input[type=radio]", choice, dialog, true), "Exact posting option");
        ui.Click(radio);
        ui.Until(() => radio.Selected || radio.GetDomAttribute("aria-checked") == "true", "Posting choice");
        var confirm = ui.Button(dialog, "OK");
        beforeConfirm();
        ui.Click(confirm);
        ui.Until(() =>
        {
            try { return !radio.Displayed; } catch (StaleElementReferenceException) { return true; }
        }, "Posting dialog closed", 60);
        if (invoice)
        {
            try
            {
                var prompt = ui.Get("[role=dialog]", new Regex("invoice|facture"), null, 5);
                ui.Click(ui.Button(prompt, "No", "Non"));
            }
            catch (WebDriverTimeoutException) { }
        }
    }
}
