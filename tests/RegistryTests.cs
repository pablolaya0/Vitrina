// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Win32;

namespace Vitrina.Tests;

/// Las tiendas que se leen del registro de Windows, con una clave propia que hace de la del equipo.
static class RegistryTests
{
    /// Rama temporal de HKCU: se borra al terminar.
    sealed class Hive : IDisposable
    {
        public readonly string Root = @"Software\VitrinaPruebas-" + Guid.NewGuid().ToString("N");
        public void Set(string path, params (string name, object value)[] values)
        {
            using var k = Registry.CurrentUser.CreateSubKey(Root + @"\SOFTWARE\" + path);
            foreach (var (n, v) in values) k.SetValue(n, v);
        }
        public void Uninstall(string name, params (string name, object value)[] values) => Set(@"Microsoft\Windows\CurrentVersion\Uninstall\" + name, values);
        public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(Root, false);
    }

    /// Al restaurar una copia, lo que solo abre la tienda no pide revisión; lo que abre un programa del equipo, sí.
    static void Standard(List<Found> l, string source, bool yes = true)
    {
        var d = new LibraryData(); Library.Merge(d, l, source, null);
        Backup.Clean(d, new()); Check.True(d.Games.All(g => g.NeedsReview != yes), "revisión: " + source);
    }

    [Test] static void Gog_sin_extras_ni_restos()
    {
        using var t = new Temp(); using var h = new Hive();
        t.Write(@"uno\uno.exe", "x"); t.Write(@"cambiado\bin\cambiado.exe", "x");
        h.Set(@"GOG.com\Games\100", ("gameID", "100"), ("gameName", "Uno"), ("path", t.Path("uno")), ("exe", t.Path(@"uno\uno.exe")), ("launchParam", "-dx11"), ("workingDir", t.Path("uno")), ("dependsOn", ""));
        h.Set(@"GOG.com\Games\101", ("gameID", "101"), ("gameName", "Uno: extra"), ("path", t.Path("uno")), ("exe", ""), ("dependsOn", "100"));
        h.Set(@"GOG.com\Games\102", ("gameID", "102"), ("gameName", "Borrado"), ("path", t.Path("no-existe")), ("exe", t.Path(@"no-existe\x.exe")));
        h.Set(@"GOG.com\Games\103", ("gameID", "103"), ("gameName", "Cambiado"), ("path", t.Path("cambiado")), ("exe", t.Path(@"cambiado\viejo.exe")), ("launchParam", "-viejo"));
        h.Set(@"GOG.com\Games\104"); // clave vacía
        var r = Importers.Gog(h.Root).ToDictionary(f => f.Id);
        Check.Equal("100,103", string.Join(",", r.Keys.Order()));
        Check.Equal("Uno", r["100"].Name); Check.Equal("-dx11", r["100"].Args); Check.Equal(t.Path(@"uno\uno.exe"), r["100"].Exe);
        Check.Equal(t.Path(@"cambiado\bin\cambiado.exe"), r["103"].Exe); Check.Equal(null, r["103"].Args);
        Standard([.. r.Values], "gog", false);
    }

    [Test] static void Ubisoft_con_nombre_de_Windows()
    {
        using var t = new Temp(); using var h = new Hive();
        t.Write(@"Carpeta Uno\a.exe", "x"); t.Write(@"Carpeta Dos\b.exe", "x");
        h.Set(@"Ubisoft\Launcher\Installs\635", ("InstallDir", t.Path("Carpeta Uno").Replace('\\', '/') + "/"));
        h.Set(@"Ubisoft\Launcher\Installs\720", ("InstallDir", t.Path("Carpeta Dos").Replace('\\', '/') + "/"));
        h.Set(@"Ubisoft\Launcher\Installs\999", ("InstallDir", "Z:/no/existe/")); h.Set(@"Ubisoft\Launcher\Installs\1");
        h.Uninstall("Uplay Install 635", ("DisplayName", "Juego con acentos: Ñandú"));
        var r = Importers.Ubisoft(h.Root).ToDictionary(f => f.Id);
        Check.Equal("635,720", string.Join(",", r.Keys.Order()));
        Check.Equal("Juego con acentos: Ñandú", r["635"].Name); Check.Equal("Carpeta Dos", r["720"].Name);
        Check.Equal("uplay://launch/635/0", r["635"].Uri); Check.Equal(t.Path("Carpeta Uno"), r["635"].Dir);
        Standard([.. r.Values], "ubisoft");
    }

    [Test] static void Ea_de_todos_sus_estudios()
    {
        using var t = new Temp(); using var h = new Hive();
        string Game(string dir, string id) { t.Write($@"{dir}\{dir}.exe", "x"); if (id != null) t.Write($@"{dir}\__Installer\installerdata.xml", $"<DiPManifest version=\"4.0\"><contentIDs><contentID>{id}</contentID><contentID>otro</contentID></contentIDs></DiPManifest>"); return t.Path(dir) + "\\"; }
        h.Set(@"EA Games\Uno", ("DisplayName", "Juego Uno"), ("Install Dir", Game("uno", "Origin.OFR.50.0001")));
        h.Set(@"Respawn\Dos", ("Install Dir", Game("dos", "196837")));
        h.Set(@"EA Games\SinFicha", ("Install Dir", Game("sinficha", null)));
        h.Set(@"EA Games\Borrado", ("Install Dir", t.Path("no-existe"))); h.Set(@"Electronic Arts\EA Desktop", ("InstallLocation", "x"));
        h.Uninstall("{AAA}", ("DisplayName", "Juego Uno"), ("InstallLocation", t.Path("UNO"))); // el mismo, apuntado dos veces
        h.Uninstall("{BBB}", ("DisplayName", "De otro estudio"), ("InstallLocation", Game("tres", "70619")));
        h.Uninstall("{CCC}", ("DisplayName", "Otro programa"), ("InstallLocation", Game("programa", null)));
        h.Uninstall("{DDD}", ("DisplayName", "Ruta rota"), ("InstallLocation", "\"C:\\a|b\""));
        t.Write(@"rota\rota.exe", "x"); t.Write(@"rota\__Installer\installerdata.xml", "<sin cerrar"); h.Set(@"Maxis\Rota", ("Install Dir", t.Path("rota")));
        var r = Importers.Ea(h.Root).ToDictionary(f => f.Id);
        Check.Equal("Dos,Rota,SinFicha,Uno,{BBB}", string.Join(",", r.Keys.Order(StringComparer.Ordinal)));
        Check.Equal("Juego Uno", r["Uno"].Name); Check.Equal("origin2://game/launch?offerIds=Origin.OFR.50.0001", r["Uno"].Uri);
        Check.Equal("De otro estudio", r["{BBB}"].Name); Check.Equal("origin2://game/launch?offerIds=70619", r["{BBB}"].Uri);
        Check.Equal(null, r["SinFicha"].Uri); Check.Equal(t.Path(@"sinficha\sinficha.exe"), r["SinFicha"].Exe); Check.Equal(null, r["Rota"].Uri);
    }

    [Test] static void BattleNet_con_cliente_y_sin_el()
    {
        using var t = new Temp(); using var h = new Hive();
        string Cmd(string uid) => $"\"C:\\ProgramData\\Battle.net\\Agent\\Blizzard Uninstaller.exe\" --lang=esES --uid={uid} --displayname=\"x\"";
        void Game(string dir, string uid) { t.Write($@"{dir}\{dir}.exe", "x"); h.Uninstall(dir, ("DisplayName", dir), ("InstallLocation", t.Path(dir)), ("UninstallString", Cmd(uid))); }
        Game("Diablo III", "diablo3_eses"); Game("Hearthstone", "hs_beta"); Game("Overwatch", "prometheus"); Game("Nuevo", "juego_nuevo");
        h.Uninstall("Resto", ("DisplayName", "Resto"), ("InstallLocation", t.Path("no-existe")), ("UninstallString", Cmd("fenris")));
        h.Uninstall("Otro", ("DisplayName", "Otro"), ("InstallLocation", t.Path("Nuevo")), ("UninstallString", "msiexec /x"));
        var sin = Importers.BattleNet(h.Root).ToDictionary(f => f.Id);
        Check.Equal("diablo3_eses,hs_beta,juego_nuevo,prometheus", string.Join(",", sin.Keys.Order(StringComparer.Ordinal)));
        Check.Equal(t.Path(@"Overwatch\Overwatch.exe"), sin["prometheus"].Exe); Check.Equal(null, sin["prometheus"].Args);

        t.Write(@"cliente\Battle.net.exe", "x");
        h.Uninstall("Battle.net", ("DisplayName", "Battle.net"), ("InstallLocation", t.Path("cliente")), ("UninstallString", Cmd("battle.net")));
        var r = Importers.BattleNet(h.Root).ToDictionary(f => f.Id);
        Check.Equal(4, r.Count); Check.Equal(t.Path(@"cliente\Battle.net.exe"), r["prometheus"].Exe);
        Check.Equal("--exec=\"launch Pro\"", r["prometheus"].Args); Check.Equal("--exec=\"launch WTCG\"", r["hs_beta"].Args); Check.Equal("--exec=\"launch D3\"", r["diablo3_eses"].Args);
        Check.Equal(t.Path(@"Nuevo\Nuevo.exe"), r["juego_nuevo"].Exe); // desconocido: se abre directamente
    }

    [Test] static void Sin_ninguna_tienda_no_falla()
    {
        using var h = new Hive();
        Check.Equal(0, Importers.Gog(h.Root).Count + Importers.Ubisoft(h.Root).Count + Importers.Ea(h.Root).Count + Importers.BattleNet(h.Root).Count);
    }
}
