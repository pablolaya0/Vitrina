// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

namespace Vitrina.Tests;

static class LegalTests
{
    [Test] static void Los_textos_legales_van_dentro_del_programa()
    {
        string Read(string n) { using var r = new StreamReader(typeof(Store).Assembly.GetManifestResourceStream("legal/" + n)); return r.ReadToEnd(); }
        Check.True(Read("licencia").Contains("GNU GENERAL PUBLIC LICENSE") && Read("licencia").Contains("Version 3, 29 June 2007"));
        Check.True(Read("privacidad").StartsWith("# Privacidad")); Check.True(Read("privacy").StartsWith("# Vitrina privacy")); Check.True(Read("avisos").Contains("Microsoft.Web.WebView2"));
    }

    [Test] static void La_estetica_nueva_se_aplica_una_vez_y_respeta_lo_elegido()
    {
        var old = new Settings { Theme = "dark", Accent = "#5ac8fa" }.Renew();
        Check.Equal("light", old.Theme); Check.Equal("#b8a9f6", old.Accent);
        old.Theme = "dark"; old.Accent = "#5ac8fa"; old.Renew();
        Check.Equal("dark", old.Theme); Check.Equal("#5ac8fa", old.Accent);
        var own = new Settings { Theme = "dark", Accent = "#ff8a5c" }.Renew();
        Check.Equal("dark", own.Theme); Check.Equal("#ff8a5c", own.Accent);
    }

    [Test] static void Conectarse_exige_permiso_y_una_copia_no_lo_concede()
    {
        using var t = new Temp();
        var a = new Store(t.Path("a\\x")[..^2]);
        Check.False(a.Online);
        a.Settings.WelcomeDone = true; Check.True(a.Online);
        a.Settings.AutoMetadata = false; Check.False(a.Online);
        a.Settings.AutoMetadata = true; a.Export(t.Path("c.zip"));
        var b = new Store(t.Path("b\\x")[..^2]); b.Import(t.Path("c.zip"));
        Check.False(b.Online);
    }
}
