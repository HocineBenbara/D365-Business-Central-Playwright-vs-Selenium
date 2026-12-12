namespace ERA.D365.Tests.Selenium.Helpers;

public static class TestEnvironment
{
    public static readonly string ProjectRoot = Root();
    private static readonly Dictionary<string, string> Values = Load();

    private static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (dir.EnumerateFiles("*.csproj").Any()) return dir.FullName;
        return Directory.GetCurrentDirectory();
    }

    private static Dictionary<string, string> Load()
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var path = Path.Combine(ProjectRoot, ".env");
        if (File.Exists(path))
            foreach (var line in File.ReadLines(path))
            {
                var parts = line.Trim().Split('=', 2);
                if (parts.Length != 2 || parts[0].StartsWith('#')) continue;
                var v = parts[1].Trim();
                if (v.Length >= 2 && v[0] is '"' or '\'' && v[^1] == v[0]) v = v[1..^1];
                values[parts[0].Trim()] = v;
            }
        return values;
    }

    public static string? Optional(string key) =>
        Environment.GetEnvironmentVariable(key) ?? Values.GetValueOrDefault(key);
    public static string Required(string key) =>
        Optional(key) is { Length: > 0 } value ? value : throw new InvalidOperationException("Missing " + key);
    public static bool Enabled(string key) => bool.TryParse(Optional(key), out var flag) && flag;

    public static string WebUrl()
    {
        var url = new Uri(Required("D365_URL"));
        if (url.Scheme != "https" || !url.IsDefaultPort || url.Host != "businesscentral.dynamics.com"
            || url.UserInfo.Length != 0 || url.Fragment.Length != 0)
            throw new InvalidOperationException("Invalid Business Central URL.");
        return url.AbsoluteUri;
    }
}

public sealed class TestDataCleanup
{
    private readonly Stack<(string Name, Func<Task> Run)> jobs = new();
    public void Register(string name, Func<Task> run) => jobs.Push((name, run));
    public async Task<List<string>> RunAsync()
    {
        var failures = new List<string>();
        while (jobs.TryPop(out var job))
        {
            try { await job.Run(); }
            catch (Exception e) { failures.Add($"{job.Name}: {e.Message}"); }
        }
        return failures;
    }
}
