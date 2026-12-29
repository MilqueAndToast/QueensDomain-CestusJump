using CestusJump;
using System.Text;

internal class Tests
{
    static int checks;
    static void Check(bool result, string name)
    {
        if (!result) throw new Exception(name);
        Console.WriteLine($"PASS {++checks}: {name}");
    }

    static void Refuse<T>(Action action, string name) where T : Exception
    {
        try { action(); }
        catch (T) { Check(true, name); return; }
        throw new Exception(name);
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        var temp = Directory.CreateTempSubdirectory("CestusTests-");
        try { Test(temp.FullName); }
        finally { temp.Delete(true); }
        foreach (var path in Steam.Find(Steam.Roots()))
            Console.WriteLine($"Detected {path}: {new InstallTarget(path).Detect()}");
    }

    static void Test(string root)
    {
        string MakeGame(string drive)
        {
            string lib = Path.Combine(root, drive), apps = Path.Combine(lib, "steamapps");
            var dir = Path.Combine(apps, "common", "Queen's Domain");
            Directory.CreateDirectory(Path.Combine(dir, @"QueensDomain\Binaries\Win64"));
            Directory.CreateDirectory(Path.Combine(dir, @"QueensDomain\Content\Paks"));
            foreach (var path in new[] { "QueensDomain.exe", @"QueensDomain\Binaries\Win64\QueensDomain-Win64-Shipping.exe",
                @"QueensDomain\Content\Paks\QueensDomain-WindowsNoEditor.pak" })
                File.WriteAllText(Path.Combine(dir, path), "fixture");
            File.WriteAllText(Path.Combine(apps, "appmanifest_1799840.acf"), "\"appid\" \"1799840\"\n\"installdir\" \"Queen's Domain\"");
            return dir;
        }
        var a = MakeGame("Steam");
        var b = MakeGame("Other library");
        var steam = Path.Combine(root, "Steam");
        string record = Path.Combine(root, "Other library").Replace(@"\", @"\\");
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), $"\"1\" {{ \"path\" \"{record}\" }}");
        var choices = Steam.Find([steam, steam]);
        Check(choices.SequenceEqual([a, b]), "multiple libraries, apostrophe, deduplication");
        using var form = new InstallerForm(choices);
        var folder = (ComboBox)form.Controls["GameFolder"]!;
        var browse = form.Controls["Browse"]!;
        var button = form.Controls["Install"]!;
        Check(folder.Items.Count == 2 && browse.Enabled && folder.Text == a && button.Text == "Install both", "Browse after detection");
        folder.SelectedIndex = 1;
        Check(folder.Text == b && browse.Enabled, "switch installations");
        folder.Text = root;
        Check(!button.Enabled && browse.Enabled, "manual selection rejects wrong folder");
        using var empty = new InstallerForm([]);
        Check(empty.Controls["Browse"]!.Enabled && !empty.Controls["Install"]!.Enabled, "no Steam");
        var win = Path.Combine(b, @"QueensDomain\Binaries\Win64");
        File.WriteAllText(Path.Combine(win, "dwmapi.dll"), "unrelated");
        folder.Text = b;
        Check(!button.Enabled && browse.Enabled, "proxy collision");
        var target = new InstallTarget(b);
        Refuse<InvalidOperationException>(() => target.Install(LoaderState.Missing, _ => { }), "stale selection");
        Directory.CreateDirectory(Path.Combine(win, @"ue4ss\Mods\shared\UEHelpers"));
        foreach (var path in new[] { @"ue4ss\Mods\mods.txt", @"ue4ss\Mods\shared\UEHelpers\UEHelpers.lua", @"ue4ss\UE4SS.dll" })
            File.WriteAllText(Path.Combine(win, path), "stub");
        folder.Text = a;
        folder.Text = b;
        Check(button.Text == "Install" && button.Enabled && browse.Enabled, "installed loader branch");
        Refuse<InvalidOperationException>(() => target.Install(LoaderState.Installed, _ => { }), "incompatible loader");
        Refuse<InvalidDataException>(() => Loader.Prepare([0, 1, 2]), "wrong loader digest");
        string Enable(string s) => Encoding.UTF8.GetString(InstallTarget.Enable(Encoding.UTF8.GetBytes(s)));
        Check(Enable("Demo : 1") == "Demo : 1\nCestusJump : 1\n", "append after missing newline");
        string old = "\uFEFFDemo : 1\r\ncestusJump : 0 ; test\r\n";
        Check(Enable(old) == old.Replace(": 0", ": 1") && Enable(Enable(old)) == Enable(old), "BOM, casing, comment and idempotence");
        Refuse<InvalidDataException>(() => Enable("CestusJump : 0\nCestusJump : 1"), "duplicate list entries");
        var existing = Path.Combine(root, "original");
        var created = Path.Combine(root, "nested", "new");
        var sentinel = Path.Combine(root, "changed");
        File.WriteAllBytes(existing, [1]);
        File.WriteAllBytes(sentinel, [3]);
        Refuse<IOException>(() => InstallTarget.Apply([(existing, [1], [2]), (created, null, [5]), (sentinel, null, [6])],
            Path.Combine(root, "backup")), "failure midway through update");
        Check(File.ReadAllBytes(existing).Single() == 1 && File.ReadAllBytes(sentinel).Single() == 3 &&
            !Directory.Exists(Path.GetDirectoryName(created)), "rollback restores prior file and removes new files");
        Check(File.ReadAllBytes(Path.Combine(root, "backup", "original")).Single() == 1, "backup preserved");
    }
}
