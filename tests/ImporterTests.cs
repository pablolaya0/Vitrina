// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Vitrina.Tests;

/// Cada tienda se prueba con archivos como los que deja su cliente, sin red ni registro.
static class ImporterTests
{
    static readonly ScanOptions All = new([], true, null), OnlyInstalled = new([], false, null);

    [Test] static void Vdf_con_escapes_comentarios_y_anidado()
    {
        var v = Vdf.Parse("// nota\n\"Raiz\" { \"ruta\" \"D:\\\\Juegos\" suelto 5 \"b\" { \"llave\" \"}\" } \"fin\" \"si\" }")["raiz"];
        Check.Equal(@"D:\Juegos", v.Str("ruta")); Check.Equal(5L, v.Num("suelto")); Check.Equal("}", v["b"].Str("llave")); Check.Equal("si", v.Str("fin"));
        Vdf.Parse("\"a\" { \"b\""); // incompleto: no debe colgarse ni fallar
    }

    static byte[] AppInfo(int version, params (uint id, string name, string type)[] apps)
    {
        var keys = new List<string>();
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        void Str(BinaryWriter b, string s) { b.Write(Encoding.UTF8.GetBytes(s)); b.Write((byte)0); }
        void Key(BinaryWriter b, byte type, string k) { b.Write(type); if (version < 0x29) { Str(b, k); return; } if (!keys.Contains(k)) keys.Add(k); b.Write(keys.IndexOf(k)); }
        w.Write(0x07564400 | version); w.Write(1);
        long slot = ms.Position; if (version == 0x29) w.Write(0L);
        foreach (var (id, name, type) in apps)
        {
            var body = new MemoryStream(); var b = new BinaryWriter(body);
            b.Write(new byte[4 + 4 + 8 + 20 + 4 + 20]);
            Key(b, 0, "appinfo"); Key(b, 2, "appid"); b.Write(id); Key(b, 0, "common");
            Key(b, 1, "name"); Str(b, name); Key(b, 1, "type"); Str(b, type);
            b.Write((byte)8); b.Write((byte)8); b.Write((byte)8);
            w.Write(id); w.Write((uint)body.Length); w.Write(body.ToArray());
        }
        w.Write(0u);
        if (version == 0x29) { long off = ms.Position; w.Write(keys.Count); keys.ForEach(k => Str(w, k)); ms.Position = slot; w.Write(off); }
        return ms.ToArray();
    }

    [Test] static async Task Steam_completo_con_dos_bibliotecas()
    {
        foreach (var version in new[] { 0x28, 0x29 })
        {
            using var t = new Temp();
            var second = t.Path(@"otro\x")[..^2];
            t.Write(@"steam\steamapps\libraryfolders.vdf", $"\"libraryfolders\" {{ \"0\" {{ \"path\" \"{t.Path("steam").Replace(@"\", @"\\")}\" }} \"1\" {{ \"path\" \"{second.Replace(@"\", @"\\")}\" }} }}");
            string Acf(int id, string n, int flags) => $"\"AppState\" {{ \"appid\" \"{id}\" \"name\" \"{n}\" \"StateFlags\" \"{flags}\" \"installdir\" \"{n}\" \"SizeOnDisk\" \"1000\" \"LastPlayed\" \"0\" }}";
            t.Write(@"steam\steamapps\appmanifest_10.acf", Acf(10, "Uno", 4)); t.Write(@"otro\steamapps\appmanifest_20.acf", Acf(20, "Dos", 1026));
            t.Write(@"steam\steamapps\appmanifest_228980.acf", Acf(228980, "Redist", 4)); t.Write(@"steam\steamapps\appmanifest_30.acf", Acf(30, "Proton", 4));
            t.Write(@"steam\config\loginusers.vdf", "\"users\" { \"76561197960265729\" { \"MostRecent\" \"0\" } \"76561197960265730\" { \"MostRecent\" \"1\" } }");
            t.Write(@"steam\userdata\2\config\localconfig.vdf", "\"UserLocalConfigStore\" { \"Software\" { \"Valve\" { \"Steam\" { \"apps\" { \"10\" { \"Playtime\" \"90\" \"LastPlayed\" \"1700000000\" } \"40\" { \"Playtime\" \"5\" } \"50\" { \"LastPlayed\" \"0\" } } } } } }");
            t.Write(@"steam\appcache\librarycache\10\abc\library_600x900.jpg", "x");
            File.WriteAllBytes(t.Path(@"steam\appcache\appinfo.vdf"), AppInfo(version, (10, "Uno", "game"), (20, "Dos", "Game"), (30, "Proton", "Tool"), (40, "Jugado y borrado", "Game")));

            var r = (await Importers.Steam(All, t.Path("steam"))).ToDictionary(f => f.Id);
            Check.Equal("10,20,40", string.Join(",", r.Keys.Order()));
            Check.Equal(5400L, r["10"].PlaySec); Check.Equal(1700000000L, r["10"].LastPlayed); Check.True(r["10"].Installed); Check.True(r["10"].Cover.EndsWith("library_600x900.jpg"));
            Check.False(r["20"].Installed, "a medio descargar"); Check.True(r["20"].Dir.StartsWith(second));
            Check.Equal("Jugado y borrado", r["40"].Name); Check.False(r["40"].Installed);
            Check.Equal(2, (await Importers.Steam(OnlyInstalled, t.Path("steam"))).Count);
        }
    }

    [Test] static async Task Sin_permiso_Steam_no_se_conecta()
    {
        using var t = new Temp();
        t.Write(@"steam\steamapps\appmanifest_10.acf", "\"AppState\" { \"appid\" \"10\" \"name\" \"Uno\" \"StateFlags\" \"4\" \"installdir\" \"Uno\" }");
        int before = Net.Requests; // sin appinfo.vdf, con permiso preguntaría los nombres a la tienda
        Check.Equal("Uno", (await Importers.Steam(All, t.Path("steam"))).Single().Name);
        Check.Equal(before, Net.Requests);
    }

    [Test] static void Epic_instalados_y_catalogo()
    {
        using var t = new Temp();
        string Item(string app, string main, string cat) => $$"""{"AppName":"{{app}}","MainGameAppName":"{{main}}","DisplayName":"{{app}} nombre","InstallLocation":"D:\\Epic\\{{app}}","LaunchExecutable":"bin/x.exe","CatalogNamespace":"ns","CatalogItemId":"it","InstallSize":77,"AppCategories":["public","{{cat}}"],"bIsIncompleteInstall":false}""";
        t.Write(@"Manifests\1.item", Item("Uno", "Uno", "games")); t.Write(@"Manifests\2.item", Item("DLC", "Uno", "games")); t.Write(@"Manifests\3.item", Item("Motor", "Motor", "engines"));
        var cat = """[{"id":"it","namespace":"ns","title":"Uno","description":"Desc","developer":"Dev","categories":[{"path":"games"}],"releaseInfo":[{"appId":"Uno"}],"keyImages":[{"type":"DieselGameBoxTall","url":"https://x/c.jpg"}]},{"id":"b","namespace":"n2","title":"Sin instalar","categories":[{"path":"games"}],"releaseInfo":[{"appId":"Dos"}]},{"id":"c","namespace":"n","title":"Extra","categories":[{"path":"games"},{"path":"addons"}],"releaseInfo":[{"appId":"Tres"}]}]""";
        t.Write(@"Catalog\catcache.bin", Convert.ToBase64String(Encoding.UTF8.GetBytes(cat)));
        var r = Importers.Epic(All, t.Dir).ToDictionary(f => f.Id);
        Check.Equal("Dos,Uno", string.Join(",", r.Keys.Order()));
        Check.Equal("com.epicgames.launcher://apps/ns%3Ait%3AUno?action=launch&silent=true", r["Uno"].Uri);
        Check.Equal("https://x/c.jpg", r["Uno"].Cover); Check.Equal(77L, r["Uno"].Size); Check.False(r["Dos"].Installed);
        var d = new LibraryData(); Library.Merge(d, [.. r.Values], "epic", null);
        Backup.Clean(d, new()); Check.False(d.Games.Any(g => g.NeedsReview), "lo que genera el importador es estándar");
        t.Write(@"Catalog\catcache.bin", "basura"); Check.Equal(1, Importers.Epic(All, t.Dir).Count);
    }

    /// Lanzador nuevo (0.139): diario de instalaciones y cachés en AppData\Local.
    [Test] static void Epic_lanzador_nuevo()
    {
        using var t = new Temp();
        string Dir(string n) { t.Write($@"juegos\{n}\bin\x.exe", ""); return t.Path($@"juegos\{n}"); }
        string Line(string id, string app, string item, string dir, string done = "true") => $$"""{"installationId":"{{id}}","complete":{{done}},"dir":{{JsonSerializer.Serialize(dir)}},"namespace":"ns","itemId":"{{item}}","artifactId":"{{app}}","launchExecutable":"bin/x.exe"}""";
        string Item(string id, string title, string cat, string main = "null", string os = "Windows") => $$$"""
            "{{{id}}}":{"item":{"id":"{{{id}}}","title":"{{{title}}}","description":"Desc","developer":"Dev","categories":[{"path":"{{{cat}}}"},{"path":"applications"}],"mainGameItem":{{{main}}},"releaseInfo":[{"platform":["{{{os}}}"]}],"keyImages":[{"type":"DieselGameBoxTall","url":"https://x/{{{id}}}.jpg"}]}}
            """;
        string Own(string app, string item) => $$"""{"appId":{"namespaceId":"ns","itemId":"{{item}}","appName":"{{app}}"},"title":"{{app}}","owned":true}""";
        t.Write("installations.jsonl", string.Join("\n", """{"version":1,"entries":0}""", Line("1", "Uno", "i1", Dir("uno"), "false"), Line("1", "Uno", "i1", Dir("uno")),
            Line("2", "Medias", "i2", Dir("medias")), Line("2", "Medias", "i2", Dir("medias"), "false"), Line("3", "Borrado", "i3", t.Path("no-existe")), Line("4", "Extra", "i4", Dir("extra")),
            Line("5", "SinFicha", "i9", Dir("sinficha")), """{"installationId":"6","compl"""));
        t.Write(@"cache\prod\catalog-cache.json", "{\"items\":{" + string.Join(",", Item("i1", "Juego uno", "games"), Item("i2", "A medias", "games"), Item("i3", "Borrado", "games"),
            Item("i4", "Extra", "addons", "{\"id\":\"i1\"}"), Item("i5", "Programa", "software"), Item("i6", "De móvil", "games", os: "Android")) + "}}");
        t.Write(@"cache\prod\account\abc\library-cache.json", "{\"items\":[" + string.Join(",", Own("Uno", "i1"), Own("Medias", "i2"), Own("Borrado", "i3"), Own("Extra", "i4"), Own("Programa", "i5"), Own("Movil", "i6"), Own("Raro", "i8")) + "]}");
        t.Write(@"cache\disk-size-cache.json", """{"entries":[{"app_id":{"appName":"Uno"},"bytes":77.0}]}""");

        t.Write(@"cache\prod\account\abc\playtime-cache.json", """{"items":[{"accountId":"abc","artifactId":"Uno","totalTime":494196},{"artifactId":"Borrado","totalTime":60},{"artifactId":"Motor","totalTime":9}]}""");
        t.Write("last-played.json", """{"abc":{"ns:i1:Uno":"2027-01-01T16:35:12.450650500+00:00","roto":"x"}}""");

        using var open = new FileStream(t.Path("installations.jsonl"), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite); // el lanzador lo tiene abierto
        var r = Importers.EpicV2(All, t.Dir, []).ToDictionary(f => f.Id);
        Check.Equal("Borrado,Medias,SinFicha,Uno", string.Join(",", r.Keys.Order()));
        Check.Equal("SinFicha,Uno", string.Join(",", r.Values.Where(g => g.Installed).Select(g => g.Id).Order()));
        Check.Equal("Juego uno", r["Uno"].Name); Check.Equal(77L, r["Uno"].Size); Check.Equal("https://x/i1.jpg", r["Uno"].Cover); Check.True(File.Exists(r["Uno"].Exe));
        Check.Equal("com.epicgames.launcher://apps/ns%3Ai1%3AUno?action=launch&silent=true", r["Uno"].Uri);
        Check.Equal(494196L, r["Uno"].PlaySec); Check.Equal(60L, r["Borrado"].PlaySec); Check.Equal(1798821312L, r["Uno"].LastPlayed);
        Check.Equal("SinFicha,Uno", string.Join(",", Importers.EpicV2(OnlyInstalled, t.Dir, []).Select(f => f.Id).Order()));
        var d = new LibraryData(); Library.Merge(d, [.. r.Values], "epic", null);
        Backup.Clean(d, new()); Check.False(d.Games.Any(g => g.NeedsReview), "lo que genera el importador es estándar");

        // Epic borra la caché de horas tras cada partida: lo ya sabido, más lo medido por Vitrina, no se pierde
        d.Games.Single(g => g.SourceId == "Uno").PlaytimeSec += 100; File.Delete(t.Path(@"cache\prod\account\abc\playtime-cache.json"));
        Library.Merge(d, Importers.EpicV2(All, t.Dir, []), "epic", null); Check.Equal(494296L, d.Games.Single(g => g.SourceId == "Uno").PlaytimeSec);

        // Sin diario ni cachés legibles queda lo que apunta Windows
        using var t2 = new Temp(); t2.Write(@"cache\prod\catalog-cache.json", "basura");
        var w = Importers.EpicV2(All, t2.Dir, [("ns:i1:Uno", "Uno de Windows", Dir("uno")), ("raro", "x", t.Dir), ("ns:i3:Borrado", "Borrado", t.Dir + @"\no-existe\nada")]).Single();
        Check.Equal("Uno de Windows", w.Name); Check.True(w.Installed);
        Check.Equal(0, Importers.EpicV2(All, t.Dir + @"\nada", []).Count);
    }

    [Test] static void Xbox_y_su_identificador_de_paquete()
    {
        Check.Equal("8wekyb3d8bbwe", Importers.PublisherHash("CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US"));
        using var t = new Temp();
        t.Write(@"Halo\Content\MicrosoftGame.config", """<Game><Identity Name="Halo.Game" Publisher="CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US"/><ExecutableList><Executable Name="h.exe" Id="Juego"/></ExecutableList><ShellVisuals DefaultDisplayName="Halo" PublisherDisplayName="ms-resource:x"/></Game>""");
        t.Write(@"Roto\Content\MicrosoftGame.config", "<no");
        var f = Importers.Xbox(t.Dir).Single();
        Check.Equal(@"shell:AppsFolder\Halo.Game_8wekyb3d8bbwe!Juego", f.Uri); Check.Equal("Halo", f.Name); Check.Equal(0, f.Publishers.Count);
    }

    [Test] static void Riot_e_itch()
    {
        using var t = new Temp();
        var dir = t.Path(@"VALORANT\live\x")[..^2].Replace('\\', '/');
        t.Write(@"riot\RiotClientInstalls.json", """{"rc_default":"C:/Riot Games/RiotClientServices.exe"}""");
        t.Write(@"riot\Metadata\valorant.live\valorant.live.product_settings.yaml", $"a: 1\nproduct_install_full_path: \"{dir}\"\n");
        t.Write(@"riot\Metadata\Riot Client.\x.product_settings.yaml", "");
        var r = Importers.Riot(t.Path("riot")).Single();
        Check.Equal("VALORANT", r.Name); Check.Equal("--launch-product=valorant --launch-patchline=live", r.Args);

        t.Write(@"itch\juego\Mi Juego.exe", "x"); t.Write(@"itch\juego\UnityCrashHandler64.exe", new string('x', 5000));
        using (var gz = new GZipStream(File.Create(t.Path(@"itch\juego\.itch\receipt.json.gz")), CompressionMode.Compress)) gz.Write("""{"game":{"id":7,"title":"Mi Juego"}}"""u8);
        var i = Importers.Itch(t.Path("itch")).Single();
        Check.Equal("7", i.Id); Check.True(i.Exe.EndsWith("Mi Juego.exe"));
    }

    [Test] static void Roms_y_carpetas()
    {
        using var t = new Temp();
        t.Write(@"roms\Zelda (Europe) [!].gba", ""); t.Write(@"roms\sub\Metroid_Fusion.GBA", ""); t.Write(@"roms\leeme.txt", "");
        var emu = new Emulator { Name = "E", RomDir = t.Path("roms"), Extensions = "*.gba, gb" };
        Check.Equal("Metroid Fusion,Zelda", string.Join(",", Importers.Roms(emu).Select(f => f.Name).Order()));
        emu.Extensions = ""; Check.UserError(() => Importers.Roms(emu));
        t.Write(@"juegos\Celeste\Celeste.exe", "x"); t.Write(@"juegos\Celeste\setup.exe", new string('x', 99)); t.Write(@"juegos\Docs\a.txt", "");
        Check.True(Importers.ScanFolder(t.Path("juegos")).Single().Exe.EndsWith("Celeste.exe"));
    }
}
