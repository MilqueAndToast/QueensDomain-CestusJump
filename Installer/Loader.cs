using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace CestusJump;

internal enum LoaderState { Missing, Installed, Conflict }

internal static class Loader
{
    const string Url = "https://github.com/UE4SS-RE/RE-UE4SS/releases/download/experimental2/UE4SS_v4.0.0-83-gbe802251.zip";
    const string Digest = "3BF0F9D3AA128D59888456AF60880F57AF80CDCED4DB81698BCB31D5053C36B4";

    internal static byte[] Download()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(90), MaxResponseContentBufferSize = 10_000_000 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("CestusJump/1.0");
        try { return client.GetByteArrayAsync(Url).GetAwaiter().GetResult(); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            throw new IOException("UE4SS download failed. Check your connection or install UE4SS manually from its official GitHub releases.", e);
        }
    }

    internal static Dictionary<string, byte[]> Prepare(byte[] archive)
    {
        if (Convert.ToHexString(SHA256.HashData(archive)) != Digest)
            throw new InvalidDataException("The UE4SS download failed verification. No files were installed.");
        using var zip = new ZipArchive(new MemoryStream(archive), ZipArchiveMode.Read);
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in zip.Entries)
        {
            if (entry.Name.Length == 0) continue;
            var name = entry.FullName.Replace('/', '\\');
            if (name != "dwmapi.dll" && !name.StartsWith(@"ue4ss\", StringComparison.OrdinalIgnoreCase)
                || name.Split('\\').Any(part => part is "" or "." or ".." || part.Contains(':')))
                throw new InvalidDataException("Unexpected UE4SS archive path.");
            using var stream = entry.Open();
            using var data = new MemoryStream();
            stream.CopyTo(data);
            files.Add(name, data.ToArray());
        }
        // Match the tested setup: don't turn on the bundled developer mods.
        const string list = @"ue4ss\Mods\mods.txt";
        string config = Regex.Replace(Encoding.UTF8.GetString(files[list]), @"(?m):[ \t]*1(?=[ \t]*\r?$)", ": 0");
        files[list] = Encoding.UTF8.GetBytes(config);
        return files;
    }
}
