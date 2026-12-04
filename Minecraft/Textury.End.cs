using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Minecraft
{
    // textury pro End: perla, oko, rám portálu, krystal, prázdnota a enderman
    internal static partial class Textury
    {
        public static Texture2D Krystal;

        static readonly string[] PERLA =
        {
            "..GGGG..",
            ".GggggG.",
            "GgLggggG",
            "GgggggDG",
            "GggggDDG",
            "GgggDDDG",
            ".GgDDDG.",
            "..GGGG..",
        };

        static readonly string[] OKO =
        {
            "..GGGG..",
            ".GYYYYG.",
            "GYYKKYYG",
            "GYKKKKYG",
            "GYKKKKYG",
            "GYYKKYYG",
            ".GYYYYG.",
            "..GGGG..",
        };

        // rám portálu shora: end kámen s tmavou prohlubní na oko
        static readonly string[] RAM =
        {
            "ZZZZZZZZ",
            "ZzzzzzzZ",
            "ZzTTTTzZ",
            "ZzTDDTzZ",
            "ZzTDDTzZ",
            "ZzTTTTzZ",
            "ZzzzzzzZ",
            "ZZZZZZZZ",
        };

        static readonly string[] KRYSTAL =
        {
            "...WW...",
            "..WPPW..",
            ".WPppPW.",
            "WPpBBpPW",
            "WPpBBpPW",
            ".WPppPW.",
            "..WPPW..",
            "...WW...",
        };

        static readonly string[] PRAZDNOTA =
        {
            "KKKKKKKK",
            "KKKKKsKK",
            "KKKKKKKK",
            "KKKKKKKK",
            "KsKKKKKK",
            "KKKKKKKK",
            "KKKKKKsK",
            "KKKKKKKK",
        };

        // vysoký černý enderman (8x12) shora: dlouhé ruce dopředu, velká hlava se svítícíma fialovýma očima
        static readonly string[] ENDERMAN =
        {
            ".B....B.",
            ".B....B.",
            ".B....B.",
            ".B....B.",
            ".BHHHHB.",
            "BHPHHPHB",
            "BHPHHPHB",
            ".HHHHHH.",
            "..BBBB..",
            "..BBBB..",
            "..B..B..",
            "..B..B..",
        };

        public static Texture2D PrazdnotaEndu(GraphicsDevice zarizeni)
        {
            return ZMasky(zarizeni, PRAZDNOTA, new Dictionary<char, Color>
                { { 'K', new Color(8, 4, 14) }, { 's', new Color(70, 55, 95) } });
        }

        static partial void NactiEnd(GraphicsDevice zarizeni)
        {
            Predmety[Predmet.EnderPerla] = ZMasky(zarizeni, PERLA, new Dictionary<char, Color>
                { { 'G', new Color(10, 60, 55) }, { 'g', new Color(30, 130, 115) }, { 'L', new Color(140, 230, 210) }, { 'D', new Color(15, 85, 75) } });
            Predmety[Predmet.OkoEndu] = ZMasky(zarizeni, OKO, new Dictionary<char, Color>
                { { 'G', new Color(20, 80, 60) }, { 'Y', new Color(150, 200, 90) }, { 'K', new Color(15, 30, 20) } });
            Predmety[Predmet.EndPortalRam] = ZMasky(zarizeni, RAM, new Dictionary<char, Color>
                { { 'Z', new Color(60, 105, 85) }, { 'z', new Color(215, 220, 160) }, { 'T', new Color(40, 70, 60) }, { 'D', new Color(10, 20, 18) } });
            Krystal = ZMasky(zarizeni, KRYSTAL, new Dictionary<char, Color>
                { { 'W', new Color(255, 230, 255) }, { 'P', new Color(230, 110, 230) }, { 'p', new Color(170, 60, 190) }, { 'B', Color.White } });
            Moby[TypMoba.Enderman] = ZMasky(zarizeni, ENDERMAN, new Dictionary<char, Color>
                { { 'B', new Color(15, 12, 20) }, { 'H', new Color(45, 35, 55) }, { 'P', new Color(235, 130, 255) } });
        }
    }
}
