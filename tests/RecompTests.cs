// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace Vitrina.Tests;

static class RecompTests
{
    [Test] static void Se_detectan_por_su_archivo_o_por_su_ejecutable()
    {
        using var t = new Temp();
        t.Write(@"j\sw\recomplauncher.json", """{"name":"Viento","repo":"Revivedx/SavageWindRecomp","start":{"program":["otro.AppImage","savagewind.exe"]},}""");
        t.Write(@"j\sw\savagewind.exe", ""); t.Write(@"j\sw\configurar.exe", "xxxx"); t.Write(@"j\sw\sw-manifest.txt", "manifest 1\nversion 0.7.2-beta.1\n");
        t.Write(@"j\DKB\dkb.exe", ""); t.Write(@"j\DKB\dkb_xlate.exe", "xx"); t.Write(@"j\DKB\dkb-install.json", """{"a":{"release": "0.6.0+3dacca73"}}""");
        t.Write(@"j\Dusklight-v2.0.3-win32-x86_64\dusklight.exe", "");
        t.Write(@"j\normal\juego.exe", ""); t.Write(@"j\falso\starship.exe", ""); t.Write(@"j\roto\recomplauncher.json", "{"); t.Write(@"j\roto\juego.exe", "");
        var r = Recomps.Scan([t.Path("j"), t.Path("no-existe")]).ToDictionary(f => Path.GetFileName(f.Dir));
        Check.Equal("DKB,Dusklight-v2.0.3-win32-x86_64,sw", string.Join(",", r.Keys.Order()));
        Check.Equal("Viento", r["sw"].Name); Check.Equal("savagewind.exe", Path.GetFileName(r["sw"].Exe)); Check.Equal("0.7.2-beta.1", r["sw"].Version);
        Check.Equal("0.6.0", r["DKB"].Version); Check.Equal("2.0.3", r["Dusklight-v2.0.3-win32-x86_64"].Version); Check.Equal("twilitrealm/dusklight", r["Dusklight-v2.0.3-win32-x86_64"].Id);
        Check.True(Importers.ScanFolder(t.Path("j")).Any(f => f.Name == "Viento" && f.Exe.EndsWith("savagewind.exe")), "también al añadir una carpeta");
    }

    [Test] static void El_archivo_no_puede_salirse_de_su_carpeta_ni_colar_direcciones()
    {
        using var t = new Temp();
        t.Write("fuera.exe", ""); t.Write(@"j\x\juego.exe", ""); t.Write(@"j\x\script.bat", "");
        foreach (var p in new[] { @"..\\..\\fuera.exe", "../../fuera.exe", t.Path("fuera.exe").Replace(@"\", @"\\"), "script.bat", @"\\\\servidor\\x.exe", "{data}/x.exe", "" })
        {
            t.Write(@"j\x\recomplauncher.json", $$"""{"name":"X","repo":"https://malo.example/a/b","start":{"program":"{{p}}"} }""");
            var f = Recomps.Detect(t.Path(@"j\x"));
            Check.Equal("juego.exe", Path.GetFileName(f.Exe), p); Check.Equal(null, f.Repo);
        }
        Check.True(Recomps.ValidRepo("a-b/c.d_e")); foreach (var m in new[] { null, "a", "a/b/c", "a/..", "../b", "a/b?x", "a b/c", "a/b\n" }) Check.False(Recomps.ValidRepo(m), m);
    }

    [Test] static void Versiones_nuevas()
    {
        int C(string a, string b) => Math.Sign(Recomps.Compare(a, b) ?? 99);
        Check.Equal(1, C("v2.0.4", "2.0.3.0")); Check.Equal(0, C("v2.0.3", "2.0.3.0")); Check.Equal(1, C("0.1.30", "0.1.4")); Check.Equal(-1, C("1.0", "1.0.1"));
        Check.Equal(1, C("v0.7.3-beta.1", "0.7.2-beta.1")); Check.Equal(1, C("1.0", "1.0-rc2")); Check.Equal(1, C("1.0-beta.10", "1.0-beta.9")); Check.Equal(null, Recomps.Compare("nightly", "1.0"));
        static (string tag, long at)? L(string json) => Recomps.Latest(JsonDocument.Parse(json).RootElement);
        static string R(string tag, string at, string pre = "false", string draft = "false") => $$"""{"tag_name":"{{tag}}","published_at":"{{at}}","prerelease":{{pre}},"draft":{{draft}}}""";
        Check.Equal("v0.5", L($"[{R("v0.6-rc1", "2027-01-02T00:00:00Z", "true")},{R("v0.4.9", "2027-01-01T00:00:00Z")},{R("v0.5", "2026-12-01T00:00:00Z")},{R("v9", "2027-01-03T00:00:00Z", draft: "true")}]")?.tag);
        Check.Equal("v0.7.3-beta.1", L($"[{R("nightly", "2027-01-02T00:00:00Z", "true")},{R("v0.7.3-beta.1", "2026-12-27T00:00:00Z", "true")}]")?.tag);
        Check.Equal(null, L("[]")); Check.Equal(null, L("""{"message":"Not Found"}"""));
        Check.True(Recomps.IsNewer(("v2", 0), "1.9", 0)); Check.False(Recomps.IsNewer(("v2", 999999999), "2.0", 5));
        Check.True(Recomps.IsNewer(("v2", 1000000), null, 500000)); Check.False(Recomps.IsNewer(("v2", 500000 + 3600), null, 500000)); Check.False(Recomps.IsNewer(("v2", 1000000), null, 0));
    }

    [Test] static void Los_anadidos_a_mano_se_convierten_sin_perder_nada()
    {
        using var t = new Temp();
        t.Write(@"j\mkw-recomp\mkw.exe", ""); t.Write(@"j\mkw-recomp\mkw.ini", ""); t.Write(@"j\mkw-recomp\update\new\mkw.exe", "");
        var d = new LibraryData();
        d.Games.Add(new Game { Id = "a", Name = "mkw-recomp", Exe = t.Path(@"j\mkw-recomp\update\new\mkw.exe"), InstallDir = t.Path(@"j\mkw-recomp\update\new"), PlaytimeSec = 500, Notes = "nota", Installed = true });
        d.Games.Add(new Game { Id = "b", Name = "Otro", Exe = t.Path(@"j\mkw-recomp-2\x.exe"), Installed = true });
        void Scan() => Library.Merge(d, Recomps.Scan([t.Path("j")]), "recomp", null);
        Scan(); Scan();
        Check.Equal(2, d.Games.Count); var g = d.Games[0];
        Check.Equal("recomp", g.Source); Check.Equal("Mario Kart World Recompiled", g.Name); Check.Equal(t.Path(@"j\mkw-recomp\mkw.exe"), g.Exe); Check.Equal(500L, g.PlaytimeSec); Check.Equal("nota", g.Notes);
        Check.Equal("https://github.com/adriadam10/mkw-recomp", g.Website); Check.Equal("manual", d.Games[1].Source);

        // Al actualizar el juego se olvida el aviso y se vuelve a preguntar
        g.Update = "v9"; g.UpdateChecked = 50; Scan(); Check.Equal("v9", g.Update);
        File.SetLastWriteTimeUtc(g.Exe, DateTime.UtcNow.AddDays(1)); Scan(); Check.Equal(null, g.Update); Check.Equal(0L, g.UpdateChecked);

        long now = 1_000_000; Check.True(Recomps.ShouldAsk(g, now)); g.UpdateChecked = now - 60; Check.False(Recomps.ShouldAsk(g, now)); g.UpdateChecked = 0; g.Repo = "x"; Check.False(Recomps.ShouldAsk(g, now));
        d.Games.RemoveAt(0); d.Ignored.Add("recomp:adriadam10/mkw-recomp"); Scan(); Check.Equal(1, d.Games.Count);
    }

    [Test] static void Carpetas_donde_se_busca()
    {
        var l = Recomps.Folders([new Game { InstallDir = @"D:\Cosas\Juego A", Exe = @"D:\Cosas\Juego A\a.exe" }, new Game { Exe = @"E:\x.exe" }, new Game { InstallDir = @"\\servidor\x\y" }, new Game { Source = "steam", InstallDir = @"D:\Steam\z" }]);
        Check.True(l.Contains(@"D:\Cosas")); Check.False(l.Any(x => x.Length < 4 || x.StartsWith(@"\\") || x.Contains("Steam")));
    }
}
