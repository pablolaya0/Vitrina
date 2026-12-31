// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only
// Genera el tráiler: sirve la página en 127.0.0.1, abre Chrome o Edge sin ventana, recoge cada fotograma y lo codifica con WebCodecs.
//   render <carpeta de salida> preparar <carpeta de datos de Vitrina> | fotos 0.5,3,7.2 | video | comprobar
using System.Net; using System.Net.WebSockets; using System.Text; using System.Text.Json; using System.Text.Json.Nodes; using System.Diagnostics;

const int Puerto = 9471, Cdp = 9472, Fps = 60;
// «en» al final de la orden saca la versión en inglés, con las equivalencias de ingles.json
var ingles = args[^1] == "en"; if (ingles) args = args[..^1];
var horizontal = args[^1] == "horizontal"; if (horizontal) args = args[..^1]; // antes de «en»: 1920×1080 en vez de 1080×1920
int ancho = horizontal ? 1920 : 1080, alto = horizontal ? 1080 : 1920;
var guion = args[^1] == "launchers" ? "launchers" : "trailer"; if (guion != "trailer") { args = args[..^1]; if (!horizontal) alto = 2520; } // TikTok de los launchers, en 9:21 o, con «horizontal», en 16:9
var salida = Path.GetFullPath(args[0]); var modo = args[1];
var trailer = Directory.GetCurrentDirectory(); while (!File.Exists(Path.Combine(trailer, "Vitrina.csproj"))) trailer = Path.GetDirectoryName(trailer) ?? throw new("Ejecútalo dentro del proyecto");
var ui = Path.Combine(trailer, "ui"); trailer = Path.Combine(trailer, "publicidad", "trailer");
var medios = Path.Combine(salida, "media"); Directory.CreateDirectory(medios);
var nombre = guion == "trailer" ? "vitrina-trailer-bn" : "vitrina-tiktok-" + guion;
var cuadros = new System.Collections.Concurrent.ConcurrentDictionary<int, byte[]>();

if (modo == "preparar") { // copia carátula, fondo y logotipo de cada juego del tráiler
  var usados = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(trailer, "juegos.js")), "name: '([^']+)'").Select(m => Clave(m.Groups[1].Value)).ToHashSet(); int n = 0;
  static string Clave(string s) => new(s.ToLowerInvariant().Where(c => c is >= 'a' and <= 'z' or >= '0' and <= '9').ToArray());
  var raizJson = JsonNode.Parse(File.ReadAllText(Path.Combine(args[2], "library.json")))!; var lista = (raizJson as JsonArray) ?? (raizJson["games"] as JsonArray)!;
  foreach (var g in lista) { var id = Clave((string)g!["name"]!); if (!usados.Contains(id)) continue;
    foreach (var (k, s) in new[] { ("cover", "-c.jpg"), ("hero", "-h.jpg"), ("logo", "-l.png") }) File.Copy(Path.Combine(args[2], "media", (string)g[k]!), Path.Combine(medios, id + s), true); n++; }
  Console.WriteLine($"{n} de {usados.Count} juegos"); return;
}
var pares = JsonSerializer.Deserialize<List<string[]>>(File.ReadAllText(Path.Combine(trailer, "ingles.json")))!; var usadas = new bool[pares.Count]; string cola = "?" + (ingles ? "en&" : "") + (guion != "trailer" ? "g=" + guion + "&" : "") + (horizontal ? "h" : ""), sufijo = (ingles ? "-en" : "") + (horizontal ? "-16x9" : "");
var web = new HttpListener(); web.Prefixes.Add($"http://127.0.0.1:{Puerto}/"); web.Start();
_ = Task.Run(async () => { while (true) { var c = await web.GetContextAsync(); _ = Task.Run(() => Atiende(c)); } });

async Task Atiende(HttpListenerContext c) {
  try {
    var p = Uri.UnescapeDataString(c.Request.Url!.AbsolutePath); byte[]? b = null;
    if (c.Request.HttpMethod == "POST") {
      // Solo se guarda por nombre, siempre dentro de la carpeta de salida
      var n = Path.GetFileName(p); using var f = File.Create(Path.Combine(p.StartsWith("/guardar/") ? medios : salida, n)); await c.Request.InputStream.CopyToAsync(f); b = [];
    }
    else if (p.StartsWith("/cuadro/")) { var i = int.Parse(p[8..]); for (int k = 0; k < 3000 && !cuadros.ContainsKey(i); k++) await Task.Delay(10); cuadros.TryRemove(i, out b); }
    else {
      var f = p.StartsWith("/salida/") ? Path.Combine(salida, Path.GetFileName(p)) : p.StartsWith("/media/") ? Path.Combine(medios, Path.GetFileName(p)) : p.StartsWith("/logos/") ? Path.Combine(trailer, "logos", Path.GetFileName(p)) : p.StartsWith("/ui/") ? Path.Combine(ui, Path.GetFileName(p)) : Path.Combine(trailer, Path.GetFileName(p));
      if (p == "/ui/lang.js") b = Encoding.UTF8.GetBytes($"const LANG = '{(ingles ? "en" : "es")}', LOC = '{(ingles ? "en-GB" : "es")}', TEXTS = {(ingles ? "{}" : File.ReadAllText(Path.Combine(ui, "es.json")))};");
      else if (File.Exists(f)) {
        b = File.ReadAllBytes(f);
        if (p == "/ui/index.html") {
          var t = Encoding.UTF8.GetString(b); t = System.Text.RegularExpressions.Regex.Replace(t, "<meta http-equiv=\"Content-Security-Policy\"[^>]*>", "");
          b = Encoding.UTF8.GetBytes((c.Request.Url!.Query == "?color" ? t : t.Replace("</head>", "<link rel=\"stylesheet\" href=\"/bn.css\"></head>")).Replace("<script src=\"glass.js\">", "<script src=\"/reloj.js\"></script><script src=\"/juegos.js\"></script><script src=\"/simulacro.js\"></script><script src=\"glass.js\">"));
        }
        if (p.StartsWith("/ui/") && p.EndsWith(".js")) b = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(b).Replace("https://media.vitrina.example/", "/media/").Replace("loading=\"lazy\"", "").Replace("decoding=\"async\"", "decoding=\"sync\""));
      }
    }
    if (b != null && ingles && !p.StartsWith("/ui/") && Path.GetExtension(p) is ".js" or ".html") { var t = Encoding.UTF8.GetString(b!); for (int i = 0; i < pares.Count; i++) { if (!t.Contains(pares[i][0])) continue; usadas[i] = true; t = t.Replace(pares[i][0], pares[i][1]); } b = Encoding.UTF8.GetBytes(t); }
    if (b == null) c.Response.StatusCode = 404;
    else { c.Response.ContentType = Path.GetExtension(p) switch { ".html" => "text/html; charset=utf-8", ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8", ".png" => "image/png", ".svg" => "image/svg+xml", ".jpg" => "image/jpeg", _ => "application/octet-stream" }; await c.Response.OutputStream.WriteAsync(b); }
    c.Response.Close();
  } catch (Exception e) { Console.Error.WriteLine("servidor: " + e.Message); try { c.Response.Abort(); } catch { } }
}

var edge = Process.Start(new ProcessStartInfo(new[] { @"C:\Program Files\Google\Chrome\Application\chrome.exe", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" }.First(File.Exists)) { ArgumentList = {
  "--headless=new", $"--remote-debugging-port={Cdp}", "--user-data-dir=" + Path.Combine(salida, "perfil-render"), "--no-first-run", "--hide-scrollbars", "--disable-gpu-vsync", "--disable-frame-rate-limit", "--disable-features=CalculateNativeWinOcclusion", "--force-device-scale-factor=1", "--force-color-profile=srgb",
  "--disable-background-timer-throttling", "--disable-renderer-backgrounding", "--disable-backgrounding-occluded-windows", "--autoplay-policy=no-user-gesture-required", "about:blank" } })!;
if (modo != "video") _ = Task.Delay(50000).ContinueWith(_ => { Console.WriteLine("tiempo agotado"); edge.Kill(true); Environment.Exit(3); }); // nunca deja Edge abierto
try {
  using var http = new HttpClient();
  async Task<Pagina> Abre(string url) {
    for (int i = 0; ; i++) try {
      var r = await http.PutAsync($"http://127.0.0.1:{Cdp}/json/new?{Uri.EscapeDataString(url)}", null); r.EnsureSuccessStatusCode();
      var p = new Pagina { Ancho = ancho, Alto = alto }; await p.Conecta(JsonNode.Parse(await r.Content.ReadAsStringAsync())!["webSocketDebuggerUrl"]!.ToString()); return p;
    } catch when (i < 60) { await Task.Delay(200); }
  }
  var raiz = $"http://127.0.0.1:{Puerto}/";

  if (modo == "analizar") { var p = await Abre(raiz + "analiza.html"); await Task.Delay(500); Console.WriteLine(await p.Js("analizar()")); return; }
  if (modo == "comprobar") { var p = await Abre(raiz + "comprobar.html" + cola); await Task.Delay(800); Console.WriteLine(await p.Js("comprobar()")); return; }
  var esc = await Abre(raiz + guion + ".html" + cola);
  await esc.Cdp("Emulation.setDeviceMetricsOverride", new() { ["width"] = ancho, ["height"] = alto, ["deviceScaleFactor"] = 1, ["mobile"] = false });
  for (int i = 0; i < 100 && (await esc.Js("typeof listo"))?.ToString() != "function"; i++) await Task.Delay(100);
  Console.WriteLine("listo: " + await esc.Js("listo()"));
  if (ingles) foreach (var (x, i) in pares.Select((x, i) => (x[0], i)).Where(x => !usadas[x.i])) Console.WriteLine("sin usar: " + x);

  await esc.Cdp("Page.bringToFront");
  await esc.Cdp("Page.enable"); await esc.Emite();
  if (modo == "fotos") {
    int n = 0; foreach (var s in args[2].Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).Order()) {
      for (var fin = (int)Math.Round(s * Fps); n <= fin; n++) await esc.Js($"cuadro({n})");
      File.WriteAllBytes(Path.Combine(salida, $"foto-{s.ToString("00.00", System.Globalization.CultureInfo.InvariantCulture)}.jpg"), await esc.Cuadro(n - 1));
    }
    Console.WriteLine("errores: " + await esc.Js("errores.join(' | ')")); return;
  }
  foreach (var v in new[] { $"{nombre}{sufijo}.mp4", $"{nombre}-sin-cancion{sufijo}.mp4" }) File.Delete(Path.Combine(salida, v)); // que un fallo no deje pasar el anterior
  int total = args.Length > 2 ? int.Parse(args[2]) : int.Parse((await esc.Js("TOTAL"))!.ToString()); var cod = await Abre(raiz + "codificar.html" + cola); await Task.Delay(800);
  await esc.Cdp("Page.bringToFront"); // una pestaña tapada no se dibuja
  var fin2 = cod.Js($"codificar({total},{Fps})"); var sw = Stopwatch.StartNew();
  for (int n = 0; n < total; n++) {
    await esc.Js($"cuadro({n})"); cuadros[n] = await esc.Cuadro(n);
    while (cuadros.Count > 24 && !fin2.IsCompleted) await Task.Delay(5);
    if (fin2.IsCompleted) break;
    if (n == 0 || n == 59 || n % 300 == 299) Console.WriteLine($"{n + 1}/{total} en {sw.Elapsed.TotalSeconds:0} s");
  }
  Console.WriteLine(await fin2 + $", emisión reiniciada {esc.Reinicios} veces"); Console.WriteLine("errores: " + await esc.Js("errores.join(' | ')"));
} finally { edge.Kill(true); }

class Pagina {
  readonly ClientWebSocket ws = new(); int id; readonly SemaphoreSlim uno = new(1);
  public Task Conecta(string u) { ws.Options.KeepAliveInterval = TimeSpan.Zero; return ws.ConnectAsync(new(u), default); }
  public async Task<JsonNode> Cdp(string m, JsonObject? a = null) {
    await uno.WaitAsync(); try {
      var n = ++id; await ws.SendAsync(Encoding.UTF8.GetBytes(new JsonObject { ["id"] = n, ["method"] = m, ["params"] = a ?? [] }.ToJsonString()), WebSocketMessageType.Text, true, default);
      var buf = new byte[1 << 18];
      while (true) {
        using var ms = new MemoryStream(); WebSocketReceiveResult r; do { r = await ws.ReceiveAsync(buf, default); ms.Write(buf, 0, r.Count); } while (!r.EndOfMessage);
        var j = JsonNode.Parse(ms.ToArray())!; if (await Emision(j) || (int?)j["id"] != n) continue;
        if (j["error"] != null) throw new(m + ": " + j["error"]); return j["result"]!;
      }
    } finally { uno.Release(); }
  }
  // Emisión: el navegador manda cada fotograma dibujado y la página dice cuál es con su desplazamiento vertical
  int visto = -1; string datos = "";
  async Task<bool> Emision(JsonNode j) {
    if ((string?)j["method"] != "Page.screencastFrame") return false;
    var p = j["params"]!; visto = (int)Math.Round((double)p["metadata"]!["scrollOffsetY"]!); datos = (string)p["data"]!;
    await ws.SendAsync(Encoding.UTF8.GetBytes(new JsonObject { ["id"] = ++id, ["method"] = "Page.screencastFrameAck", ["params"] = new JsonObject { ["sessionId"] = (int)p["sessionId"]! } }.ToJsonString()), WebSocketMessageType.Text, true, default);
    return true;
  }
  public int Reinicios, Ancho, Alto;
  public Task Emite() => Cdp("Page.startScreencast", new() { ["format"] = "jpeg", ["quality"] = 97, ["maxWidth"] = Ancho, ["maxHeight"] = Alto, ["everyNthFrame"] = 1 });
  public async Task<byte[]> Cuadro(int n) {
    int vueltas = 0, reinicios = 0; await Js($"scrollTo(0,{n + 1})"); var sw = Stopwatch.StartNew();
    while (visto != n + 1) { if (sw.ElapsedMilliseconds > 25000) throw new($"No llega el fotograma {n} (último {visto - 1})"); await Js("new Promise(r=>requestAnimationFrame(()=>r(1)))"); if (++vueltas % 12 == 0) await Js("repite()"); if (sw.ElapsedMilliseconds > 1200 * (reinicios + 1)) { reinicios++; Reinicios++; await Cdp("Page.stopScreencast"); await Emite(); } }
    return Convert.FromBase64String(datos);
  }
  public async Task<JsonNode?> Js(string e) {
    var r = await Cdp("Runtime.evaluate", new() { ["expression"] = e, ["awaitPromise"] = true, ["returnByValue"] = true });
    if (r["exceptionDetails"] is { } x) throw new("JS: " + (x["exception"]?["description"] ?? x["text"])); return r["result"]?["value"];
  }
}
