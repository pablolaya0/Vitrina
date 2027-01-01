// Vitrina - Copyright (C) 2026 pablolaya_
// SPDX-License-Identifier: GPL-3.0-only

namespace Vitrina;

/// Logotipo y captura del juego original de cada recomp, de sitios que no piden clave.
/// Los logotipos salen de Wikimedia Commons, donde constan como dominio público, y los que no tiene o no se leen bien, de las miniaturas de Libretro.
/// Las capturas son de la consola original, con poca resolución: se usan solo desenfocadas.
public static class FreeArt
{
    /// Dark: el logotipo tiene letras negras, que no se leerían sobre el fondo.
    public record Art(string Logo, bool Dark, string Snap);

    const string N64 = "Nintendo - Nintendo 64";
    static string Commons(string file) => "https://upload.wikimedia.org/wikipedia/commons/thumb/" + file + "/960px-" + file[(file.LastIndexOf('/') + 1)..] + (file.EndsWith(".svg") ? ".png" : "");
    static string Libretro(string system, string kind, string name) => $"https://thumbnails.libretro.com/{Uri.EscapeDataString(system)}/Named_{kind}/{Uri.EscapeDataString(name)}.png";

    internal static readonly Dictionary<string, Art> List = new()
    {
        ["Super Mario 64"] = new(Commons("4/44/Super_Mario_64_logo.png"), false, Libretro(N64, "Snaps", "Super Mario 64 (Japan) (Rev 3) (Shindou Edition)")),
        ["The Legend of Zelda: Ocarina of Time"] = new(Commons("4/48/The_Legend_of_Zelda_Ocarina_of_Time.svg"), true, Libretro(N64, "Snaps", "Legend of Zelda, The - Ocarina of Time (USA)")),
        ["The Legend of Zelda: Majora's Mask"] = new(Commons("2/2f/The_Legend_of_Zelda_Majora%27s_Mask.svg"), true, Libretro(N64, "Snaps", "Legend of Zelda, The - Majora's Mask (Europe) (En,Fr,De,Es) (Rev 1) (Debug)")),
        ["The Legend of Zelda: Twilight Princess"] = new(Libretro("Nintendo - Wii", "Logos", "Legend of Zelda, The - Twilight Princess (Europe, Australia) (En,Fr,De,Es,It)"), false, Libretro("Nintendo - GameCube", "Snaps", "Legend of Zelda, The - Twilight Princess (USA)")),
        ["The Legend of Zelda: Breath of the Wild"] = new(Commons("a/ae/The_Legend_of_Zelda_Breath_of_the_Wild.svg"), true, null),
        ["The Legend of Zelda: Tears of the Kingdom"] = new(Commons("b/bd/The_Legend_of_Zelda_Tears_of_the_Kingdom.svg"), true, null),
        ["Mario Kart World"] = new(Commons("f/f2/Mario_Kart_2025Logo.png"), false, null),
        ["Star Fox 64"] = new(Libretro(N64, "Logos", "Star Fox 64 (USA)"), false, Libretro(N64, "Snaps", "Lylat Wars (Australia) (En,Fr,De)")),
        ["Mario Kart 64"] = new(Libretro(N64, "Logos", "Mario Kart 64 (USA)"), false, Libretro(N64, "Snaps", "Mario Kart 64 (Europe) (Rev 1)")),
        ["Sonic Unleashed"] = new(Libretro("Nintendo - Wii", "Logos", "Sonic Unleashed (USA) (En,Ja,Fr,De,Es,It)"), false, Libretro("Nintendo - Wii", "Snaps", "Sonic Unleashed (USA) (En,Ja,Fr,De,Es,It)")),
    };

    /// Null si no es un recomp conocido o su juego no está en ninguno de los dos sitios.
    public static Art Of(Game g) => Recomps.GameOf(g) is { } name ? List.GetValueOrDefault(name) : null;
}
