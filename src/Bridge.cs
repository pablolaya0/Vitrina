// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace Vitrina;

/// Atiende las peticiones de la interfaz: { id, m: método, a: argumentos } → { id, r } o { id, e }.
/// Todo el estado se toca en el hilo de la interfaz; el trabajo pesado va a Task.Run.
public class Bridge
{
    readonly Store _store;
    readonly MainForm _form;
    public readonly Launcher Launcher;
    (string id, CancellationTokenSource stop)? _updating;
    bool _gridOk = true;
    readonly HashSet<string> _freeTried = [];
    readonly List<string> _sheets = []; // juegos que no están en Steam y esperan su ficha
    int _sheetFails;
    DateTime _nextSheets;
    Roms.Thumbnails _thumbs;
    SelfUpdate.News _news;
    CancellationTokenSource _selfStop;
    (string version, bool ok)? _updated;
    bool _watching;
    bool _ready, _scanning, _metaRunning, _checking;
    readonly Queue<string> _metaQueue = new();

    public Bridge(Store store, MainForm form)
    {
        _store = store;
        _form = form;
        Launcher = new Launcher(store);
        _updated = SelfUpdate.Outcome(store.Dir, SelfUpdate.Current);
        if (_updated is { } u) Log.Write($"Vitrina: la actualización a {u.version} {(u.ok ? "ha terminado bien" : "no se ha instalado")}");
        Launcher.Busy = g => _updating?.id == g.Id;
        Launcher.Changed += () => Emit("running", Launcher.Active);
        Launcher.Started += g =>
        {
            Emit("game", g);
            if (_store.Settings.MinimizeOnLaunch && _form.Visible) _form.WindowState = FormWindowState.Minimized;
        };
        Launcher.Ended += g =>
        {
            Emit("game", g);
            Emit("sessions", _store.Data.Sessions);
            if (_store.Settings.MinimizeOnLaunch && _form.Visible) _form.ShowUp();
        };
    }

    // ---------- mensajería ----------
    public void Emit(string ev, object data)
    {
        if (!_ready || _form.IsDisposed) return;
        _form.Web.PostWebMessageAsJson(JsonSerializer.Serialize(new { ev, d = data }, Store.Json));
    }

    public async void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith($"https://{MainForm.AppHost}/")) return;
        int id = 0;
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            id = root.GetProperty("id").GetInt32();
            var a = root.TryGetProperty("a", out var x) ? x.Clone() : default;
            var files = e.AdditionalObjects?.OfType<CoreWebView2File>().Select(f => f.Path).ToList();
            var r = await Handle(root.GetProperty("m").GetString(), a, files);
            Reply(new { id, r });
        }
        catch (Exception ex)
        {
            if (ex is not UserError) Log.Write("Petición: " + ex);
            Reply(new { id, e = ex switch { UserError => ex.Message, HttpRequestException or TaskCanceledException => Lang.T("The server isn’t responding. Check your connection."), _ => Lang.T("Something went wrong: {0}", ex.Message) } });
        }
    }

    void Reply(object o) { if (!_form.IsDisposed) _form.Web.PostWebMessageAsJson(JsonSerializer.Serialize(o, Store.Json)); }

    static string Str(JsonElement a, string p) => a.ValueKind == JsonValueKind.Object && a.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool Bool(JsonElement a, string p) => a.ValueKind == JsonValueKind.Object && a.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.True;
    static List<string> Ids(JsonElement a) => a.GetProperty("ids").Deserialize<List<string>>();
    Game G(JsonElement a) => _store.Find(Str(a, "id")) ?? throw new UserError(Lang.T("That game is no longer in the library."));
    Game Reviewed(JsonElement a) { var g = G(a); Library.RequireReviewed(_store.Data, g); return g; }

    async Task<object> Handle(string m, JsonElement a, List<string> files)
    {
        switch (m)
        {
            case "init":
                // La interfaz se vuelve a cargar al cambiar de idioma: entonces no hace falta buscar juegos otra vez
                bool scan = !_ready && _store.Settings.ScanOnStart && _store.Settings.WelcomeDone;
                _ready = true;
                if (!_watching) { _watching = true; _ = Later(WatchUpdates); }
                if (scan) _ = Later(async () => await Scan());
                else QueueMissingMeta();
                return State(scan);
            case "scan": return await Scan();

            case "saveSettings": Patch(_store.Settings, a, null); _store.Save(); Lang.Set(_store.Settings.Language); _form.ApplyFrameTheme(); return null;
            case "selfCheck": await CheckSelf(); return News();
            case "selfUpdate": await UpdateSelf(); return null;
            case "selfCancel": _selfStop?.Cancel(); return null;
            case "report": return new { text = Report.Build(_store.Data, _store.Settings, Computer(), _store.Dir, _updated is { ok: false }), url = Report.Form(SelfUpdate.Current, Environment.OSVersion.Version) };
            case "reportCopy": CopyReport(Str(a, "text")); return null;
            case "setSteamKey": _store.SteamKey = Str(a, "key"); _store.Save(); return _store.SteamKey != null;
            case "setGridKey": return await SetGridKey(Str(a, "key")?.Trim());
            case "setAutostart": Native.Autostart = Bool(a, "on"); return Native.Autostart;

            case "launch": await Launcher.Launch(G(a)); return null;
            case "approve": { var g = G(a); Library.Approve(_store.Data, g); _store.Save(); Emit("game", g); return _store.Data.Emulators; }
            case "recompCatalog": return new { folder = Recomps.Home(_store.Data.Games), list = Recomps.Catalog.Select(k => new { k.Repo, k.Name, k.Game, k.Zip, k.Folder, id = _store.Data.Games.FirstOrDefault(g => g.Installed && k.Repo.Equals(g.Repo, StringComparison.OrdinalIgnoreCase))?.Id }) };
            case "recompInstall": return await InstallRecomp(Str(a, "repo"), Str(a, "folder"));
            case "recompAdd": return await AddRecomp(Str(a, "path"));
            case "recompUpdate": return await UpdateRecomp(Reviewed(a));
            case "recompCancel": _updating?.stop.Cancel(); return null;
            case "recompUndo": return await UndoRecomp(Reviewed(a));
            case "recompOpen": await OpenRecomp(Reviewed(a)); return null;
            case "recompSaves": OpenSaves(G(a)); return null;
            case "stop": await Launcher.Stop(Str(a, "id")); return null;
            case "install": StoreAction(Reviewed(a), true); return null;
            case "uninstall": StoreAction(Reviewed(a), false); return null;
            case "openFolder": OpenFolder(Reviewed(a)); return null;
            case "openWeb": OpenWeb(Str(a, "url")); return null;
            case "shortcut": return Shortcut(Reviewed(a));

            case "update":
            {
                var g = G(a); var was = g.Name;
                PatchGame(g, a.GetProperty("patch"));
                if (g.Name != was) Renamed(g);
                _store.Save(); Emit("game", g); return g;
            }
            case "bulk":
                foreach (var g in Ids(a).Select(_store.Find).Where(g => g != null))
                {
                    if (a.TryGetProperty("patch", out var p)) PatchGame(g, p);
                    if (Str(a, "addCategory") is { } add && !g.Categories.Contains(add, StringComparer.OrdinalIgnoreCase)) g.Categories.Add(add);
                    if (Str(a, "removeCategory") is { } rem) g.Categories.Remove(rem);
                    Emit("game", g);
                }
                _store.Save();
                return null;
            case "remove": Remove(Ids(a)); return null;
            case "restoreIgnored": { var n = _store.Data.Ignored.Count; _store.Data.Ignored.Clear(); _store.Save(); return n; }

            case "pickExe": return Pick(Lang.T("Choose the executable"), Lang.T("Programs") + "|*.exe;*.lnk;*.bat;*.cmd;*.url|" + Lang.T("All files") + "|*.*");
            case "pickImage": return Pick(Lang.T("Choose an image"), Lang.T("Images") + "|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.avif");
            case "pickFolder": return PickFolder();
            case "music": return await FindMusic();
            case "musicPick":
            {
                var g = G(a);
                if (Pick(Lang.T("Choose a song"), Lang.T("Music") + "|" + Music.Filter) is not { } f) return null;
                g.Music = f; _store.Save(); Emit("game", g);
                return await FindMusic();
            }
            // Vacío: la que encuentre Vitrina. "none": ninguna
            case "musicSet": { var g = G(a); g.Music = Bool(a, "none") ? Music.None : null; _store.Save(); Emit("game", g); return await FindMusic(); }
            case "musicFolder":
            {
                var dir = Bool(a, "clear") ? null : PickFolder();
                if (dir == null && !Bool(a, "clear")) return null;
                _store.Settings.MusicFolder = dir; _store.Save();
                return new { folder = dir ?? "", count = (await FindMusic()).Values.Count(t => t.from == "folder") };
            }
            case "describeExe": return Describe(Str(a, "path"));
            case "drop":
                if (files == null) return null;
                return files.Where(f => Path.GetExtension(f).ToLowerInvariant() is ".exe" or ".lnk" or ".bat" or ".cmd" or ".url").Select(Describe).ToList();
            case "scanFolder":
            {
                var path = Str(a, "path");
                var known = _store.Data.Games.Where(g => g.Exe != null).Select(g => g.Exe).ToHashSet(StringComparer.OrdinalIgnoreCase);
                return (await Task.Run(() => Importers.ScanFolder(path))).Select(f => new { name = f.Name, exe = f.Exe, installDir = f.Dir, known = known.Contains(f.Exe) });
            }
            case "add": return a.GetProperty("games").EnumerateArray().Select(Add).ToList();

            case "setImage": return await SetImage(G(a), Str(a, "kind"), Str(a, "src"));
            case "metaSearch":
            {
                // En todas partes a la vez. Si una falla, valen los resultados de la otra
                var name = Str(a, "name") ?? "";
                Task<List<Candidate>> steam = MetadataService.Search(name), wiki = FromWiki(() => Roms.Search(name));
                try { await Task.WhenAll(steam, wiki); }
                catch when (steam.IsCompletedSuccessfully && steam.Result.Count > 0 || wiki.IsCompletedSuccessfully && wiki.Result.Count > 0) { }
                List<Candidate> s = steam.IsCompletedSuccessfully ? steam.Result : [], w = wiki.IsCompletedSuccessfully ? wiki.Result : [];
                // Primero el que se llama exactamente así; los de consola no suelen estar en Steam
                if (_nextSheets < DateTime.UtcNow.AddSeconds(8)) _nextSheets = DateTime.UtcNow.AddSeconds(8); // lo que se pide a mano va antes que la cola
                return new
                {
                    list = (Console(G(a)) ? w.Concat(s) : s.Concat(w)).OrderByDescending(c => MetadataService.Norm(System.Text.RegularExpressions.Regex.Replace(c.Name, @"\s*\(.*\)", "")) == MetadataService.Norm(name)),
                    note = wiki.Exception?.InnerException is UserError busy ? busy.Message : null, // si no, parecería que no está
                };
            }
            case "metaApply":
            {
                var g = G(a);
                if (Str(a, "appId") is { } w && w.StartsWith(Roms.Wiki, StringComparison.Ordinal))
                {
                    var title = w[Roms.Wiki.Length..];
                    if (!(await FromWiki(() => Roms.Sheets([title]))).TryGetValue(title, out var sheet)) throw new UserError(Lang.T("That game wasn’t found. Try searching for it under another name."));
                    if (await FetchRom(g, title, true, Console(g) || sheet.Cover == null)) sheet.Cover = null; // la carátula de su consola es mejor que la del artículo
                    await ApplyMeta(g, sheet, true);
                    (g.Picked, g.Searched) = (true, g.Name);
                    if (_gridOk && _store.GridKey != null) await FetchArt(g, title);
                    _store.Save();
                    return g;
                }
                var appId = Str(a, "appId") ?? g.SteamAppId ?? (g.Source == "steam" ? g.SourceId : await MetadataService.Match(g.Name)) ?? throw new UserError(Lang.T("That game wasn’t found. Try searching for it under another name."));
                await ApplyMeta(g, await MetadataService.Fetch(appId), true);
                (g.Picked, g.Searched) = (true, g.Name);
                _store.Save();
                return g;
            }

            case "saveEmulator": return SaveEmulator(a.GetProperty("emulator").Deserialize<Emulator>(Store.Json));
            case "deleteEmulator":
            {
                var eid = Str(a, "id");
                _store.Data.Emulators.RemoveAll(e => e.Id == eid);
                Remove([.. _store.Data.Games.Where(g => g.EmulatorId == eid).Select(g => g.Id)], false);
                return _store.Data.Emulators;
            }
            case "scanEmulator":
            {
                var emu = _store.Data.Emulators.First(e => e.Id == Str(a, "id"));
                if (emu.NeedsReview) throw new UserError(Lang.T("This emulator comes from a restored backup. Select Edit, check its details and save it."));
                var found = await Task.Run(() => Importers.Roms(emu));
                var res = Merge(found, "emulator", emu);
                EmitGames(); _store.Save(); QueueMissingMeta();
                return res;
            }

            case "export":
            {
                using var d = new SaveFileDialog { Filter = Lang.T("Vitrina backup") + "|*.zip", FileName = $"Vitrina-{DateTime.Now:yyyy-MM-dd}.zip" };
                if (d.ShowDialog(_form) != DialogResult.OK) return null;
                _store.Flush();
                await Task.Run(() => _store.Export(d.FileName));
                return d.FileName;
            }
            case "restore":
            {
                if (Launcher.Active.Count > 0) throw new UserError(Lang.T("Close the running game before restoring a backup."));
                var f = Pick(Lang.T("Choose a Vitrina backup"), Lang.T("Vitrina backup") + "|*.zip");
                if (f == null) return null;
                _metaQueue.Clear();
                _store.Import(f);
                _music = [];
                return State();
            }

            case "legal": return Legal(Str(a, "name"));

            case "minimize": _form.WindowState = FormWindowState.Minimized; return null;
            case "maximize": _form.WindowState = _form.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; return null;
            case "close": _form.BeginInvoke(_form.Close); return null;
            case "fullscreen": _form.SetFullscreen(Bool(a, "on")); return null;
            case "resizeTop": _form.BeginInvoke(_form.ResizeTop); return null;
            default: throw new InvalidOperationException("Método desconocido: " + m);
        }
    }

    static string Legal(string name)
    {
        if (name is not ("licencia" or "privacidad" or "avisos")) throw new UserError(Lang.T("That document doesn’t exist."));
        using var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("legal/" + (name == "privacidad" && Lang.Current == "en" ? "privacy" : name)));
        return r.ReadToEnd();
    }

    object State(bool scanning = false) => new
    {
        version = SelfUpdate.Current, news = News(), updated = _updated is { } u ? new { u.version, u.ok } : null,
        settings = _store.Settings, games = _store.Data.Games, sessions = _store.Data.Sessions, emulators = _store.Data.Emulators,
        sources = Importers.All.Select(s => new { s.id, s.name }), running = Launcher.Active, ignored = _store.Data.Ignored.Count,
        systemLanguage = Lang.System, scanning = scanning || _scanning, steamKeySet = _store.SteamKey != null, gridKeySet = _store.GridKey != null, autostart = Native.Autostart, dataDir = _store.Dir,
        musicLost = _store.Data.MusicLost,
        maximized = _form.WindowState == FormWindowState.Maximized, fullscreen = _form.Fullscreen,
    };

    // ---------- informe de fallos ----------

    IEnumerable<string> Computer()
    {
        yield return $"Vitrina {SelfUpdate.Current} ({(SelfUpdate.Installed ? "installed" : "portable")}), language {Lang.Current}";
        yield return $"{Report.Windows(Environment.OSVersion.Version)}, {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}, WebView2 {_form.Web.Environment.BrowserVersionString}";
        yield return $"{Environment.ProcessorCount} threads, {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824.0:0} GB of memory, {string.Join(" + ", Native.Graphics())}";
        yield return $"Screens: {string.Join(", ", Screen.AllScreens.Select(s => $"{s.Bounds.Width}x{s.Bounds.Height}"))}, scale {_form.DeviceDpi * 100 / 96} %";
    }

    static void CopyReport(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new UserError(Lang.T("There’s nothing to copy."));
        try { Clipboard.SetText(text.Length > Report.MaxText ? text[..Report.MaxText] : text); }
        catch (System.Runtime.InteropServices.ExternalException) { throw new UserError(Lang.T("Another program is using the clipboard. Try again.")); }
    }

    // ---------- versión nueva de Vitrina ----------

    object News() => _news == null ? null : new { version = _news.Version, page = _news.Page, can = _news.Setup != null && SelfUpdate.Installed };

    async Task CheckSelf() { _news = await SelfUpdate.Ask(); Emit("news", News()); }

    /// Pregunta al abrirse y, si se queda en la bandeja, una vez al día.
    async Task WatchUpdates()
    {
        await Task.Run(() => SelfUpdate.Clean(_store.Dir));
        while (!_form.IsDisposed)
        {
            if (_store.Settings.WelcomeDone && (_store.Settings.CheckUpdates ?? _store.Settings.AutoMetadata))
                try { await CheckSelf(); }
                catch (Exception ex) { Log.Write("Versión nueva de Vitrina: " + ex.Message); }
            await Task.Delay(TimeSpan.FromHours(24));
        }
    }

    async Task UpdateSelf()
    {
        if (_selfStop != null) return;
        if (_news?.Setup is not { } setup || !SelfUpdate.Installed) throw new UserError(Lang.T("This copy of Vitrina can’t update itself. Download the new version from GitHub."));
        void Free()
        {
            if (Launcher.Active.Count > 0) throw new UserError(Lang.T("Close the game you’re playing first."));
            if (_updating != null) throw new UserError(Lang.T("Another recomp is being updated. Wait for it to finish."));
        }
        Free();
        using var stop = _selfStop = new CancellationTokenSource();
        try
        {
            long shown = 0;
            var progress = new Progress<long>(n => { if (_selfStop != null && (n - shown > setup.Size / 100 || n == setup.Size)) { shown = n; Emit("selfUpdate", new { done = n, total = setup.Size }); } });
            var file = await Task.Run(() => SelfUpdate.Download(setup, _store.Dir, ((IProgress<long>)progress).Report, stop.Token));
            Free(); // mientras se descargaba se puede haber abierto un juego
            stop.Token.ThrowIfCancellationRequested();
            _store.Flush();
            Log.Write($"Vitrina: de {SelfUpdate.Current} a {_news.Version}");
            SelfUpdate.Expect(_store.Dir, _news.Version);
            try { SelfUpdate.Run(file, _store.Dir); }
            catch { SelfUpdate.Outcome(_store.Dir, SelfUpdate.Current); throw; } // no ha llegado a empezar
            _form.Quit();
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { Log.Write("Actualizar Vitrina: " + ex); throw new UserError(Lang.T("The update couldn’t be installed. You still have the version you had.")); }
        finally { _selfStop = null; }
    }

    public void WindowChanged() => Emit("window", new { maximized = _form.WindowState == FormWindowState.Maximized, fullscreen = _form.Fullscreen, minimized = _form.WindowState == FormWindowState.Minimized });
    void EmitGames() => Emit("games", _store.Data.Games);

    static async Task Later(Func<Task> f)
    {
        await Task.Delay(600);
        try { await f(); } catch (Exception ex) { Log.Write("Tarea: " + ex); }
    }

    // ---------- edición ----------
    static readonly HashSet<string> Launchy = ["exe", "args", "workDir", "launchUri", "runAsAdmin", "installDir"];
    static readonly HashSet<string> Editable =
    [
        .. Launchy, "name", "preCommand", "postCommand", "description", "developers", "publishers", "genres", "features", "releaseDate", "criticScore",
        "platform", "website", "categories", "status", "userScore", "favorite", "hidden", "notes", "playtimeSec", "cover", "hero", "logo", "updateSkipped",
    ];

    static void Patch(object target, JsonElement patch, HashSet<string> allowed)
    {
        foreach (var p in patch.EnumerateObject())
        {
            if (allowed != null && !allowed.Contains(p.Name)) continue;
            if (p.Name is "steamKeyProtected" or "gridKeyProtected") continue;
            var prop = target.GetType().GetProperty(p.Name, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
            prop?.SetValue(target, p.Value.Deserialize(prop.PropertyType, Store.Json));
        }
    }

    static void PatchGame(Game g, JsonElement p)
    {
        foreach (var k in p.EnumerateObject())
            if (Launchy.Contains(k.Name)) g.CustomLaunch = true;
        Patch(g, p, Editable);
        g.Name = string.IsNullOrWhiteSpace(g.Name) ? Lang.T("Untitled") : g.Name.Trim();
        if (g.Source == "manual" && !g.NeedsReview) g.Installed = Library.Exists(g);
    }

    Game Add(JsonElement e)
    {
        var g = new Game();
        Patch(g, e, Editable);
        if (string.IsNullOrWhiteSpace(g.Name)) throw new UserError(Lang.T("Enter the game’s name."));
        g.Installed = Library.Exists(g);
        _store.Data.Games.Add(g);
        AddIcon(g);
        _store.Save();
        Emit("game", g);
        if (_store.Online) QueueMeta(g);
        return g;
    }

    void AddIcon(Game g)
    {
        if (g.Icon == null && !g.NeedsReview && g.Exe != null && File.Exists(g.Exe) && Native.ExeIcon(g.Exe) is { } png)
            g.Icon = MetadataService.SaveBytes(_store.MediaDir, g.Id, "icon", png);
    }

    static object Describe(string path)
    {
        string exe = path, args = "", dir = null, uri = null, name = Path.GetFileNameWithoutExtension(path);
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".lnk":
                (exe, args, dir) = Native.ReadShortcut(path);
                break;
            case ".url":
                uri = File.ReadLines(path).FirstOrDefault(l => l.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))?[4..];
                exe = null;
                break;
            case ".exe":
                var v = FileVersionInfo.GetVersionInfo(path);
                if (v.ProductName?.Trim() is { Length: > 1 } pn && !pn.Contains("Unity") && !pn.Contains("Unreal") && pn != "BootstrapPackagedGame") name = pn;
                break;
        }
        return new { name, exe, args, workDir = dir, launchUri = uri, installDir = string.IsNullOrEmpty(exe) ? null : Path.GetDirectoryName(exe) };
    }

    void Remove(List<string> ids, bool remember = true)
    {
        foreach (var g in ids.Select(_store.Find).Where(g => g != null).ToList())
        {
            if (Launcher.Active.Any(r => r.GameId == g.Id)) throw new UserError(Lang.T("{0} is running.", g.Name));
            if (remember && g.SourceId != null) _store.Data.Ignored.Add(Library.Key(g.Source, g.SourceId));
            _store.Data.Games.Remove(g);
            _store.Data.Sessions.RemoveAll(s => s.GameId == g.Id);
            try { var d = Path.Combine(_store.MediaDir, g.Id); if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception ex) { Log.Write("Borrar imágenes: " + ex.Message); }
        }
        _store.Save();
        EmitGames();
    }

    async Task<Game> SetImage(Game g, string kind, string src)
    {
        if (kind is not ("cover" or "hero" or "logo")) throw new UserError(Lang.T("Invalid image type."));
        string rel = null;
        if (src != null)
            rel = await MetadataService.SaveImage(_store.MediaDir, g.Id, kind, src) ?? throw new UserError(Lang.T("That image couldn’t be used. It has to be JPG, PNG, WebP, GIF or AVIF."));
        SetImg(g, kind, rel);
        _store.Save();
        Emit("game", g);
        return g;
    }

    static void SetImg(Game g, string kind, string rel)
    {
        if (kind == "cover") g.Cover = rel; else if (kind == "hero") g.Hero = rel; else g.Logo = rel;
    }

    Emulator SaveEmulator(Emulator e)
    {
        if (string.IsNullOrWhiteSpace(e.Name)) throw new UserError(Lang.T("Enter the emulator’s name."));
        if (!File.Exists(e.Exe)) throw new UserError(Lang.T("Choose the emulator’s executable."));
        if (!e.Args.Contains("{rom}")) throw new UserError(Lang.T("The arguments must include {rom}, which is replaced with the game file."));
        e.NeedsReview = false; // el usuario acaba de ver y guardar sus datos
        if (string.IsNullOrEmpty(e.Id)) e.Id = Guid.NewGuid().ToString("N");
        var i = _store.Data.Emulators.FindIndex(x => x.Id == e.Id);
        var moved = i >= 0 && (_store.Data.Emulators[i].Platform != e.Platform || _store.Data.Emulators[i].Args != e.Args);
        if (i >= 0) _store.Data.Emulators[i] = e; else _store.Data.Emulators.Add(e);
        if (moved) foreach (var g in _store.Data.Games.Where(g => g.EmulatorId == e.Id && g.Cover == null)) Again(g); // ahora se sabe de qué consola son
        _store.Save();
        return e;
    }

    // ---------- acciones ----------
    static void ShellOpen(string file, string args = "") => Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true })?.Dispose();

    public static void OpenWeb(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is ("https" or "http")) ShellOpen(u.AbsoluteUri);
    }

    static void StoreAction(Game g, bool install)
    {
        var uri = (g.Source, install) switch
        {
            ("steam", true) => "steam://install/" + g.SourceId,
            ("steam", false) => "steam://uninstall/" + g.SourceId,
            ("epic", true) => g.LaunchUri?.Replace("action=launch", "action=install"),
            ("epic", false) => "com.epicgames.launcher://apps",
            ("recomp", true) when Recomps.ValidRepo(g.Repo) => $"https://github.com/{g.Repo}/releases",
            ("ubisoft", true) => "uplay://install/" + g.SourceId,
            (_, false) => "ms-settings:appsfeatures",
            _ => throw new UserError(Lang.T("Install this game from its store, then refresh the library.")),
        };
        ShellOpen(uri);
    }

    static void OpenFolder(Game g)
    {
        var file = g.RomPath ?? g.Exe;
        if (Directory.Exists(g.InstallDir)) ShellOpen("explorer.exe", $"\"{g.InstallDir}\"");
        else if (File.Exists(file)) ShellOpen("explorer.exe", $"/select,\"{file}\"");
        else throw new UserError(Lang.T("The game’s folder no longer exists."));
    }

    static string Shortcut(Game g)
    {
        var safe = string.Concat(g.Name.Split(Path.GetInvalidFileNameChars())).Trim();
        var lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), safe + ".lnk");
        var icon = File.Exists(g.Exe) ? g.Exe : Directory.Exists(g.InstallDir) ? Importers.GuessExe(g.InstallDir, g.Name) : null;
        Native.CreateShortcut(lnk, Environment.ProcessPath, "--launch " + g.Id, icon);
        return lnk;
    }

    // ---------- música ----------
    Dictionary<string, Music.Track> _music = [];
    public string MusicOf(string id) => _music.GetValueOrDefault(id)?.Path;

    /// A la interfaz solo le llega el nombre del archivo; el reproductor lo pide por el identificador del juego.
    record Song(string name, string from);
    async Task<Dictionary<string, Song>> FindMusic()
    {
        var games = _store.Data.Games.Select(g => new Music.Ask(g.Id, g.Name, g.Music, g.Source == "steam" && g.Installed ? g.InstallDir : null)).ToList();
        var folder = _store.Settings.MusicFolder;
        try { _music = await Task.Run(() => Music.Find(games, folder, Importers.SteamPath() is { } root ? Importers.SteamLibraries(root) : [])); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log.Write("Música: " + ex.Message); }
        return _music.ToDictionary(m => m.Key, m => new Song(Path.GetFileNameWithoutExtension(m.Value.Path), m.Value.From));
    }

    string Pick(string title, string filter)
    {
        using var d = new OpenFileDialog { Title = title, Filter = filter, DereferenceLinks = false };
        return d.ShowDialog(_form) == DialogResult.OK ? d.FileName : null;
    }

    string PickFolder()
    {
        using var d = new FolderBrowserDialog { UseDescriptionForTitle = true, Description = Lang.T("Choose a folder") };
        return d.ShowDialog(_form) == DialogResult.OK ? d.SelectedPath : null;
    }

    // ---------- importación ----------
    async Task<object> Scan()
    {
        if (_scanning) return null;
        _scanning = true;
        Emit("scan", new { active = true });
        int added = 0;
        var errors = new List<string>();
        try
        {
            // Una actualización que se quedó a medias se deshace antes de mirar las carpetas
            foreach (var g in _store.Data.Games.Where(g => g.Source == "recomp" && !g.NeedsReview && g.Id != _updating?.id && g.Repo != _updating?.id && Directory.Exists(g.InstallDir)).ToList())
                try { if (await Task.Run(() => Updater.Recover(g.InstallDir))) Log.Write($"{g.Recomp}: se ha deshecho una actualización a medias"); }
                catch (Exception ex) { Log.Write($"{g.Recomp}: {ex.Message}"); }
            var outcomes = await Importers.Scan(new([.. _store.Settings.DisabledSources], _store.Settings.ImportUninstalled, _store.Settings.WelcomeDone ? _store.SteamKey : null, _store.Online, Recomps.Folders(_store.Data.Games), Recomps.Own(_store.Data.Games)));
            foreach (var o in outcomes)
                if (o.Error != null) errors.Add($"{Importers.All.First(s => s.id == o.Source).name}: {o.Error}");
                else added += Merge(o.Games, o.Source, null);
            Library.RefreshInstalled(_store.Data);
            _store.Save();
            EmitGames();
            QueueMissingMeta();
            _ = Later(CheckRecomps);
        }
        finally { _scanning = false; Emit("scan", new { active = false, added, errors }); }
        return new { added, errors };
    }

    /// Pregunta a GitHub por la última versión de cada recomp, como mucho una vez por hora.
    async Task CheckRecomps()
    {
        if (_checking) return;
        _checking = true;
        try
        {
            foreach (var g in _store.Data.Games.Where(g => Recomps.ShouldAsk(g, DateTimeOffset.UtcNow.ToUnixTimeSeconds())).ToList())
            {
                if (!_store.Online) return;
                try
                {
                    var (repo, version, built) = (g.Repo, g.Version, g.Built);
                    var latest = await Recomps.Ask(repo);
                    if (_store.Find(g.Id) == null || (repo, version, built) != (g.Repo, g.Version, g.Built)) continue;
                    g.Update = latest is { } l && Recomps.IsNewer(l, g.Version, g.Built) ? l.tag : null;
                }
                catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { Log.Write($"{g.Repo} ya no está en GitHub"); }
                catch (Exception ex) { Log.Write($"Versiones de {g.Repo}: {ex.Message}"); return; } // sin conexión o límite de peticiones
                g.UpdateChecked = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                _store.Save();
                Emit("game", g);
            }
        }
        finally { _checking = false; }
    }

    // ---------- actualizar recomps ----------

    /// Reserva el juego mientras dura el trabajo: ni se abre ni se actualiza dos veces.
    async Task<T> Exclusive<T>(Game g, Func<CancellationToken, Task<T>> work)
    {
        if (_updating != null) throw new UserError(Lang.T("Another recomp is being updated. Wait for it to finish."));
        if (!Directory.Exists(g.InstallDir) || !File.Exists(g.Exe)) throw new UserError(Lang.T("The game’s folder no longer exists."));
        using var stop = new CancellationTokenSource();
        _updating = (g.Id, stop);
        try
        {
            var dir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(g.InstallDir)) + "\\";
            if (Launcher.Active.Any(r => r.GameId == g.Id) || (await Task.Run(() => Launcher.ProcessesIn(dir))).Count > 0) throw new UserError(Lang.T("Close the game first."));
            return await work(stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return default; }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { Log.Write($"{g.Recomp}: {ex}"); throw new UserError(Lang.T("Windows won’t let Vitrina change the files in that folder. The version you had is still there.")); }
        finally { _updating = null; Emit("recomp", new { id = g.Id, step = (string)null }); }
    }

    string SavesDir(Game g) => Path.Combine(_store.Dir, "recomp-saves", g.Id);
    string NewCopy(Game g) => Path.Combine(SavesDir(g), $"{DateTime.Now:yyyyMMdd-HHmmss} {string.Concat((g.Version ?? "").Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-'))}".TrimEnd(' ', '.'));

    void Reread(Game g)
    {
        if (Recomps.Detect(g.InstallDir) is { } f) (g.Version, g.Built, g.Previous, g.How, g.Update) = (f.Version, f.Built, f.Previous, f.How, null);
        _store.Save();
        Emit("game", g);
    }

    async Task<object> UpdateRecomp(Game g)
    {
        if (g.How != "zip" || !Recomps.ValidRepo(g.Repo)) throw new UserError(Lang.T("Vitrina can’t update this recomp. Download it from GitHub."));
        return await Exclusive<object>(g, async stop =>
        {
            void Step(string step, long done = 0, long total = 0) => Emit("recomp", new { id = g.Id, step, done, total });
            Step("check");
            // Otra vez desde cero: lo que se instala depende de lo que hay en la carpeta, no de lo apuntado en la biblioteca
            if (await Task.Run(() => Recomps.Detect(g.InstallDir)) is not { How: "zip" } now || !now.Repo.Equals(g.Repo, StringComparison.OrdinalIgnoreCase)) throw new UserError(Lang.T("Vitrina can’t update this recomp. Download it from GitHub."));
            using var releases = await Recomps.Releases(now.Repo);
            if (Recomps.Latest(releases.RootElement) is not { } latest || !Recomps.IsNewer(latest, now.Version, now.Built)) { Reread(g); throw new UserError(Lang.T("You already have the latest version.")); }
            var asset = Updater.Pick(releases.RootElement, now.Repo, latest.tag);
            var (dir, exe) = (now.Dir, Path.GetFileName(now.Exe));
            var work = await Task.Run(() => Updater.Prepare(dir));
            try
            {
                await Fetch(asset, work, exe, Step, stop);
                await Task.Run(() => Updater.CopySaves(dir, Recomps.Outside(g), NewCopy(g)), stop);
                // A partir de aquí ya no se cancela: o termina o se deshace
                await Task.Run(() => Updater.Apply(dir, exe, now.Version, latest.tag), stop);
            }
            finally { try { await Task.Run(() => Updater.Clean(dir)); } catch (Exception ex) { Log.Write($"Limpieza de {dir}: {ex.Message}"); } }
            Log.Write($"{g.Recomp}: de {now.Version} a {latest.tag}");
            Reread(g);
            g.UpdateChecked = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return new { version = g.Version };
        });
    }

    static async Task Fetch(Updater.Asset asset, string work, string exe, Action<string, long, long> step, CancellationToken stop)
    {
        long shown = 0;
        var progress = new Progress<long>(n => { if (n - shown > asset.Size / 100 || n == asset.Size) { shown = n; step("download", n, asset.Size); } });
        step("download", 0, asset.Size);
        var zip = Path.Combine(work, "download.zip");
        await Task.Run(() => Updater.Download(asset, zip, ((IProgress<long>)progress).Report, stop), stop);
        step("install", 0, 0);
        await Task.Run(() => Updater.Extract(zip, Path.Combine(work, "new"), exe, stop), stop);
    }

    // ---------- añadir recomps ----------

    /// Instala en una carpeta nueva uno de los que Vitrina conoce. Si algo falla o se cancela, la carpeta se quita.
    async Task<object> InstallRecomp(string repo, string folder)
    {
        if (Recomps.Catalog.FirstOrDefault(k => k.Zip && k.Repo == repo) is not { } k) throw new UserError(Lang.T("Vitrina can’t install this recomp. Download it from GitHub."));
        if (!Path.IsPathFullyQualified(folder ?? "") || folder.StartsWith(@"\\")) throw new UserError(Lang.T("Choose a folder on this PC."));
        if (_updating != null) throw new UserError(Lang.T("Another recomp is being updated. Wait for it to finish."));
        void Step(string step, long done = 0, long total = 0) => Emit("recomp", new { id = k.Repo, step, done, total });
        using var stop = new CancellationTokenSource();
        _updating = (k.Repo, stop);
        var (dir, ours) = (Path.Combine(folder, k.Folder), false);
        try
        {
            Step("check");
            using var releases = await Recomps.Releases(k.Repo);
            if (Recomps.Latest(releases.RootElement) is not { } latest) throw new UserError(Lang.T("Vitrina can’t install this recomp. Download it from GitHub."));
            var asset = Updater.Pick(releases.RootElement, k.Repo, latest.tag);
            await Task.Run(() => Updater.Claim(dir));
            ours = true;
            await Fetch(asset, await Task.Run(() => Updater.Prepare(dir)), k.Exe, Step, stop.Token);
            await Task.Run(() => { Updater.Apply(dir, k.Exe, null, latest.tag); Updater.Clean(dir); });
            var found = await Task.Run(() => Recomps.Detect(dir)) ?? throw new UserError(Lang.T("The downloaded file isn’t laid out as expected. Nothing has been changed."));
            ours = false;
            Log.Write($"{k.Name}: instalado {latest.tag}");
            return new { id = Keep([found]) };
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return new { id = (string)null }; }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { Log.Write($"{k.Name}: {ex}"); throw new UserError(Lang.T("Windows won’t let Vitrina write in that folder. Choose another one.")); }
        finally
        {
            if (ours) try { await Task.Run(() => Directory.Delete(dir, true)); } catch (Exception ex) { Log.Write($"Limpieza de {dir}: {ex.Message}"); }
            _updating = null;
            Emit("recomp", new { id = k.Repo, step = (string)null });
        }
    }

    /// Añade el recomp de esa carpeta o, si no lo es, los que tenga dentro.
    async Task<object> AddRecomp(string path)
    {
        var found = await Task.Run(() => Recomps.Scan([], [path]) is { Count: > 0 } one ? one : Recomps.Scan([path]));
        if (found.Count == 0) throw new UserError(Lang.T("Vitrina doesn’t recognize any recomp in that folder. You can add it with “Add a game”."));
        return new { id = Keep(found), count = found.Count };
    }

    /// Guarda en la biblioteca lo que el usuario ha pedido añadir, aunque antes lo hubiera quitado. Devuelve el primero.
    string Keep(List<Found> found)
    {
        foreach (var f in found) _store.Data.Ignored.Remove(Library.Key("recomp", f.Id));
        Merge(found, "recomp", null, true);
        _store.Save();
        EmitGames();
        QueueMissingMeta();
        return _store.Data.Games.First(g => g.Source == "recomp" && g.SourceId == found[0].Id).Id;
    }

    async Task<object> UndoRecomp(Game g) => await Exclusive<object>(g, async _ =>
    {
        await Task.Run(() => Updater.CopySaves(g.InstallDir, Recomps.Outside(g), NewCopy(g)));
        var tag = await Task.Run(() => Updater.Undo(g.InstallDir, g.Exe));
        Reread(g);
        (g.Update, g.UpdateSkipped) = (tag, tag); // si la ha quitado, no se le vuelve a ofrecer
        _store.Save();
        Emit("game", g);
        return new { version = g.Version };
    });

    /// Para los que se actualizan solos: se copian sus partidas y se abre su actualizador.
    async Task OpenRecomp(Game g)
    {
        if (g.How is not ("tool" or "self")) throw new UserError(Lang.T("Vitrina can’t update this recomp. Download it from GitHub."));
        await Exclusive<object>(g, async _ => { await Task.Run(() => Updater.CopySaves(g.InstallDir, Recomps.Outside(g), NewCopy(g))); return true; });
        if (g.How == "self") { await Launcher.Launch(g); return; }
        var tool = Recomps.Tool(g);
        if (tool == null || !File.Exists(tool)) throw new UserError(Lang.T("Executable not found: {0}", tool));
        using var p = Process.Start(new ProcessStartInfo(tool) { UseShellExecute = true, WorkingDirectory = g.InstallDir });
    }

    void OpenSaves(Game g)
    {
        if (!Directory.Exists(SavesDir(g))) throw new UserError(Lang.T("There are no copies of its saves yet."));
        ShellOpen("explorer.exe", $"\"{SavesDir(g)}\"");
    }

    int Merge(List<Found> found, string source, Emulator emu, bool partial = false)
    {
        var added = Library.Merge(_store.Data, found, source, emu, partial);
        if (added.Count > 0) _ = Later(() => SaveArt(added));
        return added.Count;
    }

    async Task SaveArt(List<(Game g, Found f)> list)
    {
        // Sin permiso para conectarse solo se copian las imágenes que ya están en el disco
        string Allowed(string src) => _store.Online || src == null || Path.IsPathFullyQualified(src) ? src : null;
        foreach (var (g, f) in list)
        {
            var dir = _store.MediaDir;
            var r = await Task.Run(async () => (
                cover: await MetadataService.SaveImage(dir, g.Id, "cover", Allowed(f.Cover)),
                hero: await MetadataService.SaveImage(dir, g.Id, "hero", Allowed(f.Hero)),
                logo: await MetadataService.SaveImage(dir, g.Id, "logo", Allowed(f.Logo))));
            if (_store.Find(g.Id) == null) continue;
            g.Cover ??= r.cover; g.Hero ??= r.hero; g.Logo ??= r.logo;
            if (g.Cover == null) AddIcon(g);
            Emit("game", g);
        }
        _store.Save();
    }

    // ---------- metadatos en segundo plano ----------
    void QueueMissingMeta()
    {
        if (!_store.Online) return;
        // Los que se quedaron a medias cuando solo se buscaba en Steam
        foreach (var g in _store.Data.Games.Where(g => g.Source != "steam" && g.SteamAppId == null && g.MetaFetched && g.Searched == null && !g.Picked && (g.Cover == null || string.IsNullOrEmpty(g.Description)))) Again(g);
        foreach (var g in _store.Data.Games.Where(g => !g.MetaFetched || NeedsArt(g) || NeedsFree(g) || NeedsRom(g)).OrderByDescending(g => g.Installed).ThenByDescending(g => g.LastPlayed)) QueueMeta(g);
    }

    /// Juegos de consola: no están en Steam, y buscarlos allí traería la ficha de otro o la de una versión nueva.
    static bool Console(Game g) => g.Source is "recomp" or "emulator";
    bool NeedsRom(Game g) => g.Source == "emulator" && g.SteamAppId == null && !g.FreeArtFetched && !_freeTried.Contains(g.Id);
    bool NeedsArt(Game g) => (Console(g) || g.MetaFetched && (g.Cover == null || g.Hero == null || g.Cover == g.AutoCover)) && !g.ArtFetched && _gridOk && _store.GridKey != null;
    bool NeedsFree(Game g) => g.Source == "recomp" && !g.FreeArtFetched && !_freeTried.Contains(g.Id) && FreeArt.Of(g) != null;

    /// Se prueba antes de guardarla, para avisar en el momento si está mal copiada.
    async Task<object> SetGridKey(string key)
    {
        if (!string.IsNullOrEmpty(key)) await GridDb.Find("Super Mario 64", GridDb.With(key));
        _store.GridKey = key;
        _gridOk = true;
        _store.Save();
        if (_store.GridKey != null) QueueMissingMeta();
        return _store.GridKey != null;
    }

    async Task FetchArt(Game g, string title = null)
    {
        try
        {
            if (await GridDb.Find(title ?? g.Name, GridDb.With(_store.GridKey)) is { } art)
            {
                Fresh(g);
                var had = Had(g);
                var dir = _store.MediaDir;
                Task<string> Img(string kind, string url) => url == null ? Task.FromResult<string>(null) : Task.Run(() => MetadataService.SaveImage(dir, g.Id, kind, url));
                if (g.Cover == null || g.Cover == g.AutoCover) if (await Img("cover", art.Cover) is { } c) g.Cover = g.AutoCover = c;
                if (g.Hero == null || g.Hero == g.AutoHero) if (await Img("hero", art.Hero) is { } h) (g.Hero, g.AutoHero) = (h, null);
                if (g.Logo == null || g.Logo == g.AutoLogo) if (await Img("logo", art.Logo) is { } l) (g.Logo, g.AutoLogo) = (l, null);
                Ours(g, had);
            }
            g.ArtFetched = true;
            _store.Save();
            Emit("game", g);
        }
        catch (GridDb.BadKey) { _gridOk = false; Log.Write("SteamGridDB no acepta la clave"); }
        catch (Exception ex) { _gridOk = false; Log.Write($"SteamGridDB, {g.Name}: {ex.Message}"); } // sin conexión o límite: otro día
        await Task.Delay(500);
    }

    /// Logotipo y fondo que no piden clave, solo para lo que aún esté vacío. Si alguno falla, se reintenta en el próximo arranque.
    async Task FetchFree(Game g)
    {
        Fresh(g);
        var had = Had(g);
        _freeTried.Add(g.Id);
        var (art, dir, ok) = (FreeArt.Of(g), _store.MediaDir, true);
        async Task<string> Img(string kind, string url, bool light)
        {
            var r = await Task.Run(() => MetadataService.SaveImage(dir, g.Id, kind, url, light: light));
            ok &= r != null;
            return r;
        }
        if (g.Logo == null) g.Logo = g.AutoLogo = await Img("logo", art.Logo, art.Dark);
        if (g.Hero == null && art.Snap != null) g.Hero = g.AutoHero = await Img("hero", art.Snap, false);
        Ours(g, had);
        g.FreeArtFetched = ok;
        _store.Save();
        Emit("game", g);
        await Task.Delay(500);
    }

    /// Con otro nombre puede ser otro juego: se busca en todas las fuentes. Si no aparece en ninguna, se queda como estaba.
    void Renamed(Game g)
    {
        if (g.Source == "steam" || g.Picked || g.Source == "recomp" && Recomps.GameOf(g) != null) return; // ya se sabe cuál es
        if (Console(g)) g.SteamAppId = null;
        g.Searched = ""; g.MetaFetched = false; g.AutoText ??= [];
        Again(g);
    }

    /// Huella de cada dato de la ficha, para saber después si sigue como lo puso Vitrina. Los vacíos no cuentan.
    internal static Dictionary<string, string> TextOf(Game g) => new (string key, object value)[]
    {
        ("description", g.Description), ("developers", g.Developers), ("publishers", g.Publishers), ("genres", g.Genres), ("features", g.Features),
        ("screenshots", g.Screenshots), ("releaseDate", g.ReleaseDate), ("website", g.Website), ("criticScore", g.CriticScore == 0 ? null : g.CriticScore),
    }.Where(f => f.value is not (null or "" or List<string> { Count: 0 })).ToDictionary(f => f.key, f => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(f.value)), 0, 6));

    /// Se ha encontrado el juego del nombre nuevo: fuera lo que Vitrina puso del anterior.
    internal static void Fresh(Game g)
    {
        if (g.Searched != "") return;
        g.Searched = null;
        bool Mine(string cur, string auto) => cur != null && (cur == auto || g.AutoArt?.Contains(cur) == true);
        if (Mine(g.Cover, g.AutoCover)) g.Cover = null;
        if (Mine(g.Hero, g.AutoHero)) g.Hero = null;
        if (Mine(g.Logo, g.AutoLogo)) g.Logo = null;
        if (g.Source != "steam") g.SteamAppId = null;
        var now = TextOf(g);
        foreach (var (key, hash) in g.AutoText ?? [])
            if (now.GetValueOrDefault(key) == hash)
                switch (key)
                {
                    case "description": g.Description = null; break;
                    case "developers": g.Developers = []; break;
                    case "publishers": g.Publishers = []; break;
                    case "genres": g.Genres = []; break;
                    case "features": g.Features = []; break;
                    case "screenshots": g.Screenshots = []; break;
                    case "releaseDate": g.ReleaseDate = null; break;
                    case "website": g.Website = null; break;
                    case "criticScore": g.CriticScore = 0; break;
                }
        g.AutoText = [];
    }

    /// Apunta las imágenes que acaba de poner Vitrina.
    static void Ours(Game g, string[] had) => g.AutoArt = [.. new[] { g.Cover, g.Hero, g.Logo }.Where(p => p != null && (!had.Contains(p) || g.AutoArt?.Contains(p) == true))];
    static string[] Had(Game g) => [g.Cover, g.Hero, g.Logo];

    /// Vuelve a buscar un juego. Solo se rellena lo vacío y lo que puso Vitrina.
    void Again(Game g)
    {
        if (g.SteamAppId == null && (g.Cover == null || string.IsNullOrEmpty(g.Description))) g.MetaFetched = false;
        g.FreeArtFetched = g.ArtFetched = false;
        _freeTried.Remove(g.Id);
        if (_store.Online) QueueMeta(g);
    }

    static async Task<T> FromWiki<T>(Func<Task<T>> ask)
    {
        try { return await ask(); }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests) { throw new UserError(Lang.T("Wikipedia is busy. Try again in a minute.")); }
    }

    /// Carátula, logotipo y captura de un juego emulado o de un recomp que Vitrina no conoce. Dice si tiene carátula de su consola.
    async Task<bool> FetchRom(Game g, string title = null, bool force = false, bool box = true)
    {
        _freeTried.Add(g.Id);
        bool ok = true, cover = false;
        try
        {
            _thumbs ??= new Roms.Thumbnails(Path.Combine(_store.Dir, "cache", "libretro"));
            var emu = _store.Data.Emulators.FirstOrDefault(e => e.Id == g.EmulatorId);
            var rom = g.Source == "emulator";
            IReadOnlyList<string> systems = rom ? await Task.Run(() => Roms.Systems(emu, g.RomPath)) : Roms.Recompiled;
            var art = await _thumbs.Find(systems, title ?? g.Name, g.RomPath, !rom);
            async Task<string> Img(string kind, List<string> urls, string cur, string auto)
            {
                if (cur != null && !(rom && cur == auto) && !force) return null; // en los recomps puede haber ya una mejor, de SteamGridDB
                foreach (var url in urls)
                {
                    var gone = true;
                    if (await Task.Run(() => MetadataService.SaveImage(_store.MediaDir, g.Id, kind, url, kind == "cover", failed: ex => gone = ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound })) is { } r) return r;
                    if (!gone) { ok = false; break; } // sin conexión: otro día
                }
                return null;
            }
            if (art != null)
            {
                Fresh(g);
                var had = Had(g);
                if (box && await Img("cover", art.Covers, g.Cover, g.AutoCover) is { } c) { g.Cover = g.AutoCover = c; cover = true; }
                if (await Img("logo", art.Logos, g.Logo, g.AutoLogo) is { } l) g.Logo = g.AutoLogo = l;
                if (await Img("hero", art.Snaps, g.Hero, g.AutoHero) is { } h) g.Hero = g.AutoHero = h;
                Ours(g, had);
            }
            // El nombre del archivo se cambia por el del juego, si nadie lo ha tocado
            if (g.RomPath != null && g.Name == Roms.FileTitle(g.RomPath)) g.Name = title ?? art?.Title ?? Roms.Title(g.Name);
        }
        catch (Exception ex) when (ex is not UserError) { ok = false; Log.Write($"Libretro, {g.Name}: {ex.Message}"); }
        g.FreeArtFetched = ok;
        if (string.IsNullOrEmpty(g.Description)) g.MetaFetched = false; // antes se buscaban en Steam y se daban por hechos
        _store.Save();
        Emit("game", g);
        return cover;
    }

    /// Fichas de lo que no está en Steam, de cinco en cinco por el límite de Wikipedia.
    async Task FetchSheets()
    {
        // La espera entre consultas no retrasa las imágenes de lo que se añada mientras tanto
        if (DateTime.UtcNow < _nextSheets) { await Task.Delay(300); return; }
        var games = _sheets.Take(Roms.Batch).Select(_store.Find).ToList();
        _sheets.RemoveRange(0, games.Count);
        games = [.. games.Where(g => g != null && !g.MetaFetched)];
        if (games.Count == 0) return;
        Emit("meta", new { left = _sheets.Count + games.Count, name = games[0].Name });
        try
        {
            var found = await Roms.Sheets([.. games.Select(g => g.Name).Distinct()]);
            foreach (var g in games)
            {
                if (_store.Find(g.Id) == null) continue;
                var (name, done) = (g.Name, true);
                if (found.TryGetValue(name, out var m))
                {
                    Fresh(g);
                    // Fuera de las consolas, una caja de PlayStation o de Xbox solo sirve si no hay otra
                    if (g.Source != "emulator" && FreeArt.Of(g) == null && await FetchRom(g, box: Console(g) || m.Cover == null)) m.Cover = null;
                    await ApplyMeta(g, m, false);
                    done = m.Cover == null || g.Cover != null; // sin carátula por un fallo de red: otro día
                }
                (g.MetaFetched, g.Searched) = (done, name);
                Emit("game", g);
                if (NeedsArt(g)) QueueMeta(g);
            }
            _sheetFails = 0;
            _store.Save();
            _nextSheets = DateTime.UtcNow.AddSeconds(27); // cuatro consultas, de unas diez por minuto
        }
        catch (Exception ex)
        {
            Log.Write("Fichas de Wikipedia: " + ex.Message);
            if (++_sheetFails >= 3) { _sheets.Clear(); _sheetFails = 0; return; } // otro día
            _sheets.InsertRange(0, games.Select(g => g.Id));
            _nextSheets = DateTime.UtcNow.AddSeconds(ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } ? 61 : 15);
        }
    }

    void QueueMeta(Game g)
    {
        if (!_metaQueue.Contains(g.Id)) _metaQueue.Enqueue(g.Id);
        if (!_metaRunning) _ = Later(RunMeta);
    }

    async Task RunMeta()
    {
        if (_metaRunning) return;
        _metaRunning = true;
        int fails = 0;
        try
        {
            while (_store.Online && (_metaQueue.Count > 0 || _sheets.Count > 0))
            {
                if (!_metaQueue.TryDequeue(out var id)) { await FetchSheets(); continue; }
                var g = _store.Find(id);
                if (g == null || g.MetaFetched && !NeedsArt(g) && !NeedsFree(g) && !NeedsRom(g)) continue;
                Emit("meta", new { left = _metaQueue.Count + _sheets.Count + 1, name = g.Name });
                if (NeedsRom(g)) await FetchRom(g);
                if (NeedsArt(g)) await FetchArt(g);
                if (NeedsFree(g)) await FetchFree(g);
                if (g.MetaFetched) continue;
                if (Console(g) && g.SteamAppId == null) { if (!_sheets.Contains(g.Id)) _sheets.Add(g.Id); continue; }
                try
                {
                    var name = g.Name;
                    if (((g.Searched == "" ? null : g.SteamAppId) ?? await MetadataService.Match(name)) is { } app)
                    {
                        var found = await MetadataService.Fetch(app);
                        Fresh(g);
                        await ApplyMeta(g, found, false);
                        (g.MetaFetched, g.Searched) = (true, name);
                        if (NeedsArt(g)) QueueMeta(g);
                    }
                    else if (!_sheets.Contains(g.Id)) _sheets.Add(g.Id); // no está en Steam: se mira en las demás
                    fails = 0;
                }
                catch (Exception ex)
                {
                    Log.Write($"Metadatos de {g.Name}: {ex.Message}");
                    // Sin conexión o límite de peticiones: se reintenta en el próximo arranque.
                    if (++fails >= 3) { _metaQueue.Clear(); break; }
                }
                _store.Save();
                await Task.Delay(1600); // límite de la tienda: unas 200 peticiones cada 5 minutos
            }
        }
        finally { _metaRunning = false; _thumbs = null; Emit("meta", new { left = 0 }); }
    }

    async Task ApplyMeta(Game g, Meta m, bool force)
    {
        static List<string> L(List<string> old, List<string> now, bool force) => now.Count > 0 && (force || old.Count == 0) ? now : old;
        var was = TextOf(g);
        g.SteamAppId = m.AppId;
        if (m.Description != null && (force || string.IsNullOrEmpty(g.Description) || g.AutoText == null && g.Description.Length < 200)) g.Description = m.Description;
        g.Developers = L(g.Developers, m.Developers, force); g.Publishers = L(g.Publishers, m.Publishers, force);
        g.Genres = L(g.Genres, m.Genres, force); g.Features = L(g.Features, m.Features, force);
        g.Screenshots = L(g.Screenshots, m.Screenshots, force);
        if (m.Released != null && (force || g.ReleaseDate == null)) g.ReleaseDate = m.Released;
        if (m.Website != null && (force || g.Website == null)) g.Website = m.Website;
        if (m.Critic > 0) g.CriticScore = m.Critic;
        g.AutoText = TextOf(g).Where(f => was.GetValueOrDefault(f.Key) != f.Value || g.AutoText?.GetValueOrDefault(f.Key) == f.Value).ToDictionary();
        var before = Had(g);
        var dir = _store.MediaDir;
        async Task<string> Img(string kind, string cur, params string[] urls)
        {
            if (cur != null && !force) return cur;
            foreach (var u in urls)
                if (await Task.Run(() => MetadataService.SaveImage(dir, g.Id, kind, u, kind == "cover" && m.AppId == null, kind == "logo" && m.AppId == null ? null : false)) is { } r) return r;
            return cur;
        }
        var had = g.Cover;
        g.Cover = await Img("cover", g.Cover, m.Cover, m.Header);
        if (m.AppId == null && g.Cover != had) g.AutoCover = g.Cover;
        g.Hero = await Img("hero", g.Hero, m.Hero, m.Screenshots.FirstOrDefault());
        g.Logo = await Img("logo", g.Logo, m.Logo);
        Ours(g, before);
        g.MetaFetched = true;
        _store.Save();
        Emit("game", g);
    }
}
