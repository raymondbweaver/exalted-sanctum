using System.Text.RegularExpressions;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace ExaltedSanctum.Platform;

public sealed partial class PlayServer
{
    private readonly string folder;
    private readonly string? host;
    private readonly int wsPort;
    private readonly bool? secure;
    private readonly ContentTypes types = new();

    public PlayServer(string siteFolder, IConfiguration configuration, string? publicHost)
    {
        folder = Path.Combine(siteFolder, "play");
        var configured = configuration["Play:Host"];
        host = !string.IsNullOrWhiteSpace(configured) ? configured.Trim() : string.IsNullOrWhiteSpace(publicHost) ? null : publicHost.Trim();
        wsPort = int.TryParse(configuration["Play:WsPort"], out var port) ? port : 0;
        secure = bool.TryParse(configuration["Play:Secure"], out var fixedSecure) ? fixedSecure : null;
    }

    public bool Published => File.Exists(Path.Combine(folder, "index.html"));

    [GeneratedRegex(@"^[A-Za-z0-9.\-:\[\]]{1,253}\z")]
    private static partial Regex HostName();

    private string HostFor(HttpContext context) => host ?? context.Request.Host.Host;

    private bool SecureFor(HttpContext context) => secure ?? context.Request.IsHttps;

    public object Config(HttpContext context) => new { host = HostFor(context), wsPort, secure = SecureFor(context) };

    private string Policy(HttpContext context)
    {
        var target = HostFor(context);
        var socket = HostName().IsMatch(target) && wsPort > 0 ? " " + (SecureFor(context) ? "wss://" : "ws://") + target + ":" + wsPort : "";
        return "default-src 'self'; script-src 'self' 'unsafe-inline' 'wasm-unsafe-eval' blob:; worker-src 'self' blob:; style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data: blob:; font-src 'self' data:; media-src 'self' blob:; connect-src 'self' blob: data:" + socket +
            "; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
    }

    [GeneratedRegex("^[0-9a-f]{32}\\.")]
    private static partial Regex HashedName();

    public void MapFiles(IApplicationBuilder app) => app.Map("/play", branch =>
    {
        Directory.CreateDirectory(folder);
        var files = new PhysicalFileProvider(folder);
        branch.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        branch.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = files,
            ContentTypeProvider = types,
            OnPrepareResponse = file =>
            {
                var headers = file.Context.Response.Headers;
                var name = file.File.Name;
                if (name.EndsWith(".br", StringComparison.OrdinalIgnoreCase)) headers.ContentEncoding = "br";
                else if (name.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)) headers.ContentEncoding = "gzip";
                var hashed = file.Context.Request.Path.StartsWithSegments("/Build") && HashedName().IsMatch(name);
                headers.CacheControl = hashed ? "public, max-age=31536000, immutable" : "no-cache";
                headers.ContentSecurityPolicy = Policy(file.Context);
            }
        });
        branch.Run(context => { context.Response.StatusCode = StatusCodes.Status404NotFound; return Task.CompletedTask; });
    });

    private sealed class ContentTypes : IContentTypeProvider
    {
        private readonly FileExtensionContentTypeProvider known = new();

        public ContentTypes()
        {
            known.Mappings[".wasm"] = "application/wasm";
            known.Mappings[".data"] = "application/octet-stream";
            known.Mappings[".unityweb"] = "application/octet-stream";
        }

        public bool TryGetContentType(string subpath, out string contentType)
        {
            if (subpath.EndsWith(".br", StringComparison.OrdinalIgnoreCase) || subpath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
                subpath = subpath.Substring(0, subpath.Length - 3);
            return known.TryGetContentType(subpath, out contentType!);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
