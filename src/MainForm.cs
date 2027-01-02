// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Vitrina;

public class MainForm : Form
{
    public const string AppHost = "vitrina.example", MediaHost = "media.vitrina.example";
    readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    readonly NotifyIcon _tray = new() { Text = "Vitrina", Visible = true };
    readonly Store _store;
    readonly Bridge _bridge;
    readonly string _launchId;
    bool _startHidden, _quit;
    Rectangle _beforeFull;
    bool _maxBeforeFull;

    public bool Fullscreen { get; private set; }
    public CoreWebView2 Web => _web.CoreWebView2;

    public MainForm(Store store, bool tray, string launchId)
    {
        _store = store;
        _launchId = launchId;
        _startHidden = tray || store.Settings.StartMinimized;
        _bridge = new Bridge(store, this);
        Text = "Vitrina";
        BackColor = store.Settings.Theme == "light" ? Color.FromArgb(241, 239, 236) : Color.FromArgb(18, 16, 23);
        Icon = new Icon(Assembly.GetExecutingAssembly().GetManifestResourceStream("vitrina.ico"));
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(LogicalToDeviceUnits(860), LogicalToDeviceUnits(560));
        var w = store.Settings.Window;
        var rect = w is { Length: 4 } ? new Rectangle(w[0], w[1], w[2], w[3]) : Rectangle.Empty;
        if (rect.IsEmpty || !Screen.AllScreens.Any(s => Rectangle.Intersect(s.WorkingArea, rect) is { Width: > 100, Height: > 60 }))
        {
            var a = Screen.PrimaryScreen.WorkingArea;
            var size = new Size(Math.Min(LogicalToDeviceUnits(1360), a.Width * 9 / 10), Math.Min(LogicalToDeviceUnits(860), a.Height * 9 / 10));
            rect = new Rectangle(new Point(a.X + (a.Width - size.Width) / 2, a.Y + (a.Height - size.Height) / 2), size);
        }
        Bounds = rect;
        if (store.Settings.Maximized) WindowState = FormWindowState.Maximized;
        _web.DefaultBackgroundColor = BackColor;
        Controls.Add(_web);

        _tray.Icon = Icon;
        _tray.DoubleClick += (_, _) => ShowUp();
        _tray.ContextMenuStrip = new ContextMenuStrip();
        _tray.ContextMenuStrip.Opening += (_, e) => { BuildTray(); e.Cancel = false; };
        BuildTray();
        _ = Init();
    }

    // Arranque en la bandeja: la ventana existe pero no se muestra hasta que se pide.
    protected override void SetVisibleCore(bool value)
    {
        if (_startHidden && value) { if (!IsHandleCreated) CreateHandle(); value = false; }
        base.SetVisibleCore(value);
    }

    async Task Init()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(_store.Dir, "webview"),
                // La configuración inicial tiene música desde el principio, antes de la primera pulsación
                new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required" });
            await _web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            Log.Write("WebView2: " + ex);
            MessageBox.Show(Lang.T("Couldn’t start Microsoft Edge WebView2, which Vitrina needs to show its interface.") + "\n\n" + ex.Message, "Vitrina", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _quit = true; Close(); return;
        }
        var s = Web.Settings;
        s.IsNonClientRegionSupportEnabled = true;
        s.AreDefaultContextMenusEnabled = false;
        s.IsStatusBarEnabled = false;
        s.IsZoomControlEnabled = false;
        s.IsPasswordAutosaveEnabled = false;
        s.IsGeneralAutofillEnabled = false;
        s.AreBrowserAcceleratorKeysEnabled = false;
        s.IsSwipeNavigationEnabled = false;
        Web.SetVirtualHostNameToFolderMapping(MediaHost, _store.MediaDir, CoreWebView2HostResourceAccessKind.Allow);
        Web.AddWebResourceRequestedFilter($"https://{AppHost}/*", CoreWebView2WebResourceContext.All);
        Web.WebResourceRequested += Serve;
        Web.NavigationStarting += (_, e) => { if (!e.Uri.StartsWith($"https://{AppHost}/")) e.Cancel = true; };
        Web.NewWindowRequested += (_, e) => { e.Handled = true; Bridge.OpenWeb(e.Uri); };
        Web.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
        Web.WebMessageReceived += _bridge.OnMessage;
        Web.ProcessFailed += (_, e) =>
        {
            Log.Write("WebView2 falló: " + e.ProcessFailedKind);
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) Web.Reload();
        };
        Web.Navigate($"https://{AppHost}/index.html");
        if (_launchId != null) Command("launch " + _launchId);
    }

    void Serve(object sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var path = new Uri(e.Request.Uri).AbsolutePath.TrimStart('/');
        if (path.StartsWith("music/")) { e.Response = Song(e.Request, _bridge.MusicOf(path[6..])); return; }
        var stream = path == "lang.js" ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Lang.Script())) : Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/" + path);
        var mime = Path.GetExtension(path) switch
        { ".html" => "text/html", ".css" => "text/css", ".js" => "text/javascript", ".svg" => "image/svg+xml", ".png" => "image/png", ".mp3" => "audio/mpeg", _ => "application/octet-stream" };
        e.Response = stream == null
            ? Web.Environment.CreateWebResourceResponse(null, 404, "Not Found", "")
            : Web.Environment.CreateWebResourceResponse(stream, 200, "OK", $"Content-Type: {mime}; charset=utf-8\nCache-Control: no-store");
    }

    CoreWebView2WebResourceResponse Song(CoreWebView2WebResourceRequest request, string file)
    {
        try
        {
            if (Music.Mime(file) is { } mime)
            {
                var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var r = Music.Range(request.Headers.Contains("Range") ? request.Headers.GetHeader("Range") : null, f.Length);
                var (from, to) = r ?? (0, f.Length - 1);
                var head = $"Content-Type: {mime}\nAccept-Ranges: bytes\nContent-Length: {to - from + 1}\nCache-Control: no-store";
                if (r != null) head += $"\nContent-Range: bytes {from}-{to}/{f.Length}";
                return Web.Environment.CreateWebResourceResponse(new Music.Slice(f, from, to - from + 1), r == null ? 200 : 206, r == null ? "OK" : "Partial Content", head);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log.Write("Música: " + ex.Message); }
        return Web.Environment.CreateWebResourceResponse(null, 404, "Not Found", "");
    }

    // ---------- comandos externos y bandeja ----------
    public async void Command(string cmd)
    {
        if (cmd.StartsWith("quit "))
        {
            // Otra Vitrina (por ejemplo, la portátil) no se cierra al instalar o desinstalar esta
            if (cmd[5..].Equals(Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) { _quit = true; Close(); }
            return;
        }
        if (cmd.StartsWith("launch ") && _store.Find(cmd[7..].Trim()) is { } g)
            try { await _bridge.Launcher.Launch(g); }
            catch (Exception ex) { _tray.ShowBalloonTip(5000, g.Name, ex.Message, ToolTipIcon.Warning); }
        else ShowUp();
    }

    public void ShowUp()
    {
        _startHidden = false;
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = _store.Settings.Maximized && !Fullscreen ? FormWindowState.Maximized : FormWindowState.Normal;
        Activate();
        Native.SetForegroundWindow(Handle);
        _web.Focus();
    }

    void BuildTray()
    {
        var m = _tray.ContextMenuStrip.Items;
        m.Clear();
        m.Add(Lang.T("Open Vitrina"), null, (_, _) => ShowUp());
        m.Add(new ToolStripSeparator());
        foreach (var g in _store.Data.Games.Where(g => g.Installed && !g.Hidden && g.LastPlayed > 0).OrderByDescending(g => g.LastPlayed).Take(6))
            m.Add(g.Name.Replace("&", "&&"), null, (_, _) => Command("launch " + g.Id));
        if (m.Count > 2) m.Add(new ToolStripSeparator());
        m.Add(Lang.T("Exit"), null, (_, _) => { _quit = true; Close(); });
    }

    /// Cierra del todo, aunque esté configurada para quedarse en la bandeja.
    public void Quit() { _quit = true; Close(); }

    public void Notify(string title, string text) => _tray.ShowBalloonTip(4000, title, text, ToolTipIcon.None);

    // ---------- ventana ----------
    public void SetFullscreen(bool on)
    {
        if (on == Fullscreen) return;
        const uint FrameChanged = 0x20, NoActivate = 0x10, NoZOrder = 0x4;
        int corner = on ? 1 : 0;
        if (on)
        {
            _maxBeforeFull = WindowState == FormWindowState.Maximized;
            if (_maxBeforeFull) WindowState = FormWindowState.Normal;
            _beforeFull = Bounds;
        }
        Fullscreen = on;
        Native.DwmSetWindowAttribute(Handle, 33, ref corner, 4);
        var b = on ? Screen.FromControl(this).Bounds : _beforeFull;
        Native.SetWindowPos(Handle, 0, b.X, b.Y, b.Width, b.Height, FrameChanged | NoActivate | NoZOrder);
        if (!on && _maxBeforeFull) WindowState = FormWindowState.Maximized;
        _bridge.WindowChanged();
    }

    /// Redimensionar desde el borde superior, que ocupa la vista web.
    public void ResizeTop() { Native.ReleaseCapture(); Native.SendMessage(Handle, 0xA1, 12, 0); }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyFrameTheme();
        Native.SetWindowPos(Handle, 0, 0, 0, 0, 0, 0x20 | 0x1 | 0x2 | 0x4 | 0x10); // recalcula el marco
    }

    public void ApplyFrameTheme()
    {
        int dark = _store.Settings.Theme == "light" ? 0 : 1;
        Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
    }

    protected override void WndProc(ref Message m)
    {
        // Quita la barra de título pero conserva sombras, esquinas, Snap y bordes de redimensionado.
        if (m.Msg == 0x83 && m.WParam != 0)
        {
            if (Fullscreen) { m.Result = 0; return; }
            int top = Marshal.PtrToStructure<Native.RECT>(m.LParam).Top;
            base.WndProc(ref m);
            var r = Marshal.PtrToStructure<Native.RECT>(m.LParam);
            r.Top = top;
            if (Native.IsZoomed(Handle)) r.Top += Native.GetSystemMetricsForDpi(33, (uint)DeviceDpi) + Native.GetSystemMetricsForDpi(92, (uint)DeviceDpi);
            Marshal.StructureToPtr(r, m.LParam, false);
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_bridge != null && IsHandleCreated) _bridge.WindowChanged();
    }

    protected override void OnActivated(EventArgs e) { base.OnActivated(e); _web.Focus(); }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        var b = Fullscreen ? _beforeFull : WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _store.Settings.Window = [b.X, b.Y, b.Width, b.Height];
        _store.Settings.Maximized = Fullscreen ? _maxBeforeFull : WindowState == FormWindowState.Maximized;
        // Con un juego en marcha se queda en la bandeja para no dejar de contar el tiempo.
        if (e.CloseReason == CloseReason.UserClosing && !_quit && (_store.Settings.CloseToTray || _bridge.Launcher.Active.Count > 0))
        {
            e.Cancel = true;
            Hide();
            _store.Flush();
            return;
        }
        _bridge.Launcher.SaveAll();
        _store.Flush();
        _tray.Visible = false;
        base.OnFormClosing(e);
    }
}
