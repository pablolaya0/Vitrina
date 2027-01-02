// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

namespace Vitrina.Tests;

static class ReportTests
{
    static string Clean(string t, params string[] names) => Report.Clean(t, names, ["marta", "PC-DE-MARTA"]);

    [Test] static void El_informe_no_lleva_rutas_nombres_ni_claves()
    {
        var s = Clean(string.Join("\r\n",
            @"2027-01-02 10:00:00 Petición: System.IO.FileNotFoundException: Could not find file 'C:\Users\marta\Juegos\Baldur's Gate\save file.dat'.",
            @"2027-01-02 10:00:01 Recomp D:\Mis cosas\Zelda secreto: Access to the path 'D:\Mis cosas\x' is denied.",
            @"2027-01-02 10:00:02 VDF \\nas-casa\juegos\libraryfolders.vdf: mal formado",
            @"2027-01-02 10:00:03 Biblioteca recuperada de C:\Users\marta\AppData\Roaming\Vitrina\library.json",
            "2027-01-02 10:00:04 Metadatos de Hollow Knight: Silksong: sin respuesta (api.steampowered.com:443)",
            "2027-01-02 10:00:05 Metadatos de Un juego borrado: otra cosa: sin respuesta",
            "2027-01-02 10:00:06 Imágenes de 367520: 404",
            "2027-01-02 10:00:07 https://api.example/x?key=ABCDEF123&steamid=76561198000000001 desde 192.168.1.20:5000, marta.p+x@correo.example en pc-de-marta",
            "2027-01-02 10:00:08 Versiones de autor/privado: 403",
            "   at Vitrina.Bridge.Handle(String m) in E:/obra/src/Bridge.cs:line 20"), "Hollow Knight", "Hollow Knight: Silksong");
        foreach (var no in new[] { "marta", "Baldur", "Gate", "save file", "Mis cosas", "Zelda", "secreto", "nas-casa", "libraryfolders", "Hollow", "Silksong", "borrado", "otra cosa", "367520", "ABCDEF", "76561198", "192.168", "correo", "autor/", "obra", "\\", "\r" })
            Check.False(s.Contains(no, StringComparison.OrdinalIgnoreCase), no + " en " + s);
        // Lo que sirve para encontrar el fallo sigue ahí
        foreach (var si in new[] { "FileNotFoundException", "<path>.dat", "is denied.", "<path>.vdf: mal formado", "Metadatos de <game>: sin respuesta (api.steampowered.com:443)", "Imágenes de <id>: 404", "https://api.example/x?key=<hidden>", "Vitrina.Bridge.Handle(String m)", "2027-01-02 10:00:08" })
            Check.True(s.Contains(si), si + " no está en " + s);
    }

    [Test] static void El_informe_lleva_lo_ultimo_del_registro_y_los_totales()
    {
        using var t = new Temp();
        t.Write("vitrina.log", string.Join("\n", Enumerable.Range(0, 500).Select(i => $"línea {i}")) + "\nMi Juego Secreto se cerró\n");
        t.Write(SelfUpdate.LogName, "Setup version: 6");
        var d = new LibraryData(); d.Games.Add(new Game { Id = "a", Name = "Mi Juego Secreto", Source = "steam" }); d.Games.Add(new Game { Id = "b", Name = "Otro", Source = "epic" });
        var r = Report.Build(d, new Settings(), ["Vitrina 1.2.3"], t.Dir, false);
        Check.True(r.StartsWith("Vitrina 1.2.3\n")); Check.True(r.Contains("Games: 2 (steam 1, epic 1)")); Check.True(r.EndsWith("<game> se cerró"));
        Check.True(r.Contains("línea 499")); Check.False(r.Contains("línea 100\n")); Check.False(r.Contains("Setup version")); Check.False(r.Contains("Secreto"));
        Check.True(Report.Build(d, new Settings(), [], t.Dir, true).Contains("Setup version"));
        Check.True(Report.Tail(new string('x', 50_000)).Length < 13_000);
        Check.True(Report.Build(new(), new Settings(), [], t.Path("vacía/x"), false).EndsWith("(empty)"));
    }

    [Test] static void El_formulario_solo_lleva_la_version()
    {
        Check.Equal("Windows 11 (26300)", Report.Windows(new(10, 0, 26300))); Check.Equal("Windows 10 (19045)", Report.Windows(new(10, 0, 19045)));
        var u = new Uri(Report.Form("0.10.1", new(10, 0, 26300)));
        Check.Equal("github.com", u.Host); Check.True(u.Query.EndsWith(".yml&version=0.10.1&windows=Windows%2011%20%2826300%29"), u.Query);
    }
}
