// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Vitrina.Tests;

static class LangTests
{
    static string Root([CallerFilePath] string f = null) => Path.GetDirectoryName(Path.GetDirectoryName(f));
    static string Slots(string s) => string.Join(",", Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Distinct().Order());

    [Test] static void Todos_los_textos_tienen_traduccion_y_ninguno_sobra()
    {
        var used = new HashSet<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(Root(), "ui"), "*.js"))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"\btx\('((?:[^'\\]|\\.)*)'")) used.Add(m.Groups[1].Value.Replace("\\'", "'"));
        foreach (var f in Directory.GetFiles(Path.Combine(Root(), "src"), "*.cs"))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"Lang\.T\(""((?:[^""\\]|\\.)*)""")) used.Add(m.Groups[1].Value);
        Check.True(used.Count > 300);
        Check.Equal("", string.Join(" | ", used.Except(Lang.Es.Keys)));
        Check.Equal("", string.Join(" | ", Lang.Es.Keys.Except(used)));
        Check.Equal("", string.Join(" | ", Lang.Es.Where(p => Slots(p.Key) != Slots(p.Value) || string.IsNullOrWhiteSpace(p.Value)).Select(p => p.Key)));
    }

    [Test] static void El_idioma_sigue_a_Windows_salvo_que_se_elija_otro()
    {
        Check.Equal("es", Lang.Resolve("auto", "es")); Check.Equal("es", Lang.Resolve(null, "es"));
        Check.Equal("en", Lang.Resolve("auto", "fr")); Check.Equal("en", Lang.Resolve("en", "es"));
        Check.Equal("es", Lang.Resolve("es", "en")); Check.Equal("en", Lang.Resolve("klingon", "de"));
    }

    [Test] static void Los_textos_se_traducen_con_sus_datos()
    {
        Check.Equal("Remove {1} games?", Lang.Translate("en", "Remove {0} games?", "{1}"));
        Check.Equal("¿Quitar 3 juegos?", Lang.Translate("es", "Remove {0} games?", 3));
        Check.Equal("Installed", Lang.Translate("en", "Installed~one")); Check.Equal("Instalado", Lang.Translate("es", "Installed~one"));
        Check.True(Lang.Translate("es", "{rom} is replaced with the game file.").StartsWith("{rom}"));
    }

    [Test] static void Restaurar_una_copia_no_cambia_el_idioma()
    {
        using var t = new Temp();
        var a = new Store(t.Path("a\\x")[..^2]); a.Settings.Language = "es"; a.Export(t.Path("c.zip"));
        var b = new Store(t.Path("b\\x")[..^2]); b.Settings.Language = "en"; b.Import(t.Path("c.zip"));
        Check.Equal("en", b.Settings.Language);
    }
}
