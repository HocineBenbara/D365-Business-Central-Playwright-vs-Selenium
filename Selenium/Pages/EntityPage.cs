using static ERA.D365.Tests.Selenium.Helpers.TestEnvironment;
using System.Text.RegularExpressions;
using OpenQA.Selenium.Support.UI;
namespace ERA.D365.Tests.Selenium.Pages;

/// <summary>
/// Scopes searches to a list and edits to its record card in the Business Central
/// frame.
/// </summary>
public sealed class EntityPage(Ui ui, string list, string card)
{
    public IWebElement List => ui.Get(Ui.Forms, Labels.Match(list));
    private readonly Regex cardName = new(@"^(?:(New|Nouveau|Nouvelle|Créer|Création|Edit|Modifier)\s*[:–-]?\s*)?(?:" +
        string.Join("|", Labels.Names(card).Select(Regex.Escape)) + @")(?:\s*[:∙·•–-].*|\s+\(.+\))?$");
    public IWebElement Card => ui.Get(Ui.Forms, cardName);
    /// <summary>
    /// Finds a field by its localized label within the current card.
    /// </summary>
    public IWebElement Field(params string[] names) => ui.Get(Ui.Fields, Labels.Match(names), Card);
    public void Value(string key, string value) => ui.Until(() => Ui.Read(Field(key)) == value, $"{key} must match {value}", 15);
    public void Set(string field, string value) => ui.Fill(Field(field), value, Keys.Tab);
    /// <summary>
    /// Waits for a nonempty item number before registering the record for cleanup.
    /// </summary>
    public string AssignedItemNumber() => ui.Wait(() =>
    {
        var input = ui.Find("input", Labels.Match("No."), Card, true);
        return input == null || string.IsNullOrWhiteSpace(Ui.Read(input)) ? null : Ui.Read(input);
    }, "Unique assigned item number");
    /// <summary>
    /// Reads the card identifier while avoiding item numbers in the line grid.
    /// </summary>
    public string Number()
    {
        return ui.Wait(() =>
        {
            var c = Card;
            var h = ui.Find("h1,h2,[role=heading]", new Regex(@"^.+\s[∙·•]\s"), c);
            if (h != null) return Regex.Split(h.Text, @"\s[∙·•]\s")[0].Trim();
            var f = ui.Find("input", Labels.Match("No."), c);
            return f != null && Ui.Read(f) != "" ? Ui.Read(f) : null;
        }, "Assigned record number");
    }
    /// <summary>
    /// Starts a new record and selects the configured template if a chooser appears.
    /// </summary>
    public void New()
    {
        ui.Click(ui.Button(List, "New", "Nouveau"));
        var pattern = new Regex("Template|Modèle|Gabarit");
        ui.Wait(() => ui.Find(Ui.Forms, pattern) ?? ui.Find(Ui.Forms, cardName), "New card or template");
        if (ui.Find(Ui.Forms, pattern) is { } template)
        {
            var code = Required("D365_" + list.TrimEnd('s').Replace(" ", "_").ToUpperInvariant() + "_TEMPLATE");
            ui.Double(ui.Get("td,[role=gridcell],span,button,a", Ui.Exactly(code), template));
        }
        _ = Card;
        ui.Dismiss();
    }
    public void Close()
    {
        ui.Click(ui.Button(Card, "Back", "Précédent", "Retour"));
        ui.Until(() => ui.Find(Ui.Forms, cardName) == null, "Close card");
        _ = List;
    }
    /// <summary>
    /// Opens the list search control without invoking the separate Find Entries action.
    /// </summary>
    public void Filter(string value)
    {
        const string css = "input[type=search],[role=searchbox]";
        if (ui.Find(css, null, List) == null)
        {
            var labels = Labels.Names(list).SelectMany(x => new[] { "Search " + x, "Rechercher " + x })
                .Concat(new[] { "Search", "Rechercher" }).ToArray();
            ui.Click(ui.Get("[role=menuitem],button", Ui.Exactly(labels), List));
        }
        ui.Fill(ui.Get(css, null, List), value, Keys.Enter);
    }
    public static Regex Token(string text) => new(@"(?:^|[^\w-])" + Regex.Escape(text) + @"(?:$|[^\w-])");
    /// <summary>
    /// Matches a complete identifier in a grid cell or tile to avoid partial matches.
    /// </summary>
    public IWebElement? Record(string value) => ui.Find(Ui.Cells, Token(value), List);
    /// <summary>
    /// Applies the list filter and waits for the requested record to appear.
    /// </summary>
    public IWebElement Search(string value)
    {
        Filter(value);
        return ui.Wait(() => Record(value), "Record " + value);
    }
    /// <summary>
    /// Opens a matching record from the filtered list and waits for its card.
    /// </summary>
    public void Open(string value, string? itemNumber = null)
    {
        var cell = Search(value);
        if (itemNumber != null)
        {
            var row = cell.FindElement(By.XPath("ancestor::*[@role='row' or self::tr][1]"));
            ui.Click(ui.Get(Ui.ActionsCss, Token(itemNumber), row));
        }
        else if (ui.Find(Ui.ActionsCss, Token(value), cell) is { } link) ui.Click(link);
        else ui.Double(cell);
        _ = Card;
        ui.Dismiss();
    }
    public void Action(params string[] labels)
    {
        if (ui.Find(Ui.ActionsCss, Ui.Exactly(labels), Card) == null)
            ui.Click(ui.Button(Card, "Home", "Accueil"));
        ui.Click(ui.Button(Card, labels));
    }
    /// <summary>
    /// Selects the localized All option and handles an optional confirmation.
    /// </summary>
    public void Block()
    {
        var select = new SelectElement(Field("Blocked"));
        select.SelectByText(select.Options.Single(o => Labels.Match("All").IsMatch(o.Text.Trim())).Text);
        try
        {
            var confirm = ui.Get("[role=dialog] button", Ui.Exactly("Oui", "Yes"), null, 2);
            ui.Click(confirm);
        }
        catch (WebDriverTimeoutException) { }
    }
    /// <summary>
    /// Restricts cleanup to the supported entity prefixes and hexadecimal suffix
    /// lengths.
    /// </summary>
    public static bool SafeTag(string tag) => Regex.IsMatch(tag, @"^QA_(?:(?:Client|Vendor)_[a-f0-9]{9}|Item_[a-f0-9]{11}|ORDER_[A-F0-9]{10})$");
    /// <summary>
    /// Checks the marker and confirmation before deleting the test record.
    /// </summary>
    public void Delete(string field, string tag, string? id)
    {
        if (!SafeTag(tag)) throw new InvalidOperationException("Unexpected tag");
        void Check()
        {
            Value(field, tag);
            if (id != null && (list == "Items" ? AssignedItemNumber() : Number()) != id) throw new InvalidOperationException("Different record number");
        }
        Check();
        if (list == "Sales Orders")
        {
            if (Labels.Match("Released").IsMatch(Ui.Read(Field("Status"))))
                Action("Reopen", "Rouvrir", "Réouvrir");
            ui.Until(() => Labels.Match("Open").IsMatch(Ui.Read(Field("Status"))), "Order must be open");
        }
        var remove = Ui.Exactly("Supprimer les informations", "Delete the information", "Delete the information.", "Delete", "Supprimer");
        var button = ui.Find(Ui.ActionsCss, remove, Card, true);
        if (button == null)
        {
            ui.Click(ui.Button(Card, "Manage", "Gérer"));
            button = ui.Wait(() => ui.Find("[role=menuitem]", remove, null, true), "Unique delete action");
        }
        Check();
        ui.Click(button);
        var dialog = ui.Wait(() => ui.Find("[role=alertdialog],[role=dialog]", new Regex("delete|supprim|effacer"), null, true), "Delete question");
        var question = dialog.Text;
        if (Regex.Matches(question, @"QA_\w+").Any(m => m.Value != tag) ||
            (id != null && !Token(id).IsMatch(question) && !question.Contains(tag)))
            throw new InvalidOperationException("Unverified delete confirmation");
        ui.Click(ui.Button(dialog, "Yes", "Oui"));
        ui.Until(() => ui.Find(Ui.Forms, cardName) == null, "Deletion confirmed");
        ui.Until(() => Record(list == "Sales Orders" ? id! : tag) == null, "Record still visible");
    }
}
