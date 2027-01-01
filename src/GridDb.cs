// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

/// Fondos, logotipos y carátulas verticales de SteamGridDB para los recomps, que no están en ninguna tienda.
/// Sus condiciones piden que cada persona use su propia cuenta: la clave la pone el usuario y solo se envía a su API.
public static partial class GridDb
{
    const string Api = "https://www.steamgriddb.com/api/v2/";
    public record Art(string Cover, string Hero, string Logo);

    public class BadKey() : UserError(Lang.T("SteamGridDB doesn’t accept that key. Check that you’ve copied all of it."));

    public static Func<string, Task<JsonDocument>> With(string key) => async path =>
    {
        using var q = new HttpRequestMessage(HttpMethod.Get, Api + path);
        if (!q.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key)) throw new BadKey();
        using var r = await Net.Http.SendAsync(q);
        if (r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) throw new BadKey();
        if (r.StatusCode == HttpStatusCode.NotFound) return null;
        r.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    };

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+")] private static partial Regex Marks();
    static string Plain(string s) => Marks().Replace(s ?? "", "").ToLowerInvariant();

    static async Task<List<JsonElement>> Data(Func<string, Task<JsonDocument>> ask, string path)
    {
        using var d = await ask(path);
        return d != null && d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.TryGetProperty("data", out var l) && l.ValueKind == JsonValueKind.Array
            ? [.. l.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object).Select(e => e.Clone())] : [];
    }

    static string Str(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// Solo con el nombre exacto del juego: mejor nada que las imágenes de otro. Null si no está.
    public static async Task<Art> Find(string name, Func<string, Task<JsonDocument>> ask)
    {
        var id = (await Data(ask, "search/autocomplete/" + Uri.EscapeDataString(name))).Where(g => Plain(Str(g, "name")) == Plain(name))
            .Select(g => g.TryGetProperty("id", out var i) && i.TryGetInt64(out var n) ? n : 0).FirstOrDefault(n => n > 0);
        if (id == 0) return null;
        const string clean = "types=static&nsfw=false&humor=false&epilepsy=false";
        async Task<string> Best(string path) => (await Data(ask, path)).Select(e => Str(e, "url"))
            .FirstOrDefault(u => Uri.TryCreate(u, UriKind.Absolute, out var x) && x.Scheme == "https" && x.Host.EndsWith(".steamgriddb.com", StringComparison.Ordinal));
        return new(
            await Best($"grids/game/{id}?dimensions=600x900&{clean}"),
            await Best($"heroes/game/{id}?{clean}"),
            await Best($"logos/game/{id}?mimes=image/png&styles=official&{clean}") ?? await Best($"logos/game/{id}?mimes=image/png&{clean}"));
    }
}
