using OpenQA.Selenium.Chrome;
using static ERA.D365.Tests.Selenium.Helpers.TestEnvironment;
namespace ERA.D365.Tests.Selenium.Helpers;

public static class Browser
{
    public static ChromeDriver Start(bool local = false, bool reuse = false)
    {
        var options = new ChromeOptions();
        options.AddArguments("--window-size=1920,1080", "--disable-dev-shm-usage", "--force-device-scale-factor=1");
        if (local || TestContext.Parameters.Get("Headless", "false") == "true") options.AddArgument("--headless=new");
        if (Optional("CHROME_BINARY") is { Length: > 0 } binary) options.BinaryLocation = binary;
        if (reuse) options.AddArgument("--user-data-dir=" + Path.Combine(ProjectRoot, ".auth", "selenium"));
        var service = Optional("CHROMEDRIVER_DIR") is { Length: > 0 } path ?
            ChromeDriverService.CreateDefaultService(path) : ChromeDriverService.CreateDefaultService();
        service.HideCommandPromptWindow = true;
        var driver = new ChromeDriver(service, options, TimeSpan.FromSeconds(100));
        driver.ExecuteCdpCommand("Emulation.setDeviceMetricsOverride", new Dictionary<string, object>
        { ["width"] = 1920, ["height"] = 1080, ["deviceScaleFactor"] = 1, ["mobile"] = false });
        return driver;
    }
    public static Video Record(ChromeDriver driver, string file)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(driver.Capabilities.GetCapability("goog:chromeOptions"));
        using var data = System.Text.Json.JsonDocument.Parse(json);
        return new Video(data.RootElement.GetProperty("debuggerAddress").GetString()!, file);
    }
}
