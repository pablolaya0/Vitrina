// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Vitrina.Tests;

static class UpdaterTests
{
    static void Fails(Action a, string what = null) { try { a(); } catch (UserError) { return; } Check.True(false, "tenía que negarse: " + what); }
    static string Zip(Temp t, string name, params (string path, string text)[] files)
    {
        using (var z = ZipFile.Open(t.Path(name), ZipArchiveMode.Create))
            foreach (var (p, x) in files) { using var w = new StreamWriter(z.CreateEntry(p).Open()); w.Write(x); }
        return t.Path(name);
    }
    /// Un juego con partidas, ajustes, archivos propios y la versión 1
    static string Game(Temp t)
    {
        t.Write(@"j\g\soh.exe", "MZ uno"); t.Write(@"j\g\a.dll", "a1"); t.Write(@"j\g\assets\x.bin", "x1"); t.Write(@"j\g\Save\file1.sav", "mi partida"); t.Write(@"j\g\soh.ini", "mis ajustes"); t.Write(@"j\g\oot.o2r", "mi juego"); t.Write(@"j\g\mods\mio.otr", "mi mod");
        return t.Path(@"j\g");
    }
    static string Foto(string dir) => string.Join("\n", Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Where(f => !f.Contains(@"\.vitrina\")).Order().Select(f => Path.GetRelativePath(dir, f) + "=" + File.ReadAllText(f)));
    static void Install(string dir, string zip, string to)
    {
        var work = Updater.Prepare(dir);
        Updater.Extract(zip, Path.Combine(work, "new"), "soh.exe", default);
        Updater.Apply(dir, "soh.exe", "1.0", to);
        Updater.Clean(dir);
    }

    [Test] static void Actualizar_cambia_el_programa_y_respeta_lo_del_jugador()
    {
        using var t = new Temp();
        var dir = Game(t); var antes = Foto(dir);
        Install(dir, Zip(t, "2.zip", ("SoH-2/soh.exe", "MZ dos!"), ("SoH-2/a.dll", "a2"), ("SoH-2/nuevo/b.dll", "b2"), ("SoH-2/soh.ini", "de fábrica"), ("SoH-2/Save/file1.sav", "vacía"), ("leeme.txt", "fuera")), "v2.0");
        string R(string f) => File.ReadAllText(Path.Combine(dir, f));
        Check.Equal("MZ dos!", R("soh.exe")); Check.Equal("a2", R("a.dll")); Check.Equal("b2", R(@"nuevo\b.dll")); Check.Equal("x1", R(@"assets\x.bin"));
        Check.Equal("mi partida", R(@"Save\file1.sav")); Check.Equal("mis ajustes", R("soh.ini")); Check.Equal("mi juego", R("oot.o2r")); Check.Equal("mi mod", R(@"mods\mio.otr")); Check.False(File.Exists(Path.Combine(dir, "leeme.txt")));
        var f = Recomps.Detect(dir); Check.Equal("2.0", f.Version); Check.Equal("1.0", f.Previous); Check.Equal("zip", f.How);
        File.WriteAllText(Path.Combine(dir, @"Save\file1.sav"), "más avanzada");
        Check.Equal("v2.0", Updater.Undo(dir, Path.Combine(dir, "soh.exe")));
        Check.Equal(antes.Replace("mi partida", "más avanzada"), Foto(dir)); Check.Equal(null, Recomps.Detect(dir).Previous);
    }

    [Test] static void Si_falla_a_mitad_todo_vuelve_a_su_sitio()
    {
        using var t = new Temp();
        var dir = Game(t); var antes = Foto(dir);
        var zip = Zip(t, "2.zip", ("soh.exe", "MZ dos!"), ("a.dll", "a2"), ("assets/x.bin", "x2"), ("b.dll", "b2"));
        using (File.Open(Path.Combine(dir, @"assets\x.bin"), FileMode.Open, FileAccess.Read, FileShare.Read)) // otro programa lo tiene abierto
            try { Install(dir, zip, "v2"); Check.True(false, "tenía que fallar"); } catch (IOException) { }
        Check.Equal(antes, Foto(dir)); Check.Equal(null, Recomps.Detect(dir).Previous);
        // Corte de luz: el diario dice "applying" y solo se ha movido una parte
        Install(dir, zip, "v2");
        var diario = Path.Combine(dir, ".vitrina", "update.json");
        File.WriteAllText(diario, File.ReadAllText(diario).Replace("\"done\"", "\"applying\""));
        File.Delete(Path.Combine(dir, "a.dll")); File.Delete(Path.Combine(dir, "b.dll"));
        Check.True(Updater.Recover(dir)); Check.Equal(antes, Foto(dir)); Check.False(Updater.Recover(dir));
    }

    [Test] static void Un_zip_malicioso_no_escribe_nada()
    {
        using var t = new Temp();
        var dir = Game(t); var antes = Foto(dir); int i = 0;
        foreach (var malo in new[] { "../fuera.txt", "a/../../fuera.txt", "/raiz.txt", "C:/x.txt", "a.txt:oculto", ".vitrina/update.json", "CON.txt", "punto./x", "a//b" })
            Fails(() => Install(dir, Zip(t, $"m{i++}.zip", ("soh.exe", "MZ"), (malo, "x")), "v2"), malo);
        Fails(() => Install(dir, Zip(t, "sin.zip", ("otro.exe", "MZ")), "v2"), "sin el ejecutable"); Fails(() => Install(dir, Zip(t, "noexe.zip", ("soh.exe", "<html>")), "v2"), "no es un programa");
        Fails(() => Install(dir, Zip(t, "dos.zip", ("soh.exe", "MZ"), ("A.dll", "1"), ("a.dll", "2")), "v2"), "repetido");
        Check.Equal(antes, Foto(dir)); Check.Equal(0, Directory.GetFiles(t.Dir, "fuera.txt", SearchOption.AllDirectories).Length);
        // Un diario falsificado tampoco puede borrar fuera de la carpeta
        t.Write(@"j\victima.txt", "intacta");
        t.Write(@"j\g\.vitrina\update.json", """{"state":"applying","added":["..\\victima.txt"],"replaced":[]}""");
        Fails(() => Updater.Recover(dir), "diario"); Check.True(File.Exists(t.Path(@"j\victima.txt")));
    }

    [Test] static void La_descarga_tiene_que_ser_la_publicada()
    {
        using var t = new Temp();
        var datos = new byte[300_000]; Random.Shared.NextBytes(datos);
        var bien = new Updater.Asset("x.zip", "", datos.Length, Convert.ToHexString(SHA256.HashData(datos)).ToLowerInvariant());
        void Baja(byte[] b, Updater.Asset a) => Updater.Save(new MemoryStream(b), a, t.Path("d.zip"), null, default).GetAwaiter().GetResult();
        Baja(datos, bien); Check.Equal(datos.Length, (int)new FileInfo(t.Path("d.zip")).Length);
        Fails(() => Baja(datos[..^1], bien), "cortada"); Check.False(File.Exists(t.Path("d.zip")));
        Fails(() => Baja([.. datos, 1], bien), "más larga"); var otro = (byte[])datos.Clone(); otro[5] ^= 1; Fails(() => Baja(otro, bien), "cambiada"); Check.False(File.Exists(t.Path("d.zip")));
    }

    [Test] static void Se_elige_el_zip_de_Windows()
    {
        var h = "sha256:" + new string('a', 64);
        string P(string digest, params string[] names) { try { return Updater.Pick(JsonDocument.Parse(JsonSerializer.Serialize(new[] { new { tag_name = "v2", assets = names.Select(n => new { name = n, size = 10, digest, browser_download_url = (n.StartsWith('!') ? "https://malo.example/" : "https://github.com/a/b/releases/download/v2/") + n }) } })).RootElement, "a/b", "v2").Name; } catch (UserError) { return null; } }
        Check.Equal("N-Win64.zip", P(h, "N-Linux.zip", "N-Mac.zip", "N-Android.zip", "N-Win64.zip")); Check.Equal("d-v2-win32-x86_64.zip", P(h, "d-v2-win32-x86_64.zip", "d-v2-win32-arm64.zip", "d-v2-darwin-x86_64.zip", "d-v2-win32-x86_64-symbols.zip"));
        Check.Equal(null, P(h, "a-windows.zip", "b-windows.zip")); Check.Equal(null, P(h, "a-darwin.zip")); Check.Equal(null, P(h, "!a-windows.zip")); Check.Equal(null, P(null, "a-windows.zip")); Check.Equal(null, P("md5:aa", "a-windows.zip")); Check.Equal(null, P(h));
    }

    [Test] static void Instalar_en_una_carpeta_nueva()
    {
        using var t = new Temp();
        var dir = t.Path(@"juegos\Ship of Harkinian"); var zip = Zip(t, "a.zip", ("soh.exe", "MZ uno"), ("soh.o2r", "datos"));
        void Poner() { Updater.Claim(dir); Updater.Extract(zip, Path.Combine(Updater.Prepare(dir), "new"), "soh.exe", default); Updater.Apply(dir, "soh.exe", null, "9.3.3"); Updater.Clean(dir); }
        Poner();
        Check.Equal("soh.exe=MZ uno|soh.o2r=datos", Foto(dir).Replace("\n", "|"));
        var f = Recomps.Detect(dir); Check.Equal("9.3.3", f.Version); Check.Equal(null, f.Previous); Check.Equal("harbourmasters/shipwright", f.Id);
        Fails(() => Updater.Claim(dir), "ya hay un juego"); Check.Equal("soh.exe=MZ uno|soh.o2r=datos", Foto(dir).Replace("\n", "|"));
        // Una instalación que se cortó a medias se retoma desde cero
        var j = Path.Combine(dir, @".vitrina\update.json"); File.WriteAllText(j, File.ReadAllText(j).Replace("done", "applying"));
        Poner(); Check.Equal("9.3.3", Recomps.Detect(dir).Version);
    }

    [Test] static void Las_partidas_se_copian_y_se_guardan_las_ultimas()
    {
        using var t = new Temp();
        var dir = Game(t); t.Write(@"fuera\Dusk\EUR\card.raw", "gc"); t.Write(@"fuera\Dusk\logs\x.log", "no"); t.Write(@"fuera\Dusk\pipeline_cache.db", "no"); t.Write(@"fuera\Dusk\texture_replacements\a\b.dds", "no"); t.Write(@"fuera\Dusk\mods\m.zip", "no");
        for (int i = 1; i <= 7; i++) Check.Equal(3, Updater.CopySaves(dir, [t.Path(@"fuera\Dusk"), t.Path("no-existe")], t.Path($@"c\2027010{i}-120000 1.0")));
        Check.Equal(5, Directory.GetDirectories(t.Path("c")).Length); var c = t.Path(@"c\20270107-120000 1.0");
        Check.Equal(@"game\Save\file1.sav=mi partida|game\soh.ini=mis ajustes|user\Dusk\EUR\card.raw=gc", Foto(c).Replace("\n", "|"));
    }
}
