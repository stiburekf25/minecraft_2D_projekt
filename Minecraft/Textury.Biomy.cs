using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Minecraft
{
    // dlaždice pro nové biomy: voda, rudy, bříza, smrk, květiny, vysoká tráva
    internal static partial class Textury
    {
        // smrk se kreslí přes sníh ('.' = průhledné)
        static readonly string[] SMRK =
        {
            "...ZZ...",
            "..ZZZZ..",
            "...ZZ...",
            "..ZZZZ..",
            ".ZZzZZZ.",
            "ZZZZZzZZ",
            "...HH...",
            "...HH...",
        };

        // dub a bříza ve stejném stylu jako smrk (koruna + kmen), přes trávu
        static readonly string[] DUB =
        {
            "..ZZZZ..",
            ".ZZzZZZ.",
            "ZZZZZZzZ",
            "ZzZZZZZZ",
            ".ZZZzZZ.",
            "..ZZZZ..",
            "...HH...",
            "...HH...",
        };

        static readonly string[] BRIZA =
        {
            "...ZZ...",
            "..ZZzZ..",
            ".ZzZZZZ.",
            ".ZZZZzZ.",
            "..ZZZZ..",
            "...BC...",
            "...CB...",
            "...BB...",
        };

        static readonly string[] KVETINA =
        {
            "........",
            ".R....Y.",
            "RYR..YWY",
            ".R....Y.",
            ".Z..R.Z.",
            ".Z.RYRZ.",
            "....RZ..",
            ".....Z..",
        };

        static readonly string[] VYSOKA_TRAVA =
        {
            "........",
            "..Z...Z.",
            ".Z..Z.Z.",
            ".Z.Z..Z.",
            "Z..Z.Z.Z",
            "Z.Z..Z.Z",
            ".ZZ.ZZ..",
            "........",
        };

        // doplní pole textur biomů o nové dlaždice (pořadí podle Katalog.Louka/Doly/Snezny)
        public static void DoplnBiomy(GraphicsDevice zarizeni, Texture2D[][] biomy, Texture2D brezoveDrevo)
        {
            Texture2D[] louka = Rozsir(biomy, Katalog.TypBiomu.Louka, Enum.GetValues<Katalog.Louka>().Length);
            Texture2D[] doly = Rozsir(biomy, Katalog.TypBiomu.Doly, Enum.GetValues<Katalog.Doly>().Length);
            Texture2D[] snezny = Rozsir(biomy, Katalog.TypBiomu.Snezny, Enum.GetValues<Katalog.Snezny>().Length);

            // ve světě se stromy kreslí jako strom, ikona předmětu zůstává poleno (Predmety[Drevo] už nastavil Nacti)
            Predmety[Predmet.BrezoveDrevo] = brezoveDrevo;
            louka[(int)Katalog.Louka.Drevo] = ZMasky(zarizeni, DUB, new Dictionary<char, Color>
                { { 'Z', new Color(45, 120, 35) }, { 'z', new Color(80, 160, 55) }, { 'H', new Color(100, 70, 40) } });
            louka[(int)Katalog.Louka.Briza] = ZMasky(zarizeni, BRIZA, new Dictionary<char, Color>
                { { 'Z', new Color(110, 165, 55) }, { 'z', new Color(150, 195, 80) }, { 'B', new Color(235, 235, 225) }, { 'C', new Color(30, 30, 30) } });

            // voda = led přebarvený do tmavší modré
            louka[(int)Katalog.Louka.Voda] = Prebarvi(snezny[(int)Katalog.Snezny.Led], b => new Color(b.R * 3 / 10, b.G / 2, b.B * 9 / 10));

            Color zelena = new Color(40, 120, 40);
            louka[(int)Katalog.Louka.Kvetina] = ZMasky(zarizeni, KVETINA, new Dictionary<char, Color>
                { { 'R', new Color(220, 40, 40) }, { 'Y', new Color(250, 220, 40) }, { 'W', Color.White }, { 'Z', zelena } });
            louka[(int)Katalog.Louka.VysokaTrava] = ZMasky(zarizeni, VYSOKA_TRAVA, new Dictionary<char, Color> { { 'Z', zelena } });

            // rudy = zlatá ruda, jen žluté skvrny mají jinou barvu
            Texture2D zlato = doly[(int)Katalog.Doly.Zlato];
            doly[(int)Katalog.Doly.Uhli] = Prebarvi(zlato, b => JeZluta(b) ? new Color(35, 35, 35) : b);
            doly[(int)Katalog.Doly.Zelezo] = Prebarvi(zlato, b => JeZluta(b) ? new Color(215, 170, 135) : b);

            snezny[(int)Katalog.Snezny.Smrk] = ZMasky(zarizeni, SMRK, new Dictionary<char, Color>
                { { 'Z', new Color(30, 80, 50) }, { 'z', new Color(230, 240, 240) }, { 'H', new Color(90, 60, 35) } });
        }

        static Texture2D[] Rozsir(Texture2D[][] biomy, Katalog.TypBiomu typ, int pocet)
        {
            Array.Resize(ref biomy[(int)typ], pocet);
            return biomy[(int)typ];
        }

        static bool JeZluta(Color b) => b.R > 200 && b.G > 150 && b.B < 100;

        // kopie textury, každý pixel projde funkcí zmena
        static Texture2D Prebarvi(Texture2D puvodni, Func<Color, Color> zmena)
        {
            Color[] data = new Color[puvodni.Width * puvodni.Height];
            puvodni.GetData(data);
            for (int i = 0; i < data.Length; i++)
                if (data[i].A > 0)
                    data[i] = zmena(data[i]);

            Texture2D nova = new Texture2D(puvodni.GraphicsDevice, puvodni.Width, puvodni.Height);
            nova.SetData(data);
            return nova;
        }
    }
}
