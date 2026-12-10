using System.Net;
using System.Text;
using LyoMicroServer.Shared.Crypto;
using LyoMicroServer.Shared.Formats;

namespace MiniResSrv;

public sealed class MiniResourceHttpServer : IDisposable
{
    private readonly ResourceCatalog _catalog;
    private readonly Action<string> _log;
    private readonly HttpListener _listener;
    private readonly HashSet<string> _blackList = new(StringComparer.OrdinalIgnoreCase);

    public MiniResourceHttpServer(ResourceCatalog catalog, Action<string> log)
    {
        _catalog = catalog;
        _log = log;

        var addr = string.IsNullOrWhiteSpace(catalog.Config.ListenAddress) ? "0.0.0.0" : catalog.Config.ListenAddress.Trim();
        var prefixHost = addr is "0.0.0.0" or "*" or "+" ? "*" : addr;
        var prefix = $"http://{prefixHost}:{catalog.Config.Port}/";

        _listener = new HttpListener();
        _listener.Prefixes.Add(prefix);
    }

    public void Run(CancellationToken cancellationToken)
    {
        _listener.Start();
        _log($"Listening on {_listener.Prefixes.First()}");

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var contextTask = _listener.GetContextAsync();
                contextTask.Wait(cancellationToken);
                var ctx = contextTask.Result;

                _ = Task.Run(() => Handle(ctx), cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // ignored
        }
        finally
        {
            _listener.Stop();
        }
    }

    private void Handle(HttpListenerContext ctx)
    {
        var ip = ctx.Request.RemoteEndPoint?.Address.ToString() ?? "unknown";
        try
        {
            if (_catalog.Config.EnableBlacklist && _blackList.Contains(ip))
            {
                _log($"黑名单拦截 IP: {ip}");
                KickSession(ctx.Response);
                return;
            }

            if (!string.Equals(ctx.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                KickSession(ctx.Response);
                return;
            }

            if (ctx.Request.ContentLength64 > 1024)
            {
                _log($"请求体过大(IP:{ip}, Size:{ctx.Request.ContentLength64}, URL:{ctx.Request.RawUrl})");
                KickSession(ctx.Response);
                return;
            }

            var path = ctx.Request.Url?.AbsolutePath ?? "/";

            if (string.Equals(path, "/Resources/List", StringComparison.OrdinalIgnoreCase))
            {
                HandleResourcesList(ctx, ip);
                return;
            }

            if (string.Equals(path, "/Resources/File", StringComparison.OrdinalIgnoreCase))
            {
                HandleResourcesFile(ctx, ip);
                return;
            }

            if (string.Equals(path, "/Resources/Ping", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.StatusCode = 200;
                WriteText(ctx.Response, "Status 200: OK");
                return;
            }

            if (path is "/" or "/index.html" or "/index.htm")
            {
                ctx.Response.StatusCode = 200;
                WriteText(ctx.Response, "Welcome!!!!!!!!");
                return;
            }

            HandleStatic(ctx);
        }
        catch (Exception ex)
        {
            _log($"异常(IP:{ip}, URL:{ctx.Request.RawUrl}): {ex.Message}");

            if (_catalog.Config.EnableBlacklist)
            {
                _blackList.Add(ip);
                _log($"加入黑名单(IP:{ip})");
            }

            KickSession(ctx.Response);
        }
    }

    private void HandleResourcesList(HttpListenerContext ctx, string ip)
    {
        var param = GetQueryParamRaw(ctx.Request, "Params");
        var decoded = WebUtility.UrlDecode(param ?? string.Empty) ?? string.Empty;

        string pass;
        try
        {
            pass = LockBoxCrypto.DecodeSource(decoded);
        }
        catch
        {
            pass = string.Empty;
        }

        if (!string.Equals(pass, _catalog.Config.Password, StringComparison.Ordinal))
        {
            _log($"资源列表密码错误(IP:{ip})");
            if (_catalog.Config.EnableBlacklist)
            {
                _blackList.Add(ip);
                _log($"加入黑名单(IP:{ip})");
            }

            KickSession(ctx.Response);
            return;
        }

        ctx.Response.StatusCode = 200;
        ctx.Response.ContentType = "application/octet-stream";
        ctx.Response.ContentLength64 = _catalog.CompressedList.Length;
        ctx.Response.OutputStream.Write(_catalog.CompressedList);
        ctx.Response.OutputStream.Close();
    }

    private void HandleResourcesFile(HttpListenerContext ctx, string ip)
    {
        var param = GetQueryParamRaw(ctx.Request, "Params");
        var decoded = WebUtility.UrlDecode(param ?? string.Empty) ?? string.Empty;

        MiniResRequest req;
        try
        {
            //解析出资源请求
            req = MiniResRequest.DecodeFromQueryParam(decoded, _catalog.Config.Password);
        }
        catch
        {
            _log($"资源请求解密失败(IP:{ip})");
            if (_catalog.Config.EnableBlacklist)
            {
                _blackList.Add(ip);
                _log($"加入黑名单(IP:{ip})");
            }

            KickSession(ctx.Response);
            return;
        }

        var nameUpper = req.FileName.ToUpperInvariant();

        if (req.Type == 0)
        {
            if (!_catalog.Images.TryGet(nameUpper, out var img))
            {
                KickSession(ctx.Response);
                return;
            }

            var bytes = img.GetEntryCompressed(req.Index);//根据获取资源分片
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "application/octet-stream";
            ctx.Response.ContentLength64 = bytes.Length;
            WriteBytesChunked(ctx.Response, bytes, _catalog.BufferSize);
            return;
        }

        if (req.Type == 1)
        {
            if (!_catalog.Files.TryGet(nameUpper, out var fileItem))
            {
                KickSession(ctx.Response);
                return;
            }

            if (!File.Exists(fileItem.PackedPath))
            {
                KickSession(ctx.Response);
                return;
            }

            using var fs = File.OpenRead(fileItem.PackedPath);
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "application/octet-stream";
            ctx.Response.ContentLength64 = fs.Length;
            WriteStreamChunked(ctx.Response, fs, _catalog.BufferSize);
            return;
        }

        KickSession(ctx.Response);
    }

    private void HandleStatic(HttpListenerContext ctx)
    {
        var path = ctx.Request.Url?.AbsolutePath ?? "/";

        var relative = path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_catalog.WwwRootFullPath, relative));

        if (!fullPath.StartsWith(_catalog.WwwRootFullPath, StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.StatusCode = 403;
            WriteText(ctx.Response, "Status 403: Forbidden");
            return;
        }

        if (!File.Exists(fullPath))
        {
            ctx.Response.StatusCode = 403;
            WriteText(ctx.Response, "Status 403: Forbidden");
            return;
        }

        using var fs = File.OpenRead(fullPath);
        ctx.Response.StatusCode = 200;
        ctx.Response.ContentType = GetContentType(path);
        ctx.Response.ContentLength64 = fs.Length;
        WriteStreamChunked(ctx.Response, fs, _catalog.BufferSize);
    }

    private static void KickSession(HttpListenerResponse resp)
    {
        resp.StatusCode = 400;
        WriteText(resp, "Status 400: Bad Request");
    }

    private static void WriteBytesChunked(HttpListenerResponse resp, ReadOnlySpan<byte> bytes, int chunkSize)
    {
        var stream = resp.OutputStream;
        var offset = 0;
        while (offset < bytes.Length)
        {
            var len = Math.Min(chunkSize, bytes.Length - offset);
            stream.Write(bytes.Slice(offset, len));
            offset += len;
        }

        stream.Close();
    }

    private static void WriteStreamChunked(HttpListenerResponse resp, Stream input, int chunkSize)
    {
        var buffer = new byte[chunkSize];
        var stream = resp.OutputStream;
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            stream.Write(buffer, 0, read);
        }

        stream.Close();
    }

    private static void WriteText(HttpListenerResponse resp, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        resp.ContentType = "text/plain; charset=utf-8";
        resp.ContentLength64 = bytes.Length;
        resp.OutputStream.Write(bytes);
        resp.OutputStream.Close();
    }

    private static string GetContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".html" or ".htm" => "text/html",
            ".js" => "text/js",
            ".css" => "text/css",
            ".txt" => "text/plain",
            ".rar" or ".zip" => "application/octet-stream",
            _ => "application/octet-stream"
        };
    }

    private static string? GetQueryParamRaw(HttpListenerRequest request, string key)
    {
        // HttpListenerRequest.QueryString treats '+' as space; Delphi clients usually URL-encode base64, so '+'
        // should arrive as %2B. We still prefer raw parsing to avoid surprises.
        var query = request.Url?.Query;
        if (string.IsNullOrEmpty(query))
        {
            return null;
        }

        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = part.IndexOf('=');
            if (idx < 0)
            {
                continue;
            }

            var k = part[..idx];
            if (!string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return part[(idx + 1)..];
        }

        return null;
    }

    public void Dispose()
    {
        _listener.Close();
    }
}
