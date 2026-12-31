// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Pipes;
using System.Text;

namespace Vitrina;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // --data <carpeta>  usa otra carpeta de datos
        // --launch <id>     lanza un juego (lo usan los accesos directos)
        // --tray            arranca en la bandeja
        // --quit            guarda y cierra la Vitrina abierta desde este mismo .exe (lo usa el instalador)
        string Arg(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }

        var exeDir = Path.GetDirectoryName(Environment.ProcessPath);
        var dir = Arg("--data")
            ?? (File.Exists(Path.Combine(exeDir, "portable.txt")) ? Path.Combine(exeDir, "Datos") : null)
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vitrina");
        dir = Path.GetFullPath(dir);
        var pipe = "Vitrina-" + MetadataService.Norm(Environment.UserName) + "-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(dir.ToLowerInvariant())))[..12];

        using var mutex = new Mutex(true, pipe, out bool first);
        bool quit = args.Contains("--quit");
        if (quit)
        {
            if (first) return;
            Send(pipe, "quit " + Environment.ProcessPath);
            try { if (mutex.WaitOne(10_000)) mutex.ReleaseMutex(); } catch (AbandonedMutexException) { }
            return;
        }
        if (!first) { Send(pipe, Arg("--launch") is { } id ? "launch " + id : "show"); return; }

        Directory.CreateDirectory(dir);
        Log.File = Path.Combine(dir, "vitrina.log");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Error fatal: " + e.ExceptionObject);
        Application.ThreadException += (_, e) => Log.Write("Error: " + e.Exception);
        ApplicationConfiguration.Initialize();

        var store = new Store(dir);
        Lang.Set(store.Settings.Language);
        var form = new MainForm(store, args.Contains("--tray"), Arg("--launch"));
        _ = Listen(pipe, cmd => form.BeginInvoke(() => form.Command(cmd)));
        Application.Run(form);
    }

    static void Send(string pipe, string cmd)
    {
        try
        {
            using var c = new NamedPipeClientStream(".", pipe, PipeDirection.Out);
            c.Connect(3000);
            c.Write(Encoding.UTF8.GetBytes(cmd));
        }
        catch { }
    }

    static async Task Listen(string pipe, Action<string> on)
    {
        while (true)
            try
            {
                using var s = new NamedPipeServerStream(pipe, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await s.WaitForConnectionAsync().ConfigureAwait(false);
                using var r = new StreamReader(s);
                on(await r.ReadToEndAsync().ConfigureAwait(false));
            }
            catch (Exception ex) { Log.Write("Canal: " + ex.Message); await Task.Delay(1000).ConfigureAwait(false); }
    }
}
