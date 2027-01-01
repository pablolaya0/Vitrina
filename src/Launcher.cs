// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;

namespace Vitrina;

public class Running
{
    public string GameId { get; set; }
    public string State { get; set; } = "starting"; // starting | running
    public long Since { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    internal CancellationTokenSource Cancel = new();
    internal string Dir;
    internal DateTimeOffset LastSeen;
    internal HashSet<int> Pids = [];
}

/// Lanza juegos y mide el tiempo observando los procesos que se ejecutan desde su carpeta.
/// Así funciona igual con un .exe directo que con juegos que arranca Steam, Epic, etc.
public class Launcher(Store store)
{
    public readonly List<Running> Active = [];
    public Func<Game, bool> Busy;
    public event Action Changed;
    public event Action<Game> Started, Ended;

    // Ajustables para que las pruebas no tarden
    internal int PollMs = 2000;
    /// Margen de gracia: muchos juegos cierran su lanzador antes de abrir el proceso real.
    internal TimeSpan Grace = TimeSpan.FromSeconds(8);

    public async Task Launch(Game g)
    {
        if (Busy?.Invoke(g) == true) throw new UserError(Lang.T("That game is being updated. Wait for it to finish."));
        if (Active.Any(r => r.GameId == g.Id)) throw new UserError(Lang.T("That game is already running."));
        Library.RequireReviewed(store.Data, g);
        var emu = g.EmulatorId != null ? store.Data.Emulators.FirstOrDefault(e => e.Id == g.EmulatorId) : null;
        if (g.Source == "emulator" && emu == null) throw new UserError(Lang.T("This game’s emulator is no longer set up."));

        var run = new Running { GameId = g.Id };
        run.Dir = TrackDir(emu != null ? Path.GetDirectoryName(emu.Exe) : g.InstallDir, emu?.Exe ?? g.Exe);
        Active.Add(run);
        Changed?.Invoke();
        try
        {
            await RunCommand(g.PreCommand, g, TimeSpan.FromMinutes(2));
            var before = await Task.Run(() => ProcessesIn(run.Dir));
            var p = Start(g, emu);
            _ = Track(g, run, p, before);
        }
        catch
        {
            Active.Remove(run);
            Changed?.Invoke();
            throw;
        }
    }

    static Process Start(Game g, Emulator emu)
    {
        var psi = new ProcessStartInfo { UseShellExecute = true };
        if (emu != null)
        {
            if (!File.Exists(emu.Exe)) throw new UserError(Lang.T("Emulator not found: {0}", emu.Exe));
            if (!File.Exists(g.RomPath)) throw new UserError(Lang.T("Game file not found: {0}", g.RomPath));
            psi.FileName = emu.Exe;
            psi.Arguments = emu.Args.Replace("{rom}", g.RomPath);
            psi.WorkingDirectory = Path.GetDirectoryName(emu.Exe);
        }
        else if (!string.IsNullOrWhiteSpace(g.LaunchUri))
        {
            if (g.LaunchUri.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) { psi.FileName = "explorer.exe"; psi.Arguments = $"\"{g.LaunchUri}\""; }
            else if (Uri.TryCreate(g.LaunchUri, UriKind.Absolute, out var u) && !u.IsFile) psi.FileName = g.LaunchUri;
            else throw new UserError(Lang.T("The launch link isn’t valid."));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(g.Exe)) throw new UserError(Lang.T("This game has no executable. Edit it to choose one."));
            if (!File.Exists(g.Exe)) throw new UserError(Lang.T("Executable not found: {0}", g.Exe));
            psi.FileName = g.Exe;
            psi.Arguments = g.Args ?? "";
            psi.WorkingDirectory = Directory.Exists(g.WorkDir) ? g.WorkDir : Path.GetDirectoryName(g.Exe);
            if (g.RunAsAdmin) psi.Verb = "runas";
        }
        try { return Process.Start(psi); }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { throw new UserError(Lang.T("You declined the administrator permission.")); }
        catch (Win32Exception ex) { throw new UserError(Lang.T("Windows couldn’t open it: {0}", ex.Message)); }
    }

    async Task Track(Game g, Running run, Process direct, HashSet<int> before)
    {
        var token = run.Cancel.Token;
        // Con un ejecutable propio seguimos también su proceso, por si está fuera de la carpeta.
        int pid = direct != null && string.IsNullOrWhiteSpace(g.LaunchUri) && g.Source is not ("battlenet" or "riot") ? SafeId(direct) : 0;
        DateTime started = default, lastSeen = default;
        var deadline = DateTime.UtcNow.AddMinutes(10); // el cliente puede estar actualizando el juego
        try
        {
            while (!token.IsCancellationRequested)
            {
                var alive = await Task.Run(() =>
                {
                    var set = ProcessesIn(run.Dir);
                    set.ExceptWith(before);
                    if (pid != 0 && Alive(direct)) set.Add(pid);
                    return set;
                });
                run.Pids = alive;
                var now = DateTime.UtcNow;
                if (alive.Count > 0)
                {
                    lastSeen = now;
                    run.LastSeen = DateTimeOffset.UtcNow;
                    if (started == default)
                    {
                        started = now;
                        run.State = "running";
                        run.Since = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                        g.LastPlayed = run.Since;
                        g.LaunchCount++;
                        store.Save();
                        Started?.Invoke(g);
                        Changed?.Invoke();
                    }
                }
                else if (started != default && now - lastSeen > Grace) break;
                else if (started == default && now > deadline) break;
                await Task.Delay(PollMs, token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Log.Write("Seguimiento: " + ex); }
        Finish(g, run);
        if (started != default)
        {
            Ended?.Invoke(g);
            try { await RunCommand(g.PostCommand, g, TimeSpan.FromMinutes(2)); } catch (Exception ex) { Log.Write("Comando posterior: " + ex.Message); }
        }
    }

    void Finish(Game g, Running run)
    {
        if (!Active.Remove(run)) return;
        if (run.State == "running")
        {
            long sec = Math.Max(1, run.LastSeen.ToUnixTimeSeconds() - run.Since); // sin contar el margen de espera
            g.PlaytimeSec += sec;
            store.Data.Sessions.Add(new Session { GameId = g.Id, Start = run.Since, Seconds = sec });
            store.Save();
        }
        Changed?.Invoke();
    }

    /// Cancela la espera o cierra los procesos del juego (primero con educación).
    public async Task Stop(string gameId)
    {
        var run = Active.FirstOrDefault(r => r.GameId == gameId);
        if (run == null) return;
        if (run.State == "starting") { run.Cancel.Cancel(); return; }
        var procs = run.Pids.Select(id => { try { return Process.GetProcessById(id); } catch { return null; } }).Where(p => p != null).ToList();
        foreach (var p in procs) try { p.CloseMainWindow(); } catch { }
        await Task.Delay(4000);
        bool denied = false;
        foreach (var p in procs)
            try { if (!p.HasExited) p.Kill(); } catch { denied = true; }
        if (denied) throw new UserError(Lang.T("Windows won’t let Vitrina close that game. Close it from the game itself."));
    }

    /// Guarda las partidas en curso al salir de Vitrina.
    public void SaveAll()
    {
        foreach (var r in Active.ToList())
            if (store.Find(r.GameId) is { } g) Finish(g, r);
    }

    static async Task RunCommand(string cmd, Game g, TimeSpan max)
    {
        if (string.IsNullOrWhiteSpace(cmd)) return;
        using var p = Process.Start(new ProcessStartInfo("cmd.exe", "/s /c \"" + cmd + "\"")
        {
            UseShellExecute = false, CreateNoWindow = true,
            WorkingDirectory = Directory.Exists(g.InstallDir) ? g.InstallDir : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        });
        using var cts = new CancellationTokenSource(max);
        try { await p.WaitForExitAsync(cts.Token); } catch (OperationCanceledException) { Log.Write("El comando tarda demasiado; se continúa sin esperar."); }
    }

    /// Carpeta que se vigila. Nunca una raíz de disco ni carpetas compartidas con otros programas.
    static string TrackDir(string dir, string exe)
    {
        if (string.IsNullOrWhiteSpace(dir)) dir = string.IsNullOrWhiteSpace(exe) ? null : Path.GetDirectoryName(exe);
        if (string.IsNullOrWhiteSpace(dir)) return null;
        dir = Path.GetFullPath(dir).TrimEnd('\\');
        var shared = new[]
        {
            Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.UserProfile,
            Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.CommonApplicationData,
        }.Select(Environment.GetFolderPath).Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        if (dir.Length <= 3 || shared.Any(s => s.Equals(dir, StringComparison.OrdinalIgnoreCase))) return null;
        if (dir.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase)) return null;
        return dir + "\\";
    }

    internal static HashSet<int> ProcessesIn(string dir)
    {
        var set = new HashSet<int>();
        if (dir == null) return set;
        foreach (var p in Process.GetProcesses())
            using (p)
                if (p.Id > 4 && p.Id != Environment.ProcessId && Native.ProcessPath(p.Id) is { } path && path.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
                    set.Add(p.Id);
        return set;
    }

    static int SafeId(Process p) { try { return p.Id; } catch { return 0; } }
    static bool Alive(Process p) { try { return !p.HasExited; } catch { return false; } }
}
