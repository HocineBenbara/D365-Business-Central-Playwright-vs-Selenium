using OpenQA.Selenium.Support.UI;
using OpenQA.Selenium.Interactions;
using System.Text.RegularExpressions;

namespace ERA.D365.Tests.Selenium.Pages;

/// <summary>
/// Centralizes frame switching, localized control lookup and explicit WebDriver
/// waits.
/// </summary>
public sealed class Ui(IWebDriver driver, int pauseMs = 0)
{
    public IWebDriver Driver => driver;
    public const string ActionsCss = "button,[role=button],[role=menuitem],[role=tab],a";
    public const string Forms = "form,[role=form],dialog,[role=dialog]";
    public const string Fields = "input,select,textarea,[role=textbox],[role=combobox],[role=spinbutton]";
    public const string Cells = "[role=gridcell],td";
    public static Regex Exactly(params string[] names) =>
        new("^(?:" + string.Join("|", names.Select(Regex.Escape)) + ")$", RegexOptions.IgnoreCase);

    /// <summary>
    /// Retries transient WebDriver lookups until a result is available or the timeout
    /// expires.
    /// </summary>
    public T Wait<T>(Func<T?> probe, string description, int seconds = 30) where T : class
    {
        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(seconds))
        { PollingInterval = TimeSpan.FromMilliseconds(220), Message = description };
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException), typeof(NoSuchElementException),
            typeof(NoSuchFrameException));
        return wait.Until(_ => probe())!;
    }

    public void Until(Func<bool> test, string description, int seconds = 30) =>
        Wait(() => test() ? "ok" : null, description, seconds);

    // Read labels in one browser round trip. Interactions always use native WebDriver.
    /// <summary>
    /// Resolves visible controls by label, title or text in one browser call.
    /// </summary>
    public IWebElement? Find(string css, Regex? name = null, IWebElement? root = null, bool unique = false)
    {
        const string query = """
            const [root, css, pattern, unique] = arguments;
            const re = pattern ? new RegExp(pattern,'i') : null;
            const norm = s => (s||'').replace(/\s+/g,' ').trim();
            const matches = [];
            for(const e of (root||document).querySelectorAll(css)){
              if(!e.getClientRects().length || getComputedStyle(e).visibility==='hidden')continue;
              if(re){
                const labelled=(e.getAttribute('aria-labelledby')||'').split(/\s+/)
                    .map(id=>document.getElementById(id)?.innerText).join(' ');
                const values=[labelled,e.getAttribute('aria-label'),e.title,
                    e.labels?.[0]?.innerText,e.getAttribute('placeholder'),e.innerText];
                if(e.matches('form,[role=form],[role=dialog],dialog')){
                  if(e.matches('.ms-TeachingBubble-content,[aria-labelledby^="teaching-bubble-title"]'))continue;
                  values.push(e.querySelector('h1,[role=heading]')?.innerText);
                }
                if(!values.some(v=>v && re.test(norm(v))))continue;
              }
              if(!unique)return e;
              matches.push(e);
            }
            return matches.length===1 ? matches[0] : null;
            """;
        return (IWebElement?)((IJavaScriptExecutor)driver).ExecuteScript(query, root!, css,
            name?.ToString().Replace(@"\ ", " ") ?? "", unique);
    }
    public IWebElement Get(string css, Regex? name = null, IWebElement? root = null, int seconds = 30) =>
        Wait(() => Find(css, name, root), $"Missing {css} {name}", seconds);
    public IWebElement Button(IWebElement? root, params string[] names) =>
        Get(ActionsCss, Exactly(names), root);
    public void Pause() { if (pauseMs > 0) Thread.Sleep(pauseMs); }
    public void Click(IWebElement e) { Pause(); e.Click(); }
    public void Double(IWebElement e) { Pause(); new Actions(driver).DoubleClick(e).Perform(); }
    public void Fill(IWebElement e, string value, string? finish = null)
    {
        Pause();
        e.SendKeys(Keys.Control + "a" + Keys.Null + value);
        if (finish != null) e.SendKeys(finish);
    }
    public static string Read(IWebElement e) =>
        (e.GetDomProperty("value") ?? e.Text).Trim();
    public void Top() => driver.SwitchTo().DefaultContent();
    /// <summary>
    /// Targets the iframe that hosts Business Central records and lists.
    /// </summary>
    public void App()
    {
        Top();
        driver.SwitchTo().Frame(Get("iframe[src*='runinframe=1']"));
    }
    public void Dismiss()
    {
        var help = Find("[role=dialog]", new Regex("^(About |À propos)"));
        if (help != null && Find(ActionsCss, Exactly("Dismiss", "Skip", "Ignorer"), help) is { } close)
            Click(close);
    }
}
