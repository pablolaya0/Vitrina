// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Informe para avisar de un fallo. Vitrina no lo envía: se enseña, el usuario lo copia y lo pega donde quiera.
/// Va a acabar en una página pública, así que ante la duda se quita de más.
public static partial class Report
{
    const int MaxLines = 80, MaxLog = 12_000;
    public const int MaxText = 40_000;

    [GeneratedRegex(@"\b(key|token|apikey|api_key|password|secret|code)=[^\s&'""]+", RegexOptions.IgnoreCase)] private static partial Regex Secret();
    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")] private static partial Regex Email();
    [GeneratedRegex(@"\b7656119\d{10}\b")] private static partial Regex SteamId();
    [GeneratedRegex(@"\b\d{1,3}(\.\d{1,3}){3}:\d+\b")] private static partial Regex Address();
    // Una ruta puede llevar espacios y apóstrofos: se quita hasta donde seguro que ha terminado
    [GeneratedRegex(@"((?<![A-Za-z])[A-Za-z]:[\\/]|\\\\|%\w+%\\).*?(?=: |['""»][\s.,;:)\]]|['""»]?$)", RegexOptions.Multiline)] private static partial Regex FullPath();
    [GeneratedRegex(@"\S*\\.*?(?=: |['""»][\s.,;:)\]]|['""»]?$)", RegexOptions.Multiline)] private static partial Regex PartPath();
    [GeneratedRegex(@"\.[A-Za-z0-9]{1,8}\z")] private static partial Regex Ext();
    [GeneratedRegex(@"\b(Imágenes de|appinfo) \d+")] private static partial Regex AppId();
    [GeneratedRegex(@"\b(Versiones de) \S+(?=: )|\S+/\S+(?= ya no está en GitHub)")] private static partial Regex RepoName();
    // Un juego que ya no está en la biblioteca no se puede reconocer por su nombre: se quita la línea entera
    [GeneratedRegex(@"(Metadatos de|SteamGridDB,) (?!<game>).*$", RegexOptions.Multiline)] private static partial Regex Unknown();

    /// Quita nombres de juegos, rutas, cuentas y claves.
    public static string Clean(string text, IEnumerable<string> names, IEnumerable<string> people)
    {
        text = text.Replace("\r", "");
        text = Secret().Replace(text, "$1=<hidden>");
        text = Email().Replace(text, "<email>");
        foreach (var n in names.Where(n => n?.Trim().Length >= 3).Select(n => n.Trim()).Distinct().OrderByDescending(n => n.Length))
            text = Word(n).Replace(text, "<game>");
        static string Path(Match m) => "<path>" + Ext().Match(m.Value).Value;
        text = FullPath().Replace(text, Path);
        text = PartPath().Replace(text, Path);
        text = Unknown().Replace(text, "$1 <game>: <hidden>");
        text = AppId().Replace(text, "$1 <id>");
        text = RepoName().Replace(text, m => (m.Groups[1].Success ? m.Groups[1].Value + " " : "") + "<repo>");
        text = SteamId().Replace(text, "<id>");
        text = Address().Replace(text, "<address>");
        foreach (var p in people.Where(p => p?.Length >= 2)) text = Word(p).Replace(text, "<user>");
        return text;
    }

    static Regex Word(string s) => new(@"(?<!\w)" + Regex.Escape(s) + @"(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// Lo último del registro, sin pasarse de largo.
    public static string Tail(string log)
    {
        var l = log.Replace("\r", "").TrimEnd('\n').Split('\n');
        var t = string.Join("\n", l.TakeLast(MaxLines));
        return t.Length > MaxLog ? "…" + t[^MaxLog..] : t;
    }

    static string Read(string file)
    {
        try { return File.Exists(file) ? File.ReadAllText(file) : ""; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; }
    }

    /// En inglés, para que lo entienda quien lo lea en GitHub. system: línea a línea, lo que describe el equipo.
    public static string Build(LibraryData data, Settings s, IEnumerable<string> system, string folder, bool installFailed)
    {
        var b = new StringBuilder();
        foreach (var l in system) b.AppendLine(l);
        b.AppendLine($"Look: {s.Theme}, blur {s.Blur}, refraction {s.Refraction}, controller {s.PadLayout}");
        var count = data.Games.GroupBy(g => g.Source ?? "?").OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}");
        b.AppendLine($"Games: {data.Games.Count} ({string.Join(", ", count)}), emulators: {data.Emulators.Count}");

        var names = data.Games.SelectMany(g => new[] { g.Name, g.Recomp, g.Repo }).Concat(data.Emulators.Select(e => e.Name))
            .Concat(Recomps.Catalog.SelectMany(k => new[] { k.Name, k.Game, k.Repo })).ToList();
        string[] people = [Environment.UserName, Environment.MachineName, Environment.UserDomainName];
        void Log(string title, string file)
        {
            var t = Tail(Clean(Read(Path.Combine(folder, file)), names, people)).Trim();
            b.AppendLine().AppendLine(title).AppendLine(t.Length == 0 ? "(empty)" : t);
        }
        Log("Error log:", "vitrina.log");
        if (installFailed) Log("Update log:", SelfUpdate.LogName);
        return b.ToString().Replace("\r", "").TrimEnd();
    }

    /// El formulario de GitHub con la versión puesta. El informe no viaja en la dirección.
    public static string Form(string version, Version windows) =>
        $"https://github.com/{SelfUpdate.Repo}/issues/new?template={(Lang.Current == "es" ? "3-fallo" : "1-bug")}.yml&version={Uri.EscapeDataString(version)}&windows={Uri.EscapeDataString(Windows(windows))}";

    public static string Windows(Version v) => $"Windows {(v.Build >= 22000 ? 11 : 10)} ({v.Build})";
}
