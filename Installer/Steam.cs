using Microsoft.Win32;
using System.Text.RegularExpressions;

namespace CestusJump;

internal static class Steam
{
    private const string AppId = "1799840";

    internal static IEnumerable<string> Roots()
    {
        foreach (var (key, value) in new[] {
            (@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath"),
            (@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
            (@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath") })
        {
            string? root;
            try { root = Registry.GetValue(key, value, null) as string; }
            catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException) { continue; }
            if (root != null) yield return root;
        }
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
    }

    // Steam stores library paths as quoted VDF strings with escaped backslashes.
    private static IEnumerable<string> Values(string file, string key)
    {
        string text;
        try { text = File.ReadAllText(file); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { yield break; }
        foreach (Match pair in Regex.Matches(text, "\"([^\"\\r\\n]+)\"\\s+\"([^\"\\r\\n]*)\""))
            if (pair.Groups[1].Value.Equals(key, StringComparison.OrdinalIgnoreCase))
                yield return pair.Groups[2].Value.Replace(@"\\", @"\");
    }

    internal static string[] Find(IEnumerable<string> roots)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var library in Values(Path.Combine(root, "steamapps", "libraryfolders.vdf"), "path").Prepend(root))
            {
                if (!Path.IsPathFullyQualified(library)) continue;
                var apps = Path.Combine(library, "steamapps");
                var manifest = Path.Combine(apps, $"appmanifest_{AppId}.acf");
                if (Values(manifest, "appid").FirstOrDefault() != AppId) continue;
                var name = Values(manifest, "installdir").FirstOrDefault();
                if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) continue;
                var candidate = Path.Combine(apps, "common", name);
                if (InstallTarget.IsGame(candidate) && seen.Add(Path.GetFullPath(candidate)))
                    found.Add(Path.GetFullPath(candidate));
            }
        }
        return found.ToArray();
    }
}
