// Vitrina - Copyright (C) 2026 los autores de Vitrina
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace Vitrina;

/// Nodo KeyValues de Valve (formato .vdf / .acf).
public class Vdf
{
    public string Value;
    public readonly Dictionary<string, Vdf> Kids = new(StringComparer.OrdinalIgnoreCase);

    public Vdf this[string key] => Kids.TryGetValue(key, out var v) ? v : null;
    public string Str(string key) => this[key]?.Value;
    public long Num(string key) => long.TryParse(Str(key), out var n) ? n : 0;
    public Vdf At(params string[] path)
    {
        var n = this;
        foreach (var p in path) { n = n?[p]; if (n == null) return null; }
        return n;
    }

    public static Vdf Load(string file)
    {
        try { return Parse(File.ReadAllText(file)); }
        catch (Exception ex) { Log.Write($"VDF {file}: {ex.Message}"); return null; }
    }

    public static Vdf Parse(string s)
    {
        int i = 0;
        return Block(s, ref i, 0);
    }

    static Vdf Block(string s, ref int i, int depth)
    {
        if (depth > 64) throw new InvalidDataException("VDF demasiado anidado");
        var node = new Vdf();
        while (true)
        {
            var key = Token(s, ref i);
            if (key is null or "}") return node;
            var val = Token(s, ref i);
            if (val == null) return node;
            node.Kids[key] = val == "{" ? Block(s, ref i, depth + 1) : new Vdf { Value = val.StartsWith('\0') ? val[1..] : val };
        }
    }

    // Los textos entre comillas que son una llave literal se marcan con \0 para no confundirlos.
    static string Token(string s, ref int i)
    {
        while (i < s.Length)
        {
            if (char.IsWhiteSpace(s[i])) { i++; continue; }
            if (s[i] == '/' && i + 1 < s.Length && s[i + 1] == '/') { while (i < s.Length && s[i] != '\n') i++; continue; }
            break;
        }
        if (i >= s.Length) return null;
        if (s[i] is '{' or '}') return s[i++].ToString();
        var sb = new StringBuilder();
        if (s[i] == '"')
        {
            i++;
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    i++;
                    sb.Append(s[i] switch { 'n' => '\n', 't' => '\t', var c => c });
                }
                else sb.Append(s[i]);
                i++;
            }
            i++;
            var r = sb.ToString();
            return r is "{" or "}" ? "\0" + r : r;
        }
        while (i < s.Length && !char.IsWhiteSpace(s[i]) && s[i] is not ('{' or '}' or '"')) sb.Append(s[i++]);
        return sb.ToString();
    }
}

public record SteamApp(string Name, string Type, List<string> Developers, List<string> Publishers, long Release, int Metacritic);

/// Lector de appcache/appinfo.vdf: nombre y tipo de las aplicaciones que conoce el cliente de Steam, sin conexión.
public static class SteamAppInfo
{
    public static Dictionary<uint, SteamApp> Load(string file, HashSet<uint> wanted)
    {
        var result = new Dictionary<uint, SteamApp>();
        if (!File.Exists(file)) return result;
        try
        {
            using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var r = new BinaryReader(fs, Encoding.UTF8);
            uint magic = r.ReadUInt32();
            int version = (int)(magic & 0xff);
            if (magic >> 8 != 0x075644 || version is < 0x27 or > 0x29) { Log.Write($"appinfo.vdf: versión desconocida {magic:x}"); return result; }
            r.ReadUInt32();
            string[] table = null;
            if (version == 0x29)
            {
                long off = r.ReadInt64(), back = fs.Position;
                fs.Position = off;
                table = new string[r.ReadUInt32()];
                for (int i = 0; i < table.Length; i++) table[i] = CStr(r);
                fs.Position = back;
            }
            while (true)
            {
                uint id = r.ReadUInt32();
                if (id == 0) break;
                uint size = r.ReadUInt32();
                long end = fs.Position + size;
                if (wanted.Contains(id))
                {
                    fs.Position += 4 + 4 + 8 + 20 + 4 + (version >= 0x28 ? 20 : 0);
                    try
                    {
                        var root = Node(r, table, 0);
                        var c = root.At("appinfo", "common") ?? root["common"];
                        if (c != null) result[id] = Convert(c);
                    }
                    catch (Exception ex) { Log.Write($"appinfo {id}: {ex.Message}"); }
                }
                fs.Position = end;
            }
        }
        catch (Exception ex) { Log.Write("appinfo.vdf: " + ex.Message); }
        return result;
    }

    static SteamApp Convert(Vdf c)
    {
        List<string> dev = [], pub = [];
        foreach (var a in c["associations"]?.Kids.Values ?? Enumerable.Empty<Vdf>())
        {
            if (a.Str("name") is not { } n) continue;
            if (a.Str("type") == "developer") dev.Add(n);
            if (a.Str("type") == "publisher") pub.Add(n);
        }
        return new(c.Str("name"), (c.Str("type") ?? "").ToLowerInvariant(), dev, pub, c.Num("steam_release_date"), (int)c.Num("metacritic_score"));
    }

    static Vdf Node(BinaryReader r, string[] table, int depth)
    {
        if (depth > 64) throw new InvalidDataException("anidado");
        var node = new Vdf();
        while (true)
        {
            byte t = r.ReadByte();
            if (t is 8 or 11) return node;
            var key = table != null ? table[r.ReadInt32()] : CStr(r);
            node.Kids[key] = t switch
            {
                0 => Node(r, table, depth + 1),
                1 => new Vdf { Value = CStr(r) },
                2 or 4 or 6 => new Vdf { Value = r.ReadInt32().ToString() },
                3 => new Vdf { Value = r.ReadSingle().ToString() },
                7 => new Vdf { Value = r.ReadUInt64().ToString() },
                10 => new Vdf { Value = r.ReadInt64().ToString() },
                _ => throw new InvalidDataException("tipo " + t),
            };
        }
    }

    static string CStr(BinaryReader r)
    {
        var buf = new List<byte>(32);
        for (byte b; (b = r.ReadByte()) != 0;) buf.Add(b);
        return Encoding.UTF8.GetString(buf.ToArray());
    }
}
