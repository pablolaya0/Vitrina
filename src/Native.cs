// Vitrina - Copyright (C) 2026 los autores de Vitrina
// SPDX-License-Identifier: GPL-3.0-only

using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace Vitrina;

public static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("kernel32", SetLastError = true)] static extern nint OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(nint h, int flags, StringBuilder sb, ref int size);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int PrivateExtractIcons(string file, int index, int cx, int cy, nint[] icons, int[] ids, int count, int flags);
    [DllImport("user32")] static extern bool DestroyIcon(nint h);
    [DllImport("user32")] public static extern int GetSystemMetricsForDpi(int index, uint dpi);
    [DllImport("user32")] public static extern bool ReleaseCapture();
    [DllImport("user32")] public static extern bool IsZoomed(nint h);
    [DllImport("user32")] public static extern nint SendMessage(nint h, int msg, nint w, nint l);
    [DllImport("user32")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32")] public static extern bool SetWindowPos(nint h, nint after, int x, int y, int cx, int cy, uint flags);
    [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(nint h, int attr, ref int value, int size);

    public static string ProcessPath(int pid)
    {
        var h = OpenProcess(0x1000, false, pid); // QUERY_LIMITED_INFORMATION: vale también para procesos elevados
        if (h == 0) return null;
        try
        {
            var sb = new StringBuilder(1024);
            int n = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null;
        }
        finally { CloseHandle(h); }
    }

    /// Icono grande de un ejecutable en PNG.
    public static byte[] ExeIcon(string exe)
    {
        try
        {
            var h = new nint[1];
            if (PrivateExtractIcons(exe, 0, 256, 256, h, new int[1], 1, 0) < 1 || h[0] == 0) return null;
            try
            {
                using var ico = Icon.FromHandle(h[0]);
                using var bmp = ico.ToBitmap();
                using var ms = new MemoryStream();
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
            finally { DestroyIcon(h[0]); }
        }
        catch (Exception ex) { Log.Write("Icono: " + ex.Message); return null; }
    }

    // ---------- accesos directos ----------
    static dynamic Shell() => Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));

    public static (string target, string args, string dir) ReadShortcut(string lnk)
    {
        var s = Shell().CreateShortcut(lnk);
        return ((string)s.TargetPath, (string)s.Arguments, (string)s.WorkingDirectory);
    }

    public static void CreateShortcut(string lnk, string target, string args, string icon)
    {
        var s = Shell().CreateShortcut(lnk);
        s.TargetPath = target;
        s.Arguments = args;
        if (icon != null) s.IconLocation = icon + ",0";
        s.Save();
    }

    // ---------- inicio con Windows ----------
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool Autostart
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue("Vitrina") != null; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) k.SetValue("Vitrina", $"\"{Environment.ProcessPath}\" --tray");
            else k.DeleteValue("Vitrina", false);
        }
    }
}
