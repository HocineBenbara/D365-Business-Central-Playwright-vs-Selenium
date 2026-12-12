using System.Net;
using ERA.D365.Tests.Selenium.Helpers;
using static ERA.D365.Tests.Selenium.Helpers.TestEnvironment;
using OpenQA.Selenium.Chrome;

namespace ERA.D365.Tests.Selenium.Tests;

/// <summary>
/// Manages the browser lifecycle, per-test evidence and cleanup failures.
/// </summary>
[NonParallelizable]
public abstract class BaseTest
{
    private static readonly string ResultsRoot = Path.Combine(ProjectRoot, "Test_Results");
    private string evidenceId = "", screenshotsFolder = "", videoFile = "";
    private DateTime startedUtc;
    private Video? video;
    private ChromeDriver? driver;
    protected Ui UiBrowser = null!;
    protected TestDataCleanup Cleanup = new();
    protected virtual bool Interactive => false;
    protected virtual bool Writes => false;
    protected virtual bool Posting => false;
    protected bool PostingRequested;
    private string VideoMode => (Optional("D365_VIDEO") ?? "always").ToLowerInvariant();

    /// <summary>
    /// Checks write permissions and configures a fresh browser and evidence folder.
    /// </summary>
    [SetUp]
    public void Start()
    {
        driver = null;
        video = null;
        PostingRequested = false;
        Cleanup = new();
        if (Writes && !Enabled("D365_ALLOW_MUTATION")) Assert.Ignore("Mutation disabled");
        if (Posting && !Enabled("D365_ALLOW_POSTING")) Assert.Ignore("Posting disabled");
        var url = WebUrl();
        if (Writes && !RoleCenterPage.ExplicitTarget(url)) throw new InvalidOperationException("Explicit tenant and Production URL required.");
        startedUtc = DateTime.UtcNow;
        evidenceId = $"{TestContext.CurrentContext.Test.Name}_{startedUtc:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..6]}";
        screenshotsFolder = Path.Combine(ResultsRoot, "Screenshots", evidenceId);
        Directory.CreateDirectory(screenshotsFolder);
        driver = Browser.Start(false, !Interactive && Enabled("D365_REUSE_AUTH"));
        UiBrowser = new Ui(driver, TestContext.Parameters.Get("SlowMo", 500));
        if (VideoMode != "off")
        {
            videoFile = Path.Combine(ResultsRoot, "Videos", evidenceId + ".mp4");
            Directory.CreateDirectory(Path.GetDirectoryName(videoFile)!);
            video = Browser.Record(driver, videoFile);
        }
    }
    protected void Login() => new LoginPage(UiBrowser).Login(Interactive);
    /// <summary>
    /// Saves a screenshot under the current test and attaches it to the NUnit result.
    /// </summary>
    protected void Capture(string name)
    {
        var file = Path.Combine(screenshotsFolder, name + ".png");
        driver!.GetScreenshot().SaveAsFile(file);
        TestContext.AddTestAttachment(file, name);
    }
    /// <summary>
    /// Registers cleanup before later assertions can fail. Posting attempts require
    /// reconciliation.
    /// </summary>
    protected void Track(string list, string card, string key, string tag, string? number)
    {
        Journal($"Pending cleanup {list} / {number} / {tag}");
        Cleanup.Register(tag, () =>
        {
            if (PostingRequested) { Journal("Retained for reconciliation " + tag); return Task.CompletedTask; }
            driver!.Navigate().GoToUrl(WebUrl());
            var page = new RoleCenterPage(UiBrowser).Open(list, card);
            page.Open(list == "Sales Orders" ? number! : tag, list == "Items" ? number : null);
            page.Delete(key, tag, number);
            Journal($"Removed {list} / {tag}");
            return Task.CompletedTask;
        });
    }
    /// <summary>
    /// Collects evidence, runs cleanup and closes the video stream before quitting
    /// Chrome.
    /// </summary>
    [TearDown]
    public async Task Finish()
    {
        if (driver == null) return;
        var result = TestContext.CurrentContext.Result;
        bool failed = result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed;
        var errors = new List<string>();
        var videos = new List<string>();
        try
        {
            if (failed) try { Capture("failure"); } catch (Exception e) { errors.Add(e.Message); }
            errors.AddRange(await Cleanup.RunAsync());
            if (errors.Count > 0) try { Capture("cleanup_failure"); } catch (Exception e) { errors.Add(e.Message); }
            if (video != null)
            {
                try
                {
                    await video.Finish();
                    if (VideoMode == "always" || failed || errors.Count > 0)
                    {
                        videos.Add(videoFile);
                        TestContext.AddTestAttachment(videoFile, "Video");
                    }
                    else File.Delete(videoFile);
                }
                catch (Exception e) { errors.Add("Video recording failed. Check FFmpeg. " + e.Message); }
            }
        }
        finally { driver.Dispose(); driver = null; }
        WriteReport(errors.Count > 0 ? "Failed" : result.Outcome.Status.ToString(), result.Message, result.StackTrace, errors, videos);
        if (errors.Count > 0) Assert.Fail(string.Join(Environment.NewLine, errors));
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
            <p>Status: <b>{E(status)}</b> | Selenium · Started (UTC): {startedUtc:u}</p>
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
