// Vitrina - Copyright (C) 2026 los autores de Vitrina
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Vitrina.Tests;

[AttributeUsage(AttributeTargets.Method)]
public class TestAttribute : Attribute;

/// Ejecutor mínimo, sin paquetes externos: dotnet run --project tests [-- texto del nombre]
static class Runner
{
    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        int ok = 0, bad = 0;
        var gate = new Lock();
        var tests = Assembly.GetExecutingAssembly().GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(m => m.GetCustomAttribute<TestAttribute>() != null).OrderBy(m => m.DeclaringType.Name).ToList();
        await Task.WhenAll(tests.Select(m => Task.Run(async () =>
        {
            var name = m.DeclaringType.Name + "." + m.Name;
            if (args.Length > 0 && !name.Contains(args[0], StringComparison.OrdinalIgnoreCase)) return;
            var sw = Stopwatch.StartNew();
            try
            {
                if (m.Invoke(null, null) is Task t) await t.WaitAsync(TimeSpan.FromSeconds(30));
                lock (gate) { ok++; Console.WriteLine($"  bien   {name} ({sw.ElapsedMilliseconds} ms)"); }
            }
            catch (Exception ex)
            {
                lock (gate) { bad++; Console.WriteLine($"  FALLO  {name}\n         {(ex is TargetInvocationException { InnerException: { } i } ? i : ex)}"); }
            }
        })));
        Console.WriteLine($"\n{ok} bien, {bad} con fallo");
        return bad > 0 || ok == 0 ? 1 : 0;
    }
}

static class Check
{
    public static void Equal<T>(T expected, T actual, [CallerArgumentExpression(nameof(actual))] string what = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: se esperaba «{expected}» y salió «{actual}»");
    }
    public static void True(bool value, [CallerArgumentExpression(nameof(value))] string what = null) { if (!value) throw new Exception("No se cumple: " + what); }
    public static void False(bool value, [CallerArgumentExpression(nameof(value))] string what = null) { if (value) throw new Exception("No debería cumplirse: " + what); }
    public static void UserError(Action a)
    {
        try { a(); } catch (UserError) { return; }
        throw new Exception("Se esperaba un error para el usuario");
    }
}

/// Carpeta temporal que se borra al terminar la prueba.
sealed class Temp : IDisposable
{
    public readonly string Dir = Directory.CreateTempSubdirectory("vitrina-test-").FullName;
    public string Path(string rel) { var p = System.IO.Path.Combine(Dir, rel); Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); return p; }
    public string Write(string rel, string text) { File.WriteAllText(Path(rel), text); return Path(rel); }
    public void Dispose() { for (int i = 0; ; i++) try { Directory.Delete(Dir, true); return; } catch when (i < 10) { Thread.Sleep(200); } catch { return; } }
}
