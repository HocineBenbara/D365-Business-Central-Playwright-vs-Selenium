using ERA.D365.Tests.Selenium.Helpers;
using OpenQA.Selenium.Chrome;
namespace ERA.D365.Tests.Selenium.Tests;

/// <summary>
/// Exercises Selenium against local HTML fixtures without contacting Business
/// Central.
/// </summary>
[TestFixture, NonParallelizable, Category("UiContract")]
public sealed class LocalTests
{
    private ChromeDriver browser = null!;
    private Ui ui = null!;
    /// <summary>
    /// Starts a headless Chrome session for the local fixture tests.
    /// </summary>
    [OneTimeSetUp] public void Init() { browser = Browser.Start(true); ui = new Ui(browser); }
    [OneTimeTearDown] public void End() => browser?.Dispose();
    private void Load(string html) => browser.Navigate().GoToUrl("data:text/html;charset=utf-8," + Uri.EscapeDataString(html));
    /// <summary>
    /// Verifies that the list search opens even when Find Entries is also present.
    /// </summary>
    [Test]
    public void ListSearch()
    {
        Load("""
        <form aria-label="Factures ventes reportées"><button type="button" role="menuitem">Rechercher des écritures...</button>
        <button type="button" role="menuitem" title="Rechercher Factures ventes reportées" onclick="document.querySelector('input').hidden=false">X</button>
        <input type="search" hidden><div role="gridcell">PS-INV123</div></form>
        """.Replace("<form ", "<form onsubmit='return false' "));
        new EntityPage(ui, "Posted Sales Invoices", "Posted Sales Invoice").Search("PS-INV123");
        Assert.That(Ui.Read(ui.Get("input")), Is.EqualTo("PS-INV123"));
    }
    /// <summary>
    /// Confirms the configured 1920 by 1080 viewport in Chrome.
    /// </summary>
    [Test, Category("PortfolioCheck")]
    public void Viewport()
    {
        Load("<h1>QA</h1>");
        Assert.That(browser.ExecuteScript("return innerWidth+'x'+innerHeight"), Is.EqualTo("1920x1080"));
    }
    /// <summary>
    /// Records a local page change and checks that FFmpeg produced a nonempty video.
    /// </summary>
    [Test, Explicit, Category("VideoCheck")]
    public async Task VideoSmoke()
    {
        Load("<h1>Test Selenium</h1>");
        var path = Path.Combine(TestEnvironment.ProjectRoot, "Test_Results", "smoke.mp4");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var video = Browser.Record(browser, path);
        await Task.Delay(1300);
        browser.ExecuteScript("document.body.style.background='teal'");
        await Task.Delay(1100);
        await video.Finish();
        Assert.That(new FileInfo(path).Length, Is.GreaterThan(1000));
    }
    /// <summary>
    /// Checks localized document headings and the source order field.
    /// </summary>
    [TestCase("Fact. vente reportée", "PS-INV123", true)]
    [TestCase("Livraison vente reportée", "S-SHPT123", false)]
    public void VerifyOrder(string card, string id, bool invoice)
    {
        Load($"<form aria-label='{card}'><h2>{id} ∙ Adatum</h2><span role='textbox' aria-label='N° commande'>S-ORD123</span></form>");
        var posted = new PostedDocumentPage(ui, new EntityPage(ui, "", invoice ? "Posted Sales Invoice" : "Posted Sales Shipment"), invoice);
        posted.Verify(id, "S-ORD123");
    }
    /// <summary>
    /// Simulates a read-only grid cell that becomes an editor when clicked.
    /// </summary>
    [Test]
    public void EditableLine()
    {
        Load("""
        <form aria-label="Document de vente"><div role="grid" aria-label="Lignes">
        <div role="gridcell" aria-label="N° (Vide)"><span role="textbox" aria-readonly="true">(Vide)</span></div>
        <div role="gridcell" aria-label="Quantité (Vide)"><span role="textbox" aria-readonly="true">(Vide)</span></div>
        </div></form>
        <script>
        for(const span of document.querySelectorAll('span'))span.onclick=()=>{
          const input=document.createElement('input');span.replaceWith(input);input.focus();
          input.onblur=()=>{span.textContent=input.value;input.replaceWith(span)};
        };
        </script>
        """);
        var page = new SalesOrderPage(ui, new EntityPage(ui, "Sales Orders", "Sales Order"));
        page.Add("1936-S");
        page.Check("1936-S");
    }
    /// <summary>
    /// Verifies selection of the French option for blocking all transactions.
    /// </summary>
    [Test]
    public void BlockCustomer()
    {
        Load("<form aria-label='Fiche client'><select aria-label='Bloqué'><option></option><option>Tous</option></select></form>");
        var page = new EntityPage(ui, "Customers", "Customer Card");
        page.Block();
        page.Value("Blocked", "Tous");
    }
    /// <summary>
    /// Ensures a conflicting QA marker stops deletion before confirmation.
    /// </summary>
    [Test]
    public void RejectMismatchedConfirmation()
    {
        Load("""
        <form aria-label="Fiche client"><input aria-label="Nom" value="QA_Client_123456789">
        <button type="button" onclick="document.querySelector('dialog').showModal()">Supprimer</button></form>
        <dialog role="dialog">Supprimer QA_Client_999999999 ?<button onclick="document.body.innerHTML=''">Oui</button></dialog>
        """);
        var page = new EntityPage(ui, "Customers", "Customer Card");
        Assert.Throws<InvalidOperationException>(() => page.Delete("Name", "QA_Client_123456789", null));
        Assert.That(ui.Find("dialog"), Is.Not.Null);
    }
    /// <summary>
    /// Checks that WebDriver switches into the embedded Business Central content frame.
    /// </summary>
    [Test]
    public void InnerFrame()
    {
        Load("<iframe src='data:text/html,runinframe=1'></iframe>");
        ui.App();
        Assert.That(ui.Get("body").Text, Does.Contain("runinframe=1"));
        ui.Top();
    }
    /// <summary>
    /// Checks localized list names and rejects partial record identifiers.
    /// </summary>
    [TestCase("Customers", "Clients")]
    [TestCase("Items", "Articles")]
    [TestCase("Vendors", "Fournisseurs")]
    [TestCase("Sales Orders", "Documents de vente")]
    public void ListLabels(string logical, string title)
    {
        Load($"<form aria-label='{title}'><div role='gridcell'>1000</div></form>");
        var page = new EntityPage(ui, logical, "");
        Assert.That(page.Record("1000"), Is.Not.Null);
        Assert.That(page.Record("100"), Is.Null);
    }

    /// <summary>
    /// Verifies replacement of an existing field value.
    /// </summary>
    [TestCase("Référence externe", "QA_ORDER_ABCD123456")]
    [TestCase("City", "Quebec")]
    public void EditText(string key, string value)
    {
        Load($"<form aria-label='Fiche client'><input aria-label='{key}' value='old'></form>");
        var page = new EntityPage(ui, "Customers", "Customer Card");
        page.Set(key, value);
        page.Value(key, value);
    }

    /// <summary>
    /// Exercises the posting choice against local HTML without touching ERP data.
    /// </summary>
    [TestCase(false, "Livrer")]
    [TestCase(true, "Livrer et facturer")]
    public void PostingChoicesOnLocalPage(bool invoice, string expected)
    {
        Load("""
            <form aria-label="Document de vente"><button type="button" onclick="document.querySelector('dialog').showModal()">Reporter...</button></form>
            <dialog role="dialog">
            <label><input type="radio" name="action">Livrer</label>
            <label><input type="radio" name="action">Livrer et facturer</label>
            <button onclick="document.querySelector('dialog').close();document.querySelector('section').hidden=false">OK</button>
            </dialog>
            <section role="dialog" hidden>Ouvrir la facture ? <button>Non</button></section>
            """);
        var page = new SalesOrderPage(ui, new EntityPage(ui, "Sales Orders", "Sales Order"));
        var observed = "";
        page.Post(invoice, () => observed = ui.Get("input:checked").FindElement(By.XPath("..")).Text);
        Assert.That(observed, Is.EqualTo(expected));
    }
    /// <summary>
    /// Confirms deletion only for the matching customer in a simulated dialog.
    /// </summary>
    [Test]
    public void DeleteOnlyMatchingCustomer()
    {
        Load("""
            <form aria-label="Clients"><div role="gridcell">QA_Client_123456789</div></form>
            <form aria-label="Fiche client"><input aria-label="Nom" value="QA_Client_123456789">
            <button type="button" onclick="document.querySelector('dialog').showModal()">Supprimer</button></form>
            <dialog role="dialog">Supprimer QA_Client_123456789 ?
            <button onclick="document.querySelectorAll('form')[1].remove();document.querySelector('div').remove();this.parentElement.close()">Oui</button></dialog>
            """);
        var page = new EntityPage(ui, "Customers", "Customer Card");
        page.Delete("Name", "QA_Client_123456789", null);
        Assert.That(page.Record("QA_Client_123456789"), Is.Null);
    }
}
