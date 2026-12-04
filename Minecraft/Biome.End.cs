using System;
using Microsoft.Xna.Framework;

namespace Minecraft
{
    // End: kulatý ostrov z end kamene uprostřed prázdnoty + zříceniny s portálem v normálním světě
    internal partial class Biome
    {
        public const int POLOMER_OSTROVA = 14;      // v dlaždicích, střed ostrova je dlaždice (0, 0)
        const int POLOMER_SLOUPU = 9;               // na jakém kruhu stojí obsidiánové sloupy

        // dlaždice sloupů s krystaly (8 kolem dokola, mezi nimi je volno)
        public static Point[] SloupyEndu()
        {
            Point[] sloupy = new Point[8];
            for (int i = 0; i < sloupy.Length; i++)
            {
                double u = (i + 0.5) * Math.PI / 4;     // +0.5 = hráč se objeví mezi sloupy
                sloupy[i] = new Point((int)Math.Round(Math.Cos(u) * POLOMER_SLOUPU), (int)Math.Round(Math.Sin(u) * POLOMER_SLOUPU));
            }
            return sloupy;
        }

        // přepíše celý biom na kus ostrova nebo prázdnoty (volá Game1.End.cs)
        public void UdelejOstrov()
        {
            Point[] sloupy = SloupyEndu();
            for (int r = 0; r < POCET; r++)
                for (int s = 0; s < POCET; s++)
                {
                    int x = svetX + s, y = svetY + r;
                    double d = Math.Sqrt(x * x + y * y);

                    // okraj je trochu rozbitý, ale vnitřek (kam hráč smí) je vždy pevný
                    bool zem = d < POLOMER_OSTROVA - 0.5 || (d < POLOMER_OSTROVA + 0.5 && nahoda.NextDouble() < 0.5);
                    kusy_biomu[r, s] = zem ? (int)Katalog.End.EndKamen : (int)Katalog.End.Prazdno;

                    // výstupní portál uprostřed: obsidiánový rám 5x5 (vnitřek 3x3 kreslí Game1.End.cs)
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) == 2)
                        kusy_biomu[r, s] = (int)Katalog.End.Obsidian;

                    foreach (Point p in sloupy)
                        if (p.X == x && p.Y == y)
                            kusy_biomu[r, s] = (int)Katalog.End.Obsidian;
                }
        }

        // zřícenina s portálem (celý biom 10x10):
        //  K = kámen, O = obsidián, R = rám portálu, _ = volná podlaha, . = nechat, co tam je
        //  portál 3x3 je uprostřed rámů (řádky a sloupce 3..5)
        static readonly string[] ZRICENINA =
        {
            "OKK_KK.KO.",
            "K_______K.",
            "K__RRR__K.",
            "._R___R_..",
            "K_R___R__.",
            "K_R___R_K.",
            "K__RRR__K.",
            "._______K.",
            "OK.K_KKKO.",
            "..........",
        };
        public const int PORTAL_ZACATEK = 3;    // první řádek / sloupec portálu ve zřícenině

        public void PostavZricenu()
        {
            for (int r = 0; r < POCET; r++)
                for (int s = 0; s < POCET; s++)
                {
                    char c = ZRICENINA[r][s];
                    if (c == '.') continue;

                    kusy_biomu[r, s] = 0;           // podlaha = základní blok biomu (žádné stromy ani kaktusy)
                    polozene[r, s] = c == 'K' ? Predmet.Kamen :
                                     c == 'O' ? Predmet.Obsidian :
                                     c == 'R' ? Predmet.EndPortalRam : Predmet.Nic;
                    truhly.Remove(new Point(s, r));
                }
        }

        // zříceniny po světě: svět je rozdělený na oblasti 8x8 kusů, ve většině z nich je jedna zřícenina
        public const int OBLAST = 8;

        // klíč kusu se zříceninou v oblasti (ox, oy), nebo null; pro stejný svět (Sum.Semeno) vždy stejně
        public static Point? ZriceninaVOblasti(int ox, int oy)
        {
            if (Sum.Hodnota(ox, oy, 1, 90) > 0.8) return null;      // 20 % oblastí je bez zříceniny

            // posun 1..6 uvnitř oblasti, ať dvě zříceniny nejsou hned vedle sebe
            int dx = 1 + (int)(Sum.Hodnota(ox, oy, 1, 91) * 5.99);
            int dy = 1 + (int)(Sum.Hodnota(ox, oy, 1, 92) * 5.99);
            Point klic = new Point(ox * OBLAST + dx, oy * OBLAST + dy);
            if (klic == Point.Zero) return null;                    // nikdy v kusu, kde hráč začíná

            // ne v jezeře: z 9 políček kusu smí být voda nanejvýš na 3
            int voda = 0;
            for (int r = 1; r < POCET; r += 4)
                for (int s = 1; s < POCET; s += 4)
                {
                    Krajina k = KrajinaNa(klic.X * POCET + s, klic.Y * POCET + r);
                    if (k == Krajina.Voda || k == Krajina.Led) voda++;
                }
            return voda > 3 ? null : klic;
        }

        // oblast, do které patří kus (Floor kvůli záporným souřadnicím)
        public static Point OblastKusu(Point klic)
        {
            return new Point((int)Math.Floor(klic.X / (double)OBLAST), (int)Math.Floor(klic.Y / (double)OBLAST));
        }

        public bool JeRamPortalu(int r, int s)
        {
            return polozene[r, s] == Predmet.EndPortalRam;
        }
    }
}
