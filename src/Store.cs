// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vitrina;

public class Game
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Source { get; set; } = "manual";
    public string SourceId { get; set; }
    public string Name { get; set; } = "";
    public string InstallDir { get; set; }
    public bool Installed { get; set; } = true;
    public long SizeBytes { get; set; }

    // Lanzamiento
    public string Exe { get; set; }
    public string Args { get; set; }
    public string WorkDir { get; set; }
    public string LaunchUri { get; set; }
    public bool RunAsAdmin { get; set; }
    public string PreCommand { get; set; }
    public string PostCommand { get; set; }
    public string EmulatorId { get; set; }
    public string RomPath { get; set; }

    // Metadatos (las imágenes son rutas relativas a la carpeta media)
    public string Cover { get; set; }
    public string Hero { get; set; }
    public string Logo { get; set; }
    public string Icon { get; set; }
    /// Archivo de este equipo que suena a pantalla completa, o "none" si no se quiere ninguno. Vacío: la que encuentre Vitrina.
    public string Music { get; set; }
    public string Description { get; set; }
    public List<string> Developers { get; set; } = [];
    public List<string> Publishers { get; set; } = [];
    public List<string> Genres { get; set; } = [];
    public List<string> Features { get; set; } = [];
    public List<string> Screenshots { get; set; } = [];
    public string ReleaseDate { get; set; }
    public int CriticScore { get; set; }
    public string Platform { get; set; }
    public string Website { get; set; }
    public string SteamAppId { get; set; }
    // Recomps (Name es el juego original): nombre del recomp, repositorio en GitHub, versión instalada, fecha de su ejecutable y versión nueva, si la hay
    public string Recomp { get; set; }
    public string Repo { get; set; }
    public string Version { get; set; }
    public long Built { get; set; }
    /// Cómo se actualiza (zip, tool, self, setup) y versión a la que se puede volver.
    public string How { get; set; }
    public string Previous { get; set; }
    public string Update { get; set; }
    public string UpdateSkipped { get; set; }
    public long UpdateChecked { get; set; }
    /// Ya se buscaron sus imágenes en SteamGridDB. AutoCover: carátula puesta por Vitrina, que se puede mejorar; la que elige el usuario no se toca.
    public bool ArtFetched { get; set; }
    public string AutoCover { get; set; }
    /// Lo mismo con el fondo y el logotipo que no piden clave. El fondo es una captura pequeña: mientras sea ese, se ve desenfocado.
    public bool FreeArtFetched { get; set; }
    public string AutoHero { get; set; }
    public string AutoLogo { get; set; }
    public bool MetaFetched { get; set; }
    /// Nombre con el que se buscó en todas las fuentes. Vacío, que no nulo: se le ha cambiado y hay que buscarlo otra vez.
    public string Searched { get; set; }
    /// Lo que puso Vitrina: si cambia el nombre, se sustituye por lo del juego nuevo. Lo que haya tocado el usuario se queda.
    public List<string> AutoArt { get; set; } = [];
    public Dictionary<string, string> AutoText { get; set; }
    /// El usuario eligió el juego a mano en «Buscar información»: cambiar el nombre ya no lo busca.
    public bool Picked { get; set; }
    /// El usuario cambió cómo se lanza: la importación no lo sobrescribe.
    public bool CustomLaunch { get; set; }
    /// Llegó en una copia de seguridad y el usuario no ha aprobado aún lo que ejecuta.
    public bool NeedsReview { get; set; }

    // Organización
    public List<string> Categories { get; set; } = [];
    public string Status { get; set; } = "none";
    public int UserScore { get; set; }
    public bool Favorite { get; set; }
    public bool Hidden { get; set; }
    public string Notes { get; set; }

    // Actividad
    public long PlaytimeSec { get; set; }
    public int LaunchCount { get; set; }
    public long LastPlayed { get; set; }
    public long Added { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}

public class Session
{
    public string GameId { get; set; }
    public long Start { get; set; }
    public long Seconds { get; set; }
}

public class Emulator
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Platform { get; set; } = "";
    public string Exe { get; set; } = "";
    public string Args { get; set; } = "\"{rom}\"";
    public string RomDir { get; set; } = "";
    public string Extensions { get; set; } = "";
    public bool NeedsReview { get; set; }
}

public class Settings
{
    /// auto (el de Windows), en o es. Vacío mientras el usuario no haya elegido.
    public string Language { get; set; }
    public string Theme { get; set; } = "light";
    public string Accent { get; set; } = "#b8a9f6";
    /// Estética con la que se guardaron los ajustes. Al estrenar una nueva se cambian una sola vez los valores que eran los de fábrica.
    public int Look { get; set; }
    public Settings Renew()
    {
        if (Look >= 1) return this;
        if (Accent == "#5ac8fa") { Accent = "#b8a9f6"; if (Theme == "dark") Theme = "light"; }
        Look = 1;
        return this;
    }
    public int Blur { get; set; } = 10;
    public int Refraction { get; set; } = 60;
    public int CardSize { get; set; } = 176;
    public string View { get; set; } = "grid";
    public string Sort { get; set; } = "lastPlayed";
    public string Group { get; set; } = "none";
    /// Botones del mando que se muestran: auto, xbox, playstation o nintendo.
    public string PadLayout { get; set; } = "auto";
    public bool AmbientArt { get; set; } = true;
    /// Música a pantalla completa: la de cada juego y, si no tiene, una ambiental según su género.
    public bool BigMusic { get; set; } = true;
    public bool MusicAmbient { get; set; } = true;
    public int MusicVolume { get; set; } = 50;
    public string MusicFolder { get; set; }
    public bool CloseToTray { get; set; }
    public bool StartMinimized { get; set; }
    public bool StartFullscreen { get; set; }
    public bool MinimizeOnLaunch { get; set; } = true;
    public bool ScanOnStart { get; set; } = true;
    public bool AutoMetadata { get; set; } = true;
    /// Preguntar a GitHub si hay una versión nueva de Vitrina. Sin elegir, lo mismo que el resto de consultas.
    public bool? CheckUpdates { get; set; }
    /// El usuario ha visto qué se consulta en internet y ha pulsado Empezar.
    public bool WelcomeDone { get; set; }
    public bool ImportUninstalled { get; set; } = true;
    public List<string> DisabledSources { get; set; } = [];
    public string SteamKeyProtected { get; set; }
    public string GridKeyProtected { get; set; }
    public int[] Window { get; set; }
    public bool Maximized { get; set; }
}

public class LibraryData
{
    public int Version { get; set; } = 1;
    public List<Game> Games { get; set; } = [];
    public List<Session> Sessions { get; set; } = [];
    public List<Emulator> Emulators { get; set; } = [];
    /// Juegos de tienda que el usuario quitó: "origen:id". No se vuelven a importar.
    public List<string> Ignored { get; set; } = [];
    /// Al restaurar una copia, melodías que hay que volver a elegir.
    [JsonIgnore] public int MusicLost;
}

/// Estado persistente. Solo se modifica desde el hilo de la interfaz.
public class Store
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public readonly string Dir;
    public string MediaDir => Path.Combine(Dir, "media");
    string LibFile => Path.Combine(Dir, "library.json");
    string SetFile => Path.Combine(Dir, "settings.json");

    public LibraryData Data = new();
    public Settings Settings = new();
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 800 };

    public Store(string dir)
    {
        Dir = dir;
        Directory.CreateDirectory(MediaDir);
        _timer.Tick += (_, _) => Flush();
        Load();
    }

    public void Load()
    {
        Data = Read<LibraryData>(LibFile) ?? RecoverFromBackup() ?? new();
        Settings = (Read<Settings>(SetFile) ?? new()).Renew();
        DailyBackup();
    }

    static T Read<T>(string file) where T : class
    {
        try { return File.Exists(file) ? JsonSerializer.Deserialize<T>(File.ReadAllText(file), Json) : null; }
        catch (Exception ex)
        {
            Log.Write($"No se pudo leer {file}: {ex.Message}");
            // Se conserva el fichero dañado en vez de sobrescribirlo.
            try { File.Copy(file, file + ".corrupto", true); } catch { }
            return null;
        }
    }

    LibraryData RecoverFromBackup()
    {
        if (!File.Exists(LibFile)) return null;
        foreach (var f in Backups().OrderByDescending(f => f))
            if (Read<LibraryData>(f) is { } d) { Log.Write("Biblioteca recuperada de " + f); return d; }
        return null;
    }

    IEnumerable<string> Backups()
    {
        var d = Path.Combine(Dir, "backups");
        return Directory.Exists(d) ? Directory.GetFiles(d, "library-*.json") : [];
    }

    void DailyBackup()
    {
        try
        {
            if (!File.Exists(LibFile) || Data.Games.Count == 0) return;
            var d = Directory.CreateDirectory(Path.Combine(Dir, "backups")).FullName;
            File.Copy(LibFile, Path.Combine(d, $"library-{DateTime.Now:yyyyMMdd}.json"), true);
            foreach (var old in Backups().OrderByDescending(f => f).Skip(7)) File.Delete(old);
        }
        catch (Exception ex) { Log.Write("Copia diaria: " + ex.Message); }
    }

    public void Save() { _timer.Stop(); _timer.Start(); }

    public void Flush()
    {
        _timer.Stop();
        try
        {
            WriteAtomic(LibFile, JsonSerializer.Serialize(Data, Json));
            WriteAtomic(SetFile, JsonSerializer.Serialize(Settings, Json));
        }
        catch (Exception ex) { Log.Write("Guardar: " + ex.Message); }
    }

    static void WriteAtomic(string file, string text)
    {
        var tmp = file + ".tmp";
        // Sin llevarlo al disco antes de cambiar el nombre, un apagón puede dejar el archivo lleno de ceros.
        using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            f.Write(System.Text.Encoding.UTF8.GetBytes(text));
            f.Flush(true);
        }
        File.Move(tmp, file, true);
    }

    /// Permiso para conexiones que no pide el usuario en ese momento.
    public bool Online => Settings.WelcomeDone && Settings.AutoMetadata;

    public Game Find(string id) => Data.Games.FirstOrDefault(g => g.Id == id);

    public void Export(string zipPath) => Backup.Write(zipPath, Data, Settings, MediaDir);

    public void Import(string zipPath)
    {
        var (data, settings) = Backup.Read(zipPath, Data, MediaDir);
        Flush();
        if (File.Exists(LibFile)) File.Copy(LibFile, LibFile + ".antes-de-restaurar", true);
        settings.SteamKeyProtected = Settings.SteamKeyProtected;
        settings.GridKeyProtected = Settings.GridKeyProtected;
        settings.MusicFolder = Settings.MusicFolder;
        settings.Window = Settings.Window;
        settings.WelcomeDone = Settings.WelcomeDone;
        settings.Language = Settings.Language;
        (Data, Settings) = (data, settings.Renew());
        Flush();
    }

    public string SteamKey { get => Open(Settings.SteamKeyProtected); set => Settings.SteamKeyProtected = Seal(value); }
    public string GridKey { get => Open(Settings.GridKeyProtected); set => Settings.GridKeyProtected = Seal(value); }

    // Cifradas con la cuenta de Windows: en otro equipo o con otro usuario no sirven
    static string Open(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(key), null, DataProtectionScope.CurrentUser)); }
        catch { return null; }
    }
    static string Seal(string key) => string.IsNullOrWhiteSpace(key) ? null
        : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), null, DataProtectionScope.CurrentUser));
}

/// Error con un mensaje pensado para mostrarse tal cual al usuario.
public class UserError(string message) : Exception(message);

public static class Log
{
    public static string File;
    static readonly Lock Gate = new();
    public static void Write(string msg)
    {
        if (File == null) return;
        lock (Gate)
        {
            try
            {
                if (System.IO.File.Exists(File) && new FileInfo(File).Length > 1_000_000) System.IO.File.Delete(File);
                System.IO.File.AppendAllText(File, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {msg}{Environment.NewLine}");
            }
            catch { }
        }
    }
}
