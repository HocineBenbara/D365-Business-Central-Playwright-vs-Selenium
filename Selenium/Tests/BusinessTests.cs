using static ERA.D365.Tests.Selenium.Helpers.TestEnvironment;
using OpenQA.Selenium.Support.UI;
namespace ERA.D365.Tests.Selenium.Tests;

/// <summary>
/// Exercises interactive sign-in and sign-out with a fresh session.
/// </summary>
[TestFixture, Category("Authentication")]
public class LoginTests : BaseTest
{
    protected override bool Interactive => true;
    /// <summary>
    /// Signs in and captures evidence of a successful login.
    /// </summary>
    [Test] public void TC001_Login() { Login(); Capture("login_success"); }
    /// <summary>
    /// Signs out and waits for evidence that the Microsoft session has ended.
    /// </summary>
    [Test]
    public void TC002_Logout()
    {
        Login();
        Capture("before_account_menu");
        new LoginPage(UiBrowser).Logout();
        Capture("logout_success");
    }
}

/// <summary>
/// Checks the target company and provides unique markers for test records.
/// </summary>
[Category("Business")]
public abstract class BusinessTest : BaseTest
{
    /// <summary>
    /// Signs in and opens the requested list after checking the company.
    /// </summary>
    protected EntityPage StartPage(string list, string card)
    {
        Login();
        return new RoleCenterPage(UiBrowser).Open(list, card);
    }
    /// <summary>
    /// Builds a 19-character test identifier with an entity prefix and a random suffix.
    /// </summary>
    protected static string Marker(string type)
    {
        var prefix = type switch
        {
            "Customer" => "QA_Client_",
            "Item" => "QA_Item_",
            "Vendor" => "QA_Vendor_",
            "Order" => "QA_ORDER_",
            _ => throw new ArgumentException(type)
        };
        var id = (prefix + Guid.NewGuid().ToString("N"))[..19];
        return type == "Order" ? id.ToUpperInvariant() : id;
    }
}

/// <summary>
/// Looks up existing master data without changing the records.
/// </summary>
[TestFixture, Category("ReadOnly")]
public class SearchTests : BusinessTest
{
    /// <summary>
    /// Searches for configured data and captures the matching list.
    /// </summary>
    private void Find(string type, string key)
    {
        StartPage(type + "s", type + " Card").Search(Required(key));
        Capture("search_result");
    }
    /// <summary>
    /// Searches for the existing customer specified by D365_CUSTOMER_SEARCH.
    /// </summary>
    [Test] public void TC004_Search_Customer() => Find("Customer", "D365_CUSTOMER_SEARCH");
    [Test] public void TC013_Search_Item() => Find("Item", "D365_ITEM_NO");
    [Test] public void TC016_Search_Vendor() => Find("Vendor", "D365_VENDOR_SEARCH");
}

/// <summary>
/// Creates isolated records, checks persisted changes and schedules cleanup.
/// </summary>
[TestFixture, Category("Mutation")]
public class MasterDataTests : BusinessTest
{
    protected override bool Writes => true;
    /// <summary>
    /// Registers cleanup and verifies that the newly created record can be found again.
    /// </summary>
    private void Create(string type, string? edit = null)
    {
        var list = type + "s";
        var card = type + " Card";
        var key = type == "Item" ? "Description" : "Name";
        var page = StartPage(list, card);
        var tag = Marker(type);
        Journal($"Starting {list} / {tag}");
        page.New();
        string? id = type == "Item" ? page.AssignedItemNumber() : null;
        Track(list, card, key, tag, id);
        page.Set(key, tag);
        if (type == "Customer") page.Set("City", "Montreal");
        page.Value(key, tag);
        page.Close();
        page.Search(tag);
        Capture("created");
        if (edit == null) return;
        page.Open(tag, id);
        page.Value(key, tag);
        if (edit == "Blocked") page.Block();
        else page.Set(edit, edit == "City" ? "Quebec" : "42");
        page.Close();
        page.Open(tag, id);
        page.Value(key, tag);
        if (id != null) Assert.That(page.AssignedItemNumber(), Is.EqualTo(id));
        if (edit == "Blocked")
            Assert.That(new SelectElement(page.Field(edit)).SelectedOption.Text, Does.Match(Labels.Match("All").ToString()).IgnoreCase);
        else if (edit == "City") page.Value(edit, "Quebec");
        else Assert.That(Ui.Read(page.Field(edit)), Does.Match(@"^42([.,]0+)?$"));
        Capture("verified");
        page.Close();
    }
    /// <summary>
    /// Creates a uniquely named customer and verifies that the list contains it.
    /// </summary>
    [Test] public void TC003_Create_Customer() => Create("Customer");
    [Test] public void TC005_Edit_Customer() => Create("Customer", "City");
    [Test] public void TC006_Block_Customer() => Create("Customer", "Blocked");
    [Test] public void TC012_Create_Item() => Create("Item");
    [Test] public void TC014_Edit_Item_Price() => Create("Item", "Unit Price");
    [Test] public void TC015_Create_Vendor() => Create("Vendor");
}
