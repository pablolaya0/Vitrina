// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Juegos emulados. Las imágenes salen de las miniaturas de Libretro, que están ordenadas por consola;
/// la descripción, de Wikipedia, y el estudio, la editora, el género y la fecha, de Wikidata. Nada de eso pide cuenta.
public static partial class Roms
{
    // ---------- consola ----------
    record Machine(string Dir, string Words, string Extensions = "");

    // Extensions: solo las que no comparte con otra consola
    static readonly Machine[] Machines =
    [
        new("Nintendo - GameCube", @"game ?cube|\bngc\b|\bgc\b|dolphin", "gcm"),
        new("Nintendo - Wii", @"\bwii\b(?! ?u\b)|dolphin", "wbfs"),
        new("Nintendo - Wii U", @"\bwii ?u\b|cemu", "wua wux wud rpx"),
        new("Nintendo - Nintendo 64", @"nintendo ?64|\bn64\b|mupen|parallel", "n64 z64 v64"),
        new("Nintendo - Super Nintendo Entertainment System", @"super ?(nintendo|nes|famicom)|\bsnes\b|\bsfc\b|snes9x|bsnes", "sfc smc"),
        new("Nintendo - Nintendo Entertainment System", @"(?<!super )nintendo entertainment|(?<!super ?)\bnes\b|(?<!super ?)famicom|nestopia|fceumm|mesen", "nes unf"),
        new("Nintendo - Game Boy Advance", @"game ?boy ?advance|\bgba\b|mgba|\bvba", "gba"),
        new("Nintendo - Game Boy Color", @"game ?boy ?colou?r|\bgbc\b|gambatte", "gbc"),
        new("Nintendo - Game Boy", @"game ?boy(?! ?(advance|colou?r))|\bgb\b|gambatte", "gb gbc"),
        new("Nintendo - Nintendo DS", @"nintendo ?ds\b|\bnds\b|\bds\b|melonds|desmume", "nds"),
        new("Nintendo - Nintendo 3DS", @"\b3ds\b|citra|azahar|lime3ds", "3ds cci cia"),
        new("Nintendo - Virtual Boy", "virtual ?boy", "vb"),
        new("Sony - PlayStation", @"play ?station(?! ?([2-5]|portable|vita))( 1| one)?|\bps ?(1|x|one)\b|duckstation|beetle_psx|pcsx_rearmed|swanstation"),
        new("Sony - PlayStation 2", @"play ?station ?2|\bps ?2\b|pcsx2"),
        new("Sony - PlayStation 3", @"play ?station ?3|\bps ?3\b|rpcs3"),
        new("Sony - PlayStation Portable", @"play ?station ?portable|\bpsp\b|ppsspp"),
        new("Sony - PlayStation Vita", @"play ?station ?vita|\b(ps ?)?vita\b", "vpk"),
        new("Sega - Mega Drive - Genesis", @"mega ?drive|genesis|picodrive", "md gen smd"),
        new("Sega - Mega-CD - Sega CD", @"mega.?cd|sega ?cd"),
        new("Sega - 32X", @"\b32x\b", "32x"),
        new("Sega - Master System - Mark III", @"master ?system|\bsms\b", "sms"),
        new("Sega - Game Gear", "game ?gear", "gg"),
        new("Sega - Saturn", @"saturn|yabause|kronos"),
        new("Sega - Dreamcast", "dreamcast|flycast|redream", "cdi gdi"),
        new("Microsoft - Xbox", @"\bxbox\b(?! ?(360|one|series))|xemu"),
        new("Microsoft - Xbox 360", @"xbox ?360|xenia"),
        new("NEC - PC Engine - TurboGrafx 16", @"pc ?engine|turbo ?grafx|\bpce\b", "pce"),
        new("SNK - Neo Geo Pocket Color", @"neo ?geo ?pocket|\bngpc?\b", "ngc ngp"),
        new("Bandai - WonderSwan", "wonder ?swan(?! ?colou?r)", "ws"),
        new("Bandai - WonderSwan Color", "wonder ?swan", "wsc"),
        new("Atari - 2600", @"atari ?2600", "a26"),
        new("Atari - 7800", @"atari ?7800", "a78"),
        new("Atari - Lynx", @"\blynx\b", "lnx"),
        new("Atari - Jaguar", @"jaguar", "j64"),
    ];

    /// Consolas a las que puede pertenecer, por su extensión, por lo que dice el emulador, por sus carpetas o por el núcleo de RetroArch.
    public static List<string> Systems(Emulator emu, string rom)
    {
        var ext = Path.GetExtension(rom ?? "").TrimStart('.').ToLowerInvariant();
        List<string> Said(string text) => string.IsNullOrWhiteSpace(text) ? [] : [.. Machines.Where(m => Regex.IsMatch(text.Replace('_', ' '), m.Words, RegexOptions.IgnoreCase) || Regex.IsMatch(text, m.Words, RegexOptions.IgnoreCase)).Select(m => m.Dir)];
        var list = ext.Length == 0 ? [] : Machines.Where(m => m.Extensions.Split(' ').Contains(ext)).Select(m => m.Dir).ToList();
        if (list.Count == 0) list = Said(emu?.Platform);
        for (var d = Path.GetDirectoryName(rom ?? ""); list.Count == 0 && !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) list = Said(Path.GetFileName(d));
        if (list.Count == 0) list = Said(emu?.Name);
        if (list.Count == 0) list = Said(emu?.Args);
        // Dolphin abre las dos: el propio disco dice de cuál es
        if (list.Count > 1 && list.Contains("Nintendo - Wii") && Disc(rom) is { } sure) return [sure];
        return list;
    }

    /// Donde buscar un recomp que Vitrina no conoce, porque nada dice de qué consola es.
    public static readonly string[] Recompiled =
    [
        "Nintendo - Nintendo 64", "Nintendo - Nintendo 3DS", "Nintendo - GameCube", "Nintendo - Wii", "Nintendo - Wii U", "Microsoft - Xbox 360", "Microsoft - Xbox", "Sony - PlayStation 2",
        "Sony - PlayStation", "Sony - PlayStation 3", "Sega - Dreamcast", "Nintendo - Nintendo DS", "Nintendo - Game Boy Advance", "Nintendo - Super Nintendo Entertainment System", "Sega - Mega Drive - Genesis", "Nintendo - Nintendo Entertainment System",
    ];

    static string Disc(string rom)
    {
        try
        {
            using var f = new FileStream(rom, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var b = new byte[0x20];
            foreach (var at in new[] { 0, 0x58, 0x200, 0x8000 }) // iso, rvz y wia, wbfs, ciso
            {
                f.Position = at;
                if (f.ReadAtLeast(b, b.Length, false) < b.Length) return null;
                if (b.AsSpan(0x18, 4).SequenceEqual<byte>([0x5D, 0x1C, 0x9E, 0xA3])) return "Nintendo - Wii";
                if (b.AsSpan(0x1C, 4).SequenceEqual<byte>([0xC2, 0x33, 0x9F, 0x3D])) return "Nintendo - GameCube";
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        return null;
    }

    // ---------- nombre ----------
    [GeneratedRegex(@"\s*[\(\[]([^\)\]]*)[\)\]]")] private static partial Regex Tags();
    [GeneratedRegex(@"\A(.+?), (The|An?|Les?|La|Los|Las|El|Die|Der|Das|Il)(?= - |\z)")] private static partial Regex Article();
    [GeneratedRegex(@"[\s,\-]+(disc|disk|disco|cd) ?\d+\z", RegexOptions.IgnoreCase)] private static partial Regex DiscNumber();

    /// El nombre con el que se importó siempre: sin lo que va entre paréntesis.
    public static string FileTitle(string rom)
    {
        var file = Path.GetFileNameWithoutExtension(rom);
        return Tags().Replace(file, "").Replace('_', ' ').Trim() is { Length: > 0 } n ? n : file;
    }

    /// «Legend of Zelda, The - Twilight Princess (USA)» pasa a «The Legend of Zelda: Twilight Princess».
    public static string Title(string file)
    {
        var n = DiscNumber().Replace(Tags().Replace(file, "").Replace(" _ ", " & ").Replace('_', ' ').Trim(), "");
        n = Article().Replace(n, "$2 $1");
        n = Regex.Replace(n, @"\APok[eé]mon( - )?\s*", "Pokémon ");
        var i = n.IndexOf(" - ", StringComparison.Ordinal);
        return i > 0 ? n[..i] + ": " + n[(i + 3)..] : n;
    }

    static readonly Dictionary<string, string> Roman = new() { ["ii"] = "2", ["iii"] = "3", ["iv"] = "4", ["vi"] = "6", ["vii"] = "7", ["viii"] = "8", ["ix"] = "9", ["xi"] = "11", ["xii"] = "12", ["xiii"] = "13" };
    /// Lo que identifica al juego: sin tildes, signos, artículos ni «Version», y con los números en cifras.
    internal static string[] Words(string title)
    {
        var s = new StringBuilder();
        foreach (var c in Title(title).Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c)) s.Append(char.ToLowerInvariant(c)); else if (c is not ('\'' or '’' or '.') && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) s.Append(' ');
        return [.. s.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w is not ("the" or "a" or "an" or "and" or "version")).Select(w => Roman.GetValueOrDefault(w, w))];
    }

    // ---------- imágenes ----------
    /// De cada imagen, las direcciones por orden de preferencia: la lista de Libretro incluye algunas que luego no tiene.
    public record Art(string Title, List<string> Covers, List<string> Logos, List<string> Snaps);

    /// Los archivos de una carpeta de Libretro, por juego.
    public class Index
    {
        readonly Dictionary<string, List<string>> _files = [];
        readonly List<(string[] words, string key)> _titles = [];
        public Index(IEnumerable<string> files)
        {
            foreach (var f in files)
            {
                var w = Words(f); var key = string.Concat(w);
                if (key.Length == 0) continue;
                if (!_files.TryGetValue(key, out var l)) { _files[key] = l = []; _titles.Add((w, key)); }
                l.Add(f);
            }
        }

        /// El mismo nombre o, si no está, uno más completo que acabe igual («Zelda Twilight Princess»), siempre que no haya dudas ni cambien los números.
        public string Find(string name, string rom = null) => All(name, rom).FirstOrDefault();
        public List<string> All(string name, string rom = null, bool exact = false)
        {
            var w = Words(name); var key = string.Concat(w);
            if (key.Length < 2) return [];
            if (!_files.TryGetValue(key, out var l))
            {
                if (exact || w.Length < 2 || key.Length < 8) return [];
                var near = _titles.Where(t => t.words.Length > w.Length && t.words[^1] == w[^1] && Inside(w, t.words)).Take(2).ToList();
                if (near.Count != 1) return [];
                l = _files[near[0].key];
            }
            var tags = TagsOf(rom ?? "");
            return [.. l.OrderByDescending(f => Score(f, tags)).ThenBy(f => f.Length).ThenBy(f => f, StringComparer.Ordinal).Take(8)];
        }

        static bool Inside(string[] some, string[] all)
        {
            var i = 0;
            foreach (var w in all) if (i < some.Length && w == some[i]) i++; else if (w.Any(char.IsDigit)) return false;
            return i == some.Length;
        }
        static string[] TagsOf(string f) => [.. Tags().Matches(f).SelectMany(m => m.Groups[1].Value.ToLowerInvariant().Split(',', StringSplitOptions.TrimEntries))];
        static int Score(string file, string[] rom)
        {
            string[] near = Lang.Current == "es" ? ["spain", "europe", "world", "usa"] : ["usa", "world", "europe"], tags = TagsOf(file);
            var n = Array.FindIndex(near, tags.Contains);
            return (tags.Any(t => Regex.IsMatch(t, @"\b(beta|proto|prototype|demo|sample|kiosk|pirate|hack|unl|aftermarket|test|program)\b")) ? -100 : 0)
                + (tags.Any(t => rom.Contains(t) && t.Length > 2) ? 50 : 0) + (n < 0 ? 0 : 10 - n);
        }
    }

    public static List<string> ReadListing(string html) =>
        [.. Regex.Matches(html, "href=\"([^\"/]+\\.png)\"").Select(m => Path.GetFileNameWithoutExtension(Uri.UnescapeDataString(WebUtility.HtmlDecode(m.Groups[1].Value))))];

    /// Las listas cambian poco: se guardan un mes, para no pedirlas en cada arranque.
    public class Thumbnails(string cacheDir, Func<string, Task<string>> get = null)
    {
        const string Site = "https://thumbnails.libretro.com/";
        readonly Dictionary<string, Index> _read = [];
        readonly Func<string, Task<string>> _get = get ?? Net.Http.GetStringAsync;

        async Task<Index> List(string system, string kind)
        {
            if (_read.TryGetValue(system + kind, out var x)) return x;
            var file = Path.Combine(cacheDir, $"{system} {kind}.txt");
            List<string> names;
            if (File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < TimeSpan.FromDays(30)) names = [.. await File.ReadAllLinesAsync(file)];
            else
            {
                try { names = ReadListing(await _get($"{Site}{Uri.EscapeDataString(system)}/Named_{kind}/")); }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound) { names = []; }
                try { Directory.CreateDirectory(cacheDir); await File.WriteAllLinesAsync(file, names); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log.Write("Lista de imágenes: " + ex.Message); }
            }
            return _read[system + kind] = await Task.Run(() => new Index(names));
        }

        /// Null si no hay nada suyo en ninguna de sus consolas. Exact: con la consola sin confirmar, solo vale el nombre completo.
        public async Task<Art> Find(IEnumerable<string> systems, string name, string rom, bool exact = false)
        {
            foreach (var s in systems)
            {
                var covers = (await List(s, "Boxarts")).All(name, rom, exact); var known = covers.FirstOrDefault() ?? name;
                if (exact && covers.Count == 0) continue;
                List<string> logos = (await List(s, "Logos")).All(known, rom), snaps = (await List(s, "Snaps")).All(known, rom);
                if (covers.Concat(logos).Concat(snaps).FirstOrDefault() is not { } any) continue;
                List<string> Url(string kind, List<string> l) => [.. l.Select(f => $"{Site}{Uri.EscapeDataString(s)}/Named_{kind}/{Uri.EscapeDataString(f)}.png")];
                return new(Title(any), Url("Boxarts", covers), Url("Logos", logos), Url("Snaps", snaps));
            }
            return null;
        }
    }

    // ---------- ficha ----------
    /// Wikipedia y Wikidata admiten unas 10 consultas por minuto entre las dos: se preguntan cinco juegos de una vez, con cuatro consultas.
    public const int Batch = 5;

    static async Task<JsonDocument> Ask(string url) => JsonDocument.Parse(await Net.Http.GetStringAsync(url));
    static string Join(IEnumerable<string> l) => Uri.EscapeDataString(string.Join("|", l));

    /// Ficha de cada título que tenga un artículo de videojuego. Los demás no aparecen.
    public static async Task<Dictionary<string, Meta>> Sheets(IReadOnlyCollection<string> titles, Func<string, Task<JsonDocument>> ask = null)
    {
        ask ??= Ask;
        var found = new Dictionary<string, (Meta m, string es, string item)>();
        const string query = "action=query&redirects=1&format=json&formatversion=2&exintro=1&explaintext=1&exlimit=max&titles=";
        static string[] Ways(string t) => [t.Replace("|", ""), Regex.Replace(t.Replace("|", ""), @" Version\z", "") + " (video game)", Regex.Replace(t.Replace("|", ""), @" Version\z", "")];
        using (var en = await ask("https://en.wikipedia.org/w/api.php?prop=pageimages|langlinks|description|extracts|pageprops|revisions&rvprop=content&rvslots=main&rvsection=0&ppprop=wikibase_item&piprop=original&pilicense=any&lllang=es&lllimit=max&" + query + Join(titles.SelectMany(Ways).Distinct())))
            foreach (var t in titles)
                foreach (var way in Ways(t))
                    if (Page(en.RootElement, way) is { } p && Recomps.ReadPage(p, out var es) is { } m)
                    {
                        Picture(m, At(p, "revisions") is { ValueKind: JsonValueKind.Array } r && r.GetArrayLength() > 0 && At(r[0], "slots", "main") is { } text ? Str(text, "content") : null);
                        found[t] = (m, es, p.TryGetProperty("pageprops", out var pp) ? Str(pp, "wikibase_item") : null);
                        break;
                    }
        if (Lang.Current == "es" && found.Values.Where(f => f.es != null).Select(f => f.es).Distinct().ToList() is { Count: > 0 } wanted)
        {
            using var es = await ask("https://es.wikipedia.org/w/api.php?prop=extracts&" + query + Join(wanted));
            foreach (var f in found.Values.Where(f => f.es != null))
                if (Page(es.RootElement, f.es) is { } p && Str(p, "extract") is { Length: > 40 } text) f.m.Description = Recomps.Tidy(text);
        }
        foreach (var f in found.Values) if (f.m.Description != null) f.m.Description += "\n\n" + Lang.T("Source: Wikipedia (CC BY-SA 4.0).");
        if (found.Values.Where(f => f.item != null).Select(f => f.item).Distinct().ToList() is { Count: > 0 } items) await Facts(items, found.Values.Select(f => (f.m, f.item)), ask);
        return found.ToDictionary(f => f.Key, f => f.Value.m);
    }

    [GeneratedRegex(@"\|\s*(?:image|cover)\s*=\s*(?:\[\[)?(?:(?:File|Image):)?\s*([^|\]\[\n<>{}#?]+\.(?:png|jpe?g|svg|gif|webp))", RegexOptions.IgnoreCase)] private static partial Regex Infobox();

    /// Muchos juegos que no se venden en tiendas solo tienen su logotipo en el artículo, casi siempre en SVG: se pide en PNG y no se usa de carátula.
    internal static void Picture(Meta m, string text)
    {
        var file = m.Cover != null ? Uri.UnescapeDataString(new Uri(m.Cover).AbsolutePath.Split('/')[^1]) : Infobox().Match(text ?? "") is { Success: true } x ? x.Groups[1].Value.Trim() : null;
        if (file == null) return;
        var logo = Regex.IsMatch(file, @"\.svg\z|logo|wordmark", RegexOptions.IgnoreCase);
        if (m.Cover != null && !logo) return;
        var url = "https://en.wikipedia.org/wiki/Special:FilePath/" + Uri.EscapeDataString(file.Replace(' ', '_')) + "?width=960";
        m.Cover = logo ? null : url; m.Logo = logo ? url : null;
    }

    static async Task Facts(List<string> items, IEnumerable<(Meta m, string item)> games, Func<string, Task<JsonDocument>> ask)
    {
        const string api = "https://www.wikidata.org/w/api.php?action=wbgetentities&format=json&formatversion=2&";
        using var d = await ask(api + "props=claims&ids=" + Join(items));
        var all = games.Where(g => g.item != null).Select(g => (g.m, dev: Ids(g.item, "P178", 2), pub: Ids(g.item, "P123", 2), genre: Ids(g.item, "P136", 4), date: Date(g.item))).ToList();
        var ids = all.SelectMany(g => g.dev.Concat(g.pub).Concat(g.genre)).Distinct().Take(50).ToList();
        var name = new Dictionary<string, string>();
        if (ids.Count > 0)
        {
            using var l = await ask(api + "props=labels&languages=es|en|mul&ids=" + Join(ids));
            foreach (var id in ids)
                if (At(l.RootElement, "entities", id, "labels") is { } n)
                    foreach (var lang in new[] { Lang.Current, "en", "mul", "es" }) if (At(n, lang) is { } v && Str(v, "value") is { Length: > 0 } text) { name[id] = text; break; }
        }
        foreach (var (m, dev, pub, genre, date) in all)
        {
            List<string> Names(List<string> l) => [.. l.Select(i => name.GetValueOrDefault(i)).Where(n => n != null).Distinct()];
            m.Developers = Names(dev); m.Publishers = Names(pub); m.Genres = [.. Names(genre).Select(Genre).Distinct()];
            if (date != null) m.Released = date;
        }

        IEnumerable<JsonElement> Claims(string item, string prop) => At(d.RootElement, "entities", item, "claims", prop) is { ValueKind: JsonValueKind.Array } a
            ? a.EnumerateArray().Where(c => Str(c, "rank") != "deprecated").Select(c => At(c, "mainsnak", "datavalue", "value")).Where(v => v != null).Select(v => v.Value) : [];
        List<string> Ids(string item, string prop, int max) => [.. Claims(item, prop).Select(v => Str(v, "id")).Where(i => i != null).Distinct().Take(max)];
        // La primera fecha completa de salida; en otro caso se queda el año de Wikipedia
        string Date(string item) => Claims(item, "P577").Where(v => At(v, "precision") is { ValueKind: JsonValueKind.Number } p && p.GetInt32() == 11)
            .Select(v => Regex.Match(Str(v, "time") ?? "", @"\A\+(\d{4}-\d\d-\d\d)T")).Where(x => x.Success).Select(x => x.Groups[1].Value).Min();
    }

    /// «videojuego de acción y aventura» y «action-adventure game» quedan en lo que importa.
    internal static string Genre(string g)
    {
        g = Regex.Replace(g, @"\A(videojuegos?|juegos?) (de |para )?|\s+(video ?)?games?\z", "", RegexOptions.IgnoreCase);
        return g.Length == 0 ? g : char.ToUpperInvariant(g[0]) + g[1..];
    }

    /// Para elegir a mano.
    public static async Task<List<Candidate>> Search(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return [];
        // Primero como empieza el nombre, que vale a medio escribir; si no sale ningún juego, por las palabras sueltas
        var list = await Articles("prefixsearch&gpslimit=20&gpssearch=" + Uri.EscapeDataString(Title(name)));
        return list.Count > 0 ? list : await Articles("search&gsrlimit=20&gsrsearch=" + Uri.EscapeDataString(Title(name) + " video game"));
    }

    static async Task<List<Candidate>> Articles(string generator)
    {
        using var d = await Ask("https://en.wikipedia.org/w/api.php?action=query&format=json&formatversion=2&redirects=1&prop=description|pageimages&piprop=thumbnail&pithumbsize=160&pilicense=any&pilimit=max&generator=" + generator);
        return At(d.RootElement, "query", "pages") is not { ValueKind: JsonValueKind.Array } pages ? [] :
            [.. pages.EnumerateArray().Where(p => Recomps.IsGame(Str(p, "description")))
                .OrderBy(p => At(p, "index") is { ValueKind: JsonValueKind.Number } i ? i.GetInt32() : 99)
                .Select(p => new Candidate(Wiki + Str(p, "title"), $"{Str(p, "title")} ({Str(p, "description")})", At(p, "thumbnail") is { } t && Str(t, "source") is { } u && (u.StartsWith("https://upload.wikimedia.org/", StringComparison.Ordinal) || u.StartsWith("https://thumb.wikimedia.org/", StringComparison.Ordinal)) ? u : null, "Wikipedia"))];
    }
    public const string Wiki = "wiki:";

    static JsonElement? At(JsonElement e, params string[] path)
    {
        foreach (var p in path) if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(p, out e)) return null;
        return e;
    }
    static string Str(JsonElement e, string n) => At(e, n) is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;

    /// El artículo al que lleva un título, después de normalizarlo y de seguir sus redirecciones.
    static JsonElement? Page(JsonElement root, string title)
    {
        foreach (var step in new[] { "normalized", "redirects" })
            if (At(root, "query", step) is { ValueKind: JsonValueKind.Array } l)
                foreach (var r in l.EnumerateArray()) if (Str(r, "from") == title && Str(r, "to") is { } to) { title = to; break; }
        if (At(root, "query", "pages") is { ValueKind: JsonValueKind.Array } pages)
            foreach (var p in pages.EnumerateArray()) if (Str(p, "title") == title && At(p, "missing") == null) return p;
        return null;
    }
}
