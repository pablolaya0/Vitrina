// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

namespace Vitrina;

/// Reglas de la biblioteca que no dependen de la ventana.
public static class Library
{
    public static string Key(string source, string id) => source + ":" + id;

    /// Une lo encontrado en una tienda con la biblioteca, respetando lo que haya editado el usuario.
    /// Devuelve los juegos nuevos. Partial: "found" no es todo lo que hay, así que lo que falte sigue como está.
    public static List<(Game game, Found found)> Merge(LibraryData data, List<Found> found, string source, Emulator emu, bool partial = false)
    {
        var added = new List<(Game, Found)>();
        if (source == "recomp") Adopt(data, found);
        var byKey = data.Games.Where(g => g.Source == source && g.SourceId != null && (emu == null || g.EmulatorId == emu.Id))
            .GroupBy(g => g.SourceId).ToDictionary(g => g.Key, g => g.First());
        var ignored = data.Ignored.ToHashSet();
        foreach (var f in found)
        {
            if (ignored.Contains(Key(source, f.Id))) continue;
            if (!byKey.Remove(f.Id, out var g))
            {
                g = new Game
                {
                    Source = source, SourceId = f.Id, Name = f.Name, Description = f.Description, Developers = f.Developers, Publishers = f.Publishers,
                    Categories = f.Categories, CriticScore = f.Metacritic, ReleaseDate = f.Released, EmulatorId = emu?.Id, Platform = emu?.Platform ?? "PC",
                    SteamAppId = source == "steam" ? f.Id : null,
                };
                data.Games.Add(g);
                added.Add((g, f));
            }
            g.Installed = f.Installed;
            // Lo que venía de una copia sin revisar se sustituye entero por lo que dice la tienda de este equipo.
            g.InstallDir = f.Dir ?? (emu == null && !g.NeedsReview ? g.InstallDir : null);
            if (emu != null) g.RomPath = f.Id;
            if (f.Size > 0) g.SizeBytes = f.Size;
            if (!g.CustomLaunch)
            {
                g.LaunchUri = f.Uri; g.Exe = f.Exe; g.Args = f.Args; g.WorkDir = f.WorkDir;
                if (!g.RunAsAdmin && string.IsNullOrWhiteSpace(g.PreCommand) && string.IsNullOrWhiteSpace(g.PostCommand)) g.NeedsReview = false;
            }
            if (f.Recomp != null) g.Recomp = f.Recomp;
            (g.How, g.Previous) = (f.How, f.Previous);
            if (f.Repo != null) g.Website ??= "https://github.com/" + f.Repo;
            if (g.Repo != f.Repo || g.Version != f.Version || g.Built != f.Built) { (g.Repo, g.Version, g.Built) = (f.Repo, f.Version, f.Built); g.Update = null; g.UpdateChecked = 0; }
            g.PlaytimeSec = Math.Max(g.PlaytimeSec, f.PlaySec);
            g.LastPlayed = Math.Max(g.LastPlayed, f.LastPlayed);
        }
        if (!partial) foreach (var gone in byKey.Values) gone.Installed = false;
        return added;
    }

    /// Un recomp que se añadió a mano pasa a ser de esta fuente sin perder horas, notas, categorías ni imágenes.
    static void Adopt(LibraryData data, List<Found> found)
    {
        foreach (var f in found.Where(f => !data.Ignored.Contains(Key("recomp", f.Id)) && !data.Games.Any(g => g.Source == "recomp" && g.SourceId == f.Id)))
        {
            var g = data.Games.FirstOrDefault(g => g.Source == "manual" && g.Exe != null && string.IsNullOrEmpty(g.LaunchUri) && g.Exe.StartsWith(f.Dir + "\\", StringComparison.OrdinalIgnoreCase));
            if (g == null) continue;
            if (g.Name.Equals(Path.GetFileName(f.Dir), StringComparison.OrdinalIgnoreCase) || g.Name.Equals(Path.GetFileNameWithoutExtension(g.Exe), StringComparison.OrdinalIgnoreCase)) g.Name = f.Name;
            (g.Source, g.SourceId) = ("recomp", f.Id);
        }
    }

    static Emulator EmulatorOf(LibraryData d, Game g) => g.EmulatorId == null ? null : d.Emulators.FirstOrDefault(e => e.Id == g.EmulatorId);

    public static bool Pending(LibraryData d, Game g) => g.NeedsReview || EmulatorOf(d, g)?.NeedsReview == true;

    /// Impide usar algo que llegó en una copia y el usuario aún no ha aprobado.
    public static void RequireReviewed(LibraryData d, Game g)
    {
        if (Pending(d, g)) throw new UserError(Lang.T("{0} comes from a restored backup. Open it from Vitrina to review what it will run.", g.Name));
    }

    public static void Approve(LibraryData d, Game g)
    {
        g.NeedsReview = false;
        if (EmulatorOf(d, g) is { } e) e.NeedsReview = false;
    }

    /// Actualiza si los juegos añadidos a mano y las ROMs siguen en el disco.
    public static void RefreshInstalled(LibraryData d)
    {
        foreach (var g in d.Games.Where(g => !Pending(d, g)))
            if (g.Source == "manual") g.Installed = Exists(g);
            else if (g.Source == "emulator") g.Installed = File.Exists(g.RomPath);
    }

    public static bool Exists(Game g) => !string.IsNullOrWhiteSpace(g.LaunchUri) || File.Exists(g.Exe);
}
