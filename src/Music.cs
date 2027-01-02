// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace Vitrina;

/// La melodía de cada juego a pantalla completa. Solo usa archivos que ya están en el equipo; no descarga nada.
/// Por orden: el que elige el usuario, su carpeta de música y las bandas sonoras de Steam.
public static partial class Music
{
    public const string None = "none"; // el usuario no quiere melodía en ese juego
    public record Track(string Path, string From);
    /// Lo que hace falta de un juego, para poder buscar fuera del hilo de la interfaz.
    public record Ask(string Id, string Name, string Chosen, string SteamDir);

    static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".mp3"] = "audio/mpeg", [".ogg"] = "audio/ogg", [".opus"] = "audio/ogg", [".flac"] = "audio/flac", [".m4a"] = "audio/mp4", [".wav"] = "audio/wav",
    };
    public static string Filter => string.Join(";", Types.Keys.Select(e => "*" + e));
    public static string Mime(string path) => Types.GetValueOrDefault(Path.GetExtension(path ?? ""));
    static readonly EnumerationOptions Deep = new() { RecurseSubdirectories = true, MaxRecursionDepth = 3, IgnoreInaccessible = true };
    static readonly EnumerationOptions Flat = new() { IgnoreInaccessible = true };

    [GeneratedRegex(@"[\s\-–—:(\[]*\b(the\s+)?((original|official|complete|full|digital|game|video\s*game|videogame)\s+)*(soundtrack|ost|score)\b.*$", RegexOptions.IgnoreCase)]
    private static partial Regex Album();
    [GeneratedRegex(@"\b(main\s*(theme|title|menu)|title\s*(theme|screen)?|menu|overture|theme)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Theme();

    /// «Hollow Knight - Official Soundtrack» es el disco de «Hollow Knight».
    internal static string AlbumOf(string name) => MetadataService.Norm(Album().Replace(name, ""));

    static List<string> Songs(string dir) => !Directory.Exists(dir) ? [] :
        [.. Directory.EnumerateFiles(dir, "*", Deep).Where(f => Mime(f) != null).Take(1000).Order(StringComparer.OrdinalIgnoreCase)];

    /// De un disco, el tema principal; si ninguno lo dice, el que se llama como el juego y, si no, el primero.
    internal static string Best(List<string> songs, string name)
    {
        // El mismo disco suele venir en varios formatos: se prefieren los ligeros
        var l = songs.OrderBy(f => Path.GetExtension(f).ToLowerInvariant() is ".flac" or ".wav").ToList();
        var key = MetadataService.Norm(name);
        return l.FirstOrDefault(f => Theme().IsMatch(Path.GetFileNameWithoutExtension(f)))
            ?? l.FirstOrDefault(f => key.Length > 2 && MetadataService.Norm(Path.GetFileNameWithoutExtension(f)).Contains(key)) ?? l.FirstOrDefault();
    }

    /// Cada disco instalado de Steam tiene su carpeta en steamapps\music.
    internal static Dictionary<string, string> SteamAlbums(IEnumerable<string> libraries)
    {
        var r = new Dictionary<string, string>();
        foreach (var lib in libraries)
        {
            var root = Path.Combine(lib, @"steamapps\music");
            if (!Directory.Exists(root)) continue;
            foreach (var d in Directory.EnumerateDirectories(root, "*", Flat))
                if (AlbumOf(Path.GetFileName(d)) is { Length: > 0 } key) r.TryAdd(key, d);
        }
        return r;
    }

    /// Música del usuario: archivos o carpetas que se llaman como el juego.
    internal static Dictionary<string, string> Folder(string dir)
    {
        var r = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) return r;
        foreach (var f in Directory.EnumerateFiles(dir, "*", Deep).Where(f => Mime(f) != null).Take(20000))
        {
            var name = Path.GetFileNameWithoutExtension(f);
            // «Juego.mp3» y también «Juego - Main Theme.mp3»
            foreach (var key in new[] { MetadataService.Norm(name), MetadataService.Norm(Theme().Replace(name, "")) }) if (key.Length > 0) r.TryAdd(key, f);
        }
        foreach (var d in Directory.EnumerateDirectories(dir, "*", Flat))
            if (AlbumOf(Path.GetFileName(d)) is { Length: > 0 } key) r.TryAdd(key, d);
        return r;
    }

    public static Dictionary<string, Track> Find(IEnumerable<Ask> games, string folder, IEnumerable<string> steamLibraries)
    {
        var mine = Folder(folder); var albums = SteamAlbums(steamLibraries);
        string Song(string at, string name) => at == null ? null : Directory.Exists(at) ? Best(Songs(at), name) : at;
        var r = new Dictionary<string, Track>();
        foreach (var g in games)
        {
            if (g.Chosen == None) continue;
            if (g.Chosen != null && Mime(g.Chosen) != null && File.Exists(g.Chosen)) { r[g.Id] = new(g.Chosen, "file"); continue; }
            var key = MetadataService.Norm(g.Name);
            if (key.Length == 0) continue;
            if (Song(mine.GetValueOrDefault(key), g.Name) is { } f) { r[g.Id] = new(f, "folder"); continue; }
            if (Song(albums.GetValueOrDefault(key) ?? Inside(g.SteamDir), g.Name) is { } s) r[g.Id] = new(s, "steam");
        }
        return r;
    }

    /// Las bandas sonoras antiguas de Steam se instalaban como extra, dentro de la carpeta del juego.
    static string Inside(string dir)
    {
        try { return dir == null || !Directory.Exists(dir) ? null : Directory.EnumerateDirectories(dir, "*", Flat).FirstOrDefault(d => Path.GetFileName(d) is var n && (n.Equals("OST", StringComparison.OrdinalIgnoreCase) || n.Contains("soundtrack", StringComparison.OrdinalIgnoreCase))); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// Tramo que pide el reproductor («bytes=100-»), o null si no es válido.
    internal static (long from, long to)? Range(string header, long length)
    {
        var m = Regex.Match(header ?? "", @"^bytes=(\d+)-(\d*)$");
        if (!m.Success || !long.TryParse(m.Groups[1].Value, out var a) || a >= length) return null;
        return (a, long.TryParse(m.Groups[2].Value, out var b) ? Math.Clamp(b, a, length - 1) : length - 1);
    }

    /// Parte de un archivo: el reproductor pide trozos para no cargar la canción entera.
    public sealed class Slice(FileStream file, long from, long length) : Stream
    {
        long _at;
        public override bool CanRead => true; public override bool CanSeek => true; public override bool CanWrite => false;
        public override long Length => length;
        public override long Position { get => _at; set => _at = Math.Clamp(value, 0, length); }
        public override int Read(byte[] buffer, int offset, int count)
        {
            int n = (int)Math.Min(count, length - _at); if (n <= 0) return 0;
            file.Position = from + _at; n = file.Read(buffer, offset, n); _at += n; return n;
        }
        public override long Seek(long offset, SeekOrigin origin) => Position = origin switch { SeekOrigin.Begin => offset, SeekOrigin.Current => _at + offset, _ => length + offset };
        public override void Flush() { }
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) file.Dispose(); base.Dispose(disposing); }
    }
}
