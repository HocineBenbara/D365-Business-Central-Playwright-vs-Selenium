using ERA.D365.Tests.Playwright.Pages;
using Microsoft.Playwright;
using static ERA.D365.Tests.Playwright.Helpers.TestEnvironment;

namespace ERA.D365.Tests.Playwright.Tests;

/// <summary>
/// Exercises the sales order lifecycle. Posting scenarios require explicit
/// selection.
/// </summary>
[TestFixture, Category("Mutation")]
public class OrderTests : BusinessTest
{
    private const string Reference = "External Document No.";
    private bool crossedPostingBoundary;

    /// <summary>
    /// Clears the posting flag so that a previous order cannot suppress this test's
    /// cleanup.
    /// </summary>
    [SetUp]
    public void ResetPosting() => crossedPostingBoundary = false;

    /// <summary>
    /// Releases the order and checks its status before cleanup reopens it.
    /// </summary>
    [Test] public Task TC007_Create_Sales_Order() => RunOrderAsync(7);
    [Test] public Task TC008_Add_Sales_Order_Line() => RunOrderAsync(8);
    [Test] public Task TC009_Release_Sales_Order() => RunOrderAsync(9);

    /// <summary>
    /// Posts a shipment and matches it to its order. A retry creates another order.
    /// </summary>
    [Test, Category("Posting"), Explicit("Creates a posted shipment")]
    public Task TC010_Ship_Order() => RunOrderAsync(10);

    /// <summary>
    /// Ships and invoices a new order, then verifies the posted invoice against that
    /// order.
    /// </summary>
    [Test, Category("Posting"), Explicit("Posts a separate shipment and invoice")]
    public Task TC011_Invoice_Order() => RunOrderAsync(11);

    /// <summary>
    /// Runs a cumulative order scenario, stopping at the requested lifecycle stage.
    /// </summary>
    private async Task RunOrderAsync(int scenario)
    {
        var posting = scenario >= 10;
        if (posting && !Enabled("D365_ALLOW_POSTING")) Assert.Ignore("D365_ALLOW_POSTING is disabled.");
        var customer = Required("D365_ORDER_CUSTOMER");
        var item = scenario >= 8 ? Required("D365_ITEM_NO") : "";
        var entity = await StartAsync("Sales Orders", "Sales Order", true);
        var order = new SalesOrderPage(Page);
        var tag = Marker("Order").ToUpperInvariant();
        Journal($"New order / {tag}");
        await order.CreateOrderAsync(customer);
        var number = await entity.NumberAsync();
        if (string.IsNullOrWhiteSpace(number)) throw new InvalidOperationException("Order number unavailable.");
        Journal($"Order {number} / {tag}");
        Track("Sales Orders", "Sales Order", Reference, tag, number, () => crossedPostingBoundary);
        await Expect(entity.Field("Customer Name", "Sell-to Customer Name")).ToHaveValueAsync(customer);
        await entity.FillAsync(Reference, tag);
        await Expect(entity.Field(Reference)).ToHaveValueAsync(tag);
        if (scenario >= 8) await order.AddLineAsync(item, 1);
        await entity.CloseCardAsync();
        await entity.OpenAsync(number);
        await Expect(entity.Field(Reference)).ToHaveValueAsync(tag);
        if (scenario >= 8) await order.CheckLineAsync(item);
        if (scenario >= 9)
        {
            await order.ReleaseAsync();
            await SalesOrderPage.ExpectFieldAsync(order.Status, Labels.Match("Released"));
        }
        await CaptureAsync("order_verified");
        if (!posting)
        {
            await entity.CloseCardAsync();
            return;
        }

        await Expect(entity.Field(Reference)).ToHaveValueAsync(tag);
        await Expect(entity.Field("Customer Name", "Sell-to Customer Name")).ToHaveValueAsync(customer);
        await order.CheckLineAsync(item);
        await new CardActions(Page, entity).ClickHomeAsync("Post", "Post...", "Post…", "Valider", "Valider…", "Reporter...", "Reporter…");
        var app = Ui.App(Page);
        var dialog = app.GetByRole(AriaRole.Dialog);
        var choice = scenario == 10 ? Ui.Exactly("Ship", "Expédier", "Livrer")
            : Ui.Exactly("Ship and Invoice", "Expédier et facturer", "Livrer et facturer");
        var radio = dialog.GetByRole(AriaRole.Radio, new() { NameRegex = choice });
        await radio.CheckAsync();
        await Expect(radio).ToBeCheckedAsync();
        await CaptureAsync("posting_choice");
        Journal($"Posting requested for {number} / {tag}. Check posted documents even if the test fails. No automatic reversal.");
        crossedPostingBoundary = true;
        await dialog.GetByRole(AriaRole.Button, new() { Name = "OK", Exact = true }).ClickAsync();
        await radio.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 60000 });
        if (scenario == 11)
        {
            var no = dialog.Filter(new() { HasTextRegex = new System.Text.RegularExpressions.Regex("invoice|facture",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase) })
                .GetByRole(AriaRole.Button, new() { NameRegex = Ui.Exactly("No", "Non") });
            try { await no.WaitForAsync(new() { Timeout = 4000 }); }
            catch (TimeoutException) { }
            if (await no.IsVisibleAsync()) await no.ClickAsync();
        }
        await VerifyPostedAsync(scenario, number, customer);
        Journal($"Confirmed posted document for {number} / {tag}");
    }

    /// <summary>
    /// Checks the source order on the posted document before recording success.
    /// </summary>
    private async Task VerifyPostedAsync(int scenario, string number, string customer)
    {
        var list = scenario == 10 ? "Posted Sales Shipments" : "Posted Sales Invoices";
        var card = scenario == 10 ? "Posted Sales Shipment" : "Posted Sales Invoice";
        await new RoleCenterPage(Page).NavigateToAsync(list);
        var posted = new EntityPage(Page, list, card);
        if (scenario == 10)
        {
            var id = await new PostedShipmentPage(posted).FindAsync(customer, number);
            Journal($"Shipment {id} / {number}");
        }
        else
        {
            var id = await new PostedInvoicePage(posted).FindAsync(number);
            Journal($"Invoice {id} / {number}");
        }

        await CaptureAsync("posted_document");
    }
}

/// <summary>
/// Checks an existing shipment without creating or posting another order.
/// </summary>
[TestFixture, Category("ReadOnly")]
public class ShipmentLookupTests : BusinessTest
{
    /// <summary>
    /// Checks the configured shipment and order numbers without posting.
    /// </summary>
    [Test, Explicit("Check a previous shipment without posting")]
    public async Task VerifyExistingShipment()
    {
        var number = Required("D365_SHIPMENT_NO").Trim();
        var order = Required("D365_SHIPMENT_ORDER_NO").Trim();
        var shipment = await StartAsync("Posted Sales Shipments", "Posted Sales Shipment");
        Journal($"Checking shipment {number} against order {order}");
        await shipment.OpenAsync(number);
        await new PostedShipmentPage(shipment).VerifyAsync(number, order);
        Journal($"Confirmed existing posted shipment {number} / {order}");
        await CaptureAsync("existing_shipment");
    }
}

/// <summary>
/// Checks an existing invoice without creating or posting another order.
/// </summary>
[TestFixture, Category("ReadOnly")]
public class InvoiceLookupTests : BusinessTest
{
    /// <summary>
    /// Checks the configured invoice and order numbers without posting.
    /// </summary>
    [Test, Explicit("Check a previous invoice without posting")]
    public async Task VerifyExistingInvoice()
    {
        var id = Required("D365_INVOICE_NO").Trim();
        var order = Required("D365_INVOICE_ORDER_NO").Trim();
        var invoice = await StartAsync("Posted Sales Invoices", "Posted Sales Invoice");
        Journal($"Checking invoice {id} against order {order}");
        await invoice.OpenAsync(id);
        await new PostedInvoicePage(invoice).VerifyAsync(id, order);
        Journal($"Confirmed invoice {id} / {order}");
        await CaptureAsync("existing_invoice");
    }
}
