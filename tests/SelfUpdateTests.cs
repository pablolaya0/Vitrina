// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace Vitrina.Tests;

static class SelfUpdateTests
{
    static readonly string H = "sha256:" + new string('a', 64);
    static object Rel(string tag, string digest = null, string file = null, string from = "https://github.com/pablolaya0/Vitrina/releases/download/", bool pre = false, bool draft = false, long size = 5)
    {
        file ??= $"Vitrina-Setup-{tag.TrimStart('v')}.exe";
        return new { tag_name = tag, prerelease = pre, draft, assets = new[] { new { name = file, size, digest = digest ?? H, browser_download_url = from + tag + "/" + file } } };
    }
    static SelfUpdate.News Find(string current, params object[] l) => SelfUpdate.Find(JsonDocument.Parse(JsonSerializer.Serialize(l)).RootElement, current);

    [Test] static void Se_ofrece_la_version_mas_nueva()
    {
        var n = Find("0.10.0", Rel("v0.9.0"), Rel("v0.11.0"), Rel("v0.10.1"));
        Check.Equal("0.11.0", n.Version); Check.Equal("https://github.com/pablolaya0/Vitrina/releases/tag/v0.11.0", n.Page); Check.Equal("Vitrina-Setup-0.11.0.exe", n.Setup.Name);
        Check.Equal(null, Find("0.10.0", Rel("v0.9.0"), Rel("v0.10.0"))); Check.Equal(null, Find("0.10.0"));
        Check.Equal(null, Find("0.10.0", Rel("v0.11.0", pre: true), Rel("v0.12.0", draft: true), Rel("v0.11"), Rel("nightly"), Rel("v0.11.0-rc1")));
        Check.Equal(null, SelfUpdate.Find(JsonDocument.Parse("""{"message":"rate limit"}""").RootElement, "0.10.0"));
    }

    [Test] static void Sin_un_instalador_comprobable_solo_se_ofrece_la_pagina()
    {
        foreach (var r in new[] { Rel("v1.0.0", digest: ""), Rel("v1.0.0", digest: "md5:aa"), Rel("v1.0.0", file: "otro.exe"), Rel("v1.0.0", from: "https://github.com/otro/Vitrina/releases/download/"), Rel("v1.0.0", from: "https://malo.example/"), Rel("v1.0.0", size: 0), Rel("v1.0.0", size: 900_000_000) })
            Check.True(Find("0.10.0", r) is { Version: "1.0.0", Setup: null });
    }

    [Test] static void Se_sabe_si_la_actualizacion_termino_bien()
    {
        using var t = new Temp();
        Check.Equal(null, SelfUpdate.Outcome(t.Dir, "0.10.1"));
        SelfUpdate.Expect(t.Dir, "0.11.0"); Check.Equal(("0.11.0", false), SelfUpdate.Outcome(t.Dir, "0.10.1").Value);
        Check.Equal(null, SelfUpdate.Outcome(t.Dir, "0.10.1")); // solo se dice una vez
        SelfUpdate.Expect(t.Dir, "0.11.0"); Check.Equal(("0.11.0", true), SelfUpdate.Outcome(t.Dir, "0.11.0").Value);
        t.Write("actualizando.txt", "roto"); Check.Equal(null, SelfUpdate.Outcome(t.Dir, "0.10.1"));
    }

    [Test] static void Las_consultas_se_respetan()
    {
        // Quien no quiso consultas en internet no las encuentra activadas al actualizar
        var s = JsonSerializer.Deserialize<Settings>("""{"autoMetadata":false}""", Store.Json); Check.Equal(null, s.CheckUpdates);
    }
}
