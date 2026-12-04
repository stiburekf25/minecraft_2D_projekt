using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Minecraft
{
    // co z bloku padne, jak dlouho se těží (v sekundách holou rukou) a jaký krumpáč je potřeba
    internal class InfoBloku
    {
        public Predmet Drop;
        public float Tvrdost;
        public int PotrebnaSila;            // úroveň krumpáče (viz InfoPredmetu.Uroven)
        public TypNastroje Nastroj;         // který nástroj těžení zrychlí

        public InfoBloku(Predmet drop, float tvrdost, int potrebnaSila, TypNastroje nastroj = TypNastroje.Zadny)
        {
            Drop = drop;
            Tvrdost = tvrdost;
            PotrebnaSila = potrebnaSila;
            // co potřebuje krumpáč, to krumpáč i zrychlí
            Nastroj = potrebnaSila > 0 ? TypNastroje.Krumpac : nastroj;
        }
    }

    internal partial class Biome
    {
        public const int POCET = 10;
        public const int DLAZDICE = 64;
        public const int VELIKOST = POCET * DLAZDICE;

        // vytěžené políčko (nakreslí se jako ztmavený základní blok)
        public const int VYTEZENO = -1;

        static Random nahoda = new Random();

        // vesnice: dvě chatky, cesta a políčka
        //  L = dřevo (rohy), P = prkna (stěny), # = cesta, S = pracovní stůl, C = truhla,
        //  _ = volná podlaha uvnitř, F = pole, . = nechat, co tam je
        static readonly string[] VESNICE =
        {
            "LPPPL.FFF.",
            "P_S_P.FFF.",
            "P___P.FFF.",
            "LP#PL.....",
            "##########",
            ".....LP#PL",
            ".FFF.P___P",
            ".FFF.P__CP",
            ".....LPPPL",
            "..........",
        };

        const double SANCE_NA_VESNICI = 0.25;   // 25 % kusů s loukou má vesnici

        int[,] kusy_biomu;
        Predmet[,] polozene;        // bloky, které tu položil hráč (Nic = nic tu neleží)
        Dictionary<Point, Slot[]> truhly = new Dictionary<Point, Slot[]>();   // obsah truhel, klíč = (sloupec, řádek)
        Katalog.TypBiomu MujTyp;
        Texture2D[][] obrazky;      // textury všech biomů (každé políčko může mít jiný biom)
        Vector2 pozice;
        int svetX, svetY;           // souřadnice levého horního políčka v dlaždicích celého světa

        public Biome(Texture2D[][] obrazky, Katalog.TypBiomu typ, Vector2 pozice)
        {
            MujTyp = typ;
            this.obrazky = obrazky;
            this.pozice = pozice;
            svetX = (int)pozice.X / DLAZDICE;
            svetY = (int)pozice.Y / DLAZDICE;

            kusy_biomu = new int[POCET, POCET];
            polozene = new Predmet[POCET, POCET];
            typy = new Katalog.TypBiomu[POCET, POCET];

            if (typ == Katalog.TypBiomu.End)
            {
                for (int r = 0; r < POCET; r++)
                    for (int s = 0; s < POCET; s++)
                        typy[r, s] = Katalog.TypBiomu.End;
                GenerujEnd();
            }
            else
                GenerujKrajinu();   // Biome.Biomy.cs
        }

        void GenerujEnd()
        {
            // všude end kámen (0), občas obsidiánový sloup 2x2
            if (nahoda.NextDouble() < 0.6)
            {
                int r = 1 + nahoda.Next(POCET - 3), s = 1 + nahoda.Next(POCET - 3);
                for (int dr = 0; dr < 2; dr++)
                    for (int ds = 0; ds < 2; ds++)
                        kusy_biomu[r + dr, s + ds] = (int)Katalog.End.Obsidian;
            }
        }

        // ---------- generování ----------

        // náhodná procházka z (r, s): souvislá "žíla" rudy, jen v kameni
        void UdelejZilu(int r, int s, int kus, int delka)
        {
            for (int i = 0; i < delka; i++)
            {
                if (typy[r, s] == Katalog.TypBiomu.Doly && kusy_biomu[r, s] == (int)Katalog.Doly.Kamen)
                    kusy_biomu[r, s] = kus;
                switch (nahoda.Next(4))
                {
                    case 0: r++; break;
                    case 1: r--; break;
                    case 2: s++; break;
                    case 3: s--; break;
                }
                r = Math.Clamp(r, 0, POCET - 1);
                s = Math.Clamp(s, 0, POCET - 1);
            }
        }

        bool SousediS(int r, int s, int kus)
        {
            for (int dr = -1; dr <= 1; dr++)
                for (int ds = -1; ds <= 1; ds++)
                {
                    int rr = r + dr, ss = s + ds;
                    if ((dr != 0 || ds != 0) && rr >= 0 && rr < POCET && ss >= 0 && ss < POCET &&
                        typy[rr, ss] == typy[r, s] && kusy_biomu[rr, ss] == kus)
                        return true;
                }
            return false;
        }

        // ---------- truhly ----------

        // obsah truhly ve vesnici: jídlo a suroviny často, železné věci občas, ender věci a diamanty vzácně
        static readonly (Predmet Predmet, int Min, int Max, double Sance)[] LOOT =
        {
            (Predmet.Chleba, 1, 4, 0.5),
            (Predmet.Psenice, 2, 8, 0.45),
            (Predmet.Prkna, 3, 10, 0.4),
            (Predmet.Uhli, 2, 8, 0.4),
            (Predmet.Pochoden, 2, 8, 0.35),
            (Predmet.Drevo, 2, 6, 0.3),
            (Predmet.Tycka, 2, 6, 0.3),
            (Predmet.PeceneVeprove, 1, 3, 0.3),
            (Predmet.ZeleznaRuda, 1, 5, 0.3),
            (Predmet.Dyne, 1, 3, 0.25),
            (Predmet.Vlna, 1, 4, 0.25),
            (Predmet.ZeleznyIngot, 1, 4, 0.25),
            (Predmet.Sklo, 2, 6, 0.2),
            (Predmet.Zlato, 1, 4, 0.2),
            (Predmet.KamennaSekera, 1, 1, 0.15),
            (Predmet.KamennyKrumpac, 1, 1, 0.12),
            (Predmet.ZeleznyKrumpac, 1, 1, 0.08),
            (Predmet.ZeleznyMec, 1, 1, 0.08),
            (Predmet.ZeleznaHelma, 1, 1, 0.07),
            (Predmet.ZeleznyKyrys, 1, 1, 0.05),
            (Predmet.ZelezneKalhoty, 1, 1, 0.05),
            (Predmet.ZelezneBoty, 1, 1, 0.07),
            (Predmet.ZlataHelma, 1, 1, 0.06),
            (Predmet.ZlateBoty, 1, 1, 0.06),
            (Predmet.Diamant, 1, 3, 0.1),
            (Predmet.EnderPerla, 1, 2, 0.05),
            (Predmet.OkoEndu, 1, 1, 0.02),
        };

        static Slot[] NovaTruhla()
        {
            Slot[] obsah = new Slot[Inventar.TRUHLA];
            for (int i = 0; i < obsah.Length; i++)
                obsah[i] = new Slot();
            return obsah;
        }

        static Slot[] TruhlaSLootem()
        {
            Slot[] obsah = NovaTruhla();
            if (nahoda.NextDouble() < 0.1) return obsah;     // desetina truhel je prázdná

            int volnych = obsah.Length;
            foreach (var loot in LOOT)
            {
                if (volnych == 0) break;      // truhla je plná (jinak by se hledání volného místa zacyklilo)
                if (nahoda.NextDouble() >= loot.Sance) continue;
                volnych--;

                // na náhodné volné místo
                int index;
                do index = nahoda.Next(obsah.Length); while (!obsah[index].JePrazdny);
                obsah[index].Nastav(loot.Predmet, nahoda.Next(loot.Min, loot.Max + 1));
            }
            return obsah;
        }

        public Slot[] Truhla(int r, int s)
        {
            truhly.TryGetValue(new Point(s, r), out Slot[] obsah);
            return obsah;
        }

        public bool JeTruhla(int r, int s)
        {
            return polozene[r, s] == Predmet.Truhla;
        }

        void UdelejVesnici()
        {
            // náhodně otočíme, ať nejsou všechny vesnice stejné
            bool zrcadlitVodorovne = nahoda.Next(2) == 0;
            bool zrcadlitSvisle = nahoda.Next(2) == 0;

            for (int r = 0; r < POCET; r++)
                for (int s = 0; s < POCET; s++)
                {
                    char c = VESNICE[r][s];
                    if (c == '.') continue;

                    int rr = zrcadlitSvisle ? POCET - 1 - r : r;
                    int ss = zrcadlitVodorovne ? POCET - 1 - s : s;

                    typy[rr, ss] = Katalog.TypBiomu.Louka;      // vesnice je vždycky na louce
                    if (c == 'F')
                    {
                        kusy_biomu[rr, ss] = (int)Katalog.Louka.Pole;
                        continue;
                    }

                    kusy_biomu[rr, ss] = (int)Katalog.Louka.Trava;   // pod stavbou je tráva (žádné stromy)
                    switch (c)
                    {
                        case 'L': polozene[rr, ss] = Predmet.Drevo; break;
                        case 'P': polozene[rr, ss] = Predmet.Prkna; break;
                        case '#': polozene[rr, ss] = Predmet.Cesta; break;
                        case 'S': polozene[rr, ss] = Predmet.PracovniStul; break;
                        case 'C':
                            polozene[rr, ss] = Predmet.Truhla;
                            truhly[new Point(ss, rr)] = TruhlaSLootem();
                            break;
                    }
                }
        }

        public Vector2 Pozice => pozice;

        // obdélník políčka ve světových souřadnicích
        public Rectangle RectKusu(int r, int s)
        {
            return new Rectangle((int)pozice.X + s * DLAZDICE, (int)pozice.Y + r * DLAZDICE, DLAZDICE, DLAZDICE);
        }

        // null = tohle políčko se těžit nedá
        public InfoBloku InfoKusu(int r, int s)
        {
            // položený blok má přednost před tím, co je pod ním
            if (polozene[r, s] != Predmet.Nic)
                return InfoPolozeneho(polozene[r, s]);

            int kus = kusy_biomu[r, s];
            if (kus == VYTEZENO) return null;

            switch (typy[r, s])
            {
                case Katalog.TypBiomu.Louka:
                    switch ((Katalog.Louka)kus)
                    {
                        case Katalog.Louka.Drevo: return new InfoBloku(Predmet.Drevo, 1.5f, 0, TypNastroje.Sekera);
                        case Katalog.Louka.Briza: return new InfoBloku(Predmet.BrezoveDrevo, 1.5f, 0, TypNastroje.Sekera);
                        case Katalog.Louka.Pole: return new InfoBloku(Predmet.Psenice, 0.4f, 0);
                        default: return null;   // tráva, květiny ani voda se netěží
                    }

                case Katalog.TypBiomu.Doly:
                    switch ((Katalog.Doly)kus)
                    {
                        case Katalog.Doly.Kamen: return new InfoBloku(Predmet.Kamen, 3f, 1);
                        case Katalog.Doly.Zlato: return new InfoBloku(Predmet.Zlato, 4f, 3);        // jako v MC: aspoň železný
                        case Katalog.Doly.Diamanty: return new InfoBloku(Predmet.Diamant, 5f, 3);
                        case Katalog.Doly.Uhli: return new InfoBloku(Predmet.Uhli, 3f, 1);
                        case Katalog.Doly.Zelezo: return new InfoBloku(Predmet.ZeleznaRuda, 3.5f, 2);   // aspoň kamenný
                    }
                    break;

                case Katalog.TypBiomu.Snezny:
                    switch ((Katalog.Snezny)kus)
                    {
                        case Katalog.Snezny.Snih: return new InfoBloku(Predmet.Snih, 0.8f, 0);
                        case Katalog.Snezny.Led: return new InfoBloku(Predmet.Led, 1.5f, 1);
                        case Katalog.Snezny.Dyne: return new InfoBloku(Predmet.Dyne, 1f, 0);
                        case Katalog.Snezny.Smrk: return new InfoBloku(Predmet.Drevo, 1.5f, 0, TypNastroje.Sekera);
                    }
                    break;

                case Katalog.TypBiomu.Poust:
                    switch ((Katalog.Poust)kus)
                    {
                        case Katalog.Poust.Pisek: return new InfoBloku(Predmet.Pisek, 0.6f, 0);
                        case Katalog.Poust.Kaktus: return new InfoBloku(Predmet.Kaktus, 0.8f, 0);
                        case Katalog.Poust.Krovi: return new InfoBloku(Predmet.Tycka, 0.3f, 0);   // jako v MC: z křoví padají tyčky
                    }
                    break;

                case Katalog.TypBiomu.End:
                    switch ((Katalog.End)kus)
                    {
                        case Katalog.End.EndKamen: return new InfoBloku(Predmet.EndKamen, 3f, 1);
                        case Katalog.End.Obsidian: return new InfoBloku(Predmet.Obsidian, 8f, 4);   // jen diamantovým krumpáčem
                    }
                    break;
            }
            return null;
        }

        static InfoBloku InfoPolozeneho(Predmet p)
        {
            switch (p)
            {
                case Predmet.Kamen: return new InfoBloku(p, 3f, 1);
                case Predmet.Led: return new InfoBloku(p, 1.5f, 1);
                case Predmet.Snih: return new InfoBloku(p, 0.8f, 0);
                case Predmet.Dyne: return new InfoBloku(p, 1f, 0);
                case Predmet.Pisek: return new InfoBloku(p, 0.6f, 0);
                case Predmet.Kaktus: return new InfoBloku(p, 0.8f, 0);
                case Predmet.Cesta: return new InfoBloku(p, 0.6f, 0);
                case Predmet.EndKamen: return new InfoBloku(p, 3f, 1);
                case Predmet.Obsidian: return new InfoBloku(p, 8f, 4);
                case Predmet.Vlna: return new InfoBloku(p, 0.6f, 0);
                case Predmet.Postel: return new InfoBloku(p, 0.4f, 0);
                case Predmet.Pec: return new InfoBloku(p, 3.5f, 1);
                case Predmet.Pochoden: return new InfoBloku(p, 0.1f, 0);
                case Predmet.Sklo: return new InfoBloku(p, 0.5f, 0);
                case Predmet.EndPortalRam: return null;     // rám portálu se rozbít nedá (jako v MC)
                default: return new InfoBloku(p, 1.5f, 0, TypNastroje.Sekera);   // dřevo, prkna, pracovní stůl, truhla
            }
        }

        public void Vytez(int r, int s)
        {
            if (polozene[r, s] != Predmet.Nic)
            {
                polozene[r, s] = Predmet.Nic;      // pod položeným blokem zůstane, co tam bylo
                truhly.Remove(new Point(s, r));
                pece.Remove(new Point(s, r));
            }
            else
                kusy_biomu[r, s] = VYTEZENO;
        }

        // pokládat jde jen na volnou zem (vytěžené políčko, základní blok biomu, květiny a tráva)
        public bool MuzePolozit(int r, int s)
        {
            int kus = kusy_biomu[r, s];
            return polozene[r, s] == Predmet.Nic && (kus == VYTEZENO || kus == 0 || JeOzdoba(r, s));
        }

        public void Poloz(int r, int s, Predmet p)
        {
            if (JeOzdoba(r, s)) kusy_biomu[r, s] = 0;     // položený blok květinu zašlape
            polozene[r, s] = p;
            if (p == Predmet.Truhla)
                truhly[new Point(s, r)] = NovaTruhla();   // položená truhla je prázdná
            if (p == Predmet.Pec)
                pece[new Point(s, r)] = new Pec();
        }

        public bool JePracovniStul(int r, int s)
        {
            return polozene[r, s] == Predmet.PracovniStul;
        }

        public bool JePostel(int r, int s)
        {
            return polozene[r, s] == Predmet.Postel;
        }

        // kaktus píchá
        public bool JeKaktus(int r, int s)
        {
            if (polozene[r, s] != Predmet.Nic)
                return polozene[r, s] == Predmet.Kaktus;
            return typy[r, s] == Katalog.TypBiomu.Poust && kusy_biomu[r, s] == (int)Katalog.Poust.Kaktus;
        }

        public void Vykreslit(SpriteBatch davka, Vector2 kamera)
        {
            // kus mimo obrazovku vůbec nekreslíme (svět se pořád zvětšuje)
            Rectangle celyKus = new Rectangle((int)(pozice.X - kamera.X), (int)(pozice.Y - kamera.Y), VELIKOST, VELIKOST);
            if (!celyKus.Intersects(davka.GraphicsDevice.Viewport.Bounds)) return;

            for (int r = 0; r < POCET; r++)
                for (int s = 0; s < POCET; s++)
                {
                    int kus = kusy_biomu[r, s];
                    Texture2D[] obrazky_biomu = obrazky[(int)typy[r, s]];
                    int x = svetX + s, y = svetY + r;

                    // trochu jiný jas a otočení zemi, ať velké plochy nevypadají jako jedna opakovaná dlaždice
                    float jas = 0.88f + 0.12f * (float)Sum.Hodnota(x, y, 4, 50);
                    Color barva = kus == VYTEZENO ? new Color(110, 95, 80) : new Color(jas, jas, jas);
                    SpriteEffects otoceni = (SpriteEffects)(int)(Sum.Hodnota(x, y, 1, 51) * 3.99);   // 0..3 = žádné, vodorovně, svisle, obojí

                    Rectangle kam = new Rectangle(
                        (int)(pozice.X + s * DLAZDICE - kamera.X),
                        (int)(pozice.Y + r * DLAZDICE - kamera.Y),
                        DLAZDICE, DLAZDICE);

                    // nejdřív zem, pak strom / kaktus / květina / ruda přes ni
                    davka.Draw(obrazky_biomu[0], kam, null, barva, 0, Vector2.Zero, otoceni, 0);
                    if (kus > 0)
                        davka.Draw(obrazky_biomu[kus], kam, barva);

                    // položený blok + tmavý okraj, aby šel poznat od země
                    if (polozene[r, s] == Predmet.Cesta || polozene[r, s] == Predmet.Pochoden)
                    {
                        davka.Draw(Textury.Predmety[polozene[r, s]], kam, Color.White);   // cesta je "zem", pochodeň malá, bez okraje
                    }
                    else if (polozene[r, s] != Predmet.Nic)
                    {
                        davka.Draw(Textury.Predmety[polozene[r, s]], kam, Color.White);

                        Color okraj = Color.Black * 0.4f;
                        davka.Draw(Textury.Pixel, new Rectangle(kam.X, kam.Y, kam.Width, 2), okraj);
                        davka.Draw(Textury.Pixel, new Rectangle(kam.X, kam.Bottom - 2, kam.Width, 2), okraj);
                        davka.Draw(Textury.Pixel, new Rectangle(kam.X, kam.Y, 2, kam.Height), okraj);
                        davka.Draw(Textury.Pixel, new Rectangle(kam.Right - 2, kam.Y, 2, kam.Height), okraj);
                    }
                }
        }
    }
}
