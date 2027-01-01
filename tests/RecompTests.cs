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
        Check.Equal("Viento", r["sw"].Recomp); Check.Equal("The Legend of Zelda: Breath of the Wild", r["sw"].Name); Check.Equal("savagewind.exe", Path.GetFileName(r["sw"].Exe)); Check.Equal("0.7.2-beta.1", r["sw"].Version);
        Check.Equal("0.6.0", r["DKB"].Version); Check.Equal("2.0.3", r["Dusklight-v2.0.3-win32-x86_64"].Version); Check.Equal("twilitrealm/dusklight", r["Dusklight-v2.0.3-win32-x86_64"].Id);
        Check.True(Importers.ScanFolder(t.Path("j")).Any(f => f.Name.EndsWith("Breath of the Wild") && f.Exe.EndsWith("savagewind.exe")), "también al añadir una carpeta");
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
        Check.Equal("recomp", g.Source); Check.Equal("Mario Kart World", g.Name); Check.Equal("Mario Kart World Recompiled", g.Recomp); Check.Equal(t.Path(@"j\mkw-recomp\mkw.exe"), g.Exe); Check.Equal(500L, g.PlaytimeSec); Check.Equal("nota", g.Notes);
        Check.Equal("https://github.com/adriadam10/mkw-recomp", g.Website); Check.Equal("manual", d.Games[1].Source);

        // Al actualizar el juego se olvida el aviso y se vuelve a preguntar
        g.Update = "v9"; g.UpdateChecked = 50; Scan(); Check.Equal("v9", g.Update);
        File.SetLastWriteTimeUtc(g.Exe, DateTime.UtcNow.AddDays(1)); Scan(); Check.Equal(null, g.Update); Check.Equal(0L, g.UpdateChecked);

        long now = 1_000_000; Check.True(Recomps.ShouldAsk(g, now)); g.UpdateChecked = now - 60; Check.False(Recomps.ShouldAsk(g, now)); g.UpdateChecked = 0; g.Repo = "x"; Check.False(Recomps.ShouldAsk(g, now));
        d.Games.RemoveAt(0); d.Ignored.Add("recomp:adriadam10/mkw-recomp"); Scan(); Check.Equal(1, d.Games.Count);
    }

    [Test] static void Ficha_del_juego_original()
    {
        foreach (var (a, b) in new[] { ("Sonic Unleashed Recompiled", "Sonic Unleashed"), ("Zelda 64: Recompiled", "Zelda 64"), ("LAS Recomp", "LAS"), ("Juego (PC Port)", "Juego"), ("Recomp", "Recomp"), ("Recompense", "Recompense") }) Check.Equal(b, Recomps.OriginalName(a));
        static Meta M(string page, out string es) => Recomps.ReadArticle(JsonDocument.Parse("{\"query\":{\"pages\":[" + page + "]}}").RootElement, out es);
        var m = M("""{"title":"X","description":"2006 video game","extract":"Una descripción suficientemente larga para servir de ficha.","langlinks":[{"lang":"es","title":"X (es)"}],"original":{"source":"https://upload.wikimedia.org/x.jpg"}}""", out var es);
        Check.Equal("2006", m.Released); Check.Equal("X (es)", es); Check.Equal("https://upload.wikimedia.org/x.jpg", m.Cover); Check.True(m.Description.StartsWith("Una"));
        Check.Equal(null, M("""{"title":"Starship","description":"SpaceX rocket","extract":"x"}""", out _)); Check.Equal(null, M("""{"title":"X","missing":true}""", out _));
        Check.Equal("Zelda es un juego (bueno).", Recomps.Tidy("Zelda (ゼルダの伝説（でんせつ）, Zeruda (no Densetsu)?) es un juego (bueno).\u200b")); Check.Equal("Uno (2006) es", Recomps.Tidy("Uno (2006) es")); Check.Equal("Uno (ゼ", Recomps.Tidy("Uno (ゼ"));
        Check.Equal(null, M("""{"description":"video game","original":{"source":"https://otro.example/x.jpg"}}""", out _).Cover);
    }

    [Test] static void Imagenes_de_SteamGridDB()
    {
        var pedido = new List<string>();
        Func<string, Task<JsonDocument>> Api(string buscar, string fondos) => p =>
        {
            pedido.Add(p);
            return Task.FromResult(p.StartsWith("search/") ? JsonDocument.Parse(buscar) : p.StartsWith("heroes/") ? JsonDocument.Parse(fondos)
                : p.Contains("styles=official") ? null : JsonDocument.Parse($$"""{"success":true,"data":[{"id":1,"url":"https://cdn2.steamgriddb.com/{{p.Split('/')[0]}}/a.png"}]}"""));
        };
        const string hay = """{"data":[{"id":5,"name":"The Legend of Zelda: Twilight Princess HD"},{"id":7,"name":"The Legend of Zelda - Twilight Princess"}]}""";
        var a = GridDb.Find("The Legend of Zelda: Twilight Princess", Api(hay, """{"data":[{"url":"https://malo.example/x.png"},{"url":"http://cdn2.steamgriddb.com/x.png"},{"url":"https://cdn2.steamgriddb.com/hero/b.png"}]}""")).Result;
        Check.Equal("https://cdn2.steamgriddb.com/hero/b.png", a.Hero); Check.Equal("https://cdn2.steamgriddb.com/grids/a.png", a.Cover); Check.Equal("https://cdn2.steamgriddb.com/logos/a.png", a.Logo);
        Check.True(pedido.Skip(1).All(p => p.Contains("/game/7?") && p.Contains("nsfw=false")));
        pedido.Clear(); Check.Equal(null, GridDb.Find("Mario Kart 64", Api(hay, "{}")).Result); Check.Equal(1, pedido.Count);
        Check.Equal(null, GridDb.Find("X", Api("""{"data":null}""", "{}")).Result);
    }

    [Test] static void Arte_sin_clave_para_los_recomps_conocidos()
    {
        Check.Equal("Donkey Kong Bananza", string.Join("|", Recomps.Games.Distinct().Where(n => !FreeArt.List.ContainsKey(n)))); // el único que no está
        Check.True(FreeArt.List.Keys.All(Recomps.Games.Contains));
        foreach (var u in FreeArt.List.Values.SelectMany(a => new[] { a.Logo, a.Snap }).Where(u => u != null)) Check.True(new Uri(u) is { Scheme: "https", Host: "upload.wikimedia.org" or "thumbnails.libretro.com" } x && x.AbsolutePath.EndsWith(".png"));
        Check.True(FreeArt.Of(new Game { Repo = "twilitrealm/dusklight", Name = "Otro nombre" }).Logo.Contains("Twilight%20Princess")); Check.Equal(null, FreeArt.Of(new Game { Repo = "a/b" })); Check.Equal(null, FreeArt.Of(new Game()));
        using var b = new System.Drawing.Bitmap(4, 1);
        b.SetPixel(0, 0, System.Drawing.Color.Black); b.SetPixel(1, 0, System.Drawing.Color.FromArgb(100, 0, 0)); b.SetPixel(2, 0, System.Drawing.Color.Transparent); b.SetPixel(3, 0, System.Drawing.Color.FromArgb(128, 20, 20, 20));
        using var ms = new MemoryStream(); b.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        using var r = new System.Drawing.Bitmap(new MemoryStream(MetadataService.Light(ms.ToArray())));
        Check.Equal(System.Drawing.Color.FromArgb(255, 255, 255).ToArgb(), r.GetPixel(0, 0).ToArgb()); Check.Equal(System.Drawing.Color.FromArgb(100, 0, 0).ToArgb(), r.GetPixel(1, 0).ToArgb());
        Check.Equal(0, r.GetPixel(2, 0).A); Check.True(r.GetPixel(3, 0) is { A: 128, R: > 200 });
        var rara = new byte[32]; Check.True(ReferenceEquals(rara, MetadataService.Light(rara)));
    }

    [Test] static void Las_cajas_apaisadas_se_ven_enteras()
    {
        static byte[] Png(int w, int h)
        {
            using var b = new System.Drawing.Bitmap(w, h); using var g = System.Drawing.Graphics.FromImage(b);
            g.Clear(System.Drawing.Color.Blue); g.FillRectangle(System.Drawing.Brushes.Red, 0, 0, 40, h); g.FillRectangle(System.Drawing.Brushes.Lime, w - 40, 0, 40, h);
            using var ms = new MemoryStream(); b.Save(ms, System.Drawing.Imaging.ImageFormat.Png); return ms.ToArray();
        }
        using var r = new System.Drawing.Bitmap(new MemoryStream(MetadataService.Portrait(Png(387, 270))));
        Check.Equal(600, r.Width); Check.Equal(900, r.Height);
        var a = r.GetPixel(30, 450); var z = r.GetPixel(569, 450);
        Check.True(a.R > 200 && a.G < 60); Check.True(z.G > 200 && z.R < 60); // se ven los dos extremos de la caja
        var alta = Png(267, 373); Check.True(ReferenceEquals(alta, MetadataService.Portrait(alta)));
        var rara = new byte[32]; Check.True(ReferenceEquals(rara, MetadataService.Portrait(rara)));
    }

    [Test] static void Anadir_un_recomp_suelto()
    {
        using var t = new Temp();
        t.Write(@"a\uno\soh.exe", "x"); t.Write(@"b\dos\2ship.exe", "x");
        var d = new LibraryData(); Library.Merge(d, Recomps.Scan([t.Path("a")]), "recomp", null);
        Check.Equal(1, Library.Merge(d, Recomps.Scan([], [t.Path(@"b\dos")]), "recomp", null, true).Count); // añadir uno no da por desinstalados los demás
        Check.True(d.Games.Count == 2 && d.Games.All(g => g.Installed));
        Library.Merge(d, Recomps.Scan([t.Path("a")], Recomps.Own(d.Games)), "recomp", null); Check.True(d.Games.All(g => g.Installed)); // y se sigue encontrando aunque esté en otro sitio
        Directory.Delete(t.Path(@"b\dos"), true); Library.Merge(d, Recomps.Scan([t.Path("a")], Recomps.Own(d.Games)), "recomp", null); Check.Equal(1, d.Games.Count(g => g.Installed));
        Check.Equal(t.Path("a"), Recomps.Home(d.Games)); Check.True(Recomps.Home([]).EndsWith(@"\Games"));
        Check.True(Recomps.Catalog.All(k => Recomps.ValidRepo(k.Repo) && k.Folder.Length > 0 && k.Folder.IndexOfAny(Path.GetInvalidFileNameChars()) < 0));
        Check.Equal("DKB Recomp|Mario Kart World Recompiled|Savage Wind|TotK Recomp", string.Join("|", Recomps.Catalog.Where(k => !k.Zip).Select(k => k.Name).Order()));
    }

    [Test] static void Carpetas_donde_se_busca()
    {
        var l = Recomps.Folders([new Game { InstallDir = @"D:\Cosas\Juego A", Exe = @"D:\Cosas\Juego A\a.exe" }, new Game { Exe = @"E:\x.exe" }, new Game { InstallDir = @"\\servidor\x\y" }, new Game { Source = "steam", InstallDir = @"D:\Steam\z" }]);
        Check.True(l.Contains(@"D:\Cosas")); Check.False(l.Any(x => x.Length < 4 || x.StartsWith(@"\\") || x.Contains("Steam")));
    }
}
