// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Vitrina;

/// Juego encontrado en una tienda. ImageUrls/ImageFiles son pistas para la carátula.
public class Found
{
    public string Source, Id, Name, Dir, Exe, Args, WorkDir, Uri, Description, Cover, Hero, Logo, Released;
    public bool Installed = true;
    public long Size, PlaySec, LastPlayed;
    public List<string> Developers = [], Publishers = [], Categories = [];
    public int Metacritic;
    public string Recomp, Repo, Version, Previous, How;
    public long Built;
}

public record ScanOptions(HashSet<string> Disabled, bool Uninstalled, string SteamKey, bool Online = false, List<string> Folders = null, List<string> Recomps = null);
public record ScanOutcome(string Source, List<Found> Games, string Error);

public static partial class Importers
{
    public static readonly (string id, string name, Func<ScanOptions, Task<List<Found>>> run)[] All =
    [
        ("steam", "Steam", Steam),
        ("epic", "Epic Games", o => Task.FromResult(Epic(o))),
        ("gog", "GOG", _ => Task.FromResult(Gog(null))),
        ("xbox", "Xbox", _ => Task.FromResult(Xbox())),
        ("ubisoft", "Ubisoft Connect", _ => Task.FromResult(Ubisoft(null))),
        ("ea", "EA app", _ => Task.FromResult(Ea(null))),
        ("battlenet", "Battle.net", _ => Task.FromResult(BattleNet(null))),
        ("riot", "Riot Games", _ => Task.FromResult(Riot())),
        ("itch", "itch.io", _ => Task.FromResult(Itch())),
        ("recomp", "Recomps", o => Task.FromResult(Recomps.Scan(o.Folders ?? [], o.Recomps))),
    ];

    public static async Task<List<ScanOutcome>> Scan(ScanOptions o)
    {
        var tasks = All.Where(s => !o.Disabled.Contains(s.id)).Select(s => Task.Run(async () =>
        {
            try { return new ScanOutcome(s.id, await s.run(o), null); }
            catch (Exception ex) { Log.Write($"Importar {s.id}: {ex}"); return new ScanOutcome(s.id, null, ex.Message); }
        }));
        return [.. await Task.WhenAll(tasks)];
    }

    // ---------- utilidades ----------
    static IEnumerable<(string name, RegistryKey key)> SubKeys(RegistryHive hive, string path)
    {
        foreach (var view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
        {
            using var b = RegistryKey.OpenBaseKey(hive, view);
            using var k = b.OpenSubKey(path);
            if (k == null) continue;
            foreach (var n in k.GetSubKeyNames())
            {
                RegistryKey s = null;
                try { s = k.OpenSubKey(n); } catch { }
                if (s == null) continue;
                using (s) yield return (n, s);
            }
        }
    }

    /// Claves del equipo. Las pruebas pasan en `test` una clave de HKCU que hace de HKLM.
    static IEnumerable<(string name, RegistryKey key)> Machine(string path, string test) =>
        test == null ? SubKeys(RegistryHive.LocalMachine, path) : SubKeys(RegistryHive.CurrentUser, test + "\\" + path);

    static IEnumerable<(string name, RegistryKey key)> Uninstall(string test = null) => Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", test);

    static string S(this RegistryKey k, string name) => k.GetValue(name)?.ToString();

    static string S(this JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static List<Found> Unique(this IEnumerable<Found> list) => [.. list.GroupBy(f => f.Id).Select(g => g.First())];

    [GeneratedRegex(@"unins|setup|install|crash|report|redist|vcred|vc_|dxsetup|dotnet|helper|cefprocess|webview|update|touchup|cleanup|anticheat|easyanti|battleye|beservice|benchmark|config|server|editor|unitycrash|ffmpeg|7z|python|subprocess", RegexOptions.IgnoreCase)]
    private static partial Regex NotAGame();

    /// Elige el ejecutable más probable: se parece al nombre de la carpeta o, si no, el más grande.
    public static string GuessExe(string dir, string name = null)
    {
        if (!Directory.Exists(dir)) return null;
        var opt = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 4, IgnoreInaccessible = true };
        var hint = MetadataService.Norm(name ?? Path.GetFileName(dir.TrimEnd('\\')));
        return Directory.EnumerateFiles(dir, "*.exe", opt).Take(400)
            .Where(f => !NotAGame().IsMatch(Path.GetFileName(f)))
            .Select(f =>
            {
                var n = MetadataService.Norm(Path.GetFileNameWithoutExtension(f));
                bool like = n.Length > 2 && hint.Length > 2 && (hint.Contains(n) || n.Contains(hint));
                return (f, like, size: new FileInfo(f).Length);
            })
            .OrderByDescending(x => x.like).ThenByDescending(x => x.size).Select(x => x.f).FirstOrDefault();
    }

    /// Busca juegos en una carpeta cualquiera: cada subcarpeta con un ejecutable es un candidato.
    public static List<Found> ScanFolder(string root)
    {
        var list = new List<Found>();
        foreach (var d in Directory.EnumerateDirectories(root, "*", new EnumerationOptions { IgnoreInaccessible = true }).Take(500))
            if (Recomps.Detect(d) is { } r)
                list.Add(new Found { Source = "manual", Id = r.Exe, Name = r.Name, Dir = d, Exe = r.Exe });
            else if (GuessExe(d) is { } exe)
                list.Add(new Found { Source = "manual", Id = exe, Name = Path.GetFileName(d), Dir = d, Exe = exe });
        if (list.Count == 0 && GuessExe(root) is { } e)
            list.Add(new Found { Source = "manual", Id = e, Name = Path.GetFileName(root.TrimEnd('\\')), Dir = root, Exe = e });
        return list;
    }

    // ---------- Steam ----------
    public static string SteamPath()
    {
        using var cu = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        if (cu?.S("SteamPath") is { } p && Directory.Exists(p)) return Path.GetFullPath(p);
        using var lm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32).OpenSubKey(@"SOFTWARE\Valve\Steam");
        return lm?.S("InstallPath") is { } q && Directory.Exists(q) ? q : null;
    }

    const long SteamIdBase = 76561197960265728;

    public static HashSet<string> SteamLibraries(string root)
    {
        var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { root };
        foreach (var l in Vdf.Load(Path.Combine(root, @"steamapps\libraryfolders.vdf"))?["libraryfolders"]?.Kids.Values ?? Enumerable.Empty<Vdf>())
            if (l.Str("path") is { } p) libs.Add(Path.GetFullPath(p));
        return libs;
    }

    static async Task<List<Found>> Steam(ScanOptions o) => SteamPath() is { } root ? await Steam(o, root) : [];

    internal static async Task<List<Found>> Steam(ScanOptions o, string root)
    {
        var games = new Dictionary<uint, Found>();

        // 1. Instalados, en todas las bibliotecas
        foreach (var lib in SteamLibraries(root))
        {
            var apps = Path.Combine(lib, "steamapps");
            if (!Directory.Exists(apps)) continue;
            foreach (var acf in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
            {
                var s = Vdf.Load(acf)?["AppState"];
                if (s == null || !uint.TryParse(s.Str("appid"), out var id) || id is 228980 or 250820) continue; // componentes de Steam y SteamVR
                games[id] = new Found
                {
                    Name = s.Str("name"), Dir = Path.Combine(apps, "common", s.Str("installdir") ?? ""),
                    Installed = (s.Num("StateFlags") & 4) != 0, Size = s.Num("SizeOnDisk"), LastPlayed = s.Num("LastPlayed"),
                };
            }
        }

        // 2. Tiempo de juego del usuario actual (y juegos que ha jugado aunque no estén instalados)
        long steamId = 0;
        var users = Vdf.Load(Path.Combine(root, @"config\loginusers.vdf"))?["users"]?.Kids;
        if (users?.Count > 0)
            long.TryParse(users.OrderByDescending(u => u.Value.Num("MostRecent")).ThenByDescending(u => u.Value.Num("Timestamp")).First().Key, out steamId);
        var cfg = Path.Combine(root, "userdata", (steamId - SteamIdBase).ToString(), @"config\localconfig.vdf");
        var played = steamId > 0 && File.Exists(cfg) ? Vdf.Load(cfg)?.At("UserLocalConfigStore", "Software", "Valve", "Steam", "apps") : null;
        foreach (var (key, a) in played?.Kids ?? [])
        {
            if (!uint.TryParse(key, out var id)) continue;
            if (!games.TryGetValue(id, out var g))
            {
                if (!o.Uninstalled || (a.Num("Playtime") == 0 && a.Num("LastPlayed") == 0)) continue;
                games[id] = g = new Found { Installed = false };
            }
            g.PlaySec = a.Num("Playtime") * 60;
            g.LastPlayed = Math.Max(g.LastPlayed, a.Num("LastPlayed"));
        }

        // 3. Biblioteca completa, solo si el usuario ha puesto su clave de la API de Steam
        if (o.SteamKey != null && steamId > 0 && o.Uninstalled)
        {
            try
            {
                using var doc = JsonDocument.Parse(await Net.Http.GetStringAsync(
                    $"https://api.steampowered.com/IPlayerService/GetOwnedGames/v1/?key={Uri.EscapeDataString(o.SteamKey)}&steamid={steamId}&include_appinfo=1&include_played_free_games=1"));
                if (doc.RootElement.GetProperty("response").TryGetProperty("games", out var arr))
                    foreach (var e in arr.EnumerateArray())
                    {
                        var id = e.GetProperty("appid").GetUInt32();
                        if (!games.TryGetValue(id, out var g)) games[id] = g = new Found { Installed = false, Name = e.S("name") };
                        g.PlaySec = Math.Max(g.PlaySec, e.GetProperty("playtime_forever").GetInt64() * 60);
                        if (e.TryGetProperty("rtime_last_played", out var t)) g.LastPlayed = Math.Max(g.LastPlayed, t.GetInt64());
                    }
            }
            // El mensaje de HttpClient no incluye la URL, así que la clave no llega al registro.
            catch (Exception ex) { Log.Write("API de Steam: " + ex.Message); }
        }

        // 4. Nombres y tipos desde la caché local de Steam
        var info = SteamAppInfo.Load(Path.Combine(root, @"appcache\appinfo.vdf"), [.. games.Keys]);
        // Las versiones recientes de Steam ya no guardan ese archivo: se pregunta a la tienda pública
        if (o.Online) await AddStoreInfo(info, [.. games.Keys.Where(k => !info.ContainsKey(k))]);
        var result = new List<Found>();
        foreach (var (id, g) in games)
        {
            info.TryGetValue(id, out var i);
            g.Name ??= i?.Name;
            if (string.IsNullOrWhiteSpace(g.Name)) continue;
            if (i != null)
            {
                if (i.Type is "tool" or "config" or "dlc" or "music" or "video" or "hardware" or "other" || (i.Type == "demo" && !g.Installed)) continue;
                if (i.Type is "application")
                {
                    if (!g.Installed) continue;
                    g.Categories.Add(Lang.T("Apps"));
                }
                g.Developers = i.Developers; g.Publishers = i.Publishers; g.Metacritic = i.Metacritic;
                if (i.Release > 0) g.Released = DateTimeOffset.FromUnixTimeSeconds(i.Release).ToString("yyyy-MM-dd");
            }
            if (g.LastPlayed < 100000) g.LastPlayed = 0; // Steam usa 86400 como «nunca»
            g.Source = "steam"; g.Id = id.ToString(); g.Uri = "steam://rungameid/" + id;
            var art = Path.Combine(root, @"appcache\librarycache", g.Id);
            if (Directory.Exists(art))
            {
                var files = Directory.GetFiles(art, "*", SearchOption.AllDirectories);
                string Pick(params string[] names) => names.SelectMany(n => files.Where(f => Path.GetFileName(f).Equals(n, StringComparison.OrdinalIgnoreCase))).FirstOrDefault();
                g.Cover = Pick("library_600x900.jpg", "library_capsule.jpg");
                g.Hero = Pick("library_hero.jpg");
                g.Logo = Pick("logo.png");
            }
            result.Add(g);
        }
        return result;
    }

    static async Task AddStoreInfo(Dictionary<uint, SteamApp> info, uint[] ids)
    {
        foreach (var part in ids.Chunk(50))
            try
            {
                var q = "{\"ids\":[" + string.Join(",", part.Select(i => $"{{\"appid\":{i}}}")) + "],\"context\":{\"language\":\"spanish\",\"country_code\":\"ES\"},\"data_request\":{\"include_basic_info\":true}}";
                using var doc = JsonDocument.Parse(await Net.Http.GetStringAsync("https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json=" + Uri.EscapeDataString(q)));
                foreach (var e in doc.RootElement.GetProperty("response").GetProperty("store_items").EnumerateArray())
                    if (e.S("name") is { } name && e.TryGetProperty("appid", out var id))
                        info[id.GetUInt32()] = new(name, (e.TryGetProperty("type", out var t) ? t.GetInt32() : 0) switch { 0 => "game", 1 or 12 => "demo", 4 => "dlc", 6 => "application", 11 => "music", _ => "other" }, [], [], 0, 0);
            }
            catch (Exception ex) { Log.Write("Nombres de Steam: " + ex.Message); return; }
    }

    // ---------- Epic ----------
    static List<Found> Epic(ScanOptions o)
    {
        var old = Epic(o, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data"));
        var apps = SubKeys(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")
            .Select(k => (id: k.key.S("EpicAppId"), name: k.key.S("DisplayName"), dir: k.key.S("InstallLocation"))).Where(a => a.id != null).ToList();
        var now = EpicV2(o, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "com.epicgames.eglv2"), apps);
        // Con los dos lanzadores en el equipo manda el que lo tenga instalado y, si empatan, el nuevo
        return now.Concat(old).OrderByDescending(g => g.Installed).Unique();
    }

    static string EpicUri(string ns, string item, string app) => $"com.epicgames.launcher://apps/{ns}%3A{item}%3A{app}?action=launch&silent=true";

    /// Ficha del catálogo: los dos lanzadores guardan los mismos campos.
    static void EpicDetails(Found g, JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object) return;
        g.Description = e.S("description");
        if (e.S("developer") is { Length: > 0 } dev) g.Developers = [dev];
        if (e.TryGetProperty("keyImages", out var imgs) && imgs.ValueKind == JsonValueKind.Array)
            foreach (var im in imgs.EnumerateArray())
                switch (im.S("type"))
                {
                    case "DieselGameBoxTall": g.Cover = im.S("url"); break;
                    case "DieselGameBox": g.Hero = im.S("url"); break;
                    case "DieselGameBoxLogo": g.Logo = im.S("url"); break;
                }
    }

    /// Lanzador de Epic rehecho a finales de 2026: ya no escribe Manifests ni catcache.bin en ProgramData.
    internal static List<Found> EpicV2(ScanOptions o, string root, List<(string id, string name, string dir)> registry)
    {
        var list = new Dictionary<string, Found>();
        if (!Directory.Exists(root)) return [];

        // El lanzador puede estar abierto y escribiendo; un archivo ilegible no debe ocultar los demás.
        static string Text(string file)
        {
            if (!File.Exists(file)) return null;
            using var r = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            return r.ReadToEnd();
        }
        static JsonElement Json(string file)
        {
            try { if (Text(file) is { } s) { using var d = JsonDocument.Parse(s); return d.RootElement.Clone(); } }
            catch (Exception ex) { Log.Write($"Epic, {Path.GetFileName(file)}: {ex.Message}"); }
            return default;
        }
        static JsonElement At(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;
        static IEnumerable<JsonElement> Each(JsonElement e) => e.ValueKind == JsonValueKind.Array ? e.EnumerateArray() : [];

        var catalog = At(Json(Path.Combine(root, @"cache\prod\catalog-cache.json")), "items");
        JsonElement Item(string id) => id == null ? default : At(At(catalog, id), "item");
        static bool IsGame(JsonElement e) => At(e, "mainGameItem").ValueKind != JsonValueKind.Object
            && Each(At(e, "categories")).Select(c => c.S("path")).ToList() is var p && p.Contains("games") && !p.Any(x => x is "addons" or "digitalextras");

        void Installed(string ns, string item, string app, string name, string dir, string exe)
        {
            if (string.IsNullOrEmpty(ns) || string.IsNullOrEmpty(item) || string.IsNullOrEmpty(app) || string.IsNullOrEmpty(dir)) return;
            var e = Item(item); // sin ficha no se puede saber qué es: mejor enseñarlo que esconder un juego
            if (e.ValueKind == JsonValueKind.Object && !IsGame(e)) return;
            exe = string.IsNullOrEmpty(exe) ? null : Path.Combine(dir, exe.Replace('/', '\\'));
            if (exe != null ? !File.Exists(exe) : !Directory.Exists(dir)) return;
            list[app] = new Found { Installed = true, Name = e.S("title") ?? name ?? app, Dir = dir, Exe = exe, Uri = EpicUri(ns, item, app) };
            EpicDetails(list[app], e);
        }

        // Es un diario: cada cambio añade una línea y la última de cada instalación es la buena.
        var last = new Dictionary<string, JsonElement>();
        try
        {
            foreach (var line in (Text(Path.Combine(root, "installations.jsonl")) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                try { using var d = JsonDocument.Parse(line); if (d.RootElement.S("installationId") is { } id) last[id] = d.RootElement.Clone(); }
                catch (JsonException) { } // línea a medio escribir
        }
        catch (Exception ex) { Log.Write("Instalaciones de Epic: " + ex.Message); }
        foreach (var e in last.Values)
            if (At(e, "complete").ValueKind == JsonValueKind.True)
                Installed(e.S("namespace"), e.S("itemId"), e.S("artifactId"), null, e.S("dir"), e.S("launchExecutable"));

        // Windows también apunta cada juego, por si el diario falta o cambia de formato
        foreach (var (id, name, dir) in registry)
            if (id.Split(':') is [var ns, var item, var app] && !list.ContainsKey(app) && !last.Values.Any(e => e.S("artifactId") == app))
                Installed(ns, item, app, name, dir, null);

        foreach (var e in Each(At(Json(Path.Combine(root, @"cache\disk-size-cache.json")), "entries")))
            if (At(e, "app_id").S("appName") is { } app && list.TryGetValue(app, out var g) && At(e, "bytes") is { ValueKind: JsonValueKind.Number } n) g.Size = (long)n.GetDouble();

        var accounts = Path.Combine(root, @"cache\prod\account");
        if (o.Uninstalled && Directory.Exists(accounts))
            foreach (var account in Directory.EnumerateDirectories(accounts))
                foreach (var own in Each(At(Json(Path.Combine(account, "library-cache.json")), "items")))
                {
                    var id = At(own, "appId"); var e = Item(id.S("itemId"));
                    // La biblioteca incluye complementos, programas y las versiones de móvil
                    if (id.S("appName") is not { } app || id.S("namespaceId") is not { } ns || list.ContainsKey(app) || At(own, "owned").ValueKind == JsonValueKind.False || !IsGame(e)
                        || !Each(At(e, "releaseInfo")).Any(r => Each(At(r, "platform")).Any(p => p.ValueKind == JsonValueKind.String && p.GetString() is "Windows" or "Win32"))) continue;
                    list[app] = new Found { Installed = false, Name = e.S("title") ?? own.S("title") ?? app, Uri = EpicUri(ns, id.S("itemId"), app) };
                    EpicDetails(list[app], e);
                }

        // Horas de la cuenta. Epic borra esta caché al acabar cada partida y la rehace al abrir su biblioteca;
        // mientras falta se conserva lo que ya tenía Vitrina, porque al unir gana siempre el mayor.
        if (Directory.Exists(accounts))
            foreach (var account in Directory.EnumerateDirectories(accounts))
                foreach (var e in Each(At(Json(Path.Combine(account, "playtime-cache.json")), "items")))
                    if (e.S("artifactId") is { } app && list.TryGetValue(app, out var g) && At(e, "totalTime") is { ValueKind: JsonValueKind.Number } n) g.PlaySec += (long)n.GetDouble();
        if (Json(Path.Combine(root, "last-played.json")) is { ValueKind: JsonValueKind.Object } played)
            foreach (var account in played.EnumerateObject().Where(a => a.Value.ValueKind == JsonValueKind.Object))
                foreach (var p in account.Value.EnumerateObject())
                    if (p.Name.Split(':') is [_, _, var app] && list.TryGetValue(app, out var g) && p.Value.ValueKind == JsonValueKind.String
                        && DateTimeOffset.TryParse(p.Value.GetString(), System.Globalization.CultureInfo.InvariantCulture, out var at)) g.LastPlayed = Math.Max(g.LastPlayed, at.ToUnixTimeSeconds());
        foreach (var (k, g) in list) { g.Source = "epic"; g.Id = k; }
        return [.. list.Values];
    }

    internal static List<Found> Epic(ScanOptions o, string data)
    {
        var list = new Dictionary<string, Found>();

        var manifests = Path.Combine(data, "Manifests");
        if (Directory.Exists(manifests))
            foreach (var f in Directory.EnumerateFiles(manifests, "*.item"))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(f));
                var e = doc.RootElement;
                var app = e.S("AppName");
                if (app == null || e.S("MainGameAppName") is { Length: > 0 } main && main != app) continue;
                if (e.TryGetProperty("AppCategories", out var cats) && !cats.EnumerateArray().Any(c => c.GetString() == "games")) continue;
                var dir = e.S("InstallLocation");
                list[app] = new Found
                {
                    Name = e.S("DisplayName") ?? app, Dir = dir,
                    Exe = dir != null && e.S("LaunchExecutable") is { Length: > 0 } x ? Path.Combine(dir, x) : null,
                    Size = e.TryGetProperty("InstallSize", out var sz) && sz.TryGetInt64(out var n) ? n : 0,
                    Uri = EpicUri(e.S("CatalogNamespace"), e.S("CatalogItemId"), app),
                    Installed = !(e.TryGetProperty("bIsIncompleteInstall", out var inc) && inc.ValueKind == JsonValueKind.True),
                };
            }

        // Catálogo de la cuenta que guarda el propio lanzador de Epic
        var cache = Path.Combine(data, @"Catalog\catcache.bin");
        if (File.Exists(cache))
            try
            {
                using var doc = JsonDocument.Parse(Convert.FromBase64String(File.ReadAllText(cache)));
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    if (!e.TryGetProperty("releaseInfo", out var rel) || rel.GetArrayLength() == 0) continue;
                    var app = rel[0].S("appId");
                    if (app == null) continue;
                    var paths = e.TryGetProperty("categories", out var c) ? c.EnumerateArray().Select(x => x.S("path")).ToList() : [];
                    if (!list.TryGetValue(app, out var g))
                    {
                        if (!o.Uninstalled || !paths.Contains("games") || paths.Any(p => p is "addons" or "digitalextras") || e.TryGetProperty("mainGameItem", out _)) continue;
                        list[app] = g = new Found { Installed = false, Name = e.S("title") ?? app, Uri = EpicUri(e.S("namespace"), e.S("id"), app) };
                    }
                    EpicDetails(g, e);
                }
            }
            catch (Exception ex) { Log.Write("Catálogo de Epic: " + ex.Message); }
        foreach (var (k, g) in list) { g.Source = "epic"; g.Id = k; }
        return [.. list.Values];
    }

    // ---------- GOG ----------
    internal static List<Found> Gog(string test) => Machine(@"SOFTWARE\GOG.com\Games", test)
        .Where(k => string.IsNullOrEmpty(k.key.S("dependsOn")))
        .Select(k => new Found
        {
            Source = "gog", Id = k.key.S("gameID") ?? k.name, Name = k.key.S("gameName") ?? k.name,
            Dir = k.key.S("path"), Exe = k.key.S("exe"), Args = k.key.S("launchParam"), WorkDir = k.key.S("workingDir"),
        }).Where(f => Directory.Exists(f.Dir)).Select(f => { if (!File.Exists(f.Exe)) { f.Exe = GuessExe(f.Dir, f.Name); f.Args = f.WorkDir = null; } return f; })
        .Where(f => f.Exe != null).Unique();

    // ---------- Ubisoft ----------
    internal static List<Found> Ubisoft(string test)
    {
        var names = Uninstall(test).Where(u => u.name.StartsWith("Uplay Install ")).Select(u => (id: u.name[14..], n: u.key.S("DisplayName")))
            .GroupBy(x => x.id).ToDictionary(g => g.Key, g => g.First().n);
        return Machine(@"SOFTWARE\Ubisoft\Launcher\Installs", test).Select(k =>
        {
            var dir = k.key.S("InstallDir")?.Replace('/', '\\').TrimEnd('\\');
            return new Found
            {
                Source = "ubisoft", Id = k.name, Dir = dir, Name = names.GetValueOrDefault(k.name) ?? Path.GetFileName(dir),
                Uri = $"uplay://launch/{k.name}/0",
            };
        }).Where(f => f.Dir != null && Directory.Exists(f.Dir)).Unique();
    }

    // ---------- EA ----------
    internal static List<Found> Ea(string test)
    {
        var list = new List<Found>();
        var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string name, string title, string dir)
        {
            dir = dir?.Replace('/', '\\').TrimEnd('\\');
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir) || !dirs.Add(dir)) return;
            var f = new Found { Source = "ea", Id = name, Name = title ?? name, Dir = dir };
            var xml = Path.Combine(dir, EaManifest);
            try
            {
                if (File.Exists(xml) && XDocument.Load(xml).Descendants("contentID").FirstOrDefault()?.Value.Trim() is { Length: > 0 } cid)
                    f.Uri = "origin2://game/launch?offerIds=" + Uri.EscapeDataString(cid);
            }
            catch (Exception ex) { Log.Write("EA: " + ex.Message); }
            f.Exe = GuessExe(dir, f.Name);
            if (f.Uri != null || f.Exe != null) list.Add(f);
        }
        // Cada estudio de EA apunta sus juegos en su propia clave
        foreach (var studio in new[] { "EA Games", "Electronic Arts", "Respawn", "Maxis", "BioWare", "Criterion Games", "EA Sports" })
            foreach (var (name, key) in Machine(@"SOFTWARE\" + studio, test)) Add(name, key.S("DisplayName"), key.S("Install Dir"));
        // Y los de cualquier otro se reconocen porque llevan dentro la ficha del instalador de EA
        foreach (var (name, key) in Uninstall(test))
            if (key.S("InstallLocation") is { Length: > 0 } dir && dir.IndexOfAny(Path.GetInvalidPathChars()) < 0 && File.Exists(Path.Combine(dir, EaManifest))) Add(name, key.S("DisplayName"), dir);
        return list.Unique();
    }
    const string EaManifest = @"__Installer\installerdata.xml";

    // ---------- Battle.net ----------
    static readonly Dictionary<string, string> Blizz = new()
    {
        ["wow"] = "WoW", ["wow_classic"] = "WoWC", ["prometheus"] = "Pro", ["fenris"] = "Fen", ["osi"] = "OSI", ["diablo3"] = "D3",
        ["hs_beta"] = "WTCG", ["heroes"] = "Hero", ["s1"] = "S1", ["s2"] = "S2", ["w3"] = "W3", ["anbs"] = "ANBS", ["odin"] = "ODIN",
        ["auks"] = "AUKS", ["zeus"] = "ZEUS", ["viper"] = "VIPR", ["lazr"] = "LAZR", ["fore"] = "FORE", ["rtro"] = "RTRO", ["w1r"] = "W1R", ["w2r"] = "W2R",
    };

    internal static List<Found> BattleNet(string test)
    {
        string client = null;
        var list = new List<Found>();
        foreach (var (name, key) in Uninstall(test))
        {
            var dir = key.S("InstallLocation");
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
            if (name == "Battle.net") { client = Path.Combine(dir, "Battle.net.exe"); continue; }
            var m = Regex.Match(key.S("UninstallString") ?? "", @"--uid=""?([a-z0-9_]+)", RegexOptions.IgnoreCase);
            if (!m.Success || m.Groups[1].Value == "battle.net") continue;
            list.Add(new Found { Source = "battlenet", Id = m.Groups[1].Value, Name = key.S("DisplayName") ?? name, Dir = dir });
        }
        foreach (var f in list)
        {
            // Algunos llevan el idioma detrás: diablo3_eses
            if (client != null && File.Exists(client) && (Blizz.TryGetValue(f.Id, out var code) || Blizz.TryGetValue(Regex.Replace(f.Id, "_[a-z]{4}$", ""), out code))) { f.Exe = client; f.Args = $"--exec=\"launch {code}\""; }
            else f.Exe = GuessExe(f.Dir, f.Name);
        }
        return list.Where(f => f.Exe != null).Unique();
    }

    // ---------- Riot ----------
    static List<Found> Riot() => Riot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Riot Games"));

    internal static List<Found> Riot(string pd)
    {
        var installs = Path.Combine(pd, "RiotClientInstalls.json");
        var meta = Path.Combine(pd, "Metadata");
        if (!File.Exists(installs) || !Directory.Exists(meta)) return [];
        using var doc = JsonDocument.Parse(File.ReadAllText(installs));
        var client = doc.RootElement.S("rc_default") ?? doc.RootElement.S("rc_live");
        if (client == null) return [];
        var names = new Dictionary<string, string> { ["valorant"] = "VALORANT", ["league_of_legends"] = "League of Legends", ["bacon"] = "Legends of Runeterra", ["lion"] = "2XKO" };
        var list = new List<Found>();
        foreach (var d in Directory.EnumerateDirectories(meta))
        {
            var parts = Path.GetFileName(d).Split('.', 2);
            if (parts.Length != 2 || parts[0].StartsWith("Riot Client")) continue;
            var yaml = Directory.EnumerateFiles(d, "*.product_settings.yaml").FirstOrDefault();
            if (yaml == null) continue;
            var m = Regex.Match(File.ReadAllText(yaml), @"product_install_full_path:\s*""?([^""\r\n]+)");
            if (!m.Success || !Directory.Exists(m.Groups[1].Value.Trim())) continue;
            list.Add(new Found
            {
                Source = "riot", Id = Path.GetFileName(d), Name = names.GetValueOrDefault(parts[0], parts[0]) + (parts[1] == "live" ? "" : $" ({parts[1]})"),
                Dir = Path.GetFullPath(m.Groups[1].Value.Trim()), Exe = client, Args = $"--launch-product={parts[0]} --launch-patchline={parts[1]}",
            });
        }
        return list;
    }

    // ---------- Xbox / Game Pass ----------
    static List<Found> Xbox()
    {
        var list = new List<Found>();
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
        {
            var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.Combine(drive.Name, "XboxGames") };
            // .GamingRoot: «RGBX», número de carpetas y rutas UTF-16 terminadas en cero
            var gr = Path.Combine(drive.Name, ".GamingRoot");
            try
            {
                if (File.Exists(gr) && File.ReadAllBytes(gr) is { Length: > 8 } b)
                    foreach (var p in Encoding.Unicode.GetString(b, 8, b.Length - 8).Split('\0', StringSplitOptions.RemoveEmptyEntries))
                        roots.Add(Path.Combine(drive.Name, p));
            }
            catch (Exception ex) { Log.Write("Xbox: " + ex.Message); }
            foreach (var root in roots.Where(Directory.Exists)) list.AddRange(Xbox(root));
        }
        return list.Unique();
    }

    internal static List<Found> Xbox(string root)
    {
        var list = new List<Found>();
        foreach (var d in Directory.EnumerateDirectories(root))
        {
            var content = Path.Combine(d, "Content");
            var cfg = Path.Combine(content, "MicrosoftGame.config");
            if (!File.Exists(cfg)) continue;
            try
            {
                var x = XDocument.Load(cfg);
                var id = x.Descendants("Identity").First();
                var exe = x.Descendants("Executable").FirstOrDefault();
                var vis = x.Descendants("ShellVisuals").FirstOrDefault();
                var title = vis?.Attribute("DefaultDisplayName")?.Value;
                if (title == null || title.StartsWith("ms-resource")) title = Path.GetFileName(d);
                var pfn = id.Attribute("Name").Value + "_" + PublisherHash(id.Attribute("Publisher").Value);
                list.Add(new Found
                {
                    Source = "xbox", Id = pfn, Name = title, Dir = content,
                    Uri = $@"shell:AppsFolder\{pfn}!{exe?.Attribute("Id")?.Value ?? "Game"}",
                    Publishers = vis?.Attribute("PublisherDisplayName")?.Value is { } p && !p.StartsWith("ms-resource") ? [p] : [],
                });
            }
            catch (Exception ex) { Log.Write($"Xbox {d}: {ex.Message}"); }
        }
        return list.Unique();
    }

    /// Identificador de editor de los paquetes MSIX: primeros 64 bits de SHA-256 en base32 de Crockford.
    public static string PublisherHash(string publisher)
    {
        var h = SHA256.HashData(Encoding.Unicode.GetBytes(publisher));
        var bits = string.Concat(h.Take(8).Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))) + "0";
        return string.Concat(Enumerable.Range(0, 13).Select(i => "0123456789abcdefghjkmnpqrstvwxyz"[Convert.ToInt32(bits.Substring(i * 5, 5), 2)]));
    }

    // ---------- itch.io ----------
    static List<Found> Itch() => Itch(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"itch\apps"));

    internal static List<Found> Itch(string root)
    {
        if (!Directory.Exists(root)) return [];
        var list = new List<Found>();
        foreach (var d in Directory.EnumerateDirectories(root))
        {
            var receipt = Path.Combine(d, @".itch\receipt.json.gz");
            if (!File.Exists(receipt)) continue;
            using var gz = new GZipStream(File.OpenRead(receipt), CompressionMode.Decompress);
            using var doc = JsonDocument.Parse(gz);
            if (!doc.RootElement.TryGetProperty("game", out var g)) continue;
            var name = g.S("title") ?? Path.GetFileName(d);
            if (GuessExe(d, name) is not { } exe) continue;
            list.Add(new Found { Source = "itch", Id = g.GetProperty("id").ToString(), Name = name, Description = g.S("shortText"), Cover = g.S("coverUrl"), Dir = d, Exe = exe });
        }
        return list;
    }

    // ---------- ROMs ----------
    public static List<Found> Roms(Emulator emu)
    {
        if (!Directory.Exists(emu.RomDir)) throw new UserError(Lang.T("The games folder for {0} doesn’t exist.", emu.Name));
        var ext = emu.Extensions.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries).Select(e => "." + e.Trim('.', '*').ToLowerInvariant()).ToHashSet();
        if (ext.Count == 0) throw new UserError(Lang.T("Enter the extensions for {0}, for example: iso, chd.", emu.Name));
        return [.. Directory.EnumerateFiles(emu.RomDir, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
            .Where(f => ext.Contains(Path.GetExtension(f).ToLowerInvariant())).Take(5000)
            .Select(f => new Found
            {
                Source = "emulator", Id = f, Size = new FileInfo(f).Length,
                Name = Regex.Replace(Path.GetFileNameWithoutExtension(f), @"\s*[\(\[][^\)\]]*[\)\]]", "").Replace('_', ' ').Trim() is { Length: > 0 } n ? n : Path.GetFileNameWithoutExtension(f),
            })];
    }
}
