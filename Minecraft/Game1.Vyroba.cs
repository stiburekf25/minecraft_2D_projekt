using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Minecraft
{
    // pece a pochodně (světlo v noci)
    public partial class Game1
    {
        const int DOSVIT_POCHODNE = 6;      // na kolik políček pochodeň svítí (v MC 14, tady kratší, ať je noc znát)
        const int BEZ_PRISER = 8;           // v tolika políčkách od pochodně se nespawnují příšery
        const float MAX_TMA = 0.85f;        // jak moc je tma tam, kam nic nesvítí

        partial void AktualizujVyroba(float dt)
        {
            // všechny pece ve světě pečou, i když je hráč nemá otevřené
            foreach (Biome biom in svet.Values)
                biom.AktualizujPece(dt);
        }

        // rozbitá pec vysype obsah do inventáře (jako truhla)
        void VysypPec(Biome biom, int r, int s)
        {
            if (!biom.JePec(r, s)) return;
            Pec pec = biom.DejPec(r, s);

            bool vseSeVeslo = true;
            foreach (Slot slot in new[] { pec.Vstup, pec.Palivo, pec.Vystup })
                if (!slot.JePrazdny)
                    vseSeVeslo &= inventar.Pridej(slot.Predmet, slot.Pocet);
            if (!vseSeVeslo) UkazZpravu("Inventář je plný, něco z pece se ztratilo!");
        }

        // středy všech pochodní v dané oblasti světa
        List<Vector2> Pochodne(Rectangle oblast)
        {
            var seznam = new List<Vector2>();
            foreach (Biome biom in svet.Values)
                if (biom.Oblast.Intersects(oblast))
                    biom.PridejPochodne(seznam);
            return seznam;
        }

        bool BlizkoPochodne(Vector2 kde)
        {
            int dosah = BEZ_PRISER * Biome.DLAZDICE;
            Rectangle okoli = new Rectangle((int)kde.X - dosah, (int)kde.Y - dosah, 2 * dosah, 2 * dosah);
            foreach (Vector2 p in Pochodne(okoli))
                if (Vector2.Distance(p, kde) <= dosah)
                    return true;
            return false;
        }

        // noc: každé viditelné políčko se ztmaví podle toho, kolik na něj svítí pochodní (a trochu hráč)
        void KresliTmu(Vector2 kamera, float tma)
        {
            if (tma <= 0) return;

            const int D = Biome.DLAZDICE;
            int sirka = _graphics.PreferredBackBufferWidth;
            int vyska = _graphics.PreferredBackBufferHeight;

            // rozsah viditelných políček (Floor kvůli záporným souřadnicím)
            int s0 = (int)Math.Floor(kamera.X / D), s1 = (int)Math.Floor((kamera.X + sirka) / D);
            int r0 = (int)Math.Floor(kamera.Y / D), r1 = (int)Math.Floor((kamera.Y + vyska) / D);

            // pochodně kousek za okrajem obrazovky svítí taky dovnitř
            int okraj = DOSVIT_POCHODNE * D;
            List<Vector2> pochodne = Pochodne(new Rectangle(s0 * D - okraj, r0 * D - okraj,
                (s1 - s0 + 1) * D + 2 * okraj, (r1 - r0 + 1) * D + 2 * okraj));
            Vector2 hrac = StredHrace();

            for (int r = r0; r <= r1; r++)
                for (int s = s0; s <= s1; s++)
                {
                    Vector2 stred = new Vector2(s * D + D / 2, r * D + D / 2);

                    // hráč kolem sebe trochu vidí
                    float svetlo = 0.4f * Math.Max(0, 1 - Vector2.Distance(stred, hrac) / (3f * D));
                    foreach (Vector2 p in pochodne)
                        svetlo = Math.Max(svetlo, 1 - Vector2.Distance(stred, p) / (DOSVIT_POCHODNE * D));

                    // světlo po schodech jako úrovně světla v MC
                    svetlo = (float)Math.Floor(svetlo * DOSVIT_POCHODNE) / DOSVIT_POCHODNE;

                    Rectangle kam = new Rectangle((int)(s * D - kamera.X), (int)(r * D - kamera.Y), D, D);
                    hud.Obdelnik(_spriteBatch, kam, new Color(5, 5, 30) * (tma * MAX_TMA * (1 - svetlo)));
                }
        }
    }
}
