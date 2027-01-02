// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace Vitrina.Tests;

static class RomTests
{
    [Test] static void Sabe_de_que_consola_es_cada_juego()
    {
        static string S(string platform, string rom, string args = "", string name = "") => string.Join("|", Roms.Systems(new Emulator { Platform = platform, Args = args, Name = name }, rom));
        Check.Equal("Nintendo - Game Boy Advance", S("", @"C:\x\a.gba")); Check.Equal("Nintendo - Game Boy Color|Nintendo - Game Boy|Nintendo - Game Boy", S("Game Boy Advance", @"C:\x\a.gbc") + "|" + S("", @"C:\x\a.gb"));
        Check.Equal("Sony - PlayStation", S("PlayStation", @"C:\x\a.iso")); Check.Equal("Sony - PlayStation 2", S("PlayStation 2", @"C:\x\a.iso")); Check.Equal("Sony - PlayStation Portable", S("PSP", @"C:\x\a.iso"));
        Check.Equal("Sony - PlayStation 3", S("PlayStation 3", @"C:\x\a.bin")); Check.Equal("Nintendo - Wii U", S("Wii U", @"C:\x\a.iso")); Check.Equal("Nintendo - Wii", S("Wii", @"C:\x\a.iso"));
        Check.Equal("Nintendo - Super Nintendo Entertainment System", S("", @"C:\roms\SNES\acción\a.zip")); Check.Equal("Nintendo - Nintendo Entertainment System", S("", @"C:\roms\NES\a.zip")); Check.Equal("Sony - PlayStation", S("", @"C:\roms\psx\a.cue"));
        Check.Equal("Nintendo - Super Nintendo Entertainment System", S("Super Nintendo", @"C:\x\a.zip")); Check.Equal("Nintendo - Super Nintendo Entertainment System", S("", @"C:\x\a.zip", @"-L ""cores\snes9x_libretro.dll"" ""{rom}"""));
        Check.Equal("Nintendo - GameCube|Nintendo - Wii", S("GameCube y Wii", @"C:\no-existe\a.iso")); Check.Equal("", S("Nintendo Switch", @"C:\x\a.nsp")); Check.Equal("", S("", null));
    }

    [Test] static void El_disco_dice_si_es_de_GameCube_o_de_Wii()
    {
        using var t = new Temp(); var e = new Emulator { Platform = "GameCube and Wii" };
        string Rom(string name, int at, params byte[] magic) { var b = new byte[0x9000]; magic.CopyTo(b, at); var f = t.Path(name); File.WriteAllBytes(f, b); return f; }
        Check.Equal("Nintendo - GameCube", string.Join("|", Roms.Systems(e, Rom("a.rvz", 0x58 + 0x1C, 0xC2, 0x33, 0x9F, 0x3D))));
        Check.Equal("Nintendo - Wii", string.Join("|", Roms.Systems(e, Rom("b.iso", 0x18, 0x5D, 0x1C, 0x9E, 0xA3))));
        Check.Equal(2, Roms.Systems(e, Rom("c.iso", 0)).Count); Check.Equal(2, Roms.Systems(e, t.Write("d.iso", "corto")).Count);
    }

    [Test] static void Ordena_el_nombre_del_archivo()
    {
        foreach (var (a, b) in new[] { ("Legend of Zelda, The - Twilight Princess (USA)", "The Legend of Zelda: Twilight Princess"), ("Pokemon - Ruby Version (USA, Europe)", "Pokémon Ruby Version"), ("Final Fantasy VII (Spain) (Disc 1)", "Final Fantasy VII"), ("Kirby _ The Amazing Mirror", "Kirby & The Amazing Mirror"), ("Simpsons, The", "The Simpsons"), ("Metroid Prime", "Metroid Prime"), ("Un, dos, tres", "Un, dos, tres") })
            Check.Equal(b, Roms.Title(a));
        Check.Equal("(solo)", Roms.FileTitle(@"C:\x\(solo).iso"));
    }

    [Test] static void Encuentra_el_juego_y_nunca_otro()
    {
        var x = new Roms.Index(["Legend of Zelda, The - Twilight Princess (USA)", "Legend of Zelda, The - Twilight Princess (Europe) (En,Fr)", "Legend of Zelda, The - Ocarina of Time (USA)", "Pokemon - FireRed Version (USA)", "Final Fantasy VII (USA) (Disc 1)",
            "Final Fantasy VIII (USA)", "Metal Gear Solid 2 (USA)", "Sonic Adventure 2 - Battle (USA)", "Mario Party (USA)", "Mario Party (Beta) (Europe)", "Uno - Gran Final (USA)", "Dos - Gran Final (USA)", "Majora's Mask (USA)"]);
        foreach (var n in new[] { "The Legend of Zelda: Twilight Princess", "Zelda Twilight Princess", "legend of zelda twilight princess" }) Check.True(x.Find(n).Contains("Twilight"), n);
        Check.Equal("Legend of Zelda, The - Twilight Princess (USA)", x.Find("Zelda Twilight Princess", "Zelda (USA)")); Check.Equal(2, x.All("Zelda Twilight Princess").Count);
        Check.True(x.Find("Pokémon Fire Red").Contains("FireRed")); Check.Equal("Final Fantasy VII (USA) (Disc 1)", x.Find("Final Fantasy 7")); Check.Equal("Mario Party (USA)", x.Find("Mario Party")); Check.Equal("Majora's Mask (USA)", x.Find("Majoras Mask"));
        foreach (var n in new[] { "Metal Gear Solid", "Sonic Adventure", "Sonic Battle", "Final Fantasy", "Final Fantasy IX", "Zelda", "Gran Final", "", "¿?" }) Check.Equal(null, x.Find(n), n);
    }

    [Test] static void Distingue_un_juego_de_lo_que_lo_rodea()
    {
        foreach (var s in new[] { "2000 video game", "2002 video games", "2016 mobile game", "1998 video game developed by Rare", "2026 video game remake" }) Check.True(Recomps.IsGame(s), s);
        foreach (var s in new[] { null, "", "City in Spain", "Video game series", "Video game franchise", "Video game music track by Koji Kondo", "Video game character", "Japanese video game producer", "Home video game console", "Video game developer", "American video game company" }) Check.False(Recomps.IsGame(s), s);
    }

    [Test] static void Con_otro_nombre_solo_se_cambia_lo_que_puso_Vitrina()
    {
        Game New() { var g = new Game { Source = "manual", Name = "Uno", Description = "de Steam", Genres = ["Acción"], Developers = ["Estudio"], ReleaseDate = "1998", Cover = "a/cover-1.jpg", Hero = "a/hero-1.jpg", Logo = "a/logo-1.png", AutoArt = ["a/cover-1.jpg", "a/hero-1.jpg"], SteamAppId = "70", Searched = "" }; g.AutoText = Bridge.TextOf(g); return g; }
        var x = New(); x.Description = "mis notas"; x.Hero = "a/hero-2.jpg"; Bridge.Fresh(x);
        Check.Equal("mis notas", x.Description); Check.Equal("a/hero-2.jpg", x.Hero); Check.Equal("a/logo-1.png", x.Logo); // lo del usuario
        Check.Equal(null, x.Cover); Check.Equal(0, x.Genres.Count + x.Developers.Count); Check.Equal(null, x.ReleaseDate); Check.Equal(null, x.SteamAppId);
        var y = New(); y.Searched = "Uno"; Bridge.Fresh(y); Check.Equal("de Steam", y.Description); Check.Equal("a/cover-1.jpg", y.Cover); // no ha cambiado de nombre
        var z = New(); z.AutoText = null; z.AutoArt = null; Bridge.Fresh(z); Check.Equal("de Steam", z.Description); Check.Equal("a/cover-1.jpg", z.Cover); // de antes, sin apuntar: se respeta
    }

    [Test] static void Un_logotipo_no_hace_de_caratula()
    {
        static string P(string cover, string text) { var m = new Meta { Cover = cover }; Roms.Picture(m, text); return (m.Cover ?? "-") + " " + (m.Logo ?? "-"); }
        const string at = "https://en.wikipedia.org/wiki/Special:FilePath/", box = "https://upload.wikimedia.org/wikipedia/en/4/44/Caja.png";
        Check.Equal(box + " -", P(box, "| image = Otra.png")); Check.Equal("- " + at + "LoL_2019.svg?width=960", P("https://upload.wikimedia.org/wikipedia/commons/d/d8/LoL_2019.svg?x=1", null));
        Check.Equal("- " + at + "Minecraft_Logo_%28hq%29.png?width=960", P(null, "{{Infobox video game\n| title = M\n| image = Minecraft Logo (hq).png\n}}")); Check.Equal("- " + at + "FortniteLogo.svg?width=960", P(null, "| image   = [[File:FortniteLogo.svg|200px]]"));
        Check.Equal(at + "Caja_art.jpg?width=960 -", P(null, "| image = Caja art.jpg")); Check.Equal("- -", P(null, "| image = <!-- nada -->")); Check.Equal("- -", P(null, null));
    }

    [Test] static async Task Un_recomp_desconocido_se_busca_por_su_nombre_completo()
    {
        using var t = new Temp(); var asked = new List<string>();
        Task<string> Get(string u) { asked.Add(u); return Task.FromResult(u.Contains("3DS") ? "<a href=\"Legend%20of%20Zelda%2C%20The%20-%20Majora%27s%20Mask%203D%20%28USA%29.png\">x</a>" : "<a href=\"Mario%20Party%20%28USA%29.png\">x</a>"); }
        var a = await new Roms.Thumbnails(t.Path("c"), Get).Find(Roms.Recompiled, "The Legend of Zelda: Majora's Mask 3D", null, true);
        Check.Equal("The Legend of Zelda: Majora's Mask 3D", a.Title); Check.Equal(4, asked.Count); // de las demás consolas solo se miran las carátulas
        Check.Equal(null, await new Roms.Thumbnails(t.Path("c"), Get).Find(Roms.Recompiled, "Zelda Mask 3D", null, true)); // sin saber la consola, nada de parecidos
    }

    [Test] static async Task Las_listas_se_piden_una_vez_al_mes()
    {
        using var t = new Temp(); var asked = 0;
        Task<string> Get(string u)
        {
            asked++; Check.True(u.StartsWith("https://thumbnails.libretro.com/Nintendo%20-%20Nintendo%2064/Named_"));
            if (u.Contains("Logos")) throw new HttpRequestException("", null, System.Net.HttpStatusCode.NotFound);
            return Task.FromResult("<a href=\"../\">../</a><a href=\"Tom%20%26%20Jerry%27s%20%28USA%29.png\">x</a><a href=\"otra/\">x</a>");
        }
        var a = await new Roms.Thumbnails(t.Path("c"), Get).Find(["Nintendo - Nintendo 64"], "Tom & Jerrys", "");
        Check.Equal("https://thumbnails.libretro.com/Nintendo%20-%20Nintendo%2064/Named_Boxarts/Tom%20%26%20Jerry%27s%20%28USA%29.png", a.Covers.Single()); Check.Equal(0, a.Logos.Count); Check.Equal(1, a.Snaps.Count); Check.Equal(3, asked);
        Check.Equal(null, await new Roms.Thumbnails(t.Path("c"), Get).Find(["Nintendo - Nintendo 64"], "Otro juego", "")); Check.Equal(3, asked);
    }

    [Test] static async Task Junta_la_ficha_de_Wikipedia_y_Wikidata()
    {
        var long_ = new string('x', 50); var urls = new List<string>();
        Task<JsonDocument> Ask(string u)
        {
            urls.Add(u);
            return Task.FromResult(JsonDocument.Parse(u.Contains("en.wikipedia") ? $$$"""
                {"query":{"redirects":[{"from":"Uno","to":"Uno (saga)"}],"pages":[{"title":"Uno (saga)","description":"Video game series","extract":"{{{long_}}}"},
                {"title":"Uno (video game)","description":"1998 video game","extract":"{{{long_}}}","pageprops":{"wikibase_item":"Q1"}},{"title":"Dos","description":"City in Spain","extract":"{{{long_}}}"},{"title":"Tres","missing":true}]}}
                """ : u.Contains("props=claims") ? """
                {"entities":{"Q1":{"claims":{"P178":[{"rank":"normal","mainsnak":{"datavalue":{"value":{"id":"Q2"}}}},{"rank":"deprecated","mainsnak":{"datavalue":{"value":{"id":"Q9"}}}}],"P123":[{"mainsnak":{"snaktype":"novalue"}}],"P136":[{"mainsnak":{"datavalue":{"value":{"id":"Q3"}}}}],
                "P577":[{"mainsnak":{"datavalue":{"value":{"time":"+1999-02-01T00:00:00Z","precision":11}}}},{"mainsnak":{"datavalue":{"value":{"time":"+1998-00-00T00:00:00Z","precision":9}}}},{"mainsnak":{"datavalue":{"value":{"time":"+1998-11-21T00:00:00Z","precision":11}}}}]}}}}
                """ : """{"entities":{"Q2":{"labels":{"en":{"value":"Estudio"}}},"Q3":{"labels":{"en":{"value":"role-playing video game"}}}}}"""));
        }
        var r = await Roms.Sheets(["Uno", "Dos", "Tres"], Ask);
        Check.Equal("Uno", string.Join("|", r.Keys)); var m = r["Uno"]; // la saga y la ciudad no valen
        Check.Equal("Estudio", string.Join("|", m.Developers)); Check.Equal(0, m.Publishers.Count); Check.Equal("Role-playing", string.Join("|", m.Genres)); Check.Equal("1998-11-21", m.Released);
        Check.Equal(3, urls.Count); Check.Equal("Acción y aventura", Roms.Genre("videojuego de acción y aventura"));
    }
}
