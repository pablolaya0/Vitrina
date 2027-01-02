// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Busca la última versión de Vitrina en GitHub y la instala con su propio instalador. Solo se instala cuando el usuario lo pide.
public static partial class SelfUpdate
{
    public const string Repo = "pablolaya0/Vitrina";
    const long MaxSize = 400_000_000;

    /// Setup es null si la versión no trae un instalador que se pueda comprobar: entonces solo se ofrece su página.
    public record News(string Version, string Page, Updater.Asset Setup);

    public static string Current => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

    /// La copia portátil no tiene desinstalador: se actualiza cambiando su carpeta a mano.
    public static bool Installed => File.Exists(Path.Combine(Path.GetDirectoryName(Environment.ProcessPath), "unins000.exe"));

    [GeneratedRegex(@"\Av?(\d{1,5}\.\d{1,5}\.\d{1,5})\z")] private static partial Regex Tag();
    [GeneratedRegex(@"\Asha256:([0-9a-f]{64})\z", RegexOptions.IgnoreCase)] private static partial Regex Digest();

    /// La versión más nueva publicada, si es posterior a la actual. Los borradores y las versiones de prueba no cuentan.
    public static News Find(JsonElement releases, string current)
    {
        static string S(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
        static bool Is(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
        if (releases.ValueKind != JsonValueKind.Array) return null;
        var best = releases.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.Object && !Is(r, "draft") && !Is(r, "prerelease"))
            .Select(r => (r, tag: S(r, "tag_name"), m: Tag().Match(S(r, "tag_name")))).Where(x => x.m.Success)
            .Select(x => (x.r, x.tag, v: Version.Parse(x.m.Groups[1].Value))).OrderByDescending(x => x.v).FirstOrDefault();
        if (best.v == null || best.v <= Version.Parse(current)) return null;

        var (version, name) = (best.v.ToString(3), $"Vitrina-Setup-{best.v.ToString(3)}.exe");
        Updater.Asset setup = null;
        if (best.r.TryGetProperty("assets", out var l) && l.ValueKind == JsonValueKind.Array)
            foreach (var a in l.EnumerateArray().Where(a => a.ValueKind == JsonValueKind.Object && S(a, "name") == name))
                if (S(a, "browser_download_url") is var url && url == $"https://github.com/{Repo}/releases/download/{best.tag}/{name}"
                    && a.TryGetProperty("size", out var z) && z.TryGetInt64(out var size) && size is > 0 and <= MaxSize && Digest().Match(S(a, "digest")) is { Success: true } d)
                    setup = new(name, url, size, d.Groups[1].Value.ToLowerInvariant());
        return new(version, $"https://github.com/{Repo}/releases/tag/{best.tag}", setup);
    }

    public static async Task<News> Ask()
    {
#if PRUEBA
        // Solo en la variante de pruebas: la lista de versiones y el instalador se leen de la carpeta de datos
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(Path.GetDirectoryName(Log.File), "versiones.json")));
#else
        using var doc = await Recomps.Releases(Repo);
#endif
        return Find(doc.RootElement, Current);
    }

    static string Folder(string data) => Path.Combine(data, "update");

    /// Descarga el instalador y comprueba que es el que publica GitHub. Devuelve dónde está.
    public static async Task<string> Download(Updater.Asset setup, string data, Action<long> progress, CancellationToken stop)
    {
        Clean(data);
        var path = Path.Combine(Directory.CreateDirectory(Folder(data)).FullName, setup.Name);
#if PRUEBA
        using var local = File.OpenRead(Path.Combine(data, setup.Name));
        await Updater.Save(local, setup, path, progress, stop);
#else
        await Updater.Download(setup, path, progress, stop);
#endif
        return path;
    }

    public const string LogName = "instalar.log";
    static string Mark(string data) => Path.Combine(data, "actualizando.txt");

    /// Deja apuntado a qué versión se va, para saber al volver si ha salido bien.
    public static void Expect(string data, string version) => File.WriteAllText(Mark(data), version);

    /// Cómo terminó la última actualización. Null si no había ninguna a medias; solo se responde una vez.
    public static (string version, bool ok)? Outcome(string data, string current)
    {
        try
        {
            if (!File.Exists(Mark(data))) return null;
            var t = File.ReadAllText(Mark(data)).Trim();
            File.Delete(Mark(data));
            return Version.TryParse(t, out var v) ? (v.ToString(), Version.Parse(current) >= v) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// El instalador enseña su progreso, cierra Vitrina si sigue abierta y la vuelve a abrir al acabar, también si falla.
    public static void Run(string setup, string data)
    {
        using var p = Process.Start(new ProcessStartInfo(setup, $"/SILENT /SUPPRESSMSGBOXES /NORESTART /REABRIR=1 /LOG=\"{Path.Combine(data, LogName)}\"") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(setup) });
    }

    /// Quita el instalador de la vez anterior.
    public static void Clean(string data)
    {
        try { if (Directory.Exists(Folder(data))) Directory.Delete(Folder(data), true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // aún está terminando: se quita otro día
    }
}
