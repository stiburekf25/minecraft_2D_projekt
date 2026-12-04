using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Minecraft
{
    // Ender drak. Žije na ostrově v Endu a neopustí ho (hráč taky ne).
    //  - krouží kolem středu ostrova
    //  - občas se vrhne na hráče: míří tam, kde hráč PRÁVĚ je, ale zatáčí jen omezeně (dá se uhnout)
    //  - proletí skrz hráče, zraní ho a odhodí
    //  - občas přistane na výstupním portálu uprostřed, tam se dá zranit víc
    internal class Drak
    {
        public const float MAX_ZDRAVI = 200;    // jako v MC
        const int VELIKOST = 180;               // velikost obrázku
        public const float POLOMER_TELA = 60;   // tělo bez konců křídel (Rect i náraz z toho počítají)
        const float POLOMER_KRUHU = 7 * Biome.DLAZDICE;
        const float POLOMER_HRACE = 25;

        enum Stav { Krouzi, Utoci, Prolet, Pristava, Sedi }

        static Random nahoda = new Random();

        public Vector2 Pozice;
        public float Zdravi = MAX_ZDRAVI;
        public float CasZraneni;
        public bool Zivy => Zdravi > 0;
        public bool Sedi => stav == Stav.Sedi;
        public Vector2 OdhozHrace;  // nenulový ve snímku, kdy drak do hráče narazil

        Vector2 stred;              // střed ostrova = výstupní portál
        float polomerOstrova;
        Stav stav = Stav.Krouzi;
        float casStavu = 4;
        Vector2 smer = new Vector2(1, 0);   // kam letí
        float casUtoku;             // pauza mezi zásahy hráče
        float uhel;                 // natočení obrázku
        bool pristalNaposled;       // dvakrát po sobě nepřistane, jinak by hráče dlouho nechal na pokoji

        public Drak(Vector2 stred, float polomerOstrova)
        {
            this.stred = stred;
            this.polomerOstrova = polomerOstrova;
            Pozice = stred + new Vector2(0, -POLOMER_KRUHU);
        }

        public Rectangle Rect => new Rectangle((int)(Pozice.X - POLOMER_TELA), (int)(Pozice.Y - POLOMER_TELA),
                                               (int)(POLOMER_TELA * 2), (int)(POLOMER_TELA * 2));

        void ZacniKrouzit()
        {
            stav = Stav.Krouzi;
            casStavu = 3 + (float)nahoda.NextDouble() * 3;
        }

        // vrátí poškození, které drak tento snímek dal hráči
        public float Aktualizuj(float dt, Vector2 hrac)
        {
            CasZraneni -= dt;
            casStavu -= dt;
            casUtoku -= dt;
            OdhozHrace = Vector2.Zero;

            Vector2 cil;
            float rychlost;     // pixely za snímek (hráč chodí 3)
            float otaceni;      // jak rychle umí zatočit (radiány za sekundu)

            switch (stav)
            {
                case Stav.Krouzi:
                    // míří kousek dopředu po kruhu kolem středu ostrova
                    float u = (float)Math.Atan2(Pozice.Y - stred.Y, Pozice.X - stred.X) + 0.6f;
                    cil = stred + new Vector2((float)Math.Cos(u), (float)Math.Sin(u)) * POLOMER_KRUHU;
                    rychlost = 4.5f;
                    otaceni = 3f;
                    if (casStavu <= 0)
                    {
                        stav = !pristalNaposled && nahoda.NextDouble() < 0.3 ? Stav.Pristava : Stav.Utoci;
                        pristalNaposled = stav == Stav.Pristava;
                        casStavu = stav == Stav.Utoci ? 4 : 8;
                    }
                    break;

                case Stav.Utoci:
                    cil = hrac;
                    rychlost = 7.5f;
                    otaceni = 2.5f;
                    if (casStavu <= 0) ZacniKrouzit();     // netrefil se, zkusí to znovu později
                    break;

                case Stav.Prolet:
                    cil = Pozice + smer * 100;              // po zásahu chvíli letí rovně dál
                    rychlost = 7.5f;
                    otaceni = 0;
                    if (casStavu <= 0) ZacniKrouzit();
                    break;

                case Stav.Pristava:
                    cil = stred;
                    rychlost = Math.Min(5f, Vector2.Distance(Pozice, stred) / 10 + 1);
                    otaceni = 20f;
                    if (Vector2.Distance(Pozice, stred) < 6)
                    {
                        stav = Stav.Sedi;
                        casStavu = 5;
                        Pozice = stred;
                        return 0;
                    }
                    else if (casStavu <= 0) ZacniKrouzit();
                    break;

                default:    // sedí na portálu a odhazuje hráče, který přijde moc blízko
                    if (casStavu <= 0) ZacniKrouzit();
                    if (Vector2.Distance(hrac, Pozice) < 2.5f * Biome.DLAZDICE && casUtoku <= 0)
                    {
                        casUtoku = 1f;
                        OdhozHrace = Smer(hrac - Pozice) * 22;
                        return 2;
                    }
                    return 0;
            }

            // natočí se k cíli, ale nejvýš o "otaceni" za sekundu
            Vector2 k = cil - Pozice;
            if (k.LengthSquared() > 1)
            {
                float chci = (float)Math.Atan2(k.Y, k.X);
                float mam = (float)Math.Atan2(smer.Y, smer.X);
                float rozdil = MathHelper.WrapAngle(chci - mam);
                mam += MathHelper.Clamp(rozdil, -otaceni * dt, otaceni * dt);
                smer = new Vector2((float)Math.Cos(mam), (float)Math.Sin(mam));

                // v ostré zatáčce zpomalí, jinak by kolem stojícího hráče jen kroužil
                if (stav == Stav.Utoci)
                    rychlost *= Math.Max(0.35f, (float)Math.Cos(MathHelper.WrapAngle(chci - mam)));
            }
            Pozice += smer * rychlost;
            uhel = (float)Math.Atan2(smer.X, -smer.Y);

            // drak neopustí ostrov (smí jen kousek nad okraj)
            Vector2 odStredu = Pozice - stred;
            float maxVzdalenost = polomerOstrova + Biome.DLAZDICE;
            if (odStredu.Length() > maxVzdalenost)
                Pozice = stred + Smer(odStredu) * maxVzdalenost;

            // náraz do hráče: zraní, odhodí a proletí dál
            if (Vector2.Distance(Pozice, hrac) < POLOMER_TELA + POLOMER_HRACE && casUtoku <= 0)
            {
                casUtoku = 1.2f;
                OdhozHrace = Smer(hrac - Pozice + smer * 40) * 18;
                if (stav == Stav.Utoci)
                {
                    stav = Stav.Prolet;
                    casStavu = 0.6f;
                }
                return 6;
            }
            return 0;
        }

        static Vector2 Smer(Vector2 v)
        {
            return v == Vector2.Zero ? new Vector2(0, 1) : Vector2.Normalize(v);
        }

        public void Zasah(float poskozeni)
        {
            Zdravi -= Sedi ? poskozeni * 2 : poskozeni;     // sedícího draka zasáhneš líp
            CasZraneni = 0.2f;
        }

        public void Kresli(SpriteBatch sb, Vector2 kamera)
        {
            Texture2D t = Textury.Drak;
            Color barva = CasZraneni > 0 ? new Color(255, 100, 100) : Color.White;

            // stín pod drakem (když sedí, je stín těsně pod ním)
            Vector2 stin = Sedi ? new Vector2(6, 8) : new Vector2(25, 35);
            sb.Draw(t, Pozice - kamera + stin, null, Color.Black * 0.3f, uhel,
                    new Vector2(t.Width / 2f, t.Height / 2f), (float)VELIKOST / t.Width * 0.9f, SpriteEffects.None, 0);

            sb.Draw(t, Pozice - kamera, null, barva, uhel,
                    new Vector2(t.Width / 2f, t.Height / 2f), (float)VELIKOST / t.Width, SpriteEffects.None, 0);
        }
    }
}
