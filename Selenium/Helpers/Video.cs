using System.Diagnostics;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text;

namespace ERA.D365.Tests.Selenium.Helpers;

// Chrome provides viewport JPEGs over its local debugging endpoint. FFmpeg timestamps the stream.
public sealed class Video
{
    private readonly CancellationTokenSource stop = new();
    private readonly Task recording;
    public Video(string address, string file)
    {
        recording = Task.Run(() => Record(address, file));
    }
    public async Task Finish()
    {
        stop.Cancel();
        await recording.WaitAsync(TimeSpan.FromSeconds(25));
    }
    private async Task Record(string address, string file)
    {
        var uri = new Uri("http://" + address);
        if (!uri.IsLoopback) throw new InvalidOperationException("Local Chrome only");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        using var tabs = JsonDocument.Parse(await http.GetStringAsync(new Uri(uri, "/json/list")));
        var target = tabs.RootElement.EnumerateArray().First(x => x.GetProperty("type").GetString() == "page");
        var endpoint = new Uri(target.GetProperty("webSocketDebuggerUrl").GetString()!);
        if (!endpoint.IsLoopback) throw new InvalidOperationException("Local video endpoint required");
        using var ws = new ClientWebSocket();
        await ws.ConnectAsync(endpoint, CancellationToken.None);
        var info = new ProcessStartInfo(TestEnvironment.Optional("FFMPEG_PATH") ?? "ffmpeg")
        { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
        foreach (var s in new[]{"-loglevel","error","-y","-use_wallclock_as_timestamps","1","-f","image2pipe",
            "-vcodec","mjpeg","-i","pipe:0","-vf","scale=1920:1080,fps=10","-c:v","libx264","-preset","veryfast",
            "-pix_fmt","yuv420p","-movflags","+faststart",file}) info.ArgumentList.Add(s);
        using var process = Process.Start(info)!;
        try
        {
            int id = 0;
            var buffer = new byte[65536];
            do
            {
                var request = JsonSerializer.SerializeToUtf8Bytes(new
                {
                    id = ++id,
                    method = "Page.captureScreenshot",
                    @params = new { format = "jpeg", quality = 78 }
                });
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                await ws.SendAsync(new ArraySegment<byte>(request), WebSocketMessageType.Text, true, timeout.Token);
                using var frame = new MemoryStream();
                WebSocketReceiveResult result;
                do
                {
                    result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), timeout.Token);
                    if (result.MessageType == WebSocketMessageType.Close) throw new IOException("Chrome closed video stream");
                    frame.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);
                using var reply = JsonDocument.Parse(frame.ToArray());
                var jpeg = reply.RootElement.GetProperty("result").GetProperty("data").GetBytesFromBase64();
                await process.StandardInput.BaseStream.WriteAsync(jpeg, timeout.Token);
                await Task.Delay(125);
            } while (!stop.IsCancellationRequested);
        }
        finally
        {
            process.StandardInput.Close();
            if (!process.WaitForExit(12000)) process.Kill(true);
        }
        if (process.ExitCode != 0 || !File.Exists(file)) throw new IOException("FFmpeg encoding failed.");
    }
}
