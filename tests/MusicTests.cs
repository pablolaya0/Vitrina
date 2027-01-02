// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

namespace Vitrina.Tests;

static class MusicTests
{
    static Music.Ask Ask(string id, string name, string chosen = null, string dir = null) => new(id, name, chosen, dir);

    [Test] static void Reconoce_el_disco_de_cada_juego()
    {
        foreach (var n in new[] { "Hollow Knight - Official Soundtrack", "Hollow Knight OST", "Hollow Knight (Original Game Soundtrack)", "Hollow Knight: The Original Score", "Hollow Knight Soundtrack Vol. 2", "HOLLOW KNIGHT" })
            Check.Equal("hollowknight", Music.AlbumOf(n));
        Check.Equal("ghostbusters", Music.AlbumOf("Ghostbusters")); Check.Equal("scoregetter", Music.AlbumOf("Scoregetter")); Check.Equal("", Music.AlbumOf("Original Soundtrack"));
    }

    [Test] static void Elige_el_tema_principal()
    {
        string Best(params string[] f) => Music.Best([.. f], "Mi Juego");
        Check.Equal("03 Main Theme.mp3", Best("01 Intro.mp3", "02 Mi Juego.mp3", "03 Main Theme.mp3"));
        Check.Equal("02 Mi Juego.mp3", Best("01 Intro.mp3", "02 Mi Juego.mp3")); Check.Equal("01 Intro.mp3", Best("01 Intro.mp3", "02 Otra.mp3"));
        Check.Equal("b Title.mp3", Best("a Title.flac", "b Title.mp3")); Check.Equal(null, Best());
    }

    [Test] static void Orden_archivo_carpeta_y_Steam()
    {
        using var t = new Temp();
        t.Write(@"mia\Uno.mp3", "x"); t.Write(@"mia\Dos - Main Theme.ogg", "x"); t.Write(@"mia\Tres\02.mp3", "x"); t.Write(@"mia\Tres\01.mp3", "x"); t.Write(@"mia\Cuatro.txt", "x");
        t.Write(@"steam\steamapps\music\Uno Soundtrack\1.mp3", "x"); t.Write(@"steam\steamapps\music\Cinco - Original Soundtrack\MP3\1 Menu.mp3", "x"); t.Write(@"steam\steamapps\music\Cinco - Original Soundtrack\FLAC\1 Menu.flac", "x");
        t.Write(@"juegos\Seis\Soundtrack\1.mp3", "x"); t.Write("elegida.flac", "x"); t.Write("programa.exe", "x");
        var r = Music.Find([Ask("1", "UNO"), Ask("2", "Dos"), Ask("3", "Tres"), Ask("4", "Cuatro"), Ask("5", "Cinco™"), Ask("6", "Seis", null, t.Path(@"juegos\Seis")), Ask("7", "Uno", t.Path("elegida.flac")),
            Ask("8", "Uno", "none"), Ask("9", "Uno", t.Path("borrada.mp3")), Ask("10", "Nada", t.Path("programa.exe")), Ask("11", "¿?")], t.Path("mia"), [t.Path("steam"), t.Path("no-existe")]);
        Check.Equal("1:folder 2:folder 3:folder 5:steam 6:steam 7:file 9:folder", string.Join(" ", r.OrderBy(x => int.Parse(x.Key)).Select(x => x.Key + ":" + x.Value.From)));
        Check.Equal("01.mp3", Path.GetFileName(r["3"].Path)); Check.True(r["5"].Path.EndsWith("1 Menu.mp3")); Check.Equal(t.Path("elegida.flac"), r["7"].Path);
        Check.Equal(0, Music.Find([Ask("1", "Uno")], t.Path(@"no\existe"), []).Count);
    }

    [Test] static void El_reproductor_recibe_el_trozo_que_pide()
    {
        Check.Equal((10L, 99L), Music.Range("bytes=10-", 100).Value); Check.Equal((10L, 20L), Music.Range("bytes=10-20", 100).Value); Check.Equal((0L, 99L), Music.Range("bytes=0-5000", 100).Value);
        foreach (var bad in new[] { null, "", "bytes=100-", "bytes=-5", "otra", "bytes=99999999999999999999-" }) Check.Equal(null, Music.Range(bad, 100));
        using var t = new Temp(); var f = t.Write("a.mp3", "0123456789");
        using var s = new Music.Slice(File.OpenRead(f), 3, 4); Check.Equal("3456", new StreamReader(s, leaveOpen: true).ReadToEnd());
        s.Position = 2; Check.Equal("56", new StreamReader(s, leaveOpen: true).ReadToEnd());
    }

    [Test] static void Una_copia_ajena_no_decide_que_archivo_se_abre()
    {
        string a = Guid.NewGuid().ToString("N"), b = Guid.NewGuid().ToString("N"), c = Guid.NewGuid().ToString("N");
        var here = new LibraryData { Games = [new() { Id = a, Name = "A", Music = @"D:\mia.mp3" }, new() { Id = b, Name = "B" }] };
        var d = new LibraryData { Games = [new() { Id = a, Name = "A", Music = @"D:\mia.mp3" }, new() { Id = b, Name = "B", Music = @"\\otro\x\y.mp3" }, new() { Id = c, Name = "C", Music = "none" }] };
        Backup.Clean(d, here);
        Check.Equal(@"D:\mia.mp3", d.Games[0].Music); Check.Equal(null, d.Games[1].Music); Check.Equal("none", d.Games[2].Music); Check.Equal(1, d.MusicLost);
    }
}
