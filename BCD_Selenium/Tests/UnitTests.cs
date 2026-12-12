using ERA.D365.Tests.Selenium.Helpers;
namespace ERA.D365.Tests.Selenium.Tests;

/// <summary>
/// Tests URL restrictions, marker validation and cleanup without launching Chrome.
/// </summary>
[TestFixture, Category("Unit")]
public class UnitTests
{
    /// <summary>
    /// Checks accepted sign-in URLs and rejects deceptive hosts and insecure schemes.
    /// </summary>
    [TestCase("https://login.microsoftonline.com/common", true)]
    [TestCase("https://login.microsoftonline.com.invalid/", false)]
    [TestCase("http://login.microsoftonline.com/", false)]
    [TestCase("https://login.microsoftonline.com@untrusted.invalid/", false)]
    public void LoginOrigin(string url, bool allowed) => Assert.That(LoginPage.Trusted(url), Is.EqualTo(allowed));

    /// <summary>
    /// Accepts generated test markers and rejects names that cannot identify test data.
    /// </summary>
    [TestCase("QA_Client_123456789", true)]
    [TestCase("QA_Item_0123456789a", true)]
    [TestCase("QA_Vendor_1234abcde", true)]
    [TestCase("QA_ORDER_01234ABCDE", true)]
    [TestCase("QA_Client_123", false)]
    [TestCase("Adatum Corporation", false)]
    public void Marker(string value, bool valid) => Assert.That(EntityPage.SafeTag(value), Is.EqualTo(valid));

    /// <summary>
    /// Checks which URLs qualify as explicit targets for data changes.
    /// </summary>
    [TestCase("https://businesscentral.dynamics.com/", false)]
    [TestCase("https://businesscentral.dynamics.com/00000000-0000-0000-0000-000000000001/Production", true)]
    [TestCase("https://example.com/00000000-0000-0000-0000-000000000001/Production", false)]
    public void ExplicitTarget(string url, bool valid) => Assert.That(RoleCenterPage.ExplicitTarget(url), Is.EqualTo(valid));

    /// <summary>
    /// Verifies that one failed cleanup job does not prevent the remaining jobs.
    /// </summary>
    [Test]
    public async Task CleanupContinuesAfterFailure()
    {
        var stack = new TestDataCleanup();
        bool ran = false;
        stack.Register("first", () => { ran = true; return Task.CompletedTask; });
        stack.Register("second", () => throw new Exception("expected"));
        Assert.That(await stack.RunAsync(), Has.Count.EqualTo(1));
        Assert.That(ran, Is.True);
    }
}
