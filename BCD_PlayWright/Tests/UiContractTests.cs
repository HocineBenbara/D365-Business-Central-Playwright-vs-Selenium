using ERA.D365.Tests.Playwright.Pages;
using Microsoft.Playwright;

namespace ERA.D365.Tests.Playwright.Tests;

/// <summary>
/// Local Chromium only. All requests are fulfilled from in-memory HTML.
/// </summary>
[TestFixture, Category("UiContract")]
public class UiContractTests
{
    private IPlaywright runtime = null!;
    private IBrowser browser = null!;
    private IPage page = null!;

    /// <summary>
    /// Starts Chromium with local fixtures for the contract tests.
    /// </summary>
    [OneTimeSetUp]
    public async Task StartAsync()
    {
        runtime = await Microsoft.Playwright.Playwright.CreateAsync();
        browser = await runtime.Chromium.LaunchAsync(new()
        {
            ExecutablePath = Environment.GetEnvironmentVariable("D365_TEST_CHROMIUM")
        });
    }

    /// <summary>
    /// Routes the test page and its embedded content to in-memory HTML.
    /// </summary>
    [SetUp]
    public async Task StartPageAsync()
    {
        page = await browser.NewPageAsync();
        page.SetDefaultTimeout(3500);
        await page.RouteAsync("**/*", route => route.FulfillAsync(new()
        {
            ContentType = "text/html; charset=utf-8",
            Body = route.Request.Url.Contains("runinframe=1") ? Frame : "<body></body>"
        }));
        await page.GotoAsync("https://businesscentral.dynamics.com/");
    }

    [TearDown]
    public async Task CloseAsync() { if (page != null) await page.Context.CloseAsync(); }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (browser != null) await browser.CloseAsync();
        runtime?.Dispose();
    }

    /// <summary>
    /// Checks that sign-out opens the account menu only once.
    /// </summary>
    [TestCase("Rechercher", "Responsable de compte pour QA")]
    [TestCase("Search", "Account manager for QA")]
    public async Task MenuOpensOnce(string search, string account)
    {
        await page.SetContentAsync($"""
            <button>{search}</button>
            <button onclick="let a=document.querySelector('a');a.hidden=!a.hidden">{account}</button>
            <a role="button" id="mectrl_body_signOut" hidden>Sign out</a>
            <iframe src="/?runinframe=1"></iframe>
            """);
        await new RoleCenterPage(page).WaitUntilLoadedAsync(3000);
        await Ui.OpenAccountMenuAsync(page);
        var command = await Ui.OpenAccountMenuAsync(page);
        Assert.That(await command.IsVisibleAsync(), Is.True);
    }

    /// <summary>
    /// Rejects a redirect that lacks evidence of sign-out.
    /// </summary>
    [Test]
    public async Task RedirectAloneDoesNotProveLogout()
    {
        await page.GotoAsync("https://login.microsoftonline.com/common/logout");
        Assert.ThrowsAsync<TimeoutException>(() => Ui.WaitForSignedOutAsync(page, 300));
        await page.SetContentAsync("<p>Vous êtes déconnecté.</p>");
        await Ui.WaitForSignedOutAsync(page, 2000);
    }

    /// <summary>
    /// Verifies that customer actions stay inside the embedded form.
    /// </summary>
    [Test]
    public async Task CustomerFlowUsesTheInnerForm()
    {
        await page.SetContentAsync("""
            <button>Rechercher</button><button>Nouveau</button>
            <iframe src="/?runinframe=1"></iframe>
            """);
        await new RoleCenterPage(page).NavigateToAsync("Customers");
        var customer = new CustomerPage(page);
        await customer.CreateAsync("QA_123", "Montreal");
        await customer.BlockAsync();
        Assert.That(await customer.Entity.Field("Blocked").InputValueAsync(), Is.EqualTo("All"));
        Assert.That(await customer.Entity.Field("City").InputValueAsync(), Is.EqualTo("Montreal"));
        await customer.Entity.CloseCardAsync();
        await customer.Entity.SearchAsync("QA_123");
        Assert.That(await customer.Entity.Record("QA_123").CountAsync(), Is.EqualTo(1));
    }

    /// <summary>
    /// Prevents sign-out from selecting a different account.
    /// </summary>
    [Test]
    public async Task SignOutSelectsOnlyTheRequestedAccount()
    {
        await page.GotoAsync("https://login.microsoftonline.com/common/logout");
        await page.SetContentAsync("""
            <h1>Pick an account to sign out</h1>
            <button>other@example.test</button>
            <button onclick="document.body.innerHTML='<p>You are signed out</p>'">qa@example.test</button>
            """);
        await Ui.WaitForSignedOutAsync(page, 2500, "qa@example.test");
    }

    /// <summary>
    /// Ensures credentials are withheld from an unrelated origin.
    /// </summary>
    [Test]
    public async Task LoginRefusesUnrelatedOrigin()
    {
        await page.GotoAsync("https://example.test/");
        await page.SetContentAsync("<input id='i0116'>");
        Assert.ThrowsAsync<InvalidOperationException>(() =>
            new AzureADLoginPage(page).LoginAsync("qa@example.test", "mock"));
        Assert.That(await page.Locator("#i0116").InputValueAsync(), Is.Empty);
    }

    /// <summary>
    /// Checks deletion of a record identified by the expected QA marker.
    /// </summary>
    [Test]
    public async Task DeletesOnlyTheMatchingTestCard()
    {
        await page.SetContentAsync("""<iframe src="/?runinframe=1"></iframe>""");
        var entity = new EntityPage(page, "Customers", "Customer Card");
        var app = Ui.App(page);
        await app.GetByText("Customers", new() { Exact = true }).ClickAsync();
        await entity.NewAsync();
        const string tag = "QA_0123456789abcdef";
        await entity.FillAsync("Name", tag);
        await new CardActions(page, entity).DeleteAsync("Name", tag);
        Assert.That(await entity.Card.IsVisibleAsync(), Is.False);
        Assert.That(await app.GetByText("Deleted " + tag).IsVisibleAsync(), Is.True);
    }

    private const string Frame = """
        <nav aria-label="Navigation principale">Home</nav>
        <input aria-label="Dites-moi ce que vous voulez faire.">
        <div role="gridcell" aria-label="Customers Listes Mis en favori">
          <span onclick="document.querySelector('form').hidden=false">Customers</span>
        </div>
        <form aria-label="Customers" hidden onsubmit="return false">
          <button type="button" role="menuitem" onclick="document.querySelector('#card').hidden=false">Nouveau</button>
          <input type="search" aria-label="Rechercher Customers">
          <div role="gridcell">QA_1234</div><div id="saved" role="gridcell"></div>
        </form>
        <form aria-label="Customer Card" hidden id="card">
          <input id="customer" aria-label="Name">
          <input role="combobox" aria-label="City">
          <button type="button" onclick="document.querySelector('dialog').showModal()">Supprimer</button>
          <select aria-label="Blocked"><option></option><option>All</option></select>
          <button type="button" onclick="document.querySelector('#saved').textContent=document.querySelector('#customer').value;this.form.hidden=true">Précédent</button>
        </form>
        <dialog>Supprimer cette fiche ?
          <button onclick="document.querySelector('#card').hidden=true;document.querySelector('#saved').textContent='Deleted '+document.querySelector('#customer').value;this.parentElement.close()">Oui</button>
        </dialog>
        """;
    /// <summary>
    /// Builds a local role center and waits for the embedded page to become ready.
    /// </summary>
    private async Task LocalFrameAsync(string html)
    {
        await page.RouteAsync("**/fr?runinframe=1", r => r.FulfillAsync(new()
        {
            ContentType = "text/html; charset=utf-8", Body = html
        }));
        await page.SetContentAsync("""
            <button>Rechercher</button><iframe src="/fr?runinframe=1"></iframe>
            """);
        await Ui.App(page).GetByRole(AriaRole.Menuitem, new() { Name = "Clients", Exact = true }).WaitForAsync();
    }

    /// <summary>
    /// Verifies the French search caption for each logical list name.
    /// </summary>
    [TestCase("Customers", "Clients")]
    [TestCase("Vendors", "Fournisseurs")]
    [TestCase("Items", "Articles")]
    [TestCase("Sales Orders", "Documents de vente")]
    [TestCase("Posted Sales Shipments", "Livraisons de ventes reportées")]
    [TestCase("Posted Sales Invoices", "Factures ventes reportées")]
    public async Task FrenchListSearch(string logical, string expected)
    {
        await LocalFrameAsync($"""
            <button role="menuitem">Clients</button>
            <input aria-label="Dites-moi ce que vous voulez faire." oninput="document.querySelector('section').hidden=this.value!=='{expected}'">
            <section hidden><div role="gridcell" aria-label="{expected} Listes Mis en favori">
            <span onclick="document.querySelector('form').hidden=false">{expected}</span></div></section>
            <form hidden aria-label="{expected}">Liste</form>
            """);
        await new RoleCenterPage(page).NavigateToAsync(logical);
        var input = Ui.App(page).GetByRole(AriaRole.Textbox);
        Assert.That(await input.InputValueAsync(), Is.EqualTo(expected));
    }

    /// <summary>
    /// Distinguishes the order number in the heading from a line item number.
    /// </summary>
    [Test]
    public async Task FrenchOrderUsesHeadingAndNotLineNumber()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Document de vente">
            <h2>S-ORD101001 ∙ Adatum Corporation</h2>
            <input aria-label="État" id="state" value="Ouvert">
            <input aria-label="N° document externe">
            <div role="grid" aria-label="Lignes">
            <input aria-label="N° (Vide)"><input aria-label="Quantité (Vide)"></div>
            <div role="menuitem" aria-label="Libérer"><button type="button" onclick="document.querySelector('#state').value='Libéré'">Libérer</button></div>
            </form>
            """);
        var entity = new EntityPage(page, "Sales Orders", "Sales Order");
        var order = new SalesOrderPage(page);
        await entity.FillAsync("External Document No.", "QA_123");
        await order.AddLineAsync("1000", 1);
        await order.CheckLineAsync("1000");
        Assert.That(await entity.NumberAsync(), Is.EqualTo("S-ORD101001"));
        await order.ReleaseAsync();
        Assert.That(await order.Status.InputValueAsync(), Is.EqualTo("Libéré"));
    }

    /// <summary>
    /// Recognizes the Microsoft confirmation that uses the past tense.
    /// </summary>
    [Test]
    public async Task LogoutPastTense()
    {
        await page.GotoAsync("https://login.microsoftonline.com/common/logout");
        await page.SetContentAsync("<h1>You signed out of your account</h1>");
        await Ui.WaitForSignedOutAsync(page, 2000);
    }
    /// <summary>
    /// Checks French tile lookup and exact item number matching.
    /// </summary>
    [Test]
    public async Task FrenchTileAndExactItemNumber()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Clients">
              <div role="gridcell" aria-label="N°: 10000. Nom: Adatum Corporation. Solde ($): 0,00">Carte</div>
            </form>
            <form aria-label="Articles">
              <div role="gridcell">CC-1000</div><div role="gridcell">1936-S</div>
            </form>
            """);
        var clients = new EntityPage(page, "Customers", "Customer Card");
        var items = new EntityPage(page, "Items", "Item Card");
        Assert.That(await clients.Record("Adatum Corporation").CountAsync(), Is.EqualTo(1));
        Assert.That(await items.Record("1000").CountAsync(), Is.Zero);
        Assert.That(await items.Record("1936-S").CountAsync(), Is.EqualTo(1));
    }
    /// <summary>
    /// Checks navigation through visible French role center shortcuts.
    /// </summary>
    [TestCase("Customers","Clients")]
    [TestCase("Items","Articles")]
    [TestCase("Vendors","Fournisseurs")]
    public async Task FrenchShortcuts(string logical, string label)
    {
        await LocalFrameAsync($"""
            <button role="menuitem">Clients</button>
            <nav><button role="menuitem" aria-label="{label}, Affichez la liste" onclick="document.querySelector('form').hidden=false">{label}</button></nav>
            <form hidden aria-label="{label}">Liste</form>
            """);
        await new RoleCenterPage(page).NavigateToAsync(logical);
        Assert.That(await Ui.App(page).GetByRole(AriaRole.Form, new() { Name = label }).IsVisibleAsync(), Is.True);
    }

    /// <summary>
    /// Ensures a hidden sign-in prompt cannot obscure the ready application.
    /// </summary>
    [Test]
    public async Task HiddenMicrosoftPromptDoesNotMaskApp()
    {
        await page.SetContentAsync("<div hidden>Stay signed in?</div><button>Rechercher</button>");
        await new AzureADLoginPage(page).WaitForApplicationAsync(2000);
    }

    /// <summary>
    /// Exercises the French stay-signed-in prompt.
    /// </summary>
    [Test]
    public async Task FrenchMicrosoftPrompt()
    {
        await page.GotoAsync("https://login.microsoftonline.com/common/login");
        await page.SetContentAsync("""
            <h1>Rester connecté ?</h1>
            <button id="idBtn_Back" onclick="location.href='https://businesscentral.dynamics.com/ready'">Non</button>
            """);
        await page.RouteAsync("**/ready", route => route.FulfillAsync(new()
            { ContentType = "text/html", Body = "<button>Rechercher</button>" }));
        await new AzureADLoginPage(page).WaitForApplicationAsync(4000);
        Assert.That(new Uri(page.Url).Host, Is.EqualTo("businesscentral.dynamics.com"));
    }
    /// <summary>
    /// Checks creation when the new record opens in a modal dialog.
    /// </summary>
    [TestCase("Customers", "Clients", "Customer Card", "Fiche client", "C00050")]
    [TestCase("Items", "Articles", "Item Card", "Fiche d'article", "1000")]
    [TestCase("Vendors", "Fournisseurs", "Vendor Card", "Fiche fournisseur", "V00010")]
    [TestCase("Sales Orders", "Documents de vente", "Sales Order", "Document de vente", "Nouveau")]
    public async Task NewModalCard(string list, string actual, string card, string title, string number)
    {
        await LocalFrameAsync($"""
            <button role="menuitem">Clients</button>
            <form aria-label="{actual}"><button type="button" role="menuitem"
              onclick="document.querySelector('dialog').showModal()">Nouveau</button></form>
            <dialog aria-label="{number}">
              <h1>{title}</h1><h2>{number}</h2>
              <input aria-label="N°" value="{number}">
              <input aria-label="Nom">
              <button aria-expanded="false" onclick="this.nextElementSibling.hidden=false">Prix et vente</button>
              <input aria-label="Prix unitaire" hidden>
              <button onclick="this.parentElement.close()">Précédent</button>
            </dialog>
            """);
        var entity = new EntityPage(page, list, card);
        await entity.NewAsync();
        Assert.That(await entity.Field("No.").InputValueAsync(), Is.EqualTo(number));
        if (list == "Items")
        {
            await entity.ExpandPriceAsync();
            await entity.FillAsync("Unit Price", "42");
            Assert.That(await entity.Field("Unit Price").InputValueAsync(), Is.EqualTo("42"));
        }
        await entity.CloseCardAsync();
    }

    /// <summary>
    /// Limits retries after a simulated empty-password warning.
    /// </summary>
    [Test]
    public async Task EmptyPasswordWarningAllowsOneResubmission()
    {
        await page.GotoAsync("https://login.microsoftonline.com/common/login");
        await page.SetContentAsync("""
            <input type="password" id="i0118">
            <div id="passwordError" hidden>Please enter your password.</div>
            <button id="idSIButton9" onclick="if(this.textContent==='First'){document.querySelector('input').value='';document.querySelector('div').hidden=false;this.textContent='Second'}else{document.querySelector('div').hidden=true;this.textContent='Done'}">First</button>
            """);
        await new AzureADLoginPage(page).SubmitPasswordAsync("mock-only");
        Assert.That(await page.Locator("#idSIButton9").InnerTextAsync(), Is.EqualTo("Done"));
    }
    /// <summary>
    /// Tests the French delete action and handling of conflicting markers.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task FrenchCardToolbarCleanup(bool conflictingTag)
    {
        const string tag = "QA_0123456789abcdef";
        var mentioned = conflictingTag ? "QA_1111111111111111" : tag;
        await LocalFrameAsync($"""
            <button role="menuitem">Clients</button>
            <form aria-label="Clients"><button role="menuitem" type="button">Gérer</button></form>
            <form aria-label="Fiche client" id="card">
              <input aria-label="Nom" value="{tag}">
              <button type="button" title="Supprimer les informations"
                onclick="document.querySelector('dialog').showModal()"></button>
            </form>
            <dialog>Voulez-vous supprimer le client {mentioned} ?
              <button onclick="document.querySelector('#card').hidden=true;this.parentElement.close()">Oui</button>
            </dialog>
            """);
        var entity = new EntityPage(page, "Customers", "Customer Card");
        var actions = new CardActions(page, entity);
        if (conflictingTag)
        {
            Assert.ThrowsAsync<InvalidOperationException>(() => actions.DeleteAsync("Name", tag));
            Assert.That(await entity.Card.IsVisibleAsync(), Is.True);
        }
        else
        {
            await actions.DeleteAsync("Name", tag);
            Assert.That(await entity.Card.IsVisibleAsync(), Is.False);
        }
    }
    /// <summary>
    /// Opens an item through the number link in the matching QA row.
    /// </summary>
    [Test]
    public async Task OpenItemViaNumberInTaggedRow()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Articles" onsubmit="return false">
              <input type="search">
              <div role="row">
                <div role="gridcell"><button type="button" aria-label="N°, trié dans l'ordre Croissant 1002"
                onclick="document.querySelector('#card').hidden=false">1002</button></div>
                <div role="gridcell" aria-label="Description QA_8a9870a84a184cad"><input value="QA_8a9870a84a184cad"></div>
              </div>
            </form>
            <form id="card" aria-label="Fiche d'article" hidden>
              <input aria-label="N°" value="1002"><input aria-label="Description" value="QA_8a9870a84a184cad">
            </form>
            """);
        await new EntityPage(page,"Items","Item Card").OpenItemAsync("1002","QA_8a9870a84a184cad");
    }

    /// <summary>
    /// Prevents the vendor help dialog from being mistaken for the vendor card.
    /// </summary>
    [Test]
    public async Task VendorTeachingBubbleIsNotACard()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Nouveau - Fiche fournisseur"><input aria-label="Nom"></form>
            <div role="dialog" class="ms-TeachingBubble-content" aria-label="À propos des détails"><span>Fiche fournisseur</span></div>
            """);
        var card = new EntityPage(page,"Vendors","Vendor Card").Card;
        Assert.That(await card.CountAsync(), Is.EqualTo(1));
        Assert.That(await card.GetAttributeAsync("aria-label"), Is.EqualTo("Nouveau - Fiche fournisseur"));
    }

    /// <summary>
    /// Avoids submitting a matching customer search twice.
    /// </summary>
    [Test]
    public async Task ReuseCustomerSearchWithoutSecondEnter()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Clients"><input type="search" value="QA_test" onkeydown="document.querySelector('div').remove()">
              <div role="gridcell">QA_test</div></form>
            """);
        await new EntityPage(page,"Customers","Customer Card").SearchAsync("QA_test");
    }

    /// <summary>
    /// Accepts uppercase external references during order cleanup.
    /// </summary>
    [Test]
    public async Task UppercaseOrderReferenceCleanup()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Document de vente">
              <input aria-label="N° document externe" value="QA_DBD651A09D9F4EF2">
              <button type="button" title="Supprimer les informations" onclick="document.querySelector('dialog').showModal()">X</button>
            </form>
            <dialog>Supprimer QA_DBD651A09D9F4EF2 ?
              <button onclick="document.querySelector('form').hidden=true;this.parentElement.close()">Oui</button>
            </dialog>
            """);
        var order = new EntityPage(page,"Sales Orders","Sales Order");
        await new CardActions(page, order).DeleteAsync("External Document No.", "QA_DBD651A09D9F4EF2");
        Assert.That(await order.Card.IsVisibleAsync(), Is.False);
    }

    /// <summary>
    /// Exercises cells that swap display text for an input when clicked.
    /// </summary>
    [Test]
    public async Task ReadOnlyOrderCellsActivateOnClick()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Document de vente">
              <span role="textbox" aria-label="État" aria-readonly="true">Ouvert</span>
              <div role="grid" aria-label="Lignes">
                <div role="gridcell" aria-label="N° (Vide)"><span role="textbox" aria-label="N° (Vide)" aria-readonly="true">(Vide)</span></div>
                <div role="gridcell" aria-label="Quantité (Vide)"><span role="textbox" aria-label="Quantité (Vide)" aria-readonly="true">(Vide)</span></div>
              </div>
            </form>
            <script>
              document.querySelectorAll('[role=gridcell] span').forEach(span => {
                span.onclick = () => {
                  const input = document.createElement('input');
                  span.replaceWith(input);
                  input.focus();
                  input.onblur = () => { span.textContent = input.value; input.replaceWith(span); };
                };
              });
            </script>
            """);
        var order = new SalesOrderPage(page);
        await SalesOrderPage.ExpectFieldAsync(order.Status, Labels.Match("Open"));
        await order.AddLineAsync("1000", 1);
        await order.CheckLineAsync("1000");
    }

    /// <summary>
    /// Checks current and legacy test markers and rejects unrelated names.
    /// </summary>
    [Test]
    public void CleanupTags()
    {
        foreach (var tag in new[] { "QA_Client_f973a15e9", "QA_Vendor_897f5c3b7",
            "QA_Item_48037ed1c02", "QA_ORDER_0323F8A61A", "QA_0123456789abcdef" })
            Assert.That(CardActions.ValidTag(tag), Is.True, tag);
        Assert.That(CardActions.ValidTag("QA_Client_123"), Is.False);
        Assert.That(CardActions.ValidTag("Adatum Corporation"), Is.False);
    }

    /// <summary>
    /// Distinguishes list search from the separate Find Entries command.
    /// </summary>
    [TestCase("Livraisons ventes reportées", "Rechercher", "Posted Sales Shipments")]
    [TestCase("Factures ventes reportées", "Rechercher", "Posted Sales Invoices")]
    [TestCase("Posted Sales Shipments", "Search", "Posted Sales Shipments")]
    public async Task SearchIgnoresEntriesAction(string title, string search, string list)
    {
        await LocalFrameAsync($"""
            <button role="menuitem">Clients</button>
            <form aria-label="{title}" onsubmit="return false">
              <button role="menuitem" type="button">{search} des écritures...</button>
              <div role="menuitem" title="{search} {title}" onclick="document.querySelector('input').hidden=false"><span aria-hidden="true">🔍</span></div>
              <input type="search" hidden>
            </form>
            """);
        var entity = new EntityPage(page, list, "Posted Sales Shipment");
        await entity.FilterAsync("S-SHPT102297");
        Assert.That(await entity.List.GetByRole(AriaRole.Searchbox).InputValueAsync(), Is.EqualTo("S-SHPT102297"));
    }

    /// <summary>
    /// Uses the source order when the shipment hides the external reference.
    /// </summary>
    [Test]
    public async Task ShipmentMatchesSourceOrderWithoutExternalReference()
    {
        await LocalFrameAsync("""
            <button role="menuitem">Clients</button>
            <form aria-label="Livraisons ventes reportées">
            <div role="row"><div role="gridcell" ondblclick="document.querySelector('#card').hidden=false">S-SHPT102297</div>Adatum Corporation</div>
            </form>
            <form hidden id="card" aria-label="Livraison vente reportée">
              <h2>S-SHPT102297 ∙ Adatum Corporation</h2>
              <span role="textbox" aria-label="N° commande" aria-readonly="true">S-ORD101019</span>
            </form>
            """);
        var posted = new PostedShipmentPage(new EntityPage(page, "Posted Sales Shipments", "Posted Sales Shipment"));
        Assert.That(await posted.FindAsync("Adatum Corporation", "S-ORD101019"), Is.EqualTo("S-SHPT102297"));
        Assert.ThrowsAsync<InvalidOperationException>(() => posted.VerifyAsync("S-SHPT102298", "S-ORD101019"));
    }

    /// <summary>
    /// Skips another invoice for the same customer until the order number matches.
    /// </summary>
    [Test]
    public async Task PostedInvoiceSkipsUnrelatedOrder()
    {
        await LocalFrameAsync("""
          <button role="menuitem">Clients</button>
          <form aria-label="Factures ventes reportées">
            <button type="button" aria-label="N° PS-INV103191" onclick="showInvoice(this,'S-ORD101001')">PS-INV103191</button>
            <button type="button" aria-label="N° PS-INV103297" onclick="showInvoice(this,'S-ORD101020')">PS-INV103297</button>
          </form>
          <form hidden id="invoice" aria-label="Fact. vente reportée">
            <button type="button" onclick="this.form.hidden=true">Précédent</button>
            <h2></h2><span role="textbox" aria-label="N° commande" aria-readonly="true"></span>
          </form>
          <script>
          function showInvoice(button, order) {
            document.querySelector('h2').textContent=button.textContent+' ∙ Adatum Corporation';
            document.querySelector('span').textContent=order;
            document.querySelector('#invoice').hidden=false;
          }
          </script>
          """);
        var posted = new PostedInvoicePage(new EntityPage(page, "Posted Sales Invoices", "Posted Sales Invoice"));
        Assert.That(await posted.FindAsync("S-ORD101020"), Is.EqualTo("PS-INV103297"));
        Assert.ThrowsAsync<InvalidOperationException>(() => posted.VerifyAsync("PS-INV103191", "S-ORD101020"));
    }
}
