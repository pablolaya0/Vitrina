// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Idioma de la aplicación. Los textos se escriben en inglés en el código y ui/es.json da su traducción, también a la interfaz.
/// Si dos textos iguales en inglés se traducen distinto, se distinguen con «~»: "Installed~one" se muestra como "Installed".
public static partial class Lang
{
    public static readonly IReadOnlyDictionary<string, string> Es = Load();
    public static string Current { get; private set; } = "en";
    /// El del sistema, si Vitrina lo tiene; si no, inglés.
    public static string System => Resolve("auto", CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    [GeneratedRegex(@"\{(\d)\}")] private static partial Regex Slot();
    [GeneratedRegex(@"\A[a-zA-Z]{2}(-[a-zA-Z0-9]{2,8})*\z")] private static partial Regex Tag();

    static Dictionary<string, string> Load()
    {
        using var s = typeof(Lang).Assembly.GetManifestResourceStream("ui/es.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(s);
    }

    public static string Resolve(string choice, string system) => choice is "en" or "es" ? choice : system == "es" ? "es" : "en";
    public static void Set(string choice) => Current = Resolve(choice, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    public static string T(string text, params object[] args) => Translate(Current, text, args);
    public static string Translate(string lang, string text, params object[] args)
    {
        var s = lang == "es" && Es.TryGetValue(text, out var t) ? t : text.Split('~')[0];
        return Slot().Replace(s, m => int.Parse(m.Groups[1].Value) is var i && i < args.Length ? args[i]?.ToString() : m.Value);
    }

    /// Lo primero que carga la interfaz. Fechas y números siguen el formato regional de Windows cuando es del mismo idioma.
    public static string Script()
    {
        var c = CultureInfo.CurrentCulture;
        var loc = c.TwoLetterISOLanguageName == Current && Tag().IsMatch(c.Name) ? c.Name : Current;
        return $"'use strict';\nconst LANG = '{Current}', LOC = '{loc}', TEXTS = {(Current == "es" ? JsonSerializer.Serialize(Es) : "{}")};\n";
    }
}
