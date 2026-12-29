using System.Drawing.Drawing2D;

namespace CestusJump;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new InstallerForm(Steam.Find(Steam.Roots())));
    }
}

internal sealed class InstallerForm : Form
{
    readonly ComboBox folder = new() { Name = "GameFolder", AccessibleName = "Game folder", AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
    readonly Button browse = new() { Name = "Browse", Text = "Browse…" };
    readonly Button install = new() { Name = "Install", Text = "Install" };
    readonly Button close = new() { Text = "Close" };
    readonly Label status = new() { Name = "Status", AutoEllipsis = true };
    static readonly Color ink = Color.FromArgb(28, 42, 47);
    static readonly Color green = Color.FromArgb(28, 92, 72);
    bool busy;
    LoaderState expected;
    string Selection => folder.Text.Trim().Trim('"');

    internal InstallerForm(string[] choices)
    {
        Text = "Cestus Jump  •  Queen’s Domain";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(620, 326);
        BackColor = Color.FromArgb(248, 247, 243);
        ForeColor = ink;

        void Place(Control c, int x, int y, int width, int height)
        {
            c.SetBounds(x, y, width, height);
            Controls.Add(c);
        }
        var header = new Panel { BackColor = ink };
        header.Paint += (_, e) =>
        {
            float scale = header.ClientSize.Height / 92f;
            e.Graphics.ScaleTransform(scale, scale);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var gold = new Pen(Color.FromArgb(237, 202, 137), 3);
            foreach (int y in new[] { 29, 42 })
                e.Graphics.DrawLines(gold, new Point[] { new(36, y + 13), new(51, y), new(66, y + 13) });
        };
        Place(header, 0, 0, 620, 92);
        header.Controls.Add(new Label
        {
            Text = "Cestus Jump",
            Bounds = new(88, 11, 480, 40),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 20, FontStyle.Bold)
        });
        header.Controls.Add(new Label
        {
            Text = "Queen’s Domain    /    Windows   •   v1.0.0",
            Bounds = new(91, 54, 490, 25),
            ForeColor = Color.FromArgb(237, 202, 137)
        });

        Place(new Label
        {
            Text = choices.Length switch
            {
                0 => "Game folder",
                1 => "Game folder   •   Found in Steam",
                _ => $"Game folder   •   {choices.Length} Steam installations"
            },
            Font = new Font(Font, FontStyle.Bold)
        }, 25, 111, 550, 24);
        Place(folder, 28, 144, 452, 30);
        Place(browse, 490, 140, 102, 33);
        Place(status, 26, 187, 565, 56);
        Place(new Panel { BackColor = Color.FromArgb(217, 217, 210) }, 28, 249, 564, 1);
        Place(close, 360, 268, 105, 37);
        Place(install, 477, 268, 115, 37);
        foreach (var button in new[] { browse, close, install })
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(186, 193, 188);
            button.BackColor = Color.White;
            button.Cursor = Cursors.Hand;
        }
        install.FlatAppearance.BorderSize = 0;
        install.BackColor = green;
        install.ForeColor = Color.White;
        install.Font = new Font(Font, FontStyle.Bold);
        folder.Items.AddRange(choices);
        if (choices.Length > 0) folder.SelectedIndex = 0;
        folder.TextChanged += (_, _) => RefreshTarget();
        RefreshTarget();
        browse.Click += (_, _) =>
        {
            using var picker = new FolderBrowserDialog
            {
                Description = "Select the folder containing QueensDomain.exe",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false
            };
            if (Directory.Exists(folder.Text)) picker.InitialDirectory = folder.Text;
            if (picker.ShowDialog(this) == DialogResult.OK) folder.Text = picker.SelectedPath;
        };
        close.Click += (_, _) => Close();
        CancelButton = close;
        AcceptButton = install;
        FormClosing += (_, e) => e.Cancel = busy && e.CloseReason == CloseReason.UserClosing;
        install.Click += async (_, _) => await Install();
    }

    void RefreshTarget()
    {
        status.ForeColor = ink;
        install.Text = "Install";
        install.Enabled = false;
        if (!Path.IsPathFullyQualified(Selection) || !InstallTarget.IsGame(Selection))
        {
            status.Text = "Browse to the folder containing QueensDomain.exe.";
            return;
        }
        expected = new InstallTarget(Selection).Detect();
        install.Enabled = expected != LoaderState.Conflict;
        if (expected == LoaderState.Missing) install.Text = "Install both";
        status.Text = expected switch
        {
            LoaderState.Missing => "Download UE4SS 4.0.0-83 (experimental) from its official GitHub release,\nthen install UE4SS and Cestus Jump in this folder.",
            LoaderState.Installed => "UE4SS found. Only Cestus Jump and its entry in mods.txt will be updated.",
            _ => "Existing loader files found. Check UE4SS, dwmapi.dll and mods.txt in Win64.\nNo files will be overwritten."
        };
    }

    async Task Install()
    {
        if (busy || !install.Enabled) return;
        busy = true;
        folder.Enabled = browse.Enabled = install.Enabled = close.Enabled = false;
        status.ForeColor = ink;
        var target = new InstallTarget(Selection);
        try
        {
            status.Text = await Task.Run(() => target.Install(expected, message => Invoke(() => status.Text = message)));
            status.ForeColor = green;
            expected = LoaderState.Installed;
            install.Text = "Install";
        }
        catch (Exception e)
        {
            status.ForeColor = Color.DarkRed;
            status.Text = e is UnauthorizedAccessException ? "Access denied. Check write access to the selected game folder." : e.Message;
        }
        finally
        {
            busy = false;
            folder.Enabled = browse.Enabled = install.Enabled = close.Enabled = true;
            ActiveControl = close;
        }
    }
}
