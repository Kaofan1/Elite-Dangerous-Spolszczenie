using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace EdSpolszczenie;

public sealed class MainForm : Form
{
    private readonly ListView _gameList = new();
    private readonly RichTextBox _report = new();
    private readonly RichTextBox _log = new();
    private readonly Label _packPath = new();
    private readonly EliteButton _installButton = new("Zainstaluj spolszczenie");
    private readonly EliteButton _restoreButton = new("Przywróć angielski", false);
    private readonly Label _statusLabel = new();
    private readonly Label _packBadge = new();
    private readonly Label _gameCount = new();
    private readonly Label _sidebarGameCount = new();
    private readonly Label _sidebarPackVersion = new();
    private readonly Button _updateButton = new();

    private readonly LauncherSettings _settings;
    private readonly string _defaultPackDir;
    private string _packDir;
    private List<GameInstall> _installs = new();
    private PackManifest? _manifest;
    private ValidationReport? _reportData;
    private UpdateInfo? _updateInfo;
    private CancellationTokenSource? _launchGuard;
    private CancellationTokenSource? _updateCheck;

    public MainForm()
    {
        _settings = AppPaths.LoadSettings();
        _defaultPackDir = Path.Combine(AppContext.BaseDirectory, "Spolszczenie");
        _packDir = string.IsNullOrWhiteSpace(_settings.PackDir) ? _defaultPackDir : _settings.PackDir;

        BuildUi();
        RefreshInstalls();
        CheckPack(false);
        Log("Launcher gotowy.");
        if (string.Equals(_packDir, _defaultPackDir, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_manifest?.Version, UpdateService.ExpectedPackVersion, StringComparison.OrdinalIgnoreCase))
        {
            Log(_manifest is null
                ? "Brak paczki. Pobieram ją z GitHuba..."
                : $"Jest nowsza paczka ({UpdateService.ExpectedPackVersion}). Pobieram ją z GitHuba...");
            _ = DownloadPackAsync();
        }

        _ = CheckForUpdatesAsync(false);
    }

    private void BuildUi()
    {
        Text = "ED Spolszczenie Launcher";
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(1240, 760);
        MinimumSize = new Size(1000, 660);
        BackColor = UiTheme.Background;
        ForeColor = UiTheme.Text;
        Font = UiTheme.Font(9f);
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;

        var shell = new StarFieldPanel { Dock = DockStyle.Fill };
        Controls.Add(shell);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildTitleBar(), 0, 0);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 16, 24, 18),
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 350));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.Controls.Add(BuildSidebar(), 0, 0);
        body.Controls.Add(BuildContent(), 1, 0);
        root.Controls.Add(body, 0, 1);
        shell.Controls.Add(root);
    }

    private Control BuildTitleBar()
    {
        var bar = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(4, 7, 11) };
        bar.Paint += (_, e) =>
        {
            using var textBrush = new SolidBrush(UiTheme.Text);
            using var mutedBrush = new SolidBrush(UiTheme.Muted);
            using var border = new Pen(UiTheme.Border);
            using var brandFont = UiTheme.Font(8.5f, FontStyle.Bold);
            using var stateFont = UiTheme.Font(7.5f);

            e.Graphics.DrawString("ED  //  SPOLSZCZENIE", brandFont, textBrush, 24, 16);
            var state = $"LAUNCHER  {UpdateService.CurrentVersion}      ·      SYSTEM GOTOWY";
            var stateSize = e.Graphics.MeasureString(state, stateFont);
            e.Graphics.DrawString(state, stateFont, mutedBrush,
                (bar.Width - stateSize.Width) / 2, 19);
            e.Graphics.DrawLine(border, 0, bar.Height - 1, bar.Width, bar.Height - 1);
        };

        var windowButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 96,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 8, 0)
        };

        var close = new Button
        {
            Text = "✕",
            Width = 38,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            BackColor = Color.FromArgb(4, 7, 11),
            ForeColor = UiTheme.Muted,
            Font = UiTheme.Font(10f),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 9, 0, 0)
        };
        close.Click += (_, _) => Close();
        close.MouseEnter += (_, _) => close.BackColor = Color.FromArgb(92, 32, 32);
        close.MouseLeave += (_, _) => close.BackColor = Color.FromArgb(4, 7, 11);

        var minimize = new Button
        {
            Text = "—",
            Width = 38,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            BackColor = Color.FromArgb(4, 7, 11),
            ForeColor = UiTheme.Muted,
            Font = UiTheme.Font(9f),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 9, 0, 0)
        };
        minimize.Click += (_, _) => WindowState = FormWindowState.Minimized;
        minimize.MouseEnter += (_, _) => minimize.BackColor = UiTheme.SurfaceRaised;
        minimize.MouseLeave += (_, _) => minimize.BackColor = Color.FromArgb(4, 7, 11);

        windowButtons.Controls.Add(close);
        windowButtons.Controls.Add(minimize);
        bar.Controls.Add(windowButtons);

        MouseEventHandler drag = (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        };
        bar.MouseDown += drag;
        return bar;
    }

    private Control BuildSidebar()
    {
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Margin = new Padding(0, 0, 28, 0)
        };
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 224));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));

        var logo = new EliteLogoPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        sidebar.Controls.Add(logo, 0, 0);
        sidebar.Controls.Add(BuildStats(), 0, 1);

        _installButton.Dock = DockStyle.Fill;
        _installButton.Height = 48;
        _installButton.Margin = new Padding(0, 4, 0, 6);
        _installButton.Click += (_, _) => InstallPack();
        sidebar.Controls.Add(_installButton, 0, 2);

        _restoreButton.Dock = DockStyle.Fill;
        _restoreButton.Height = 42;
        _restoreButton.Margin = new Padding(0, 0, 0, 6);
        _restoreButton.Click += (_, _) => RestoreEnglish();
        sidebar.Controls.Add(_restoreButton, 0, 3);

        var utilities = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        utilities.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        utilities.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var refresh = new EliteButton("Odśwież", false) { Dock = DockStyle.Fill, Height = 38, Margin = new Padding(0, 0, 4, 0) };
        refresh.Click += (_, _) => RefreshInstalls();
        var help = new EliteButton("Pomoc", false) { Dock = DockStyle.Fill, Height = 38, Margin = new Padding(4, 0, 0, 0) };
        help.Click += (_, _) => ShowHelp();
        utilities.Controls.Add(refresh, 0, 0);
        utilities.Controls.Add(help, 1, 0);
        sidebar.Controls.Add(utilities, 0, 4);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0)
        };
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _updateButton.Text = "Sprawdź aktualizacje";
        _updateButton.Dock = DockStyle.Fill;
        _updateButton.Height = 32;
        _updateButton.FlatStyle = FlatStyle.Flat;
        _updateButton.FlatAppearance.BorderColor = UiTheme.Border;
        _updateButton.FlatAppearance.BorderSize = 1;
        _updateButton.UseVisualStyleBackColor = false;
        _updateButton.BackColor = UiTheme.Surface;
        _updateButton.ForeColor = UiTheme.Muted;
        _updateButton.Font = UiTheme.Font(8f);
        _updateButton.Cursor = Cursors.Hand;
        _updateButton.Click += (_, _) => _ = CheckForUpdatesAsync(true);
        _updateButton.MouseEnter += (_, _) => _updateButton.BackColor = UiTheme.SurfaceRaised;
        _updateButton.MouseLeave += (_, _) => _updateButton.BackColor = UiTheme.Surface;
        bottom.Controls.Add(_updateButton, 0, 0);

        var github = new LinkLabel
        {
            Text = "GitHub  ↗",
            Dock = DockStyle.Fill,
            LinkColor = UiTheme.Accent,
            ActiveLinkColor = UiTheme.AccentHover,
            VisitedLinkColor = UiTheme.Accent,
            Font = UiTheme.Font(8f),
            TextAlign = ContentAlignment.MiddleLeft
        };
        github.LinkClicked += (_, _) => OpenUrl(UpdateService.RepositoryUrl);
        bottom.Controls.Add(github, 0, 1);

        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.ForeColor = UiTheme.Muted;
        _statusLabel.Font = UiTheme.Font(7.5f);
        _statusLabel.TextAlign = ContentAlignment.TopLeft;
        _statusLabel.Text = "Gotowy";
        bottom.Controls.Add(_statusLabel, 0, 2);
        sidebar.Controls.Add(bottom, 0, 6);
        return sidebar;
    }

    private Control BuildStats()
    {
        var stats = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var games = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = new Padding(0) };
        games.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        games.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        games.Controls.Add(new Label
        {
            Text = "WERSJE GRY",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(7f, FontStyle.Bold),
            ForeColor = UiTheme.Muted,
            TextAlign = ContentAlignment.BottomLeft
        }, 0, 0);
        _sidebarGameCount.Dock = DockStyle.Fill;
        _sidebarGameCount.Font = UiTheme.Display(19f, FontStyle.Bold);
        _sidebarGameCount.ForeColor = UiTheme.Text;
        _sidebarGameCount.TextAlign = ContentAlignment.MiddleLeft;
        games.Controls.Add(_sidebarGameCount, 0, 1);

        var pack = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = new Padding(0) };
        pack.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        pack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        pack.Controls.Add(new Label
        {
            Text = "PACZKA",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(7f, FontStyle.Bold),
            ForeColor = UiTheme.Muted,
            TextAlign = ContentAlignment.BottomLeft
        }, 0, 0);
        _sidebarPackVersion.Dock = DockStyle.Fill;
        _sidebarPackVersion.Font = UiTheme.Display(19f, FontStyle.Bold);
        _sidebarPackVersion.ForeColor = UiTheme.Accent;
        _sidebarPackVersion.TextAlign = ContentAlignment.MiddleLeft;
        pack.Controls.Add(_sidebarPackVersion, 0, 1);

        stats.Controls.Add(games, 0, 0);
        stats.Controls.Add(pack, 1, 0);
        return stats;
    }

    private Control BuildContent()
    {
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(0)
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

        content.Controls.Add(BuildContentHeader(), 0, 0);
        content.Controls.Add(new HeroBannerPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10) }, 0, 1);
        content.Controls.Add(BuildGamesCard(), 0, 2);
        content.Controls.Add(BuildBottomCards(), 0, 3);
        return content;
    }

    private Control BuildBottomCards()
    {
        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        bottom.Controls.Add(BuildPackCard(), 0, 0);
        bottom.Controls.Add(BuildLogCard(), 1, 0);
        return bottom;
    }

    private Control BuildContentHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));

        var left = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = new Padding(0) };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.Controls.Add(new Label
        {
            Text = "CENTRUM DOWODZENIA",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(12f, FontStyle.Bold),
            ForeColor = UiTheme.Text,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        left.Controls.Add(new Label
        {
            Text = "Wybrana wersja gry otrzyma polskie menu i przyciski. Oryginały zostaną zapisane w kopii zapasowej.",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(8f),
            ForeColor = UiTheme.Muted,
            TextAlign = ContentAlignment.TopLeft
        }, 0, 1);

        var version = new Label
        {
            Text = $"ED // PL\nv{UpdateService.CurrentVersion}",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(8f, FontStyle.Bold),
            ForeColor = UiTheme.Accent,
            TextAlign = ContentAlignment.MiddleRight
        };

        header.Controls.Add(left, 0, 0);
        header.Controls.Add(version, 1, 0);
        return header;
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private Control BuildGamesCard()
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        card.Controls.Add(layout);

        var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        head.Controls.Add(new Label
        {
            Text = "WYKRYTE INSTALACJE",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(8f, FontStyle.Bold),
            ForeColor = UiTheme.Muted,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        _gameCount.Text = "0";
        _gameCount.AutoSize = true;
        _gameCount.Font = UiTheme.Font(8f, FontStyle.Bold);
        _gameCount.ForeColor = UiTheme.Accent;
        _gameCount.Margin = new Padding(0, 7, 0, 0);
        head.Controls.Add(_gameCount, 1, 0);
        layout.Controls.Add(head, 0, 0);

        _gameList.Dock = DockStyle.Fill;
        _gameList.View = View.Details;
        _gameList.CheckBoxes = true;
        _gameList.FullRowSelect = true;
        _gameList.GridLines = false;
        _gameList.HideSelection = false;
        _gameList.BorderStyle = BorderStyle.None;
        _gameList.BackColor = UiTheme.Surface;
        _gameList.ForeColor = UiTheme.Text;
        _gameList.Font = UiTheme.Font(9f);
        _gameList.Columns.Add("Wersja", 240);
        _gameList.Columns.Add("Folder gry", 380);
        _gameList.Columns.Add("Stan", 150);
        _gameList.Resize += (_, _) => ResizeColumns();
        _gameList.OwnerDraw = true;
        _gameList.DrawColumnHeader += DrawGameHeader;
        _gameList.DrawItem += DrawGameItem;
        _gameList.DrawSubItem += DrawGameSubItem;
        layout.Controls.Add(_gameList, 0, 1);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };
        buttons.Controls.Add(Ghost("Odśwież", (_, _) => RefreshInstalls()));
        buttons.Controls.Add(Ghost("Dodaj folder...", (_, _) => AddGameFolder()));
        buttons.Controls.Add(Ghost("Uruchom grę", (_, _) => StartGame()));
        layout.Controls.Add(buttons, 0, 2);
        return card;
    }

    private Control BuildPackCard()
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        card.Controls.Add(layout);

        var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        head.Controls.Add(new Label
        {
            Text = "PACZKA TŁUMACZENIA",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(8f, FontStyle.Bold),
            ForeColor = UiTheme.Muted,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        _packBadge.Text = "—";
        _packBadge.AutoSize = true;
        _packBadge.Font = UiTheme.Font(8f, FontStyle.Bold);
        _packBadge.ForeColor = UiTheme.Accent;
        _packBadge.Margin = new Padding(0, 7, 0, 0);
        head.Controls.Add(_packBadge, 1, 0);
        layout.Controls.Add(head, 0, 0);

        _packPath.Dock = DockStyle.Fill;
        _packPath.TextAlign = ContentAlignment.MiddleLeft;
        _packPath.AutoEllipsis = true;
        _packPath.ForeColor = UiTheme.Muted;
        _packPath.Font = UiTheme.Font(8f);
        layout.Controls.Add(_packPath, 0, 1);

        _report.Dock = DockStyle.Fill;
        _report.Multiline = true;
        _report.ReadOnly = true;
        _report.ScrollBars = RichTextBoxScrollBars.Both;
        _report.WordWrap = false;
        _report.Font = UiTheme.Mono(8.5f);
        _report.BackColor = UiTheme.SurfaceRaised;
        _report.ForeColor = UiTheme.Text;
        _report.BorderStyle = BorderStyle.None;
        _report.Margin = new Padding(0, 4, 0, 6);
        layout.Controls.Add(_report, 0, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };
        buttons.Controls.Add(Ghost("Sprawdź", (_, _) => CheckPack(true)));
        buttons.Controls.Add(Ghost("Zmień...", (_, _) => ChangePack()));
        buttons.Controls.Add(Ghost("Szablon", (_, _) => CreateTemplate()));
        buttons.Controls.Add(Ghost("Pomoc", (_, _) => ShowHelp()));
        layout.Controls.Add(buttons, 0, 3);
        return card;
    }

    private Control BuildLogCard()
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 10, 14, 12), Margin = new Padding(8, 0, 0, 0) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.Controls.Add(layout);
        layout.Controls.Add(new Label
        {
            Text = "DZIENNIK",
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(8f, FontStyle.Bold),
            ForeColor = UiTheme.Muted,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        _log.Dock = DockStyle.Fill;
        _log.Multiline = true;
        _log.ReadOnly = true;
        _log.ScrollBars = RichTextBoxScrollBars.Vertical;
        _log.Font = UiTheme.Mono(8.5f);
        _log.BackColor = UiTheme.SurfaceRaised;
        _log.ForeColor = UiTheme.Muted;
        _log.BorderStyle = BorderStyle.None;
        layout.Controls.Add(_log, 0, 1);
        return card;
    }

    private Control BuildActions()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0, 6, 0, 0)
        };

        var close = Ghost("Zamknij", (_, _) => Close());
        close.Width = 90;

        _restoreButton.Text = "Przywróć angielski";
        _restoreButton.AutoSize = false;
        _restoreButton.Width = 150;
        _restoreButton.Height = 38;
        _restoreButton.FlatStyle = FlatStyle.Flat;
        _restoreButton.FlatAppearance.BorderColor = UiTheme.Border;
        _restoreButton.FlatAppearance.BorderSize = 1;
        _restoreButton.BackColor = UiTheme.Surface;
        _restoreButton.ForeColor = UiTheme.Text;
        _restoreButton.Font = UiTheme.Font(9f);
        _restoreButton.Cursor = Cursors.Hand;
        _restoreButton.Margin = new Padding(8, 0, 0, 0);
        _restoreButton.Click += (_, _) => RestoreEnglish();

        _installButton.Text = "Zainstaluj spolszczenie";
        _installButton.AutoSize = false;
        _installButton.Width = 205;
        _installButton.Height = 38;
        _installButton.FlatStyle = FlatStyle.Flat;
        _installButton.FlatAppearance.BorderSize = 0;
        _installButton.BackColor = UiTheme.Accent;
        _installButton.ForeColor = Color.FromArgb(20, 18, 14);
        _installButton.Font = UiTheme.Font(9.5f, FontStyle.Bold);
        _installButton.Cursor = Cursors.Hand;
        _installButton.Margin = new Padding(8, 0, 0, 0);
        _installButton.Click += (_, _) => InstallPack();

        panel.Controls.Add(close);
        panel.Controls.Add(_restoreButton);
        panel.Controls.Add(_installButton);
        return panel;
    }

    private Control BuildFooter()
    {
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.ForeColor = UiTheme.Muted;
        _statusLabel.Font = UiTheme.Font(8.5f);
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Text = "Gotowy";
        return _statusLabel;
    }

    private void DrawGameHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        using var background = new SolidBrush(UiTheme.SurfaceRaised);
        e.Graphics.FillRectangle(background, e.Bounds);
        TextRenderer.DrawText(e.Graphics, e.Header?.Text ?? "", UiTheme.Font(8f, FontStyle.Bold),
            e.Bounds, UiTheme.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private void DrawGameItem(object? sender, DrawListViewItemEventArgs e)
    {
        var color = e.Item?.Selected == true ? Color.FromArgb(45, 31, 17) : UiTheme.Surface;
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, e.Bounds);
    }

    private void DrawGameSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        var color = e.Item?.Selected == true ? Color.FromArgb(45, 31, 17) : UiTheme.Surface;
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, e.Bounds);

        var bounds = e.Bounds;
        if (e.ColumnIndex == 0)
        {
            var box = new Rectangle(bounds.Left + 4, bounds.Top + (bounds.Height - 14) / 2, 14, 14);
            ControlPaint.DrawCheckBox(e.Graphics, box, e.Item?.Checked == true ? ButtonState.Checked : ButtonState.Normal);
            bounds = new Rectangle(box.Right + 6, bounds.Top, Math.Max(20, bounds.Width - box.Width - 10), bounds.Height);
        }

        var textColor = e.ColumnIndex == 2
            ? (e.Item?.Checked == true ? UiTheme.Success : UiTheme.Muted)
            : UiTheme.Text;
        var value = e.SubItem?.Text ?? e.Item?.Text ?? "";
        TextRenderer.DrawText(e.Graphics, value, UiTheme.Font(8.5f), bounds, textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static Button Ghost(string text, EventHandler onClick)
    {
        var button = new GhostButton(text)
        {
            AutoSize = false,
            Width = Math.Max(86, text.Length * 8 + 24),
            Margin = new Padding(0, 0, 8, 0)
        };
        button.Click += onClick;
        return button;
    }

    private void ResizeColumns()
    {
        if (_gameList.Columns.Count < 3)
        {
            return;
        }

        _gameList.Columns[0].Width = 220;
        _gameList.Columns[2].Width = 160;
        _gameList.Columns[1].Width = Math.Max(180, _gameList.ClientSize.Width - 220 - 160 - 4);
    }

    private List<GameInstall> GetSelectedInstalls() =>
        _gameList.CheckedItems.Cast<ListViewItem>()
            .Select(item => item.Tag as GameInstall)
            .Where(install => install is not null)
            .Cast<GameInstall>()
            .ToList();

    private void RefreshInstalls()
    {
        var selected = GetSelectedInstalls().Select(i => i.RootPath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        _installs = GameLocator.FindAll(_settings.CustomRoots);

        _gameList.BeginUpdate();
        try
        {
            _gameList.Items.Clear();
            foreach (var install in _installs)
            {
                var item = new ListViewItem(install.DisplayName)
                {
                    Tag = install,
                    Checked = selected.Count == 0 || selected.Contains(install.RootPath)
                };
                item.SubItems.Add(install.RootPath);
                item.SubItems.Add(TranslationInstaller.GetStatus(install));
                _gameList.Items.Add(item);
            }
        }
        finally
        {
            _gameList.EndUpdate();
        }

        ResizeColumns();
        Log($"Wykryto wersje gry: {_installs.Count}.");
        if (_installs.Count == 0)
        {
            Log("Nie znaleziono gry. Użyj „Dodaj folder gry...” i wskaż folder Elite Dangerous.");
        }

        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var pack = _manifest is null ? "brak paczki" : $"{_manifest.Name} {_manifest.Version}";
        _statusLabel.Text = $"Wersje gry: {_installs.Count}   |   Paczka: {pack}   |   {(_reportData?.HasErrors == true ? "Paczka ma błędy" : "Gotowy")}";
        _gameCount.Text = _installs.Count.ToString();
        _packBadge.Text = _manifest?.Version ?? "brak";
        _sidebarGameCount.Text = _installs.Count.ToString();
        _sidebarPackVersion.Text = _manifest?.Version ?? "brak";
        _restoreButton.Enabled = true;
        _restoreButton.ForeColor = _installs.Any(TranslationInstaller.HasRecord) ? UiTheme.Text : UiTheme.Muted;
    }

    private async Task CheckForUpdatesAsync(bool manual)
    {
        _updateCheck?.Cancel();
        _updateCheck?.Dispose();
        _updateCheck = new CancellationTokenSource();
        var token = _updateCheck.Token;

        _updateButton.Enabled = false;
        _updateButton.Text = "Sprawdzam...";
        try
        {
            var info = await UpdateService.CheckAsync(token);
            _updateInfo = info;
            if (info is null)
            {
                _updateButton.Text = "Sprawdź aktualizacje";
                Log("Aktualizacje: masz najnowszą wersję.");
                if (manual)
                {
                    MessageBox.Show(this,
                        $"Masz najnowszą wersję launchera ({UpdateService.CurrentVersion}).",
                        "Aktualizacje", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                return;
            }

            _updateButton.Text = "Aktualizacja " + info.Version;
            Log($"Dostępna aktualizacja: {info.Version}.");
            if (manual)
            {
                var answer = MessageBox.Show(this,
                    $"Dostępna jest wersja {info.Version}.\n\n{info.Notes}\n\nPobrać i zainstalować teraz?",
                    "Aktualizacja launchera", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (answer == DialogResult.Yes)
                {
                    await InstallUpdateAsync(info);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _updateButton.Text = "Sprawdź aktualizacje";
        }
        catch (Exception ex)
        {
            _updateButton.Text = "Sprawdź aktualizacje";
            Log("Nie udało się sprawdzić aktualizacji: " + ex.Message);
            if (manual)
            {
                MessageBox.Show(this, "Nie udało się sprawdzić aktualizacji:\n" + ex.Message,
                    "Aktualizacje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            _updateButton.Enabled = true;
        }
    }

    private async Task InstallUpdateAsync(UpdateInfo info)
    {
        try
        {
            Log("Pobieram aktualizację " + info.Version + "...");
            await UpdateService.DownloadAndRestartAsync(info, CancellationToken.None);
            Log("Aktualizacja gotowa. Launcher uruchomi się ponownie.");
            Close();
        }
        catch (Exception ex)
        {
            Log("Błąd aktualizacji: " + ex.Message);
            MessageBox.Show(this, "Nie udało się zaktualizować launchera:\n" + ex.Message,
                "Błąd aktualizacji", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // A missing browser must not close the launcher.
        }
    }

    private void CheckPack(bool writeLog)
    {
        var report = new ValidationReport();
        var manifest = TranslationPack.Load(_packDir, report);
        _manifest = manifest;
        _reportData = report;

        _packPath.Text = "Folder paczki: " + _packDir;

        var text = new StringBuilder();
        if (manifest is not null)
        {
            text.AppendLine($"Paczka: {manifest.Name}  {manifest.Version}".TrimEnd());
            if (!string.IsNullOrWhiteSpace(manifest.Description))
            {
                text.AppendLine(manifest.Description);
            }

            text.AppendLine($"Teksty: {report.EntryCount} (zatwierdzone: {report.ReviewedCount})   |   Pliki: {manifest.Files.Count}");
        }
        else
        {
            text.AppendLine("Nie udało się wczytać paczki.");
        }

        text.AppendLine();

        var issues = report.Issues
            .OrderByDescending(issue => issue.Severity)
            .ThenBy(issue => issue.Key, StringComparer.CurrentCulture)
            .ToList();

        foreach (var issue in issues)
        {
            var prefix = issue.Severity switch
            {
                IssueSeverity.Error => "BŁĄD",
                IssueSeverity.Warning => "OSTRZEŻENIE",
                _ => "INFO"
            };
            var key = string.IsNullOrWhiteSpace(issue.Key) ? "" : $" [{issue.Key}]";
            text.AppendLine($"{prefix}{key}: {issue.Message}");
        }

        if (issues.Count == 0)
        {
            text.AppendLine("Brak błędów. Paczkę można zainstalować.");
        }
        else if (report.HasErrors)
        {
            text.AppendLine();
            text.AppendLine("Instalacja zablokowana do czasu usunięcia błędów.");
        }

        _report.Text = text.ToString();
        _report.SelectionStart = 0;

        _installButton.Enabled = manifest is not null && !report.HasErrors;

        if (writeLog)
        {
            Log(report.HasErrors
                ? $"Sprawdzenie paczki: {report.Issues.Count(i => i.Severity == IssueSeverity.Error)} błędów."
                : "Sprawdzenie paczki: brak błędów.");
        }

        UpdateStatus();
        ResizeColumns();
    }

    private void InstallPack()
    {
        CheckPack(false);
        if (_manifest is null || _reportData?.HasErrors != false)
        {
            MessageBox.Show(this,
                "Paczka ma błędy. Popraw pliki paczki i kliknij „Sprawdź paczkę”.",
                "Nie można zainstalować",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var installs = GetSelectedInstalls();
        if (installs.Count == 0)
        {
            MessageBox.Show(this, "Zaznacz co najmniej jedną wersję gry.", "Brak wyboru",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var already = installs.Where(TranslationInstaller.HasRecord).ToList();
        if (already.Count > 0)
        {
            MessageBox.Show(this,
                "Te wersje mają już spolszczenie:\n\n" +
                string.Join("\n", already.Select(i => "• " + i.DisplayName)) +
                "\n\nNajpierw kliknij „Przywróć angielski”.",
                "Spolszczenie już jest",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var answer = MessageBox.Show(this,
            $"Zainstalować „{_manifest.Name} {_manifest.Version}” w {installs.Count} wersjach gry?\n\n" +
            "Zamknij grę przed instalacją. Launcher zapisze kopię podmienianych plików.",
            "Potwierdzenie",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        var ok = 0;
        foreach (var install in installs)
        {
            try
            {
                Log($"Instalacja: {install.DisplayName} ({install.RootPath})");
                TranslationInstaller.Install(install, _packDir, _manifest, Log);
                ok++;
            }
            catch (Exception ex)
            {
                Log($"BŁĄD instalacji w {install.DisplayName}: {ex.Message}");
                MessageBox.Show(this, $"{install.DisplayName}\n\n{ex.Message}", "Błąd instalacji",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        RefreshInstalls();
        MessageBox.Show(this,
            $"Spolszczenie zainstalowano w {ok} z {installs.Count} wersji gry.\n\n" +
            "Uruchom grę przyciskiem „Uruchom grę” w tym launcherze. " +
            "Oficjalny launcher gry usuwa dodatki przy sprawdzaniu plików, więc ten launcher " +
            "wkłada je ponownie przed startem gry.",
            "Gotowe",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void RestoreEnglish()
    {
        var installs = GetSelectedInstalls()
            .Where(TranslationInstaller.HasRecord)
            .ToList();

        if (installs.Count == 0)
        {
            installs = _installs.Where(TranslationInstaller.HasRecord).ToList();
        }

        if (installs.Count == 0)
        {
            MessageBox.Show(this, "Nie znaleziono zainstalowanego spolszczenia.", "Nic do przywrócenia",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var answer = MessageBox.Show(this,
            $"Przywrócić angielskie pliki w {installs.Count} wersjach gry?",
            "Potwierdzenie",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        var ok = 0;
        foreach (var install in installs)
        {
            try
            {
                if (TranslationInstaller.Restore(install, Log))
                {
                    ok++;
                }
            }
            catch (Exception ex)
            {
                Log($"BŁĄD przywracania w {install.DisplayName}: {ex.Message}");
                MessageBox.Show(this, $"{install.DisplayName}\n\n{ex.Message}", "Błąd przywracania",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        RefreshInstalls();
        MessageBox.Show(this, $"Przywrócono angielskie pliki w {ok} wersjach gry.", "Gotowe",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void AddGameFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Wskaż folder gry: ten z folderem Products albo folder produktu z EliteDangerous64.exe",
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var path = dialog.SelectedPath;
        if (!GameLocator.Scan(path).Any())
        {
            MessageBox.Show(this,
                "Nie znaleziono pliku EliteDangerous64.exe. Wskaż folder gry lub folder produktu.",
                "Nie znaleziono gry",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        if (!_settings.CustomRoots.Any(root => string.Equals(root, path, StringComparison.OrdinalIgnoreCase)))
        {
            _settings.CustomRoots.Add(path);
            AppPaths.SaveSettings(_settings);
        }

        RefreshInstalls();
    }

    private void ChangePack()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Wybierz folder paczki z plikiem manifest.json",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(_packDir) ? _packDir : ""
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _packDir = dialog.SelectedPath;
        _settings.PackDir = _packDir;
        AppPaths.SaveSettings(_settings);
        CheckPack(true);
    }

    private void CreateTemplate()
    {
        var manifestPath = Path.Combine(_packDir, "manifest.json");
        if (File.Exists(manifestPath))
        {
            MessageBox.Show(this, "W tym folderze już jest plik manifest.json.", "Szablon istnieje",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.Combine(_packDir, "pl"));

            var manifest = new PackManifest
            {
                Name = "Moje spolszczenie",
                Version = "1.0.0",
                GameVersion = "4.5",
                Description = "Uzupełnij tłumaczenia i dopisz pliki gry w polu files.",
                StringsFile = "pl/strings.json",
                Files = new List<PackFile>()
            };

            var entries = new List<TranslationEntry>
            {
                new() { Key = "ui.menu.play", English = "Play", Polish = "Graj", Reviewed = false },
                new() { Key = "ui.menu.options", English = "Options", Polish = "Opcje", Reviewed = false },
                new() { Key = "ui.menu.exit", English = "Exit", Polish = "Wyjście", Reviewed = false },
                new() { Key = "ui.common.back", English = "Back", Polish = "Wstecz", Reviewed = false },
                new() { Key = "ui.common.cancel", English = "Cancel", Polish = "Anuluj", Reviewed = false },
                new() { Key = "ui.common.apply", English = "Apply", Polish = "Zastosuj", Reviewed = false }
            };

            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, options));
            File.WriteAllText(Path.Combine(_packDir, "pl", "strings.json"),
                JsonSerializer.Serialize(entries, options));

            _settings.PackDir = _packDir;
            AppPaths.SaveSettings(_settings);
            CheckPack(true);

            MessageBox.Show(this,
                "Szablon zapisany.\n\n" +
                "1. Uzupełnij pl/strings.json.\n" +
                "2. Ustaw reviewed = true po sprawdzeniu tekstu.\n" +
                "3. Dopisz pliki gry w polu files w manifest.json.\n\n" +
                "Kliknij „Pomoc”, aby zobaczyć format paczki.",
                "Szablon gotowy",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StartGame()
    {
        var install = GetSelectedInstalls().FirstOrDefault() ?? _installs.FirstOrDefault();
        if (install is null)
        {
            MessageBox.Show(this, "Najpierw wykryj grę lub dodaj jej folder.", "Brak gry",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (TranslationInstaller.HasRecord(install))
        {
            if (_manifest is null || _reportData?.HasErrors != false)
            {
                CheckPack(false);
            }

            if (_manifest is not null && _reportData?.HasErrors == false)
            {
                StartGameWithTranslation(install);
                return;
            }
        }

        LaunchNormal(install);
    }

    private void LaunchNormal(GameInstall install)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(install.LauncherPath) && File.Exists(install.LauncherPath))
            {
                Process.Start(new ProcessStartInfo(install.LauncherPath)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(install.LauncherPath)!
                });
                Log("Uruchomiono oficjalny launcher gry: " + install.LauncherPath);
            }
            else
            {
                Process.Start(new ProcessStartInfo("steam://rungameid/359320") { UseShellExecute = true });
                Log("Uruchomiono grę przez Steam.");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nie udało się uruchomić gry:\n" + ex.Message, "Błąd uruchamiania",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// The official launcher deletes unknown files while it checks the installation.
    /// Start it, then keep the translation files in place until the game process starts.
    /// </summary>
    private void StartGameWithTranslation(GameInstall install)
    {
        if (string.IsNullOrWhiteSpace(install.LauncherPath) || !File.Exists(install.LauncherPath))
        {
            MessageBox.Show(this,
                "Nie znaleziono oficjalnego launchera gry. Uruchom grę przez Steam i pilnuj, " +
                "żeby pliki spolszczenia zostały w folderze gry.",
                "Brak launchera gry",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(install.LauncherPath)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(install.LauncherPath)!
            });
            Log("Uruchomiono launcher gry. Pilnuję plików spolszczenia do startu gry.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nie udało się uruchomić launchera gry:\n" + ex.Message,
                "Błąd uruchamiania", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _launchGuard?.Cancel();
        _launchGuard = new CancellationTokenSource();
        var token = _launchGuard.Token;
        var manifest = _manifest!;
        var packDir = _packDir;

        _ = Task.Run(async () =>
        {
            var deadline = DateTime.UtcNow.AddMinutes(10);
            while (!token.IsCancellationRequested && DateTime.UtcNow < deadline)
            {
                try
                {
                    if (Process.GetProcessesByName("EliteDangerous64").Length > 0)
                    {
                        break;
                    }

                    if (Process.GetProcessesByName("EDLaunch").Length == 0)
                    {
                        break;
                    }

                    TranslationInstaller.Refresh(install, packDir, manifest);
                }
                catch
                {
                    // The official launcher may hold the files. Try again on the next tick.
                }

                try
                {
                    await Task.Delay(1500, token);
                }
                catch
                {
                    break;
                }
            }
        }, token);

        MessageBox.Show(this,
            "Oficjalny launcher gry jest otwarty.\n\n" +
            "Poczekaj, aż launcher sprawdzi pliki, i kliknij PLAY.\n\n" +
            "Ten launcher wkłada polskie pliki ponownie, dopóki gra nie wystartuje. " +
            "Nie zamykaj go przed startem gry.",
            "Uruchamianie z tłumaczeniem",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ShowHelp()
    {
        ShowTextDialog("Format paczki spolszczenia",
            "Paczka to folder z plikami. Launcher kopiuje pliki do folderu produktu gry,\n" +
            "obok EliteDangerous64.exe, i zapisuje kopię zapasową.\n\n" +
            "Przykład struktury:\n" +
            "  Spolszczenie/\n" +
            "    manifest.json\n" +
            "    pl/strings.json\n" +
            "    pl/ed_loc_patch.json\n\n" +
            "manifest.json:\n" +
            "{\n" +
            "  \"name\": \"Spolszczenie PL\",\n" +
            "  \"version\": \"1.0.0\",\n" +
            "  \"gameVersion\": \"4.5\",\n" +
            "  \"stringsFile\": \"pl/strings.json\",\n" +
            "  \"files\": [\n" +
            "    { \"source\": \"pl/ed_loc_patch.json\", \"target\": \"ed_loc_patch.json\" }\n" +
            "  ]\n" +
            "}\n\n" +
            "strings.json — lista wpisów:\n" +
            "{\n" +
            "  \"key\": \"ui.play\",\n" +
            "  \"english\": \"Play\",\n" +
            "  \"polish\": \"Graj\",\n" +
            "  \"reviewed\": true\n" +
            "}\n\n" +
            "Launcher blokuje instalację, gdy:\n" +
            "  • tłumaczenie jest puste lub niezatwierdzone (reviewed = false),\n" +
            "  • brakuje {0}, {1} lub $symbol; z tekstu angielskiego,\n" +
            "  • zmieniono liczbę przejść do nowej linii,\n" +
            "  • ścieżka pliku wychodzi poza folder gry,\n" +
            "  • paczka podmienia plik EXE,\n" +
            "  • klucz jest zduplikowany.\n\n" +
            "Nie można automatycznie ocenić sensu zdania. Dlatego każdy wpis musi mieć\n" +
            "reviewed = true — to potwierdzenie, że człowiek sprawdził tłumaczenie.\n\n" +
            "Uwaga: Elite Dangerous trzyma teksty w archiwach .ovl. Paczka musi zawierać\n" +
            "plik lub dodatek, który gra rzeczywiście odczyta (np. dodatek uruchamiany\n" +
            "przez DINPUT8.dll). Sam plik JSON nie zmieni tekstów w grze.\n\n" +
            "Oficjalny launcher gry usuwa nieznane pliki, gdy sprawdza instalację.\n" +
            "Dlatego uruchamiaj grę przyciskiem „Uruchom grę” w tym launcherze.\n" +
            "On wkłada pliki tłumaczenia ponownie po sprawdzeniu i przed startem gry.");
    }

    private void ShowTextDialog(string title, string text)
    {
        using var dialog = new Form
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(760, 620),
            MinimumSize = new Size(560, 420),
            Font = Font,
            ShowInTaskbar = false
        };

        var box = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Font = new Font("Consolas", 9f),
            Text = text,
            BackColor = Color.White
        };

        var close = new Button { Text = "Zamknij", Dock = DockStyle.Bottom, Height = 36, DialogResult = DialogResult.OK };
        dialog.Controls.Add(box);
        dialog.Controls.Add(close);
        dialog.AcceptButton = close;
        dialog.CancelButton = close;
        dialog.ShowDialog(this);
    }

    private async Task DownloadPackAsync()
    {
        try
        {
            var ok = await UpdateService.DownloadPackAsync(_packDir, Log, CancellationToken.None);
            if (ok)
            {
                CheckPack(true);
                Log("Paczka gotowa do instalacji.");
            }
            else
            {
                Log("Nie udało się pobrać paczki. Pobierz ED-Spolszczenie-Pack.zip z GitHuba.");
            }
        }
        catch (Exception ex)
        {
            Log("Błąd pobierania paczki: " + ex.Message);
        }
    }

    private void Log(string message)
    {
        if (_log.InvokeRequired)
        {
            _log.BeginInvoke(new Action<string>(Log), message);
            return;
        }

        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        _log.SelectionStart = _log.TextLength;
        _log.ScrollToCaret();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(this);
        var width = Math.Min(1240, Math.Max(1000, area.Width - 32));
        var height = Math.Min(760, Math.Max(660, area.Height - 32));
        if (ClientSize.Width > width || ClientSize.Height > height)
        {
            ClientSize = new Size(width, height);
        }

        Location = new Point(
            area.Left + Math.Max(0, (area.Width - Width) / 2),
            area.Top + Math.Max(0, (area.Height - Height) / 2));
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _launchGuard?.Cancel();
        _launchGuard?.Dispose();
        _updateCheck?.Cancel();
        _updateCheck?.Dispose();
        base.OnFormClosing(e);
    }
}
