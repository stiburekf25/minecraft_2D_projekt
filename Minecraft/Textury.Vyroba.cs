using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Minecraft
{
    // textury pro sekery, železo, pec, pochodně a pečené maso
    internal static partial class Textury
    {
        public static readonly Color ZELEZNA = new Color(215, 215, 215);

        static readonly string[] SEKERA =
        {
            "..HHH...",
            ".HHHHS..",
            ".HHHSS..",
            "..HSS...",
            "...SS...",
            "..SS....",
            ".SS.....",
            "SS......",
        };

        static readonly string[] UHLI =
        {
            "........",
            "..UUU...",
            ".UUuUUU.",
            ".UuUUuU.",
            "UUUUUUu.",
            ".UUuUUU.",
            "..UUUU..",
            "........",
        };

        // surové železo = béžová hrouda
        static readonly string[] RUDA =
        {
            "........",
            "...RRR..",
            "..RrRRR.",
            ".RRRRrR.",
            ".RrRRRRR",
            "..RRrRR.",
            "...RRR..",
            "........",
        };

        static readonly string[] INGOT =
        {
            "........",
            "........",
            "...IIIII",
            "..IiiiII",
            ".IIIIIIi",
            "IIIIIIi.",
            "iiiiii..",
            "........",
        };

        static readonly string[] SKLO =
        {
            "RRRRRRRR",
            "R......R",
            "R.L....R",
            "R..L...R",
            "R......R",
            "R....L.R",
            "R......R",
            "RRRRRRRR",
        };

        // pec shora: kámen a tmavý otvor s ohněm
        static readonly string[] PEC =
        {
            "KKKKKKKK",
            "KkKKKKkK",
            "KKKKKKKK",
            "KKCCCCKK",
            "KKCOoCKK",
            "KKCooCKK",
            "KkKKKKkK",
            "KKKKKKKK",
        };

        static readonly string[] POCHODEN =
        {
            "........",
            "...OO...",
            "...oO...",
            "...SS...",
            "...SS...",
            "...SS...",
            "...SS...",
            "........",
        };

        static partial void NactiVyroba(GraphicsDevice zarizeni)
        {
            Predmety[Predmet.Uhli] = ZMasky(zarizeni, UHLI, new Dictionary<char, Color>
                { { 'U', new Color(35, 35, 35) }, { 'u', new Color(70, 70, 75) } });
            Predmety[Predmet.ZeleznaRuda] = ZMasky(zarizeni, RUDA, new Dictionary<char, Color>
                { { 'R', new Color(200, 160, 120) }, { 'r', new Color(160, 115, 80) } });
            Predmety[Predmet.ZeleznyIngot] = ZMasky(zarizeni, INGOT, new Dictionary<char, Color>
                { { 'I', ZELEZNA }, { 'i', new Color(150, 150, 150) } });
            Predmety[Predmet.Sklo] = ZMasky(zarizeni, SKLO, new Dictionary<char, Color>
                { { 'R', new Color(200, 235, 245) }, { 'L', Color.White } });
            Predmety[Predmet.Pec] = ZMasky(zarizeni, PEC, new Dictionary<char, Color>
                { { 'K', new Color(125, 125, 125) }, { 'k', new Color(95, 95, 95) }, { 'C', new Color(30, 30, 30) },
                  { 'O', new Color(255, 160, 40) }, { 'o', new Color(220, 80, 20) } });
            Predmety[Predmet.Pochoden] = ZMasky(zarizeni, POCHODEN, new Dictionary<char, Color>
                { { 'O', new Color(255, 220, 80) }, { 'o', new Color(255, 140, 30) }, { 'S', HNEDA } });

            // sekery a železné nástroje (stejné masky jako ostatní, jiná barva)
            Predmet[] sekery = { Predmet.DrevenaSekera, Predmet.KamennaSekera, Predmet.ZeleznaSekera, Predmet.DiamantovaSekera };
            Color[] kovy = { new Color(170, 125, 70), new Color(140, 140, 140), ZELEZNA, DIAMANTOVA };
            for (int i = 0; i < 4; i++)
                Predmety[sekery[i]] = ZMasky(zarizeni, SEKERA, new Dictionary<char, Color> { { 'H', kovy[i] }, { 'S', HNEDA } });
            Predmety[Predmet.ZeleznyKrumpac] = ZMasky(zarizeni, KRUMPAC, new Dictionary<char, Color> { { 'H', ZELEZNA }, { 'S', HNEDA } });
            Predmety[Predmet.ZeleznyMec] = ZMasky(zarizeni, MEC, new Dictionary<char, Color> { { 'B', ZELEZNA }, { 'S', HNEDA } });

            Predmet[] zelezne = { Predmet.ZeleznaHelma, Predmet.ZeleznyKyrys, Predmet.ZelezneKalhoty, Predmet.ZelezneBoty };
            string[][] tvary = { HELMA, KYRYS, KALHOTY, BOTY };
            for (int i = 0; i < 4; i++)
                Predmety[zelezne[i]] = ZMasky(zarizeni, tvary[i], new Dictionary<char, Color>
                    { { 'H', ZELEZNA }, { 'h', new Color(160, 160, 160) } });

            // pečené maso je hnědší než syrové
            Color tuk = new Color(240, 225, 210);
            Predmety[Predmet.PeceneVeprove] = ZMasky(zarizeni, MASO, new Dictionary<char, Color>
                { { 'M', new Color(200, 130, 80) }, { 'm', new Color(160, 95, 55) }, { 'F', tuk } });
            Predmety[Predmet.PeceneHovezi] = ZMasky(zarizeni, MASO, new Dictionary<char, Color>
                { { 'M', new Color(120, 65, 40) }, { 'm', new Color(85, 45, 25) }, { 'F', tuk } });
            Predmety[Predmet.PeceneKureci] = ZMasky(zarizeni, MASO, new Dictionary<char, Color>
                { { 'M', new Color(215, 160, 95) }, { 'm', new Color(180, 125, 65) }, { 'F', tuk } });
        }
    }
}
