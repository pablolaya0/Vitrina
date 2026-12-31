// Vitrina - Copyright (C) 2026 los autores de Vitrina
// SPDX-License-Identifier: GPL-3.0-only

namespace Vitrina.Tests;

static class LibraryTests
{
    static Found F(string id, string name = "Juego") => new() { Source = "steam", Id = id, Name = name, Uri = "steam://rungameid/" + id, Installed = true };

    [Test] static void Importar_dos_veces_no_duplica()
    {
        var d = new LibraryData();
        Check.Equal(2, Library.Merge(d, [F("1"), F("2")], "steam", null).Count);
        Check.Equal(0, Library.Merge(d, [F("1"), F("2")], "steam", null).Count);
        Check.Equal(2, d.Games.Count);
    }

    [Test] static void Respeta_lo_que_edito_el_usuario()
    {
        var d = new LibraryData();
        Library.Merge(d, [F("1")], "steam", null);
        var g = d.Games[0]; g.Name = "Mi nombre"; g.PlaytimeSec = 500; g.CustomLaunch = true; g.LaunchUri = null; g.Exe = "mio.exe";
        var f = F("1"); f.PlaySec = 100;
        Library.Merge(d, [f], "steam", null);
        Check.Equal("Mi nombre", g.Name); Check.Equal(500L, g.PlaytimeSec); Check.Equal("mio.exe", g.Exe); Check.Equal(null, g.LaunchUri);
        f.PlaySec = 900; Library.Merge(d, [f], "steam", null);
        Check.Equal(900L, g.PlaytimeSec);
    }

    [Test] static void Los_quitados_no_vuelven_y_los_desinstalados_se_marcan()
    {
        var d = new LibraryData { Ignored = ["steam:2"] };
        Library.Merge(d, [F("1"), F("2")], "steam", null);
        Check.Equal(1, d.Games.Count);
        d.Games.Add(new Game { Source = "gog", SourceId = "9" });
        Library.Merge(d, [], "steam", null);
        Check.False(d.Games[0].Installed); Check.True(d.Games[1].Installed, "otra tienda no se toca");
    }

    [Test] static void La_tienda_de_este_equipo_aprueba_un_juego_restaurado_solo_sin_comandos()
    {
        Game Restored(Action<Game> a) { var g = new Game { Source = "steam", SourceId = "1", Exe = "malo.exe", InstallDir = @"\\malo\x", NeedsReview = true }; a(g); var f = F("1"); f.Installed = false; Library.Merge(new() { Games = [g] }, [f], "steam", null); return g; }
        var ok = Restored(_ => { });
        Check.False(ok.NeedsReview); Check.Equal(null, ok.Exe); Check.Equal(null, ok.InstallDir);
        Check.True(Restored(g => g.PreCommand = "x").NeedsReview); Check.True(Restored(g => g.PostCommand = "x").NeedsReview);
        Check.True(Restored(g => g.CustomLaunch = true).NeedsReview); Check.True(Restored(g => g.RunAsAdmin = true).NeedsReview);
    }

    [Test] static void Biblioteca_danada_se_recupera_de_la_copia_diaria()
    {
        using var t = new Temp();
        var s = new Store(t.Dir); s.Data.Games.Add(new Game { Name = "A" }); s.Flush();
        _ = new Store(t.Dir); // al abrir se hace la copia diaria
        File.WriteAllText(t.Path("library.json"), "{ cortado");
        Check.Equal("A", new Store(t.Dir).Data.Games.Single().Name);
        Check.True(File.Exists(t.Path("library.json.corrupto")));
    }
}
