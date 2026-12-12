using System.Net;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using ERA.D365.Tests.Playwright.Helpers;
using ERA.D365.Tests.Playwright.Pages;

namespace ERA.D365.Tests.Playwright.Tests;

/// <summary>
/// Manages the browser lifecycle, per-test evidence and cleanup failures.
/// </summary>
[NonParallelizable]
public abstract class BaseTest : PageTest
{
    private static readonly string ResultsRoot = Path.Combine(TestEnvironment.ProjectRoot, "Test_Results");
    private static readonly string AuthFile = Path.Combine(TestEnvironment.ProjectRoot, ".auth", "state.json");


    private string evidenceId = "";
    private string screenshotsFolder = "";
    private DateTime startedUtc;

    protected TestDataCleanup Cleanup { get; private set; } = new();

    /// <summary>
    /// Business tests reuse one signed-in browser session; login tests must not.
    /// </summary>
    protected virtual bool RequireInteractiveLogin => false;
    protected virtual bool UseSavedSession => false;

    /// <summary>
    /// "failures", "always" (default) or "off".
    /// </summary>
    private static string VideoMode => (TestEnvironment.Optional("D365_VIDEO") ?? "always").ToLowerInvariant() switch
    {
        "always" => "always",
        "off" => "off",
        _ => "failures",
    };

    /// <summary>
    /// Configures the viewport, optional video recording and eligible saved sessions.
    /// </summary>
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = new BrowserNewContextOptions { ViewportSize = new() { Width = 1920, Height = 1080 } };
        if (VideoMode != "off")
        {
            options.RecordVideoDir = Path.Combine(ResultsRoot, "Videos", "_pending", Guid.NewGuid().ToString("N"));
            options.RecordVideoSize = new RecordVideoSize { Width = 1920, Height = 1080 };
        }
        if (UseSavedSession && File.Exists(AuthFile))
            options.StorageStatePath = AuthFile;
        return options;
    }

    /// <summary>
    /// Creates an evidence directory and a fresh cleanup stack for this test.
    /// </summary>
    [SetUp]
    public void BaseSetUp()
    {

        Cleanup = new TestDataCleanup();
        startedUtc = DateTime.UtcNow;
        evidenceId = $"{Sanitize(TestContext.CurrentContext.Test.Name)}_{startedUtc:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..6]}";
        screenshotsFolder = Path.Combine(ResultsRoot, "Screenshots", evidenceId);
        Directory.CreateDirectory(screenshotsFolder);
        Page.SetDefaultTimeout(30_000);
    }

    /// <summary>
    /// Uses the current browser session when allowed and waits for the role center.
    /// </summary>
    protected async Task NavigateAndLoginAsync()
    {
        await Page.GotoAsync(TestEnvironment.WebUrl(), new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var login = new AzureADLoginPage(Page);
        var roleCenter = new RoleCenterPage(Page);

        var loginForm = Page.Locator("#i0116:visible");
        await loginForm.Or(Ui.SearchButton(Page)).First.WaitForAsync(new() { Timeout = 60_000 });
        if (await loginForm.IsVisibleAsync())
        {
            await login.LoginAsync(TestEnvironment.Required("D365_USERNAME"), TestEnvironment.Required("D365_PASSWORD"));
        }
        else if (!UseSavedSession && RequireInteractiveLogin)
        {
            throw new InvalidOperationException("Login form was bypassed. Check automatic sign-in.");
        }

        await roleCenter.WaitUntilLoadedAsync();
        if (UseSavedSession) await SaveSessionAsync();
    }

    /// <summary>
    /// Stores private browser state for later tests that allow session reuse.
    /// </summary>
    private async Task SaveSessionAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(AuthFile)!);
        await Context.StorageStateAsync(new() { Path = AuthFile });
    }

    /// <summary>
    /// Writes a timestamped record identifier to the test evidence and NUnit output.
    /// </summary>
    protected void Journal(string message)
    {
        var path = Path.Combine(screenshotsFolder, "records.txt");
        File.AppendAllText(path, $"{DateTime.UtcNow:u} {message}{Environment.NewLine}");
        TestContext.Progress.WriteLine(message);
    }

    /// <summary>
    /// Saves a screenshot under the current test and attaches it to the NUnit result.
    /// </summary>
    protected async Task CaptureAsync(string name)
    {
        var path = Path.Combine(screenshotsFolder, $"{Sanitize(name)}.png");
        await Page.ScreenshotAsync(new() { Path = path, FullPage = true });
        TestContext.AddTestAttachment(path, name);
    }

    /// <summary>
    /// Captures failures, runs cleanup and finalizes the video before writing the
    /// report.
    /// </summary>
    [TearDown]
    public async Task BaseTearDown()
    {
        var result = TestContext.CurrentContext.Result;
        var errors = new List<string>();
        var testFailed = result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed;
        var skipped = result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Skipped;

        if (testFailed)
        {
            try { await CaptureAsync("failure"); }
            catch (Exception ex) { errors.Add($"Failure screenshot: {ex.Message}"); }
        }

        try { errors.AddRange(await Cleanup.RunAsync()); }
        catch (Exception ex) { errors.Add($"Cleanup crashed: {ex.Message}"); }


        if (errors.Count > 0)
        {
            try { await CaptureAsync("cleanup_failure"); }
            catch (Exception ex) { errors.Add($"Cleanup screenshot: {ex.Message}"); }
        }

        var keepVideo = VideoMode == "always" || testFailed || errors.Count > 0;
        var savedVideos = new List<string>();
        if (VideoMode != "off")
        {
            try
            {
                var videos = Page.Context.Pages.Select(p => p.Video).Where(v => v is not null).Select(v => v!).ToList();
                await Page.Context.CloseAsync();
                var index = 0;
                foreach (var video in videos)
                {
                    if (keepVideo && !skipped)
                    {
                        var target = Path.Combine(ResultsRoot, "Videos", $"{evidenceId}_{++index}.webm");
                        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                        await video.SaveAsAsync(target);
                        savedVideos.Add(target);
                        TestContext.AddTestAttachment(target, "Video");
                    }
                    await video.DeleteAsync();
                }
            }
            catch (Exception ex) { if (!skipped) errors.Add($"Video: {ex.Message}"); }
        }

        var status = errors.Count == 0 ? result.Outcome.Status.ToString() : "Failed";
        try { WriteReport(status, result.Message, result.StackTrace, errors, savedVideos); }
        catch (Exception ex) { TestContext.Progress.WriteLine($"Report not written: {ex.Message}"); }

        if (testFailed && errors.Count > 0)
            TestContext.Error.WriteLine(string.Join(Environment.NewLine, errors));
        else if (errors.Count > 0)
            Assert.Fail("Teardown errors:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
    }

    /// <summary>
    /// Writes an HTML report with encoded diagnostics and relative links to local
    /// evidence.
    /// </summary>
    private void WriteReport(string status, string? message, string? stack, List<string> errors, List<string> videos)
    {
        var reportsFolder = Path.Combine(ResultsRoot, "Reports");
        Directory.CreateDirectory(reportsFolder);
        var shots = Directory.Exists(screenshotsFolder) ? Directory.GetFiles(screenshotsFolder, "*.png") : [];

        string E(string? text) => WebUtility.HtmlEncode(text ?? "");
        string Link(string path) => $"<li><a href=\"{E(Path.GetRelativePath(reportsFolder, path).Replace('\\', '/'))}\">{E(Path.GetFileName(path))}</a></li>";

        var journal = Path.Combine(screenshotsFolder, "records.txt");
        var html = $"""
            <!doctype html><html><head><meta charset="utf-8"><title>{E(TestContext.CurrentContext.Test.Name)}</title></head><body>
            <h1>{E(TestContext.CurrentContext.Test.Name)}</h1>
            <p>Status: <b>{E(status)}</b> | Started (UTC): {startedUtc:u}</p>
            {(string.IsNullOrEmpty(message) ? "" : $"<pre>{E(message)}</pre>")}
            {(string.IsNullOrEmpty(stack) ? "" : $"<pre>{E(stack)}</pre>")}
            {(errors.Count == 0 ? "" : $"<h2>Teardown errors</h2><ul>{string.Concat(errors.Select(x => $"<li>{E(x)}</li>"))}</ul>")}
            {(File.Exists(journal) ? $"<h2>Records</h2><pre>{E(File.ReadAllText(journal))}</pre>" : "")}
            <h2>Screenshots</h2><ul>{string.Concat(shots.Select(Link))}</ul>
            <h2>Videos</h2><ul>{string.Concat(videos.Select(Link))}</ul>
            </body></html>
            """;
        File.WriteAllText(Path.Combine(reportsFolder, $"{evidenceId}.html"), html);
    }

    private static string Sanitize(string value) =>
        string.Concat(value.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c == ' ' ? '_' : c));
}
