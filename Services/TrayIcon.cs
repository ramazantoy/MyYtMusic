using System.Drawing;
using WinForms = System.Windows.Forms;

namespace MyYtMusic.Services;

/// <summary>Görev çubuğu bildirim alanı simgesi ve koyu menüsü.</summary>
public sealed class TrayIcon : IDisposable
{
    readonly WinForms.NotifyIcon _icon;
    readonly WinForms.ToolStripMenuItem _nowPlaying;
    readonly WinForms.ToolStripMenuItem _playPause;
    readonly WinForms.ToolStripMenuItem _like;

    public event Action? ShowRequested;
    public event Action<string>? CommandRequested;
    public event Action? SettingsRequested;
    public event Action? QuitRequested;

    public TrayIcon()
    {
        var menu = new WinForms.ContextMenuStrip
        {
            Renderer = new WinForms.ToolStripProfessionalRenderer(new DarkColors()),
            ShowImageMargin = false,
            Font = new Font("Segoe UI", 9.5f),
        };

        _nowPlaying = new WinForms.ToolStripMenuItem("Çalan bir şey yok") { Enabled = false };
        _playPause = new WinForms.ToolStripMenuItem("Oynat", null, (_, _) => CommandRequested?.Invoke("playpause"));
        _like = new WinForms.ToolStripMenuItem("Beğen", null, (_, _) => CommandRequested?.Invoke("like"));

        menu.Items.AddRange(
        [
            _nowPlaying,
            new WinForms.ToolStripSeparator(),
            _playPause,
            new WinForms.ToolStripMenuItem("Sonraki", null, (_, _) => CommandRequested?.Invoke("next")),
            new WinForms.ToolStripMenuItem("Önceki", null, (_, _) => CommandRequested?.Invoke("previous")),
            _like,
            new WinForms.ToolStripSeparator(),
            new WinForms.ToolStripMenuItem("Pencereyi göster", null, (_, _) => ShowRequested?.Invoke()),
            new WinForms.ToolStripMenuItem("Ayarlar", null, (_, _) => SettingsRequested?.Invoke()),
            new WinForms.ToolStripSeparator(),
            new WinForms.ToolStripMenuItem("Çıkış", null, (_, _) => QuitRequested?.Invoke()),
        ]);
        foreach (WinForms.ToolStripItem item in menu.Items) item.ForeColor = Color.FromArgb(240, 240, 240);

        _icon = new WinForms.NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application,
            Text = "YouTube Music",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == WinForms.MouseButtons.Left) ShowRequested?.Invoke();
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == WinForms.MouseButtons.Middle) CommandRequested?.Invoke("playpause");
        };
    }

    public void Update(NowPlaying np)
    {
        if (np.HasTrack)
        {
            _nowPlaying.Text = Ellipsis(np.Display, 60).Replace("&", "&&");
            _playPause.Text = np.Paused ? "Oynat" : "Duraklat";
            _like.Text = np.Liked ? "Beğeniyi kaldır" : "Beğen";
            _icon.Text = Ellipsis((np.Paused ? "⏸ " : "▶ ") + np.Display, 127);
        }
        else
        {
            _nowPlaying.Text = "Çalan bir şey yok";
            _playPause.Text = "Oynat";
            _like.Text = "Beğen";
            _icon.Text = "YouTube Music";
        }
    }

    public void Balloon(string title, string text) =>
        _icon.ShowBalloonTip(3000, title, text, WinForms.ToolTipIcon.None);

    static string Ellipsis(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    sealed class DarkColors : WinForms.ProfessionalColorTable
    {
        static readonly Color Bg = Color.FromArgb(33, 33, 33);
        static readonly Color Hover = Color.FromArgb(60, 60, 60);
        public override Color ToolStripDropDownBackground => Bg;
        public override Color MenuBorder => Color.FromArgb(60, 60, 60);
        public override Color MenuItemBorder => Hover;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color SeparatorDark => Color.FromArgb(70, 70, 70);
        public override Color SeparatorLight => Bg;
        public override Color ImageMarginGradientBegin => Bg;
        public override Color ImageMarginGradientMiddle => Bg;
        public override Color ImageMarginGradientEnd => Bg;
    }
}
