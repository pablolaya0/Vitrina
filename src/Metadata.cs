// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vitrina;

public static class Net
{
    public static readonly HttpClient Http = Create();
    /// Peticiones hechas; las pruebas comprueban que sea cero sin permiso.
    internal static int Requests;
    sealed class Counter : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) { Interlocked.Increment(ref Requests); return base.SendAsync(r, c); }
    }
    static HttpClient Create()
    {
        var c = new HttpClient(new Counter { InnerHandler = new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All, PooledConnectionLifetime = TimeSpan.FromMinutes(10) } })
        { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 25_000_000 };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("GameLauncher/1.0");
        return c;
    }
}

public record Candidate(string AppId, string Name, string Image, string From = "Steam");

public class Meta
{
    public string AppId, Description, Released, Website, Cover, Hero, Logo, Header;
    public List<string> Developers = [], Publishers = [], Genres = [], Features = [], Screenshots = [];
    public int Critic;
}

/// Metadatos e imágenes desde la tienda pública de Steam (no requiere cuenta ni clave).
public static class MetadataService
{
    public static string Norm(string s)
    {
        if (s == null) return "";
        var sb = new StringBuilder();
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString();
    }

    // Las fichas se piden en el idioma de Vitrina
    static string Region => Lang.Current == "es" ? "l=spanish&cc=ES" : "l=english&cc=US";

    public static async Task<List<Candidate>> Search(string name)
    {
        var url = $"https://store.steampowered.com/api/storesearch/?term={Uri.EscapeDataString(name)}&{Region}";
        using var doc = JsonDocument.Parse(await Net.Http.GetStringAsync(url));
        if (!doc.RootElement.TryGetProperty("items", out var items)) return [];
        return [.. items.EnumerateArray().Select(i => new Candidate(i.GetProperty("id").ToString(), i.GetProperty("name").GetString(),
            i.TryGetProperty("tiny_image", out var t) ? t.GetString() : null))];
    }

    /// Solo acepta coincidencias exactas (sin acentos, símbolos ni sufijos de edición) para no inventar datos.
    public static async Task<string> Match(string name)
    {
        static string Key(string n) => Norm(Regex.Replace(n, @"[™®©]|\b(goty|game of the year|definitive|deluxe|complete|standard|gold|ultimate|enhanced)\b|\bedition\b", "", RegexOptions.IgnoreCase));
        var key = Key(name);
        if (key.Length < 2) return null;
        var list = await Search(Regex.Replace(name, "[™®©]", ""));
        return (list.FirstOrDefault(c => Norm(c.Name) == Norm(name)) ?? list.FirstOrDefault(c => Key(c.Name) == key))?.AppId;
    }

    public static async Task<Meta> Fetch(string appId)
    {
        if (!uint.TryParse(appId, out var id)) throw new UserError(Lang.T("Invalid Steam ID."));
        var m = new Meta { AppId = appId };
        using (var doc = JsonDocument.Parse(await Net.Http.GetStringAsync($"https://store.steampowered.com/api/appdetails?appids={id}&{Region}")))
        {
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(appId, out var r)
                && r.GetProperty("success").GetBoolean() && r.TryGetProperty("data", out var d))
            {
                List<string> Arr(string prop, string inner = null, int max = 20) => d.TryGetProperty(prop, out var a) && a.ValueKind == JsonValueKind.Array
                    ? [.. a.EnumerateArray().Take(max).Select(x => inner == null ? x.GetString() : x.GetProperty(inner).GetString()).Where(x => !string.IsNullOrWhiteSpace(x))] : [];
                string Str(string p) => d.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                m.Description = PlainText(Str("about_the_game") is { Length: > 0 } about ? about : Str("short_description"));
                m.Developers = Arr("developers"); m.Publishers = Arr("publishers");
                m.Genres = Arr("genres", "description"); m.Features = Arr("categories", "description");
                m.Screenshots = Arr("screenshots", "path_full", 10);
                m.Website = Str("website"); m.Header = Str("header_image");
                if (d.TryGetProperty("metacritic", out var mc) && mc.TryGetProperty("score", out var sc)) m.Critic = sc.GetInt32();
                if (d.TryGetProperty("release_date", out var rd) && rd.TryGetProperty("date", out var dt)) m.Released = ParseDate(dt.GetString());
            }
        }
        try
        {
            var q = $$$"""{"ids":[{"appid":{{{id}}}}],"context":{"language":"{{{(Lang.Current == "es" ? "spanish" : "english")}}}","country_code":"{{{(Lang.Current == "es" ? "ES" : "US")}}}"},"data_request":{"include_assets":true}}""";
            using var doc = JsonDocument.Parse(await Net.Http.GetStringAsync("https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json=" + Uri.EscapeDataString(q)));
            var item = doc.RootElement.GetProperty("response").GetProperty("store_items")[0];
            if (item.TryGetProperty("assets", out var a) && a.TryGetProperty("asset_url_format", out var fmt))
            {
                string Asset(params string[] keys)
                {
                    foreach (var k in keys)
                        if (a.TryGetProperty(k, out var v) && v.GetString() is { Length: > 0 } f)
                            return "https://shared.steamstatic.com/store_item_assets/" + fmt.GetString().Replace("${FILENAME}", f);
                    return null;
                }
                m.Cover = Asset("library_capsule_2x", "library_capsule");
                m.Hero = Asset("library_hero_2x", "library_hero");
            }
        }
        catch (Exception ex) { Log.Write($"Imágenes de {appId}: {ex.Message}"); }
        m.Logo = $"https://shared.steamstatic.com/store_item_assets/steam/apps/{id}/logo.png";
        return m;
    }

    static string ParseDate(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        foreach (var c in Lang.Current == "es" ? new[] { "es-ES", "en-US", "en-GB" } : ["en-US", "en-GB", "es-ES"])
            if (DateTime.TryParse(s, CultureInfo.GetCultureInfo(c), DateTimeStyles.None, out var d)) return d.ToString("yyyy-MM-dd");
        return Regex.Match(s, @"\b(19|20)\d\d\b") is { Success: true } y ? y.Value : null;
    }

    static string PlainText(string html)
    {
        if (html == null) return null;
        html = Regex.Replace(html, @"<(br|/p|/h\d|/li|/ul|/div)[^>]*>", "\n", RegexOptions.IgnoreCase);
        html = Regex.Replace(html, @"<li[^>]*>", "• ", RegexOptions.IgnoreCase);
        html = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", ""));
        return Regex.Replace(Regex.Replace(html, @"[ \t\r]+", " "), @"\s*\n\s*(\n\s*)*", "\n\n").Trim();
    }

    // ---------- imágenes ----------
    public static string ImageExt(byte[] b) =>
        b.Length < 16 ? null
        : b[0] == 0xFF && b[1] == 0xD8 ? ".jpg"
        : b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G' ? ".png"
        : b[0] == 'G' && b[1] == 'I' && b[2] == 'F' ? ".gif"
        : b[0] == 'R' && b[1] == 'I' && b[8] == 'W' && b[9] == 'E' ? ".webp"
        : b[4] == 'f' && b[5] == 't' && b[6] == 'y' && b[7] == 'p' && b[8] == 'a' && b[9] == 'v' ? ".avif"
        : null;

    /// Si el servidor pide esperar unos segundos entre descargas, se espera y se repite.
    static async Task<byte[]> Download(Uri u)
    {
        for (var i = 0; ; i++)
        {
            using var r = await Net.Http.GetAsync(u);
            if (r.StatusCode == System.Net.HttpStatusCode.TooManyRequests && i < 3 && (r.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(2)) is var wait && wait <= TimeSpan.FromSeconds(10))
            {
                await Task.Delay(wait + TimeSpan.FromSeconds(1));
                continue;
            }
            r.EnsureSuccessStatusCode();
            return await r.Content.ReadAsByteArrayAsync();
        }
    }

    /// Guarda una imagen (URL https o archivo local) en media/<juego>/ y devuelve su ruta relativa.
    public static async Task<string> SaveImage(string mediaDir, string gameId, string kind, string src, bool portrait = false, bool? light = false, Action<Exception> failed = null)
    {
        if (string.IsNullOrEmpty(src)) return null;
        try
        {
            byte[] data;
            if (Uri.TryCreate(src, UriKind.Absolute, out var u) && u.Scheme is ("https" or "http")) data = await Download(u);
            else data = await File.ReadAllBytesAsync(src);
            return SaveBytes(mediaDir, gameId, kind, portrait ? Portrait(data) : light ?? MostlyDark(data) ? Light(data) : data);
        }
        catch (Exception ex) { if (failed != null) failed(ex); else Log.Write($"Imagen {kind}: {ex.Message}"); return null; }
    }

    /// Las cajas de algunas consolas son apaisadas: se ponen enteras sobre un fondo vertical hecho con la misma imagen desenfocada.
    /// Las casi cuadradas, como las de PlayStation o Game Boy, también: al llenar la tarjeta perderían los lados.
    public static byte[] Portrait(byte[] data)
    {
        try
        {
            using var src = new Bitmap(new MemoryStream(data));
            if (src.Width <= src.Height * .85) return data;
            const int w = 600, h = 900, margin = 20;
            using var tiny = new Bitmap(10, 15);
            using (var g = Graphics.FromImage(tiny))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                var cut = src.Height * 2f / 3;
                g.DrawImage(src, new RectangleF(0, 0, 10, 15), new RectangleF((src.Width - cut) / 2, 0, cut, src.Height), GraphicsUnit.Pixel);
            }
            using var art = new Bitmap(w, h);
            using (var g = Graphics.FromImage(art))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                // Un poco mayor que el lienzo, para que no se vean los bordes al ampliar
                g.DrawImage(tiny, new Rectangle(-60, -90, w + 120, h + 180));
                using (var shade = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(shade, 0, 0, w, h);
                var bw = w - 2 * margin; var bh = bw * src.Height / src.Width;
                g.DrawImage(src, new Rectangle(margin, (h - bh) / 2, bw, bh));
            }
            using var ms = new MemoryStream();
            art.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }
        catch (Exception ex) when (ex is ArgumentException or System.Runtime.InteropServices.ExternalException) { return data; } // formato que Windows no lee: se deja como está
    }

    /// Un logotipo hecho casi solo de negro o gris oscuro. Los que tienen color y contornos negros ya se leen bien.
    public static bool MostlyDark(byte[] data)
    {
        try
        {
            using var src = new Bitmap(new MemoryStream(data));
            using var tiny = new Bitmap(src, 64, 64);
            int dark = 0, all = 0;
            for (var y = 0; y < 64; y++)
                for (var x = 0; x < 64; x++)
                    if (tiny.GetPixel(x, y) is { A: > 100 } c) { all++; if (Math.Max(c.R, Math.Max(c.G, c.B)) < 110) dark++; }
            return all < 64 * 64 && dark > all * .7;
        }
        catch (Exception ex) when (ex is ArgumentException or System.Runtime.InteropServices.ExternalException) { return false; }
    }

    /// Pasa a blanco lo negro y lo gris oscuro de un logotipo, para que se lea sobre fondos oscuros. Los colores no cambian.
    public static byte[] Light(byte[] data)
    {
        try
        {
            using var src = new Bitmap(new MemoryStream(data));
            using var art = src.Clone(new Rectangle(0, 0, src.Width, src.Height), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var d = art.LockBits(new Rectangle(0, 0, art.Width, art.Height), System.Drawing.Imaging.ImageLockMode.ReadWrite, art.PixelFormat);
            var p = new byte[d.Stride * d.Height];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, p, 0, p.Length);
            for (var i = 0; i < p.Length; i += 4)
            {
                int max = Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])), min = Math.Min(p[i], Math.Min(p[i + 1], p[i + 2]));
                if (p[i + 3] > 0 && max < 110 && max - min < 30) p[i] = p[i + 1] = p[i + 2] = (byte)(255 - max / 2);
            }
            System.Runtime.InteropServices.Marshal.Copy(p, 0, d.Scan0, p.Length);
            art.UnlockBits(d);
            using var ms = new MemoryStream();
            art.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }
        catch (Exception ex) when (ex is ArgumentException or System.Runtime.InteropServices.ExternalException) { return data; }
    }

    public static string SaveBytes(string mediaDir, string gameId, string kind, byte[] data)
    {
        var ext = ImageExt(data);
        if (ext == null) return null;
        var dir = Directory.CreateDirectory(Path.Combine(mediaDir, gameId)).FullName;
        foreach (var old in Directory.GetFiles(dir, kind + "-*")) try { File.Delete(old); } catch { }
        // El nombre cambia con cada versión para que la vista web no use la imagen anterior de la caché.
        var name = $"{kind}-{DateTime.UtcNow.Ticks:x}{ext}";
        File.WriteAllBytes(Path.Combine(dir, name), data);
        return gameId + "/" + name;
    }
}
