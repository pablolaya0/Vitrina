// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Vitrina.Tests;

static class BackupTests
{
    static readonly byte[] Png = [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, .. new byte[40]];

    static string Zip(Temp t, object library, params (string name, byte[] data)[] files)
    {
        var path = t.Path("copia.zip");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        void Add(string n, byte[] b) { using var s = zip.CreateEntry(n).Open(); s.Write(b); }
        if (library != null) Add("library.json", library as byte[] ?? JsonSerializer.SerializeToUtf8Bytes(library, Store.Json));
        foreach (var (n, d) in files) Add(n, d);
        return path;
    }
    static LibraryData Lib(params Game[] games) => new() { Games = [.. games] };
    static Game Steam(string id = "620") => new() { Source = "steam", SourceId = id, Name = "Portal 2", LaunchUri = "steam://rungameid/" + id };
    static Game Clean(Game g, LibraryData current = null) { var d = Lib(g); Backup.Clean(d, current ?? new()); return d.Games[0]; }

    [Test] static void Ida_y_vuelta_conserva_todo()
    {
        using var t = new Temp();
        var a = new Store(t.Path("a\\x")[..^2]);
        var g = new Game { Name = "Ñandú: «Edición»", Exe = @"C:\Juegos\n.exe", PreCommand = "echo hola", Notes = "nota", Favorite = true, PlaytimeSec = 3600 };
        g.Cover = MetadataService.SaveBytes(a.MediaDir, g.Id, "cover", Png);
        a.Data.Games.Add(g);
        a.Data.Sessions.Add(new() { GameId = g.Id, Start = 1000, Seconds = 3600 });
        a.Settings.Theme = "light";
        a.SteamKey = "secreta";
        a.Export(t.Path("c.zip"));

        a.Data.Games.Clear();
        var b = new Store(t.Path("b\\x")[..^2]);
        b.Import(t.Path("c.zip"));
        var r = b.Data.Games.Single();
        Check.Equal(g.Name, r.Name); Check.Equal("nota", r.Notes); Check.True(r.Favorite); Check.Equal(3600L, r.PlaytimeSec);
        Check.Equal(1, b.Data.Sessions.Count); Check.Equal("light", b.Settings.Theme);
        Check.True(File.Exists(Path.Combine(b.MediaDir, r.Cover)));
        Check.True(r.NeedsReview, "en otro equipo, un programa con comandos se revisa");
        Check.Equal(1, new Store(b.Dir).Data.Games.Count);
    }

    [Test] static void Las_claves_no_viajan_y_las_locales_se_conservan()
    {
        using var t = new Temp();
        var s = new Store(t.Path("a\\x")[..^2]) { SteamKey = "local", GridKey = "otra" };
        s.Data.Games.Add(Steam());
        s.Export(t.Path("c.zip"));
        using (var zip = ZipFile.OpenRead(t.Path("c.zip")))
        using (var r = new StreamReader(zip.GetEntry("settings.json").Open())) { var x = r.ReadToEnd(); Check.False(x.Contains("steamKey", StringComparison.OrdinalIgnoreCase) || x.Contains("gridKey", StringComparison.OrdinalIgnoreCase)); }
        s.Import(t.Path("c.zip"));
        Check.Equal("local", s.SteamKey); Check.Equal("otra", s.GridKey); Check.False(s.Settings.GridKeyProtected.Contains("otra"));
    }

    [Test] static void Lo_que_ya_estaba_igual_en_este_equipo_no_se_revisa()
    {
        var mine = new Game { Exe = @"C:\j\a.exe", PreCommand = "x" };
        Game Copy() => JsonSerializer.Deserialize<Game>(JsonSerializer.Serialize(mine, Store.Json), Store.Json);
        Check.False(Clean(Copy(), Lib(mine)).NeedsReview);
        var changed = Copy(); changed.PreCommand = "y";
        Check.True(Clean(changed, Lib(mine)).NeedsReview);
        mine.NeedsReview = true;
        Check.True(Clean(Copy(), Lib(mine)).NeedsReview, "algo pendiente no sirve de referencia");
    }

    [Test] static void Todo_lo_que_puede_ejecutar_algo_se_revisa()
    {
        Check.False(Clean(Steam()).NeedsReview);
        foreach (var change in new Action<Game>[]
        {
            g => g.PreCommand = "calc", g => g.PostCommand = "calc", g => g.RunAsAdmin = true, g => g.LaunchUri = null,
            g => g.LaunchUri = "ms-otra-cosa://x", g => g.LaunchUri = "steam://rungameid/620 -x", g => g.LaunchUri = "steam://rungameid/999",
            g => g.LaunchUri = "steam://rungameid/620\n", g => g.SourceId = "620/../1", g => g.InstallDir = @"\\equipo\c", g => g.Exe = "//equipo/c/x.exe", g => g.Source = "manual", g => g.Source = "gog",
        })
        {
            var g = Steam(); change(g);
            Check.True(Clean(g).NeedsReview, JsonSerializer.Serialize(g, Store.Json));
        }
        var lies = new Game { Exe = "x.exe", NeedsReview = false, CustomLaunch = false };
        Check.True(Clean(lies).NeedsReview);
    }

    [Test] static void El_emulador_bloquea_a_sus_juegos_hasta_aprobarlo()
    {
        var e = new Emulator { Name = "Emu", Exe = @"C:\e.exe" };
        var g = new Game { Source = "emulator", EmulatorId = e.Id, RomPath = @"C:\r.iso" };
        var d = Lib(g); d.Emulators.Add(e);
        Backup.Clean(d, new());
        Check.True(e.NeedsReview); Check.False(g.NeedsReview); Check.True(Library.Pending(d, g));
        Check.UserError(() => Library.RequireReviewed(d, g));
        Library.Approve(d, g);
        Library.RequireReviewed(d, g);
    }

    [Test] static void Identificadores_peligrosos_se_sustituyen()
    {
        foreach (var id in new[] { @"..\..\Documents", "", null, "../x", new string('a', 31), new string('A', 32), new string('a', 32) + "\n", "\" onload=\"x" })
        {
            var g = Steam(); g.Id = id; g.Cover = id + "/cover-1.png";
            g = Clean(g);
            Check.True(Guid.TryParseExact(g.Id, "N", out _)); Check.Equal(null, g.Cover);
        }
        Game a = Steam(), b = Steam("400"); b.Id = a.Id;
        var d = Lib(a, b); Backup.Clean(d, new());
        Check.True(a.Id != b.Id, "duplicados");
    }

    [Test] static void Solo_se_extraen_imagenes_reales_y_en_su_sitio()
    {
        using var t = new Temp();
        var g = Steam();
        g.Cover = g.Id + "/cover-1.png"; g.Hero = g.Id + "/hero-1.png"; g.Logo = g.Id + "/../../logo-1.png";
        var zip = Zip(t, Lib(g), ("media/" + g.Id + "/cover-1.png", Png), ("media/" + g.Id + "/hero-1.png", Encoding.ASCII.GetBytes("MZ esto es un programa disfrazado")),
            ("media/../../fuera.png", Png), ("../fuera.png", Png), ("media/" + g.Id + "/extra.exe", Png), ("webview/x.png", Png));
        var s = new Store(t.Path("datos\\x")[..^2]);
        s.Import(zip);
        var files = Directory.GetFiles(t.Dir, "*.png", SearchOption.AllDirectories);
        Check.Equal(1, files.Length); Check.True(files[0].EndsWith(@"datos\media\" + g.Id + @"\cover-1.png"));
        Check.Equal(0, Directory.GetFiles(t.Dir, "*.exe", SearchOption.AllDirectories).Length);
        Check.Equal(null, s.Data.Games[0].Logo);
    }

    [Test] static void Una_copia_rota_no_toca_la_biblioteca()
    {
        using var t = new Temp();
        var s = new Store(t.Path("datos\\x")[..^2]); s.Data.Games.Add(Steam()); s.Flush();
        foreach (var lib in new object[] { null, Encoding.UTF8.GetBytes("{ roto"), Encoding.UTF8.GetBytes("null"), Encoding.UTF8.GetBytes("{\"games\":null}") })
        {
            File.Delete(t.Path("copia.zip"));
            Zip(t, lib);
            Check.UserError(() => s.Import(t.Path("copia.zip")));
        }
        Check.UserError(() => s.Import(t.Write("no.zip", "esto no es un zip")));
        Check.Equal(1, s.Data.Games.Count); Check.Equal(1, new Store(s.Dir).Data.Games.Count);
    }

    [Test] static void Imagenes_gigantes_se_rechazan()
    {
        using var t = new Temp();
        var g = Steam(); g.Cover = g.Id + "/cover-1.png";
        Check.UserError(() => new Store(t.Path("d\\x")[..^2]).Import(Zip(t, Lib(g), ("media/" + g.Cover, new byte[41 << 20]))));
    }

    [Test] static void Datos_nulos_o_absurdos_se_corrigen()
    {
        using var t = new Temp();
        var id = new string('a', 32);
        var zip = Zip(t, Encoding.UTF8.GetBytes($$"""{"games":[null,{"id":"{{id}}","name":null,"genres":null,"categories":[null,"A"],"playtimeSec":-5}],"sessions":[null,{"gameId":"otro","seconds":9},{"gameId":"{{id}}","seconds":7}],"emulators":null}"""),
            ("settings.json", Encoding.UTF8.GetBytes("""{"accent":"red;}","blur":9999,"theme":"x","padLayout":"<b>","disabledSources":null}""")));
        var s = new Store(t.Path("d\\x")[..^2]); s.Import(zip);
        var g = s.Data.Games.Single();
        Check.Equal("Untitled", g.Name); Check.Equal(0, g.Genres.Count); Check.Equal("A", g.Categories.Single()); Check.Equal(0L, g.PlaytimeSec);
        Check.Equal(1, s.Data.Sessions.Count); Check.Equal("#b8a9f6", s.Settings.Accent); Check.Equal(30, s.Settings.Blur); Check.Equal("dark", s.Settings.Theme); Check.Equal("auto", s.Settings.PadLayout);
    }
}
