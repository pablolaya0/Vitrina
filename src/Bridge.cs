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
    bool _ready, _scanning, _metaRunning, _checking;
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
                if (scan) _ = Later(async () => await Scan());
                else QueueMissingMeta();
                return State(scan);
            case "scan": return await Scan();

            case "saveSettings": Patch(_store.Settings, a, null); _store.Save(); Lang.Set(_store.Settings.Language); _form.ApplyFrameTheme(); return null;
            case "setSteamKey": _store.SteamKey = Str(a, "key"); _store.Save(); return _store.SteamKey != null;
            case "setAutostart": Native.Autostart = Bool(a, "on"); return Native.Autostart;

            case "launch": await Launcher.Launch(G(a)); return null;
            case "approve": { var g = G(a); Library.Approve(_store.Data, g); _store.Save(); Emit("game", g); return _store.Data.Emulators; }
            case "stop": await Launcher.Stop(Str(a, "id")); return null;
            case "install": StoreAction(Reviewed(a), true); return null;
            case "uninstall": StoreAction(Reviewed(a), false); return null;
            case "openFolder": OpenFolder(Reviewed(a)); return null;
            case "openWeb": OpenWeb(Str(a, "url")); return null;
            case "shortcut": return Shortcut(Reviewed(a));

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

            case "pickExe": return Pick(Lang.T("Choose the executable"), Lang.T("Programs") + "|*.exe;*.lnk;*.bat;*.cmd;*.url|" + Lang.T("All files") + "|*.*");
            case "pickImage": return Pick(Lang.T("Choose an image"), Lang.T("Images") + "|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.avif");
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
                var appId = Str(a, "appId") ?? g.SteamAppId ?? (g.Source == "steam" ? g.SourceId : await MetadataService.Match(g.Name)) ?? throw new UserError(Lang.T("That game wasn’t found. Try searching for it under another name."));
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
        version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3),
        settings = _store.Settings, games = _store.Data.Games, sessions = _store.Data.Sessions, emulators = _store.Data.Emulators,
        sources = Importers.All.Select(s => new { s.id, s.name }), running = Launcher.Active, ignored = _store.Data.Ignored.Count,
        systemLanguage = Lang.System, scanning = scanning || _scanning, steamKeySet = _store.SteamKey != null, autostart = Native.Autostart, dataDir = _store.Dir,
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
        "platform", "website", "categories", "status", "userScore", "favorite", "hidden", "notes", "playtimeSec", "cover", "hero", "logo", "updateSkipped",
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
            var outcomes = await Importers.Scan(new([.. _store.Settings.DisabledSources], _store.Settings.ImportUninstalled, _store.Settings.WelcomeDone ? _store.SteamKey : null, _store.Online, Recomps.Folders(_store.Data.Games)));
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

    int Merge(List<Found> found, string source, Emulator emu)
    {
        var added = Library.Merge(_store.Data, found, source, emu);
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
        var retried = new HashSet<string>();
        try
        {
            while (_store.Online && _metaQueue.TryDequeue(out var id))
            {
                var g = _store.Find(id);
                if (g == null || g.MetaFetched) continue;
                Emit("meta", new { left = _metaQueue.Count + 1, name = g.Name });
                try
                {
                    // Los recomps son de juegos que no están en Steam: buscarlos allí traería la ficha de otro
                    var app = g.SteamAppId ?? (g.Source == "recomp" ? null : await MetadataService.Match(g.Name));
                    if (app == null && g.Source == "recomp")
                    {
                        if (await Recomps.Original(g.Name) is { } original)
                        {
                            await ApplyMeta(g, original, false);
                            g.MetaFetched = original.Cover == null || g.Cover != null;
                            if (!g.MetaFetched) throw new HttpRequestException("sin carátula"); // se reintenta otro día
                        }
                    }
                    else if (app != null) await ApplyMeta(g, await MetadataService.Fetch(app), false);
                    g.MetaFetched = true;
                    fails = 0;
                }
                catch (Exception ex)
                {
                    Log.Write($"Metadatos de {g.Name}: {ex.Message}");
                    // Wikipedia admite 10 consultas por minuto y cada juego usa dos: al llegar al tope se espera y se sigue
                    if (g.Source == "recomp" && retried.Add(g.Id)) { _metaQueue.Enqueue(g.Id); await Task.Delay(ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } ? 61000 : 15000); continue; }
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
                if (await Task.Run(() => MetadataService.SaveImage(dir, g.Id, kind, u, kind == "cover" && g.Source == "recomp")) is { } r) return r;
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
