// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Copias de seguridad. Un .zip puede venir de otra persona, así que nada de su contenido se da por bueno:
///  - los identificadores y las rutas de imagen tienen que tener el formato que genera Vitrina;
///  - solo se extraen imágenes reales, con límites de tamaño;
///  - lo que pueda ejecutar algo (programas, enlaces, comandos, emuladores) queda pendiente de revisión
///    salvo que ya estuviera, idéntico, en la biblioteca de este equipo.
public static partial class Backup
{
    const long MaxJson = 100L << 20, MaxImage = 40L << 20, MaxTotal = 20L << 30;
    const int MaxEntries = 100_000;

    [GeneratedRegex(@"\A[0-9a-f]{32}\z")] private static partial Regex IdFormat();
    [GeneratedRegex(@"\Amedia/([0-9a-f]{32}/(?:cover|hero|logo|icon)-[0-9a-f]{1,20}\.(?:jpg|png|gif|webp|avif))\z")] private static partial Regex MediaFormat();
    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")] private static partial Regex Color();
    [GeneratedRegex(@"\A[0-9]{1,10}\z")] private static partial Regex Digits();
    [GeneratedRegex(@"\Acom\.epicgames\.launcher://apps/[\w%\-.]+\?action=launch&silent=true\z")] private static partial Regex EpicUri();

    public static void Write(string zipPath, LibraryData data, Settings settings, string mediaDir)
    {
        var tmp = zipPath + ".tmp";
        File.Delete(tmp);
        using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
        {
            void Json(string name, object o) { using var s = zip.CreateEntry(name).Open(); JsonSerializer.Serialize(s, o, Store.Json); }
            Json("library.json", data);
            // Las claves no viajan en la copia: solo sirven en este equipo.
            var clean = JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(settings, Store.Json), Store.Json);
            clean.SteamKeyProtected = clean.GridKeyProtected = clean.MusicFolder = null;
            Json("settings.json", clean);
            foreach (var f in Directory.EnumerateFiles(mediaDir, "*", SearchOption.AllDirectories))
                zip.CreateEntryFromFile(f, "media/" + Path.GetRelativePath(mediaDir, f).Replace('\\', '/'), CompressionLevel.NoCompression);
        }
        File.Move(tmp, zipPath, true);
    }

    /// Lee y valida una copia. Solo escribe imágenes; la biblioteca la sustituye quien llama, cuando todo ha ido bien.
    public static (LibraryData data, Settings settings) Read(string zipPath, LibraryData current, string mediaDir)
    {
        try
        {
            using var zip = ZipFile.OpenRead(zipPath);
            if (zip.Entries.Count > MaxEntries) throw new UserError(Lang.T("The backup has too many files."));
            var data = Json<LibraryData>(zip, "library.json") ?? throw new UserError(Lang.T("That file isn’t a Vitrina backup."));
            var settings = Json<Settings>(zip, "settings.json") ?? new Settings();
            Clean(data, current);
            Clean(settings);

            long total = 0;
            var wanted = data.Games.SelectMany(g => new[] { g.Cover, g.Hero, g.Logo, g.Icon }).Where(p => p != null).ToHashSet();
            foreach (var e in zip.Entries)
            {
                var m = MediaFormat().Match(e.FullName);
                if (!m.Success || !wanted.Contains(m.Groups[1].Value)) continue;
                var bytes = Bytes(e, MaxImage);
                if (MetadataService.ImageExt(bytes) == null) continue;
                if ((total += bytes.Length) > MaxTotal) throw new UserError(Lang.T("The backup is too large."));
                var target = Path.Combine(mediaDir, m.Groups[1].Value.Replace('/', '\\'));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllBytes(target, bytes);
            }
            return (data, settings);
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException) { throw new UserError(Lang.T("The backup is damaged or isn’t from Vitrina.")); }
    }

    static T Json<T>(ZipArchive zip, string name) where T : class =>
        zip.GetEntry(name) is { } e ? JsonSerializer.Deserialize<T>(Bytes(e, MaxJson), Store.Json) : null;

    /// Lee contando los bytes reales: el tamaño que declara el .zip puede ser mentira.
    static byte[] Bytes(ZipArchiveEntry e, long max)
    {
        using var s = e.Open();
        using var ms = new MemoryStream();
        var buf = new byte[81920];
        for (int n; (n = s.Read(buf)) > 0;)
        {
            if (ms.Length + n > max) throw new UserError(Lang.T("The backup contains a file that is too large."));
            ms.Write(buf, 0, n);
        }
        return ms.ToArray();
    }

    // ---------- validación ----------
    public static void Clean(LibraryData d, LibraryData current)
    {
        d.Games = [.. (d.Games ?? throw new UserError(Lang.T("The backup is damaged or isn’t from Vitrina."))).Where(g => g != null)];
        d.Emulators = [.. (d.Emulators ?? []).Where(e => e != null)];
        d.Ignored = [.. (d.Ignored ?? []).Where(i => i != null)];

        var trustedEmus = current.Emulators.Where(e => !e.NeedsReview).Select(Signature).ToHashSet();
        var trusted = current.Games.Where(g => !g.NeedsReview).Select(Signature).ToHashSet();
        var seen = new HashSet<string>();
        foreach (var e in d.Emulators)
        {
            var old = e.Id;
            if (!ValidId(old) || !seen.Add(old))
            {
                e.Id = NewId(seen);
                foreach (var g in d.Games.Where(g => old != null && g.EmulatorId == old)) g.EmulatorId = e.Id;
            }
            e.Name ??= ""; e.Platform ??= ""; e.Exe ??= ""; e.Args ??= ""; e.RomDir ??= ""; e.Extensions ??= "";
            e.NeedsReview = !trustedEmus.Contains(Signature(e));
        }
        seen.Clear();
        // La música no viaja en la copia, y una ruta ajena podría apuntar a otro equipo: solo vale la que ya estaba aquí
        var songs = current.Games.Where(g => g.Music != null).GroupBy(g => g.Id).ToDictionary(g => g.Key, g => g.First().Music);
        foreach (var g in d.Games)
        {
            if (g.Music != null && g.Music != Music.None && !(g.Id != null && songs.GetValueOrDefault(g.Id) == g.Music)) { g.Music = null; d.MusicLost++; }
            if (!ValidId(g.Id) || !seen.Add(g.Id)) g.Id = NewId(seen);
            g.Name = string.IsNullOrWhiteSpace(g.Name) ? Lang.T("Untitled") : g.Name;
            g.Source ??= "manual"; g.Status ??= "none";
            foreach (var p in typeof(Game).GetProperties().Where(p => p.PropertyType == typeof(List<string>)))
                p.SetValue(g, ((List<string>)p.GetValue(g) ?? []).Where(x => x != null).ToList());
            g.Cover = Image(g, g.Cover); g.Hero = Image(g, g.Hero); g.Logo = Image(g, g.Logo); g.Icon = Image(g, g.Icon);
            if (g.SteamAppId != null && !Digits().IsMatch(g.SteamAppId)) g.SteamAppId = null;
            if (!Recomps.ValidRepo(g.Repo)) g.Repo = null;
            g.PlaytimeSec = Math.Max(0, g.PlaytimeSec);
            g.NeedsReview = !trusted.Contains(Signature(g)) && !Standard(g);
        }
        d.Sessions = [.. (d.Sessions ?? []).Where(s => s?.GameId != null && s.Seconds > 0 && seen.Contains(s.GameId))];
    }

    static void Clean(Settings s)
    {
        var def = new Settings();
        s.SteamKeyProtected = s.GridKeyProtected = null;
        if (s.Accent == null || !Color().IsMatch(s.Accent)) s.Accent = def.Accent;
        s.Theme = s.Theme == "light" ? "light" : "dark";
        s.View = s.View == "list" ? "list" : "grid";
        if (s.PadLayout is not ("xbox" or "playstation" or "nintendo")) s.PadLayout = def.PadLayout;
        s.Sort ??= def.Sort; s.Group ??= def.Group;
        s.MusicVolume = Math.Clamp(s.MusicVolume, 0, 100); s.MusicFolder = null;
        s.Blur = Math.Clamp(s.Blur, 0, 30); s.Refraction = Math.Clamp(s.Refraction, 0, 100); s.CardSize = Math.Clamp(s.CardSize, 120, 280);
        s.DisabledSources = [.. (s.DisabledSources ?? []).Where(x => x != null)];
        s.Window = null; // la posición es de otra pantalla
    }

    static bool ValidId(string id) => id != null && IdFormat().IsMatch(id);
    static string NewId(HashSet<string> seen) { var id = Guid.NewGuid().ToString("N"); seen.Add(id); return id; }
    static string Image(Game g, string path) => path != null && MediaFormat().IsMatch("media/" + path) && path.StartsWith(g.Id + "/") ? path : null;

    /// Rutas de red: con solo consultarlas, Windows puede enviar credenciales al otro equipo.
    static bool Remote(params string[] paths) => paths.Any(p => p != null && p.TrimStart().Replace('/', '\\').StartsWith(@"\\"));

    static string Signature(Game g) => JsonSerializer.Serialize(new object[]
        { g.Source, g.SourceId, g.Exe, g.Args, g.WorkDir, g.InstallDir, g.LaunchUri, g.RunAsAdmin, g.PreCommand, g.PostCommand, g.EmulatorId, g.RomPath });
    static string Signature(Emulator e) => JsonSerializer.Serialize(new object[] { e.Id, e.Exe, e.Args, e.RomDir });

    /// Lanzamientos que Vitrina genera sola y solo pueden abrir el juego en su tienda.
    /// Los juegos emulados tampoco necesitan revisión propia: la que cuenta es la de su emulador.
    static bool Standard(Game g)
    {
        if (!string.IsNullOrWhiteSpace(g.PreCommand) || !string.IsNullOrWhiteSpace(g.PostCommand) || g.RunAsAdmin) return false;
        if (Remote(g.Exe, g.WorkDir, g.InstallDir, g.RomPath)) return false;
        return g.Source switch
        {
            "steam" => g.SourceId != null && Digits().IsMatch(g.SourceId) && g.LaunchUri == "steam://rungameid/" + g.SourceId,
            "ubisoft" => g.SourceId != null && Digits().IsMatch(g.SourceId) && g.LaunchUri == $"uplay://launch/{g.SourceId}/0",
            "epic" => g.LaunchUri != null && EpicUri().IsMatch(g.LaunchUri),
            "emulator" => g.EmulatorId != null,
            _ => false,
        };
    }
}
