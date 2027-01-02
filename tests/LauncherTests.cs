// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

namespace Vitrina.Tests;

/// Lanza procesos reales: una copia de ping.exe hace de juego.
static class LauncherTests
{
    static (Store s, Launcher l, Game g) Setup(Temp t, int seconds)
    {
        var exe = t.Path(@"juego\MiJuego.exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "PING.EXE"), exe);
        var s = new Store(t.Path("datos\\x")[..^2]);
        var g = new Game { Name = "Prueba", Exe = exe, Args = $"-n {seconds + 1} 127.0.0.1" };
        s.Data.Games.Add(g);
        return (s, new Launcher(s) { PollMs = 150, Grace = TimeSpan.FromSeconds(3) }, g);
    }
    static async Task Until(Func<bool> f) { while (!f()) await Task.Delay(50); }

    [Test] static async Task Mide_la_partida_sin_contar_el_margen_de_espera()
    {
        using var t = new Temp();
        var (s, l, g) = Setup(t, 4);
        await l.Launch(g);
        try { await l.Launch(g); throw new Exception("permitió abrirlo dos veces"); } catch (UserError) { }
        // Se compara con lo que ha durado de verdad: si se pierde una respuesta, ping tarda más
        await Until(() => l.Active[0].Pids?.Count > 0);
        using var p = System.Diagnostics.Process.GetProcessById(l.Active[0].Pids.First()); _ = p.Handle;
        await p.WaitForExitAsync(); var real = (p.ExitTime - p.StartTime).TotalSeconds;
        await Until(() => l.Active.Count == 0);
        Check.Equal(1, g.LaunchCount); Check.Equal(1, s.Data.Sessions.Count);
        Check.True(Math.Abs(g.PlaytimeSec - real) < 1.6, $"segundos: {g.PlaytimeSec}, reales: {real:0.0}");
        Check.Equal(g.PlaytimeSec, s.Data.Sessions[0].Seconds);
    }

    [Test] static async Task Cerrar_el_juego_termina_su_proceso()
    {
        using var t = new Temp();
        var (s, l, g) = Setup(t, 25);
        await l.Launch(g);
        await Until(() => l.Active[0].State == "running");
        await l.Stop(g.Id);
        await Until(() => l.Active.Count == 0);
        Check.True(g.PlaytimeSec < 9, $"segundos: {g.PlaytimeSec}");
    }

    [Test] static async Task Lo_pendiente_de_revisar_no_ejecuta_nada()
    {
        using var t = new Temp();
        var (_, l, g) = Setup(t, 1);
        g.PreCommand = $"echo x > \"{t.Path("ejecutado.txt")}\""; g.NeedsReview = true;
        try { await l.Launch(g); throw new Exception("lo ejecutó"); } catch (UserError) { }
        await Task.Delay(300);
        Check.False(File.Exists(t.Path("ejecutado.txt"))); Check.Equal(0, l.Active.Count);
    }

    [Test] static async Task Comandos_antes_y_despues()
    {
        using var t = new Temp();
        var (_, l, g) = Setup(t, 1);
        g.PreCommand = $"echo x > \"{t.Path("antes.txt")}\""; g.PostCommand = $"echo x > \"{t.Path("despues.txt")}\"";
        await l.Launch(g);
        Check.True(File.Exists(t.Path("antes.txt"))); Check.False(File.Exists(t.Path("despues.txt")));
        await Until(() => File.Exists(t.Path("despues.txt")));
    }
}
