using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace CestusJump;

internal sealed class InstallTarget(string root)
{
    const string Win = @"QueensDomain\Binaries\Win64";
    const string Paks = @"QueensDomain\Content\Paks";
    const string Stock = Paks + @"\QueensDomain-WindowsNoEditor.pak";
    const string Mods = Win + @"\ue4ss\Mods";
    const string ListFile = Mods + @"\mods.txt";
    const string Script = Mods + @"\CestusJump\Scripts\main.lua";
    const string Patch = Paks + @"\CestusJump_P.pak";

    internal static bool IsGame(string dir) =>
        File.Exists(Path.Combine(dir, "QueensDomain.exe")) &&
        File.Exists(Path.Combine(dir, Win, "QueensDomain-Win64-Shipping.exe")) &&
        File.Exists(Path.Combine(dir, Stock));

    string At(string path) => Path.Combine(root, path);

    const string Proxy = Win + @"\dwmapi.dll";
    const string LoaderDll = Win + @"\ue4ss\UE4SS.dll";

    internal LoaderState Detect()
    {
        if (File.Exists(At(LoaderDll)) && File.Exists(At(Proxy)) &&
            File.Exists(At(Mods + @"\shared\UEHelpers\UEHelpers.lua")) && File.Exists(At(ListFile)))
            return LoaderState.Installed;
        string[] markers = ["ue4ss", "UE4SS.dll", "dwmapi.dll", "dwmapi.dll.disabled", "xinput1_3.dll", "Mods"];
        return markers.Any(name => Path.Exists(At(Path.Combine(Win, name))))
            ? LoaderState.Conflict : LoaderState.Missing;
    }

    void Validate(LoaderState expected)
    {
        if (!Path.IsPathFullyQualified(root) || !IsGame(root))
            throw new InvalidOperationException("Select the game folder containing QueensDomain.exe.");
        if (expected == LoaderState.Conflict || Detect() != expected)
            throw new InvalidOperationException("Loader files changed or are incomplete. Check your UE4SS installation and select the folder again.");
        if (expected == LoaderState.Installed &&
            File.ReadAllBytes(At(LoaderDll)).AsSpan().IndexOf("LoopInGameThreadAfterFrames"u8) < 0)
            throw new InvalidOperationException("This UE4SS build lacks frame callbacks. Update UE4SS manually to a compatible 4.x build.");
        foreach (string name in new[] { "QueensDomain", "QueensDomain-Win64-Shipping" })
        {
            var processes = Process.GetProcessesByName(name);
            foreach (var process in processes) process.Dispose();
            if (processes.Length > 0) throw new InvalidOperationException("Close Queen’s Domain, then try again.");
        }
    }

    internal static byte[] Enable(byte[] original)
    {
        var utf8 = new UTF8Encoding(false, true);
        var text = utf8.GetString(original);
        var line = new Regex(@"(?im)^(?:\uFEFF)?[ \t]*CestusJump[ \t]*:[ \t]*([01])[ \t]*(?:[;#][^\r\n]*)?\r?$");
        var matches = line.Matches(text);
        if (matches.Count > 1) throw new InvalidDataException("Duplicate CestusJump entries in mods.txt. Keep just one.");
        if (matches.Count == 1)
        {
            var flag = matches[0].Groups[1];
            return utf8.GetBytes(text.Remove(flag.Index, 1).Insert(flag.Index, "1"));
        }
        if (Regex.IsMatch(text, @"(?im)^(?:\uFEFF)?[ \t]*CestusJump[ \t]*:"))
            throw new InvalidDataException("Check the existing CestusJump entry in mods.txt.");
        var newline = text.Contains("\r\n") ? "\r\n" : "\n";
        if (text.Length > 0 && !text.EndsWith('\n')) text += newline;
        return utf8.GetBytes(text + "CestusJump : 1" + newline);
    }

    internal string Install(LoaderState expected, Action<string> progress)
    {
        Validate(expected);
        progress("Checking the game’s menu files…");
        var temp = Directory.CreateTempSubdirectory("CestusJump-");
        byte[] pak;
        try { pak = Build(temp.FullName); }
        finally { temp.Delete(true); }
        using var resource = typeof(InstallTarget).Assembly.GetManifestResourceStream("CestusJump.lua")!;
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        var changes = new List<(string File, byte[]? Old, byte[] New)>();
        byte[] list;
        if (expected == LoaderState.Missing)
        {
            progress("Downloading UE4SS from GitHub and verifying the archive…");
            var files = Loader.Prepare(Loader.Download());
            foreach (var (path, data) in files.Where(p => p.Key != @"ue4ss\Mods\mods.txt").OrderBy(pair => pair.Key == "dwmapi.dll"))
                changes.Add((At(Path.Combine(Win, path)), null, data));
            list = files[@"ue4ss\Mods\mods.txt"];
        }
        else list = File.ReadAllBytes(At(ListFile));

        var enabled = Enable(list);
        Validate(expected);
        foreach (var (path, bytes) in new[] { (Patch, pak), (Script, buffer.ToArray()), (ListFile, enabled) })
        {
            var file = At(path);
            var original = path == ListFile ? (expected == LoaderState.Missing ? null : list) : Read(file);
            if (original == null || !original.AsSpan().SequenceEqual(bytes))
                changes.Add((file, original, bytes));
        }
        if (changes.Count == 0) return "Cestus Jump is already installed and enabled.";
        var backup = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CestusJump", "Backups", DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff"));
        progress(expected == LoaderState.Missing ? "Installing UE4SS, then Cestus Jump…" : "Installing Cestus Jump…");
        Apply(changes, backup);
        return "Cestus Jump installed. Choose a key in Controls, directly below Jump.";
    }

    static byte[]? Read(string file) => File.Exists(file) ? File.ReadAllBytes(file) : null;

    // Stage each file on its destination volume. If a later operation fails,
    // restore only the files this transaction actually changed.
    internal static void Apply(List<(string File, byte[]? Old, byte[] New)> changes, string backup)
    {
        foreach (var (file, old, _) in changes)
        {
            if (old == null) continue;
            Directory.CreateDirectory(backup);
            using var output = new FileStream(Path.Combine(backup, Path.GetFileName(file)), FileMode.CreateNew);
            output.Write(old);
        }
        var directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var change in changes)
            for (var dir = Path.GetDirectoryName(change.File); dir != null && !Directory.Exists(dir); dir = Path.GetDirectoryName(dir))
                directories.Add(dir);
        var applied = new Stack<(string File, byte[]? Old, byte[] New)>();
        try
        {
            foreach (var change in changes)
            {
                Write(change.File, change.Old, change.New);
                applied.Push(change);
                if (!File.ReadAllBytes(change.File).AsSpan().SequenceEqual(change.New))
                    throw new IOException("Verification failed for " + change.File);
            }
        }
        catch (Exception error)
        {
            var failed = new List<string>();
            foreach (var (file, old, written) in applied)
            {
                try { Write(file, written, old); }
                catch { failed.Add(file); }
            }
            foreach (var dir in directories.OrderByDescending(d => d.Length))
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, false); }
                catch (IOException) { /* Leave any concurrent files alone. */ }
                catch (UnauthorizedAccessException) { }
            }
            if (failed.Count > 0)
                throw new IOException($"Could not roll back {string.Join(", ", failed)}. Check backups in {backup}", error);
            throw;
        }
    }

    static void Write(string file, byte[]? expected, byte[]? replacement)
    {
        var now = Read(file);
        if ((now == null) != (expected == null) || !now.AsSpan().SequenceEqual(expected))
            throw new IOException("File changed during installation. Try again after closing other mod tools.");
        if (replacement == null) { File.Delete(file); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(tmp, replacement);
            File.Move(tmp, file, expected != null);
        }
        finally { File.Delete(tmp); }
    }

    byte[] Build(string temp)
    {
        var tool = Path.Combine(AppContext.BaseDirectory, "tools", "repak.exe");
        const string repakHash = "C74AFD89085D5203944F274203F704CEB6BB2D5D11CF063A1C2151E84E5D6F56";
        if (!File.Exists(tool) || Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(tool))) != repakHash)
            throw new InvalidDataException("Missing or changed repak.exe. Extract the full release ZIP and try again.");
        void Run(params string[] arguments)
        {
            var info = new ProcessStartInfo(tool) { WorkingDirectory = temp, UseShellExecute = false, CreateNoWindow = true };
            foreach (var arg in arguments) info.ArgumentList.Add(arg);
            using var process = Process.Start(info) ?? throw new IOException("Could not start repak.");
            if (!process.WaitForExit(120000))
            {
                process.Kill();
                process.WaitForExit();
                throw new TimeoutException("Timed out preparing the game menu.");
            }
            if (process.ExitCode != 0) throw new IOException($"repak could not {arguments[0]} the menu (code {process.ExitCode}).");
        }
        var unpack = new List<string> { "unpack", At(Stock), "-o", "source" };
        foreach (var asset in new[] { MenuPatch.UI, MenuPatch.Controls })
            foreach (var ext in new[] { "uasset", "uexp" })
                unpack.AddRange(["-i", $"QueensDomain/Content/{asset}.{ext}"]);
        Run(unpack.ToArray());
        MenuPatch.Generate(Path.Combine(temp, "source"), Path.Combine(temp, "edited"));
        Run("pack", "--version", "V11", "edited", "menu.pak");
        var result = File.ReadAllBytes(Path.Combine(temp, "menu.pak"));
        // Only install the exact menu tested on this build.
        if (Convert.ToHexString(SHA256.HashData(result)) != "E086CE1F34BDF0024E257F300B3A4B26B8C69A1818DAC759AE6A312CAA15A2BF")
            throw new InvalidDataException("The generated menu did not match the tested version.");
        return result;
    }
}
