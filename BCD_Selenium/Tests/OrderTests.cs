using static ERA.D365.Tests.Selenium.Helpers.TestEnvironment;
namespace ERA.D365.Tests.Selenium.Tests;

/// <summary>
/// Exercises the sales order lifecycle. Posting scenarios require explicit
/// selection.
/// </summary>
[TestFixture, Category("Mutation")]
public class OrderTests : BusinessTest
{
    protected override bool Writes => true;
    protected override bool Posting => TestContext.CurrentContext.Test.Name is nameof(TC010_Ship_Order) or nameof(TC011_Invoice_Order);
    /// <summary>
    /// Runs a cumulative order scenario, stopping at the requested lifecycle stage.
    /// </summary>
    [Test] public void TC007_Create_Sales_Order() => Run(7);
    [Test] public void TC008_Add_Sales_Order_Line() => Run(8);
    [Test] public void TC009_Release_Sales_Order() => Run(9);
    [Test, Explicit, Category("Posting")] public void TC010_Ship_Order() => Run(10);
    [Test, Explicit, Category("Posting")] public void TC011_Invoice_Order() => Run(11);
    private void Run(int scenario)
    {
        const string field = "External Document No.";
        if (scenario >= 10 && !Enabled("D365_ALLOW_POSTING")) Assert.Ignore("Posting disabled");
        var customer = Required("D365_ORDER_CUSTOMER");
        var item = scenario >= 8 ? Required("D365_ITEM_NO") : "";
        var page = StartPage("Sales Orders", "Sales Order");
        var order = new SalesOrderPage(UiBrowser, page);
        var tag = Marker("Order");
        Journal("New order / " + tag);
        page.New();
        UiBrowser.Fill(page.Field("Customer Name", "Sell-to Customer Name"), customer, Keys.Tab);
        var id = page.Number();
        if (!System.Text.RegularExpressions.Regex.IsMatch(id, @"^S-ORD\d+$"))
            throw new InvalidOperationException("Missing CRONUS order number");
        Track("Sales Orders", "Sales Order", field, tag, id);
        page.Value("Customer Name", customer);
        page.Set(field, tag);
        page.Value(field, tag);
        if (scenario >= 8) order.Add(item);
        page.Close();
        page.Open(id);
        Assert.That(page.Number(), Is.EqualTo(id));
        page.Value(field, tag);
        if (scenario >= 8) order.Check(item);
        if (scenario >= 9) order.Release();
        Capture("order_verified");
        if (scenario < 10) { page.Close(); return; }
        page.Value(field, tag);
        page.Value("Customer Name", customer);
        order.Check(item);
        bool invoice = scenario == 11;
        order.Post(invoice, () =>
        {
            Capture("posting_choice");
            Journal($"Posting requested {id} / {tag}. Reconcile before any retry.");
            PostingRequested = true;
        });
        UiBrowser.Top();
        UiBrowser.Driver.Navigate().GoToUrl(WebUrl());
        var posted = new RoleCenterPage(UiBrowser).Open(invoice ? "Posted Sales Invoices" : "Posted Sales Shipments",
            invoice ? "Posted Sales Invoice" : "Posted Sales Shipment");
        var document = new PostedDocumentPage(UiBrowser, posted, invoice).Find(id);
        Journal($"Confirmed {document} / {id} / {tag}");
        Capture("posted_document");
    }
}

/// <summary>
/// Reconciles existing posted documents with their source orders in read-only mode.
/// </summary>
[TestFixture, Category("ReadOnly")]
public class PostedLookupTests : BusinessTest
{
    /// <summary>
    /// Opens an existing document and checks both configured identifiers.
    /// </summary>
    [Test, Explicit] public void VerifyExistingShipment() => Verify(false);
    [Test, Explicit] public void VerifyExistingInvoice() => Verify(true);
    private void Verify(bool invoice)
    {
        var prefix = invoice ? "D365_INVOICE_" : "D365_SHIPMENT_";
        var id = Required(prefix + "NO");
        var order = Required(prefix + "ORDER_NO");
        var entity = StartPage(invoice ? "Posted Sales Invoices" : "Posted Sales Shipments",
            invoice ? "Posted Sales Invoice" : "Posted Sales Shipment");
        entity.Open(id);
        new PostedDocumentPage(UiBrowser, entity, invoice).Verify(id, order);
        Journal($"Confirmed {id} / {order}");
        Capture("existing_document");
    }
}
