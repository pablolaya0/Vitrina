// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Recomps: juegos de consola convertidos en programas de PC por aficionados.
/// Se reconocen por el recomplauncher.json que traen muchos (formato abierto a cualquier lanzador) o por su ejecutable.
/// De ese archivo, escrito por terceros, solo se usan el nombre, el repositorio y un programa que esté dentro de la carpeta.
public static partial class Recomps
{
    /// Marker: archivo que tiene que acompañar al ejecutable cuando su nombre no basta. VersionFile y VersionPattern: dónde apunta su versión.
    record Known(string Exe, string Name, string Game, string Repo, string[] Marker = null, string VersionFile = null, string VersionPattern = null)
    {
        /// Cómo se actualiza. zip: se publica entero en un ZIP. tool: trae un programa aparte que lo actualiza (Tool). self: se actualiza desde el propio juego.
        /// setup: hay que repetir su instalador con la copia del juego del usuario, porque el programa se genera en su PC.
        public string How = "zip", Tool;
        /// Carpetas de partidas fuera de la del juego.
        public string[] Outside = [];
    }


    static readonly Known[] List =
    [
        new("dkb.exe", "DKB Recomp", "Donkey Kong Bananza", "Lucas-blip-png/dkb-pc-recomp", ["dkb_xlate.exe", "dkb-install.json"], "dkb-install.json", @"""release""\s*:\s*""(\d[\w.\-]*)") { How = "setup" },
        new("totk.exe", "TotK Recomp", "The Legend of Zelda: Tears of the Kingdom", "valentderah/totk-pc-recomp", ["totk_xlate.exe", "totk-install.json"], "totk-install.json", @"""release""\s*:\s*""(\d[\w.\-]*)") { How = "setup" },
        new("mkw.exe", "Mario Kart World Recompiled", "Mario Kart World", "adriadam10/mkw-recomp", ["mkwgame.dll", "mkw.ini"], "recomplauncher.json", @"""--port""\s*,\s*""(\d[\w.\-]*)") { How = "self" },
        new("savagewind.exe", "Savage Wind", "The Legend of Zelda: Breath of the Wild", "Revivedx/SavageWindRecomp", null, "sw-manifest.txt", @"(?m)^version (\d[\w.\-]*)") { How = "tool", Tool = "Savage Wind Configuration.exe" },
        new("dusklight.exe", "Dusklight", "The Legend of Zelda: Twilight Princess", "TwilitRealm/dusklight") { Outside = [@"{roaming}\TwilitRealm\Dusklight"] },
        new("ghostship.exe", "Ghostship", "Super Mario 64", "HarbourMasters/Ghostship", ["ghostship.o2r"]),
        new("soh.exe", "Ship of Harkinian", "The Legend of Zelda: Ocarina of Time", "HarbourMasters/Shipwright"),
        new("2ship.exe", "2 Ship 2 Harkinian", "The Legend of Zelda: Majora's Mask", "2ship2harkinian/2ship2harkinian"),
        new("starship.exe", "Starship", "Star Fox 64", "HarbourMasters/Starship", ["starship.o2r", "starship.otr"]),
        new("spaghettify.exe", "SpaghettiKart", "Mario Kart 64", "HarbourMasters/SpaghettiKart"),
        new("zelda64recompiled.exe", "Zelda 64: Recompiled", "The Legend of Zelda: Majora's Mask", "Zelda64Recomp/Zelda64Recomp") { Outside = [@"{local}\Zelda64Recompiled"] },
        new("unleashedrecomp.exe", "Unleashed Recompiled", "Sonic Unleashed", "hedge-dev/UnleashedRecomp") { Outside = [@"{local}\UnleashedRecomp\save"] },
    ];

    [GeneratedRegex(@"\A[A-Za-z0-9][\w\-]{0,60}/[\w.\-]{1,100}\z", RegexOptions.ECMAScript)] private static partial Regex RepoName();
    public static bool ValidRepo(string repo) => repo != null && RepoName().IsMatch(repo) && !repo.EndsWith("/.") && !repo.EndsWith("/..");

    // ---------- detección ----------

    /// Los recomps no se apuntan en ningún registro: se mira en las carpetas donde el usuario ya tiene juegos y en las habituales.
    public static List<string> Folders(IEnumerable<Game> games)
    {
        var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var skip = new[] { user, Path.GetDirectoryName(user), Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.GetFolderPath(Environment.SpecialFolder.System) }.Where(d => !string.IsNullOrEmpty(d)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var list = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.Combine(user, "Games"), Path.Combine(user, @"Games\Recomp Library") };
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
            foreach (var n in new[] { "Games", "Juegos", "Recomps" }) list.Add(Path.Combine(d.Name, n));
        foreach (var g in games.Where(g => g.Source is "manual" or "recomp" && !g.NeedsReview))
        {
            var dir = Path.TrimEndingDirectorySeparator(g.InstallDir ?? (Path.IsPathFullyQualified(g.Exe ?? "") ? Path.GetDirectoryName(g.Exe) : null) ?? "");
            if (!Path.IsPathFullyQualified(dir) || dir.StartsWith(@"\\")) continue;
            for (int i = 0; i < 2 && (dir = Path.GetDirectoryName(dir)) != null && Path.GetDirectoryName(dir) != null; i++)
                if (!skip.Contains(dir)) list.Add(dir);
        }
        return [.. list];
    }

    /// Own: carpetas de los recomps que ya están en la biblioteca, que pueden estar en cualquier sitio.
    public static List<Found> Scan(IEnumerable<string> folders, IEnumerable<string> own = null)
    {
        var list = new List<Found>();
        var dirs = folders.Where(Directory.Exists).SelectMany(root => Directory.EnumerateDirectories(root, "*", new EnumerationOptions { IgnoreInaccessible = true }).Take(1000));
        foreach (var d in dirs.Concat((own ?? []).Where(Directory.Exists)).Distinct(StringComparer.OrdinalIgnoreCase))
            try { if (Detect(d) is { } f) list.Add(f); }
            catch (Exception ex) { Log.Write($"Recomp {d}: {ex.Message}"); }
        // Con varias copias del mismo, la más reciente
        return [.. list.OrderByDescending(f => f.Built).GroupBy(f => f.Id).Select(g => g.First())];
    }

    /// Los recomps de las carpetas que ya están en la biblioteca.
    public static List<string> Own(IEnumerable<Game> games) => [.. games.Where(g => g.Source == "recomp" && !g.NeedsReview && Path.IsPathFullyQualified(g.InstallDir ?? "") && !g.InstallDir.StartsWith(@"\\")).Select(g => Path.TrimEndingDirectorySeparator(g.InstallDir))];

    // ---------- añadir ----------

    /// Zip: se publica entero, así que Vitrina puede instalarlo. Ninguno trae el juego original: lo pone cada uno.
    public record Entry(string Repo, string Name, string Game, string Exe, bool Zip)
    {
        /// Nombre de la carpeta donde se instala.
        public string Folder => string.Concat(Name.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
    }

    public static List<Entry> Catalog => [.. List.Select(k => new Entry(k.Repo, k.Name, k.Game, k.Exe, k.How == "zip")).OrderBy(k => k.Game, StringComparer.OrdinalIgnoreCase)];

    /// Donde el usuario ya tiene más recomps o, si no tiene ninguno, su carpeta Games.
    public static string Home(IEnumerable<Game> games) =>
        Own(games).Select(Path.GetDirectoryName).Where(Directory.Exists).GroupBy(d => d, StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Games");

    public static Found Detect(string dir)
    {
        var exes = Directory.EnumerateFiles(dir, "*.exe").Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var known = List.FirstOrDefault(k => exes.Contains(k.Exe) && (k.Marker == null || k.Marker.Any(m => File.Exists(Path.Combine(dir, m)))));
        string name = null, repo = null, exe = null;
        var file = Path.Combine(dir, "recomplauncher.json");
        bool described = File.Exists(file) && new FileInfo(file).Length < 2_000_000;
        if (described)
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file), new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                var e = doc.RootElement;
                name = Str(e, "name")?.Trim(); repo = Str(e, "repo");
                if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty("start", out var start) && start.ValueKind == JsonValueKind.Object && start.TryGetProperty("program", out var p))
                    exe = (p.ValueKind == JsonValueKind.Array ? p.EnumerateArray() : Enumerable.Repeat(p, 1)).Where(x => x.ValueKind == JsonValueKind.String)
                        .Select(x => Inside(dir, x.GetString())).FirstOrDefault(x => x != null);
            }
            catch (JsonException ex) { Log.Write($"{file}: {ex.Message}"); described = known != null; }
        if (!described && known == null) return null;
        exe ??= known != null ? Path.Combine(dir, exes.First(x => x.Equals(known.Exe, StringComparison.OrdinalIgnoreCase))) : Importers.GuessExe(dir);
        if (exe == null) return null;

        if (!ValidRepo(repo)) repo = known?.Repo;
        if (string.IsNullOrEmpty(name) || name.Length > 120) name = known?.Name ?? Path.GetFileName(dir);
        // En la biblioteca se ve el juego original; el nombre del recomp queda para su ficha
        var game = known?.Game ?? OriginalName(name);
        string Art(string n) => Path.Combine(dir, "steam-art", n) is var f && File.Exists(f) ? f : null;
        var official = repo != null && repo.Equals(known?.Repo, StringComparison.OrdinalIgnoreCase) ? known : null;
        var ours = Updater.Installed(dir, exe);
        return new Found
        {
            Source = "recomp", Id = (repo ?? "carpeta:" + Path.GetFileName(dir)).ToLowerInvariant(), Name = game, Recomp = name, Dir = dir, Exe = exe, Repo = repo,
            Version = ours?.version ?? VersionOf(dir, exe, official), Previous = ours?.previous,
            How = official == null ? null : official.Tool != null && !File.Exists(Path.Combine(dir, official.Tool)) ? "setup" : official.How,
            Built = new DateTimeOffset(File.GetLastWriteTimeUtc(exe)).ToUnixTimeSeconds(),
            Cover = known == null ? Art("portrait.png") : null, Hero = Art("hero.png"), Logo = Art("logo.png"),
        };
    }

    static Known Of(Game g) => List.FirstOrDefault(k => k.Repo.Equals(g.Repo, StringComparison.OrdinalIgnoreCase));
    public static string GameOf(Game g) => Of(g)?.Game;
    internal static IEnumerable<string> Games => List.Select(k => k.Game);
    public static string Tool(Game g) => Of(g)?.Tool is { } t ? Path.Combine(g.InstallDir, t) : null;
    public static string[] Outside(Game g) => [.. (Of(g)?.Outside ?? []).Select(p => p
        .Replace("{roaming}", Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)).Replace("{local}", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)))];

    [GeneratedRegex(@"[\s:\-–(]*\b(?:static\s+)?(?:recompiled|recompilation|recomp|(?:native\s+)?pc\s+port)\b[\s)]*\z", RegexOptions.IgnoreCase)] private static partial Regex Suffix();
    public static string OriginalName(string recomp) => Suffix().Replace(recomp, "") is { Length: > 1 } n ? n.Trim() : recomp;

    // ---------- ficha del juego original ----------

    /// Los juegos de consola no están en Steam. Wikipedia tiene su carátula y una descripción, y no pide cuenta.
    public static async Task<Meta> Original(string game)
    {
        const string query = "action=query&redirects=1&format=json&formatversion=2&exintro=1&explaintext=1&titles=";
        using var en = JsonDocument.Parse(await Net.Http.GetStringAsync("https://en.wikipedia.org/w/api.php?prop=pageimages|langlinks|description|extracts&piprop=original&pilicense=any&lllang=es&" + query + Uri.EscapeDataString(game)));
        var m = ReadArticle(en.RootElement, out var spanish);
        if (m == null) return null;
        if (Lang.Current == "es" && spanish != null)
        {
            using var es = JsonDocument.Parse(await Net.Http.GetStringAsync("https://es.wikipedia.org/w/api.php?prop=extracts&" + query + Uri.EscapeDataString(spanish)));
            if (Article(es.RootElement) is { } a && Str(a, "extract") is { Length: > 40 } text) m.Description = Tidy(text);
        }
        if (m.Description != null) m.Description += "\n\n" + Lang.T("Source: Wikipedia (CC BY-SA 4.0).");
        return m;
    }

    /// Quita el título en japonés y su pronunciación, que van entre paréntesis en la primera frase.
    public static string Tidy(string text)
    {
        var m = Regex.Match(text, @"\A([^(\n]{1,120}?)\s*\((?>[^()]+|\((?<n>)|\)(?<-n>))*(?(n)(?!))\)");
        if (m.Success && Regex.IsMatch(m.Value, @"[\u3040-\u30ff\u4e00-\u9fff]")) text = m.Groups[1].Value + text[m.Length..];
        return text.Replace("\u200b", "").Trim();
    }

    static JsonElement? Article(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("query", out var q) && q.TryGetProperty("pages", out var p) && p.ValueKind == JsonValueKind.Array && p.GetArrayLength() == 1 && !p[0].TryGetProperty("missing", out _) ? p[0] : null;

    /// Solo vale si el artículo es de un videojuego: un nombre puede coincidir con cualquier otra cosa.
    public static Meta ReadArticle(JsonElement root, out string spanish)
    {
        spanish = null;
        return Article(root) is { } a ? ReadPage(a, out spanish) : null;
    }

    public static Meta ReadPage(JsonElement a, out string spanish)
    {
        spanish = null;
        if (Str(a, "description") is not { } about || !about.Contains("video game", StringComparison.OrdinalIgnoreCase)) return null;
        if (a.TryGetProperty("langlinks", out var l) && l.ValueKind == JsonValueKind.Array && l.GetArrayLength() > 0) spanish = Str(l[0], "title");
        return new Meta
        {
            Description = Str(a, "extract") is { Length: > 40 } t ? Tidy(t) : null,
            Released = Regex.Match(about, @"\b(19|20)\d\d\b") is { Success: true } y ? y.Value : null,
            Cover = a.TryGetProperty("original", out var o) && Str(o, "source") is { } u && u.StartsWith("https://upload.wikimedia.org/", StringComparison.Ordinal) ? u : null,
        };
    }

    static string Str(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// Solo un .exe que exista de verdad dentro de la carpeta del juego.
    static string Inside(string dir, string program)
    {
        if (string.IsNullOrWhiteSpace(program) || program.IndexOfAny(['{', ':', '\0']) >= 0 || !program.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        var full = Path.GetFullPath(Path.Combine(dir, program));
        return full.StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)) + "\\", StringComparison.OrdinalIgnoreCase) && File.Exists(full) ? full : null;
    }

    static string VersionOf(string dir, string exe, Known known)
    {
        if (known?.VersionFile != null && Path.Combine(dir, known.VersionFile) is var f && File.Exists(f) && new FileInfo(f).Length < 2_000_000
            && Regex.Match(File.ReadAllText(f), known.VersionPattern) is { Success: true } m) return m.Groups[1].Value;
        var v = FileVersionInfo.GetVersionInfo(exe);
        if (Parse(v.ProductVersion) is { } p && p.core.Any(n => n > 0)) return string.Join('.', p.core.Concat([0, 0]).Take(Math.Max(3, p.core.Length))) + (p.pre.Length > 0 ? "-" + p.pre : "");
        return Regex.Match(Path.GetFileName(dir), @"(?<![\w.])v?(\d+\.\d+(?:\.\d+)*)(?![\w.])") is { Success: true } d ? d.Groups[1].Value : null;
    }

    // ---------- versiones nuevas ----------

    static (int[] core, string pre)? Parse(string version)
    {
        var m = Regex.Match(version ?? "", @"\A\D{0,20}?(\d{1,8}(?:\.\d{1,8}){0,3})(?:-([0-9A-Za-z.\-]+))?");
        if (!m.Success) return null;
        var core = m.Groups[1].Value.Split('.').Select(int.Parse).ToList();
        while (core.Count > 1 && core[^1] == 0) core.RemoveAt(core.Count - 1); // 2.0.3.0 y 2.0.3 son la misma
        return ([.. core], m.Groups[2].Value);
    }

    /// Mayor que cero si a es posterior a b; null si alguna no se entiende.
    public static int? Compare(string a, string b)
    {
        if (Parse(a) is not { } x || Parse(b) is not { } y) return null;
        for (int i = 0; i < Math.Max(x.core.Length, y.core.Length); i++)
            if (x.core.ElementAtOrDefault(i).CompareTo(y.core.ElementAtOrDefault(i)) is not 0 and var c) return c;
        if (x.pre == y.pre) return 0;
        if (x.pre == "" || y.pre == "") return x.pre == "" ? 1 : -1; // la definitiva va después de sus betas
        var (p, q) = (x.pre.Split('.', '-'), y.pre.Split('.', '-'));
        for (int i = 0; i < Math.Min(p.Length, q.Length); i++)
        {
            var c = int.TryParse(p[i], out var n) && int.TryParse(q[i], out var k) ? n.CompareTo(k) : string.CompareOrdinal(p[i], q[i]);
            if (c != 0) return c;
        }
        return p.Length.CompareTo(q.Length);
    }

    /// La versión que debería tener el jugador: la última definitiva o, si solo publica betas, la última beta.
    public static (string tag, long at)? Latest(JsonElement releases)
    {
        if (releases.ValueKind != JsonValueKind.Array) return null;
        var all = releases.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.Object && !Is(r, "draft") && Parse(Str(r, "tag_name")) != null && DateTimeOffset.TryParse(Str(r, "published_at"), out _))
            .Select(r => (tag: Str(r, "tag_name"), at: DateTimeOffset.Parse(Str(r, "published_at")).ToUnixTimeSeconds(), pre: Is(r, "prerelease"))).ToList();
        if (all.Count == 0) return null;
        if (all.Any(r => !r.pre)) all.RemoveAll(r => r.pre);
        var best = all.Aggregate((a, b) => Compare(b.tag, a.tag) > 0 ? b : a);
        return (best.tag, best.at);
        static bool Is(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
    }

    /// Sin versión conocida se compara la fecha, con dos días de margen: se publica poco después de compilar.
    public static bool IsNewer((string tag, long at) latest, string version, long built) =>
        Compare(latest.tag, version) is { } c ? c > 0 : built > 0 && latest.at > built + 2 * 86400;

    public static async Task<JsonDocument> Releases(string repo) => JsonDocument.Parse(await Net.Http.GetStringAsync($"https://api.github.com/repos/{repo}/releases?per_page=15"));

    public static async Task<(string tag, long at)?> Ask(string repo)
    {
        using var doc = await Releases(repo);
        return Latest(doc.RootElement);
    }

    public static bool ShouldAsk(Game g, long now) => g.Source == "recomp" && g.Installed && !g.NeedsReview && ValidRepo(g.Repo) && now - g.UpdateChecked > 3600;
}
