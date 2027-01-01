// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Actualiza los recomps que se publican como un ZIP completo en GitHub, y deshace la actualización si hace falta.
/// Todo pasa dentro de la carpeta del juego, en ".vitrina": la descarga, lo sustituido y un diario con lo que se ha movido.
/// Si Vitrina se cierra a mitad, el diario permite volver a la versión anterior en el siguiente arranque.
/// Solo se sustituyen archivos que vienen en el ZIP; lo demás (partidas, ajustes, archivos del juego) no se toca.
public static partial class Updater
{
    public const string Folder = ".vitrina";
    const long MaxZip = 4L << 30, MaxFiles = 12L << 30;
    const int MaxEntries = 60_000;

    public record Asset(string Name, string Url, long Size, string Sha256);

    public class Journal
    {
        public string State { get; set; } // applying | done
        public string From { get; set; }
        public string To { get; set; }
        public long ExeSize { get; set; }
        public long ExeTime { get; set; }
        public List<string> Replaced { get; set; } = [];
        public List<string> Added { get; set; } = [];
    }

    static string Work(string dir) => Path.Combine(dir, Folder);
    static string Previous(string dir) => Path.Combine(dir, Folder, "previous");
    static string JournalPath(string dir) => Path.Combine(dir, Folder, "update.json");

    static Journal Read(string dir)
    {
        try { return File.Exists(JournalPath(dir)) ? JsonSerializer.Deserialize<Journal>(File.ReadAllText(JournalPath(dir)), Store.Json) : null; }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { Log.Write($"Diario de {dir}: {ex.Message}"); return null; }
    }

    static void Write(string dir, Journal j)
    {
        var tmp = JournalPath(dir) + ".tmp";
        using (var f = File.Create(tmp)) { JsonSerializer.Serialize(f, j, Store.Json); f.Flush(true); }
        File.Move(tmp, JournalPath(dir), true);
    }

    /// Lo que instaló Vitrina en esa carpeta, si el ejecutable sigue siendo el mismo que dejó.
    public static (string version, string previous)? Installed(string dir, string exe)
    {
        if (Read(dir) is not { State: "done", To: not null } j || !Same(j, exe)) return null;
        return (Plain(j.To), Directory.Exists(Previous(dir)) ? Plain(j.From) ?? "" : null);
    }

    static bool Same(Journal j, string exe) => new FileInfo(exe) is { Exists: true } f && f.Length == j.ExeSize && f.LastWriteTimeUtc.Ticks == j.ExeTime;
    static string Plain(string tag) => tag == null ? null : Regex.Replace(tag, @"\Av(?=\d)", "");

    // ---------- elegir el archivo ----------

    [GeneratedRegex(@"(?<![a-z])win(?:dows|32|64)?(?![a-z])", RegexOptions.IgnoreCase)] private static partial Regex ForWindows();
    [GeneratedRegex(@"arm64|aarch64|(?<![a-z])arm(?![a-z])|i686|(?<![a-z\d])x86(?![_-]?64)|symbols|pdb|debug|source|(?<![a-z])src(?![a-z])", RegexOptions.IgnoreCase)] private static partial Regex NotThis();
    [GeneratedRegex(@"\Asha256:([0-9a-f]{64})\z", RegexOptions.IgnoreCase)] private static partial Regex Digest();

    /// El ZIP de Windows de esa versión. Si hay dudas entre varios no se elige ninguno; sin huella publicada no se puede comprobar.
    public static Asset Pick(JsonElement releases, string repo, string tag)
    {
        var release = releases.EnumerateArray().First(r => r.TryGetProperty("tag_name", out var t) && t.ValueKind == JsonValueKind.String && t.GetString() == tag);
        var all = release.TryGetProperty("assets", out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().ToList() : [];
        static string S(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
        var fit = all.Where(a => S(a, "name") is var n && n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && ForWindows().IsMatch(n) && !NotThis().IsMatch(n)).ToList();
        if (fit.Count != 1) throw new UserError(Lang.T("Vitrina can’t tell which file is the right one for Windows. Download it from GitHub."));
        var url = S(fit[0], "browser_download_url");
        if (!url.StartsWith($"https://github.com/{repo}/releases/download/", StringComparison.OrdinalIgnoreCase) || !fit[0].TryGetProperty("size", out var z) || !z.TryGetInt64(out var size) || size <= 0 || size > MaxZip)
            throw new UserError(Lang.T("Vitrina can’t tell which file is the right one for Windows. Download it from GitHub."));
        if (Digest().Match(S(fit[0], "digest")) is not { Success: true } m)
            throw new UserError(Lang.T("GitHub doesn’t give a checksum for this version, so Vitrina can’t verify it. Download it from GitHub."));
        return new(S(fit[0], "name"), url, size, m.Groups[1].Value.ToLowerInvariant());
    }

    // ---------- descargar y comprobar ----------

    public static async Task Download(Asset a, string path, Action<long> progress, CancellationToken stop)
    {
        using var r = await Net.Http.GetAsync(a.Url, HttpCompletionOption.ResponseHeadersRead, stop);
        r.EnsureSuccessStatusCode();
        var at = r.RequestMessage.RequestUri; // GitHub redirige a su propio almacén
        if (at.Scheme != "https" || !(at.Host == "github.com" || at.Host.EndsWith(".githubusercontent.com", StringComparison.Ordinal))) throw new UserError(Lang.T("The download isn’t coming from GitHub, so it has been stopped."));
        using var body = await r.Content.ReadAsStreamAsync(stop);
        await Save(body, a, path, progress, stop);
    }

    /// Guarda la descarga calculando su huella al vuelo; si no es la que publica GitHub, se borra.
    public static async Task Save(Stream body, Asset a, string path, Action<long> progress, CancellationToken stop)
    {
        long done = 0;
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        try
        {
            using (var f = File.Create(path))
            {
                var buf = new byte[1 << 17];
                while (true)
                {
                    using var wait = CancellationTokenSource.CreateLinkedTokenSource(stop);
                    wait.CancelAfter(TimeSpan.FromSeconds(40));
                    int n;
                    try { n = await body.ReadAsync(buf, wait.Token); }
                    catch (OperationCanceledException) when (!stop.IsCancellationRequested) { throw new UserError(Lang.T("The download has stalled. Try again later.")); }
                    if (n == 0) break;
                    if ((done += n) > a.Size) break;
                    sha.AppendData(buf, 0, n);
                    await f.WriteAsync(buf.AsMemory(0, n), stop);
                    progress?.Invoke(done);
                }
            }
            if (done != a.Size || Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant() != a.Sha256)
                throw new UserError(Lang.T("The downloaded file doesn’t match the one published on GitHub. Nothing has been changed."));
        }
        catch { try { File.Delete(path); } catch (IOException) { } throw; }
    }

    // ---------- descomprimir ----------

    static readonly HashSet<string> Reserved = new(["CON", "PRN", "AUX", "NUL", .. Enumerable.Range(0, 10).SelectMany(i => new[] { "COM" + i, "LPT" + i })], StringComparer.OrdinalIgnoreCase);

    /// Ruta relativa que no puede salirse de la carpeta ni tocar la de trabajo; null si no lo es.
    static string Rel(string name)
    {
        var parts = name.Replace('/', '\\').Split('\\');
        bool ok = name.Length is > 0 and < 240 && !parts[0].Equals(Folder, StringComparison.OrdinalIgnoreCase)
            && parts.All(p => p.Length > 0 && p[^1] is not ('.' or ' ') && p.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !Reserved.Contains(p.Split('.')[0].TrimEnd()));
        return ok ? string.Join('\\', parts) : null;
    }

    static UserError BadZip() => new(Lang.T("The downloaded file isn’t laid out as expected. Nothing has been changed."));

    /// Descomprime en "to" lo que acompaña al ejecutable, esté en la raíz del ZIP o dentro de una carpeta.
    public static void Extract(string zip, string to, string exeName, CancellationToken stop)
    {
        using var z = ZipFile.OpenRead(zip);
        var files = z.Entries.Where(e => !e.FullName.EndsWith('/') && !e.FullName.EndsWith('\\')).Select(e => (e, rel: Rel(e.FullName))).ToList();
        if (files.Count > MaxEntries || files.Any(f => f.rel == null) || files.Sum(f => f.e.Length) is var total && total > MaxFiles) throw BadZip();
        var exe = files.Where(f => Path.GetFileName(f.rel).Equals(exeName, StringComparison.OrdinalIgnoreCase)).OrderBy(f => f.rel.Count(c => c == '\\')).FirstOrDefault().rel;
        if (exe == null || exe.Count(c => c == '\\') > 2) throw BadZip();
        Space(to, total);
        var prefix = exe[..^exeName.Length];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (e, full) in files.Where(f => f.rel.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            stop.ThrowIfCancellationRequested();
            if (Rel(full[prefix.Length..]) is not { } rel || !seen.Add(rel)) throw BadZip();
            var path = Path.Combine(to, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            e.ExtractToFile(path);
            if (new FileInfo(path).Length != e.Length) throw BadZip();
        }
        using var head = File.OpenRead(Path.Combine(to, exeName));
        if (head.ReadByte() != 'M' || head.ReadByte() != 'Z') throw BadZip();
    }

    static void Space(string at, long bytes)
    {
        if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(at))).AvailableFreeSpace < bytes + (300L << 20)) throw new UserError(Lang.T("There isn’t enough free space on the drive."));
    }

    // ---------- partidas ----------

    [GeneratedRegex(@"\A(?:saves?|save[-_ ]profiles?|profiles?)\z", RegexOptions.IgnoreCase)] private static partial Regex SaveDir();
    [GeneratedRegex(@"\.(?:sav|eep|sra|fla|srm|ini|cfg|toml|json)\z", RegexOptions.IgnoreCase)] private static partial Regex SaveFile();
    [GeneratedRegex(@"\A(?:logs?|sentry|.*cache.*|crashes|.*\.z64|.*\.db)\z", RegexOptions.IgnoreCase)] private static partial Regex Junk();
    /// Paquetes de texturas y mods: pueden ocupar varios GB, no son partidas y actualizar no los toca.
    [GeneratedRegex(@"\A(?:mods|textures?|textures?[-_ ](?:replacements?|packs?))\z", RegexOptions.IgnoreCase)] private static partial Regex Extras();

    /// Las partidas y ajustes que ya existan nunca se cambian por los que traiga el ZIP.
    static bool Mine(string rel) => rel.Split('\\') is var p && p.Length > 1 ? SaveDir().IsMatch(p[0]) : Regex.IsMatch(rel, @"\.(?:sav|eep|sra|fla|srm|ini|cfg\.json)\z", RegexOptions.IgnoreCase);

    /// Copia las partidas y los ajustes, los de la carpeta del juego y los que guarda fuera. Devuelve cuántos archivos.
    public static int CopySaves(string dir, IEnumerable<string> outside, string to, int keep = 5)
    {
        var list = new List<(string from, string rel, long size)>();
        void Tree(string root, string name)
        {
            foreach (var f in new DirectoryInfo(root).EnumerateFiles()) if (!Junk().IsMatch(f.Name)) list.Add((f.FullName, Path.Combine(name, f.Name), f.Length));
            foreach (var d in new DirectoryInfo(root).EnumerateDirectories()) if (!Junk().IsMatch(d.Name) && !Extras().IsMatch(d.Name) && (d.Attributes & FileAttributes.ReparsePoint) == 0) Tree(d.FullName, Path.Combine(name, d.Name));
        }
        foreach (var d in Directory.EnumerateDirectories(dir).Where(d => SaveDir().IsMatch(Path.GetFileName(d)))) Tree(d, Path.Combine("game", Path.GetFileName(d)));
        foreach (var f in new DirectoryInfo(dir).EnumerateFiles().Where(f => f.Length < 20_000_000 && (SaveFile().IsMatch(f.Name) || f.Name.StartsWith("save", StringComparison.OrdinalIgnoreCase) && f.Extension == ".txt"))) list.Add((f.FullName, Path.Combine("game", f.Name), f.Length));
        foreach (var d in outside.Where(Directory.Exists)) Tree(d, Path.Combine("user", Path.GetFileName(d)));
        if (list.Count == 0) return 0;
        Directory.CreateDirectory(to);
        Space(to, list.Sum(f => f.size));
        try
        {
            foreach (var (from, rel, _) in list)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(to, rel)));
                File.Copy(from, Path.Combine(to, rel), true);
            }
        }
        catch { Directory.Delete(to, true); throw; } // una copia a medias no sirve y parecería buena
        // Se conservan las últimas copias; sus carpetas empiezan por la fecha
        foreach (var old in Directory.GetDirectories(Path.GetDirectoryName(to)).Where(d => Regex.IsMatch(Path.GetFileName(d), @"\A\d{8}-\d{6}")).OrderDescending().Skip(keep)) Directory.Delete(old, true);
        return list.Count;
    }

    // ---------- instalar y deshacer ----------

    /// Reserva una carpeta nueva para instalar. Si ya tiene algo que no sea una instalación a medias, no se toca.
    public static void Claim(string dir)
    {
        if (Directory.Exists(dir))
        {
            Recover(dir);
            if (Directory.EnumerateFileSystemEntries(dir).Any(e => !Path.GetFileName(e).Equals(Folder, StringComparison.OrdinalIgnoreCase)))
                throw new UserError(Lang.T("There’s already a folder with files at {0}. If it’s this recomp, add it by choosing its folder.", dir));
        }
        Directory.CreateDirectory(dir);
    }

    /// Deja lista la carpeta de trabajo, sin restos de un intento anterior.
    public static string Prepare(string dir)
    {
        var work = Directory.CreateDirectory(Work(dir));
        if ((work.Attributes & FileAttributes.ReparsePoint) != 0) throw BadZip();
        work.Attributes |= FileAttributes.Hidden;
        Clean(dir);
        return work.FullName;
    }

    /// Quita la descarga y lo descomprimido; lo sustituido se conserva.
    public static void Clean(string dir)
    {
        File.Delete(Path.Combine(Work(dir), "download.zip"));
        if (Path.Combine(Work(dir), "new") is var n && Directory.Exists(n)) Directory.Delete(n, true);
    }

    static void Move(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if (File.Exists(to)) { File.SetAttributes(to, FileAttributes.Normal); File.Delete(to); }
        File.Move(from, to);
    }

    /// Cambia los archivos por los de ".vitrina\new". Si algo falla, todo vuelve a su sitio.
    public static void Apply(string dir, string exeName, string from, string to)
    {
        var fresh = Path.Combine(Work(dir), "new");
        var j = new Journal { State = "applying", From = from, To = to };
        foreach (var f in Directory.EnumerateFiles(fresh, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(fresh, f);
            var dest = Path.Combine(dir, rel);
            if (Directory.Exists(dest)) throw BadZip();
            for (var d = Path.GetDirectoryName(dest); d.Length > dir.Length; d = Path.GetDirectoryName(d))
                if (File.Exists(d) || Directory.Exists(d) && (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) throw BadZip(); // no se escribe a través de enlaces
            if (!File.Exists(dest)) j.Added.Add(rel);
            else if (!Mine(rel)) j.Replaced.Add(rel);
        }
        if (Directory.Exists(Previous(dir))) { File.Delete(JournalPath(dir)); Directory.Delete(Previous(dir), true); }
        Write(dir, j);
        try
        {
            foreach (var rel in j.Replaced) { Move(Path.Combine(dir, rel), Path.Combine(Previous(dir), rel)); Move(Path.Combine(fresh, rel), Path.Combine(dir, rel)); }
            foreach (var rel in j.Added) Move(Path.Combine(fresh, rel), Path.Combine(dir, rel));
            var exe = new FileInfo(Path.Combine(dir, exeName));
            (j.ExeSize, j.ExeTime, j.State) = (exe.Length, exe.LastWriteTimeUtc.Ticks, "done");
            Write(dir, j);
        }
        catch { j.State = "applying"; Back(dir, j); throw; }
    }

    static void Back(string dir, Journal j)
    {
        // El diario es un archivo más de la carpeta del juego: no se confía en sus rutas
        if (j.Replaced.Concat(j.Added).Any(r => r == null || Rel(r) != r)) throw BadZip();
        foreach (var rel in j.Replaced)
            if (File.Exists(Path.Combine(Previous(dir), rel))) Move(Path.Combine(Previous(dir), rel), Path.Combine(dir, rel));
        foreach (var rel in j.Added)
            if (Path.Combine(dir, rel) is var f && File.Exists(f) && !Mine(rel)) { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); }
        File.Delete(JournalPath(dir));
        if (Directory.Exists(Previous(dir))) Directory.Delete(Previous(dir), true);
    }

    /// Termina de deshacer una actualización que se quedó a medias.
    public static bool Recover(string dir)
    {
        if (Read(dir) is not { State: "applying" } j) return false;
        Back(dir, j);
        Clean(dir);
        return true;
    }

    /// Vuelve a la versión anterior. Las partidas se quedan como están.
    public static string Undo(string dir, string exe)
    {
        if (Read(dir) is not { State: "done" } j || !Same(j, exe) || j.Replaced.Any(r => r == null || Rel(r) != r || !File.Exists(Path.Combine(Previous(dir), r))))
            throw new UserError(Lang.T("The previous version is no longer available."));
        j.State = "applying";
        Write(dir, j);
        Back(dir, j);
        return j.To;
    }
}
