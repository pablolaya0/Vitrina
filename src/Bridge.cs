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
    bool _ready, _scanning, _metaRunning;
    readonly Queue<string> _metaQueue = new();

    public Bridge(Store store, MainForm form)
    {
        _store = store;
        _form = form;
        Launcher = new Launcher(store);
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
            Reply(new { id, e = ex switch { UserError => ex.Message, HttpRequestException or TaskCanceledException => "No hay respuesta del servidor. Comprueba tu conexión.", _ => "Algo ha fallado: " + ex.Message } });
        }
    }

    void Reply(object o) { if (!_form.IsDisposed) _form.Web.PostWebMessageAsJson(JsonSerializer.Serialize(o, Store.Json)); }

    static string Str(JsonElement a, string p) => a.ValueKind == JsonValueKind.Object && a.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool Bool(JsonElement a, string p) => a.ValueKind == JsonValueKind.Object && a.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.True;
    static List<string> Ids(JsonElement a) => a.GetProperty("ids").Deserialize<List<string>>();
    Game G(JsonElement a) => _store.Find(Str(a, "id")) ?? throw new UserError("Ese juego ya no está en la biblioteca.");

    async Task<object> Handle(string m, JsonElement a, List<string> files)
    {
        switch (m)
        {
            case "init":
                _ready = true;
                if (_store.Settings.ScanOnStart) _ = Later(async () => await Scan());
                else QueueMissingMeta();
                return State();
            case "scan": return await Scan();

            case "saveSettings": Patch(_store.Settings, a, null); _store.Save(); _form.ApplyFrameTheme(); return null;
            case "setSteamKey": _store.SteamKey = Str(a, "key"); _store.Save(); return _store.SteamKey != null;
            case "setAutostart": Native.Autostart = Bool(a, "on"); return Native.Autostart;

            case "launch": await Launcher.Launch(G(a)); return null;
            case "stop": await Launcher.Stop(Str(a, "id")); return null;
            case "install": StoreAction(G(a), true); return null;
            case "uninstall": StoreAction(G(a), false); return null;
            case "openFolder": OpenFolder(G(a)); return null;
            case "openWeb": OpenWeb(Str(a, "url")); return null;
            case "shortcut": return Shortcut(G(a));

            case "update": { var g = G(a); PatchGame(g, a.GetProperty("patch")); _store.Save(); Emit("game", g); return g; }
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

            case "pickExe": return Pick("Elige el ejecutable", "Programas|*.exe;*.lnk;*.bat;*.cmd;*.url|Todos los archivos|*.*");
            case "pickImage": return Pick("Elige una imagen", "Imágenes|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.avif");
            case "pickFolder": return PickFolder();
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
            case "metaSearch": return await MetadataService.Search(Str(a, "name") ?? "");
            case "metaApply":
            {
                var g = G(a);
                var appId = Str(a, "appId") ?? g.SteamAppId ?? (g.Source == "steam" ? g.SourceId : await MetadataService.Match(g.Name)) ?? throw new UserError("No se encontró ese juego. Prueba a buscarlo con otro nombre.");
                await ApplyMeta(g, await MetadataService.Fetch(appId), true);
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
                var found = await Task.Run(() => Importers.Roms(emu));
                var res = Merge(found, "emulator", emu);
                EmitGames(); _store.Save(); QueueMissingMeta();
                return res.added;
            }

            case "export":
            {
                using var d = new SaveFileDialog { Filter = "Copia de Vitrina|*.zip", FileName = $"Vitrina-{DateTime.Now:yyyy-MM-dd}.zip" };
                if (d.ShowDialog(_form) != DialogResult.OK) return null;
                _store.Flush();
                await Task.Run(() => _store.Export(d.FileName));
                return d.FileName;
            }
            case "restore":
            {
                if (Launcher.Active.Count > 0) throw new UserError("Cierra el juego en marcha antes de restaurar una copia.");
                var f = Pick("Elige una copia de Vitrina", "Copia de Vitrina|*.zip");
                if (f == null) return null;
                _metaQueue.Clear();
                _store.Import(f);
                return State();
            }

            case "minimize": _form.WindowState = FormWindowState.Minimized; return null;
            case "maximize": _form.WindowState = _form.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; return null;
            case "close": _form.BeginInvoke(_form.Close); return null;
            case "fullscreen": _form.SetFullscreen(Bool(a, "on")); return null;
            case "resizeTop": _form.BeginInvoke(_form.ResizeTop); return null;
            default: throw new InvalidOperationException("Método desconocido: " + m);
        }
    }

    object State() => new
    {
        version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3),
        settings = _store.Settings, games = _store.Data.Games, sessions = _store.Data.Sessions, emulators = _store.Data.Emulators,
        sources = Importers.All.Select(s => new { s.id, s.name }), running = Launcher.Active, ignored = _store.Data.Ignored.Count,
        steamKeySet = _store.SteamKey != null, autostart = Native.Autostart, dataDir = _store.Dir,
        maximized = _form.WindowState == FormWindowState.Maximized, fullscreen = _form.Fullscreen,
    };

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
        "platform", "website", "categories", "status", "userScore", "favorite", "hidden", "notes", "playtimeSec", "cover", "hero", "logo",
    ];

    static void Patch(object target, JsonElement patch, HashSet<string> allowed)
    {
        foreach (var p in patch.EnumerateObject())
        {
            if (allowed != null && !allowed.Contains(p.Name)) continue;
            if (p.Name == "steamKeyProtected") continue;
            var prop = target.GetType().GetProperty(p.Name, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
            prop?.SetValue(target, p.Value.Deserialize(prop.PropertyType, Store.Json));
        }
    }

    static void PatchGame(Game g, JsonElement p)
    {
        foreach (var k in p.EnumerateObject())
            if (Launchy.Contains(k.Name)) g.CustomLaunch = true;
        Patch(g, p, Editable);
        g.Name = string.IsNullOrWhiteSpace(g.Name) ? "Sin nombre" : g.Name.Trim();
        if (g.Source == "manual") g.Installed = Exists(g);
    }

    static bool Exists(Game g) => !string.IsNullOrWhiteSpace(g.LaunchUri) || File.Exists(g.Exe);

    Game Add(JsonElement e)
    {
        var g = new Game();
        Patch(g, e, Editable);
        if (string.IsNullOrWhiteSpace(g.Name)) throw new UserError("Escribe el nombre del juego.");
        g.Installed = Exists(g);
        _store.Data.Games.Add(g);
        AddIcon(g);
        _store.Save();
        Emit("game", g);
        if (_store.Settings.AutoMetadata) QueueMeta(g);
        return g;
    }

    void AddIcon(Game g)
    {
        if (g.Icon == null && g.Exe != null && File.Exists(g.Exe) && Native.ExeIcon(g.Exe) is { } png)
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
            if (Launcher.Active.Any(r => r.GameId == g.Id)) throw new UserError($"{g.Name} está en marcha.");
            if (remember && g.SourceId != null) _store.Data.Ignored.Add(Key(g.Source, g.SourceId));
            _store.Data.Games.Remove(g);
            _store.Data.Sessions.RemoveAll(s => s.GameId == g.Id);
            try { var d = Path.Combine(_store.MediaDir, g.Id); if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception ex) { Log.Write("Borrar imágenes: " + ex.Message); }
        }
        _store.Save();
        EmitGames();
    }

    async Task<Game> SetImage(Game g, string kind, string src)
    {
        if (kind is not ("cover" or "hero" or "logo")) throw new UserError("Tipo de imagen no válido.");
        string rel = null;
        if (src != null)
            rel = await MetadataService.SaveImage(_store.MediaDir, g.Id, kind, src) ?? throw new UserError("No se pudo usar esa imagen. Tiene que ser JPG, PNG, WebP, GIF o AVIF.");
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
        if (string.IsNullOrWhiteSpace(e.Name)) throw new UserError("Escribe el nombre del emulador.");
        if (!File.Exists(e.Exe)) throw new UserError("Elige el ejecutable del emulador.");
        if (!e.Args.Contains("{rom}")) throw new UserError("Los argumentos deben incluir {rom}, que se sustituye por el archivo del juego.");
        if (string.IsNullOrEmpty(e.Id)) e.Id = Guid.NewGuid().ToString("N");
        var i = _store.Data.Emulators.FindIndex(x => x.Id == e.Id);
        if (i >= 0) _store.Data.Emulators[i] = e; else _store.Data.Emulators.Add(e);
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
            ("ubisoft", true) => "uplay://install/" + g.SourceId,
            (_, false) => "ms-settings:appsfeatures",
            _ => throw new UserError("Instala este juego desde su tienda y después actualiza la biblioteca."),
        };
        ShellOpen(uri);
    }

    static void OpenFolder(Game g)
    {
        var file = g.RomPath ?? g.Exe;
        if (Directory.Exists(g.InstallDir)) ShellOpen("explorer.exe", $"\"{g.InstallDir}\"");
        else if (File.Exists(file)) ShellOpen("explorer.exe", $"/select,\"{file}\"");
        else throw new UserError("La carpeta del juego ya no existe.");
    }

    static string Shortcut(Game g)
    {
        var safe = string.Concat(g.Name.Split(Path.GetInvalidFileNameChars())).Trim();
        var lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), safe + ".lnk");
        var icon = File.Exists(g.Exe) ? g.Exe : Directory.Exists(g.InstallDir) ? Importers.GuessExe(g.InstallDir, g.Name) : null;
        Native.CreateShortcut(lnk, Environment.ProcessPath, "--launch " + g.Id, icon);
        return lnk;
    }

    string Pick(string title, string filter)
    {
        using var d = new OpenFileDialog { Title = title, Filter = filter, DereferenceLinks = false };
        return d.ShowDialog(_form) == DialogResult.OK ? d.FileName : null;
    }

    string PickFolder()
    {
        using var d = new FolderBrowserDialog { UseDescriptionForTitle = true, Description = "Elige una carpeta" };
        return d.ShowDialog(_form) == DialogResult.OK ? d.SelectedPath : null;
    }

    // ---------- importación ----------
    static string Key(string source, string id) => source + ":" + id;

    async Task<object> Scan()
    {
        if (_scanning) return null;
        _scanning = true;
        Emit("scan", new { active = true });
        int added = 0;
        var errors = new List<string>();
        try
        {
            var outcomes = await Importers.Scan(new([.. _store.Settings.DisabledSources], _store.Settings.ImportUninstalled, _store.SteamKey));
            foreach (var o in outcomes)
                if (o.Error != null) errors.Add($"{Importers.All.First(s => s.id == o.Source).name}: {o.Error}");
                else added += Merge(o.Games, o.Source, null).added;
            foreach (var g in _store.Data.Games)
                if (g.Source == "manual") g.Installed = Exists(g);
                else if (g.Source == "emulator") g.Installed = File.Exists(g.RomPath);
            _store.Save();
            EmitGames();
            QueueMissingMeta();
        }
        finally { _scanning = false; Emit("scan", new { active = false, added, errors }); }
        return new { added, errors };
    }

    /// Une lo encontrado con la biblioteca respetando lo que haya editado el usuario.
    (int added, int total) Merge(List<Found> found, string source, Emulator emu)
    {
        int added = 0;
        var byKey = _store.Data.Games.Where(g => g.Source == source && g.SourceId != null && (emu == null || g.EmulatorId == emu.Id))
            .GroupBy(g => g.SourceId).ToDictionary(g => g.Key, g => g.First());
        var ignored = _store.Data.Ignored.ToHashSet();
        var art = new List<(Game, Found)>();
        foreach (var f in found)
        {
            if (ignored.Contains(Key(source, f.Id))) continue;
            if (byKey.Remove(f.Id, out var g)) { }
            else
            {
                g = new Game
                {
                    Source = source, SourceId = f.Id, Name = f.Name, Description = f.Description, Developers = f.Developers, Publishers = f.Publishers,
                    Categories = f.Categories, CriticScore = f.Metacritic, ReleaseDate = f.Released, EmulatorId = emu?.Id, Platform = emu?.Platform ?? "PC",
                    RomPath = emu != null ? f.Id : null, SteamAppId = source == "steam" ? f.Id : null,
                };
                _store.Data.Games.Add(g);
                art.Add((g, f));
                added++;
            }
            g.Installed = f.Installed;
            g.InstallDir = f.Dir ?? (emu == null ? g.InstallDir : null);
            if (f.Size > 0) g.SizeBytes = f.Size;
            if (!g.CustomLaunch) { g.LaunchUri = f.Uri; g.Exe = f.Exe; g.Args = f.Args; g.WorkDir = f.WorkDir; }
            g.PlaytimeSec = Math.Max(g.PlaytimeSec, f.PlaySec);
            g.LastPlayed = Math.Max(g.LastPlayed, f.LastPlayed);
        }
        foreach (var gone in byKey.Values) gone.Installed = false;
        if (art.Count > 0) _ = Later(() => SaveArt(art));
        return (added, found.Count);
    }

    async Task SaveArt(List<(Game g, Found f)> list)
    {
        foreach (var (g, f) in list)
        {
            var dir = _store.MediaDir;
            var r = await Task.Run(async () => (
                cover: await MetadataService.SaveImage(dir, g.Id, "cover", f.Cover),
                hero: await MetadataService.SaveImage(dir, g.Id, "hero", f.Hero),
                logo: await MetadataService.SaveImage(dir, g.Id, "logo", f.Logo)));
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
        if (!_store.Settings.AutoMetadata) return;
        foreach (var g in _store.Data.Games.Where(g => !g.MetaFetched).OrderByDescending(g => g.Installed).ThenByDescending(g => g.LastPlayed)) QueueMeta(g);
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
            while (_metaQueue.TryDequeue(out var id))
            {
                var g = _store.Find(id);
                if (g == null || g.MetaFetched) continue;
                Emit("meta", new { left = _metaQueue.Count + 1, name = g.Name });
                try
                {
                    var app = g.SteamAppId ?? await MetadataService.Match(g.Name);
                    if (app != null) await ApplyMeta(g, await MetadataService.Fetch(app), false);
                    g.MetaFetched = true;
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
        finally { _metaRunning = false; Emit("meta", new { left = 0 }); }
    }

    async Task ApplyMeta(Game g, Meta m, bool force)
    {
        static List<string> L(List<string> old, List<string> now, bool force) => now.Count > 0 && (force || old.Count == 0) ? now : old;
        g.SteamAppId = m.AppId;
        if (m.Description != null && (force || string.IsNullOrEmpty(g.Description) || g.Description.Length < 200)) g.Description = m.Description;
        g.Developers = L(g.Developers, m.Developers, force); g.Publishers = L(g.Publishers, m.Publishers, force);
        g.Genres = L(g.Genres, m.Genres, force); g.Features = L(g.Features, m.Features, force);
        g.Screenshots = L(g.Screenshots, m.Screenshots, force);
        if (m.Released != null && (force || g.ReleaseDate == null)) g.ReleaseDate = m.Released;
        if (m.Website != null && (force || g.Website == null)) g.Website = m.Website;
        if (m.Critic > 0) g.CriticScore = m.Critic;
        var dir = _store.MediaDir;
        async Task<string> Img(string kind, string cur, params string[] urls)
        {
            if (cur != null && !force) return cur;
            foreach (var u in urls)
                if (await Task.Run(() => MetadataService.SaveImage(dir, g.Id, kind, u)) is { } r) return r;
            return cur;
        }
        g.Cover = await Img("cover", g.Cover, m.Cover, m.Header);
        g.Hero = await Img("hero", g.Hero, m.Hero, m.Screenshots.FirstOrDefault());
        g.Logo = await Img("logo", g.Logo, m.Logo);
        g.MetaFetched = true;
        _store.Save();
        Emit("game", g);
    }
}
