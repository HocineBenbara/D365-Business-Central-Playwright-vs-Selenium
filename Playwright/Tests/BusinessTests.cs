using ERA.D365.Tests.Playwright.Helpers;
using ERA.D365.Tests.Playwright.Pages;
using Microsoft.Playwright;
using static ERA.D365.Tests.Playwright.Helpers.TestEnvironment;

namespace ERA.D365.Tests.Playwright.Tests;

/// <summary>
/// Checks the target company and provides unique markers for test records.
/// </summary>
[Category("Business")]
public abstract class BusinessTest : BaseTest
{
    protected override bool UseSavedSession => Enabled("D365_REUSE_AUTH");

    /// <summary>
    /// Requires the configured CRONUS demo company to be visible before working with
    /// records.
    /// </summary>
    protected static async Task CheckCompanyAsync(IPage page)
    {
        var company = Required("D365_EXPECTED_COMPANY_NAME");
        if (company != "CRONUS Canada, Inc.")
            throw new InvalidOperationException("This suite is scoped to CRONUS Canada, Inc.");
        await Ui.App(page).GetByRole(AriaRole.Menuitem, new() { Name = company, Exact = true })
            .WaitForAsync(new() { Timeout = 10000 });
    }

    /// <summary>
    /// Requires a tenant GUID and an explicit Production path with no query string.
    /// </summary>
    internal static bool HasExplicitTarget(string url)
    {
        var uri = new Uri(url);
        var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 && Guid.TryParse(parts[0], out _) &&
            parts[1].Equals("Production", StringComparison.OrdinalIgnoreCase) && uri.Query.Length == 0;
    }

    /// <summary>
    /// Signs in and checks the company and write settings before opening a list.
    /// </summary>
    protected async Task<EntityPage> StartAsync(string list, string card, bool write = false)
    {
        if (write && !Enabled("D365_ALLOW_MUTATION")) Assert.Ignore("D365_ALLOW_MUTATION is disabled.");
        if (write && !HasExplicitTarget(WebUrl()))
            throw new InvalidOperationException("Use a URL with the tenant ID and environment name for mutations.");
        await NavigateAndLoginAsync();
        await CheckCompanyAsync(Page);
        await new RoleCenterPage(Page).NavigateToAsync(list);
        return new EntityPage(Page, list, card);
    }

    /// <summary>
    /// Builds a 19-character test identifier with an entity prefix and a random suffix.
    /// </summary>
    protected static string Marker(string type)
    {
        var prefix = type switch
        {
            "Customer" => "QA_Client_", "Vendor" => "QA_Vendor_",
            "Item" => "QA_Item_", "Order" => "QA_ORDER_",
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
        return (prefix + Guid.NewGuid().ToString("N"))[..19];
    }

    /// <summary>
    /// Registers cleanup before later assertions can fail. Posting attempts require
    /// reconciliation.
    /// </summary>
    protected void Track(string list, string card, string field, string tag, string? number = null, Func<bool>? retain = null, string? itemNumber = null)
    {
        if (!CardActions.ValidTag(tag))
            throw new ArgumentException("Unexpected marker");
        Journal($"Pending cleanup: {list} / {tag}");
        Cleanup.Register($"{list} {tag}", async () =>
        {
            if (retain?.Invoke() == true) { Journal($"Retained for reconciliation: {tag}"); return; }
            // Return to the home page to discard any active list filters.
            await Page.GotoAsync(WebUrl(), new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            await new RoleCenterPage(Page).WaitUntilLoadedAsync();
            await CheckCompanyAsync(Page);
            await new RoleCenterPage(Page).NavigateToAsync(list);
            var record = new EntityPage(Page, list, card);
            if (itemNumber != null) await record.OpenItemAsync(itemNumber, tag);
            else await record.OpenAsync(number ?? tag);
            await Expect(record.Field(field)).ToHaveValueAsync(tag);
            if (number != null)
            {
                Assert.That(await record.NumberAsync(), Is.EqualTo(number));
                var status = record.Field("Status");
                if (Labels.Match("Released").IsMatch(await SalesOrderPage.ReadAsync(status)))
                {
                    await new CardActions(Page, record).ClickHomeAsync("Reopen", "Rouvrir", "Réouvrir");
                }
                await SalesOrderPage.ExpectFieldAsync(status, Labels.Match("Open"));
            }
            await new CardActions(Page, record).DeleteAsync(field, tag);
            await record.List.WaitForAsync();
            await record.FilterAsync(number ?? tag);
            await Expect(record.Record(number ?? tag)).ToHaveCountAsync(0);
            Journal($"Removed: {list} / {tag}");
        });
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
    private async Task FindAsync(string list, string card, string key)
    {
        var value = Required(key);
        var entity = await StartAsync(list, card);
        await entity.SearchAsync(value);
        await Expect(entity.Record(value)).ToBeVisibleAsync();
        await CaptureAsync("search_result");
    }

    /// <summary>
    /// Searches for the existing customer specified by D365_CUSTOMER_SEARCH.
    /// </summary>
    [Test] public Task TC004_Search_Customer() => FindAsync("Customers", "Customer Card", "D365_CUSTOMER_SEARCH");
    [Test] public Task TC013_Search_Item() => FindAsync("Items", "Item Card", "D365_ITEM_NO");
    [Test] public Task TC016_Search_Vendor() => FindAsync("Vendors", "Vendor Card", "D365_VENDOR_SEARCH");
}

/// <summary>
/// Creates isolated records, checks persisted changes and schedules cleanup.
/// </summary>
[TestFixture, Category("Mutation")]
public class MasterDataTests : BusinessTest
{
    private async Task<(EntityPage Entity, string Tag, string Number)> CreateAsync(string type)
    {
        var list = type + "s";
        var card = type + " Card";
        var field = type == "Item" ? "Description" : "Name";
        var entity = await StartAsync(list, card, true);
        var tag = Marker(type);
        Journal($"Starting {list} / {tag}");
        await entity.NewAsync();
        var number = entity.Field("No.");
        var code = await number.CountAsync() == 1 ? (await number.InputValueAsync()).Trim() : "";
        if (type == "Item" && code.Length == 0)
        {
            await Expect(number).ToHaveValueAsync(new System.Text.RegularExpressions.Regex(@"\S"));
            code = (await number.InputValueAsync()).Trim();
        }
        Track(list, card, field, tag, itemNumber: type == "Item" ? code : null);
        Journal($"Assigned {list} / {code} / {tag}");
        await entity.FillAsync(field, tag);
        if (type == "Customer") await entity.FillAsync("City", "Montreal");
        await entity.CloseCardAsync();
        await entity.SearchAsync(tag);
        await Expect(entity.Record(tag)).ToBeVisibleAsync();
        await CaptureAsync("created");
        return (entity, tag, code);
    }

    /// <summary>
    /// Creates a uniquely named customer and verifies that the list contains it.
    /// </summary>
    [Test] public async Task TC003_Create_Customer() => await CreateAsync("Customer");
    [Test] public async Task TC012_Create_Item() => await CreateAsync("Item");
    [Test] public async Task TC015_Create_Vendor() => await CreateAsync("Vendor");

    /// <summary>
    /// Returns to the role center to discard old list filters before checking the
    /// customer.
    /// </summary>
    private async Task ReopenCustomerAsync(EntityPage entity, string tag)
    {
        await Page.GotoAsync(WebUrl(), new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var home = new RoleCenterPage(Page);
        await home.WaitUntilLoadedAsync();
        await CheckCompanyAsync(Page);
        await home.NavigateToAsync("Customers");
        await entity.OpenAsync(tag);
        await Expect(entity.Field("Name")).ToHaveValueAsync(tag);
    }

    /// <summary>
    /// Changes the test customer's city and reopens the card to verify persistence.
    /// </summary>
    [Test]
    public async Task TC005_Edit_Customer()
    {
        var (entity, tag, _) = await CreateAsync("Customer");
        await entity.OpenAsync(tag);
        await entity.FillAsync("City", "Quebec");
        await entity.CloseCardAsync();
        await ReopenCustomerAsync(entity, tag);
        await Expect(entity.Field("City")).ToHaveValueAsync("Quebec");
        await CaptureAsync("edited");
        await entity.CloseCardAsync();
    }

    /// <summary>
    /// Sets the test customer's Blocked field to All and verifies it after reopening.
    /// </summary>
    [Test]
    public async Task TC006_Block_Customer()
    {
        var (entity, tag, _) = await CreateAsync("Customer");
        await entity.OpenAsync(tag);
        await new CustomerPage(Page).BlockAsync();
        await entity.CloseCardAsync();
        await ReopenCustomerAsync(entity, tag);
        await Expect(entity.Field("Blocked").Locator("option:checked")).ToHaveTextAsync(Labels.Match("All"));
        await CaptureAsync("blocked");
        await entity.CloseCardAsync();
    }

    /// <summary>
    /// Updates the test item's unit price and verifies the saved value after reopening.
    /// </summary>
    [Test]
    public async Task TC014_Edit_Item_Price()
    {
        var (entity, tag, number) = await CreateAsync("Item");
        await entity.OpenItemAsync(number, tag);
        await entity.ExpandPriceAsync();
        await entity.FillAsync("Unit Price", "42");
        await entity.CloseCardAsync();
        await entity.OpenItemAsync(number, tag);
        await entity.ExpandPriceAsync();
        await Expect(entity.Field("Unit Price")).ToHaveValueAsync(new System.Text.RegularExpressions.Regex(@"^42([.,]0+)?$"));
        await CaptureAsync("price");
        await entity.CloseCardAsync();
    }
}
