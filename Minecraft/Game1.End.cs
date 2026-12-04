using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Minecraft
{
    // End jako v Minecraftu:
    //  - v normálním světě je zřícenina s portálem (12 rámů), oko Endu ukazuje cestu
    //  - vložíš oka do všech rámů -> portál se otevře -> vstoupíš do Endu
    //  - End = samostatný svět: ostrov uprostřed prázdnoty, krystaly na sloupech léčí draka
    //  - po smrti draka se otevře výstupní portál uprostřed a vrátí tě domů
    public partial class Game1
    {
        const int POCET_RAMU = 12;
        static readonly Vector2 STRED_ENDU = new Vector2(Biome.DLAZDICE / 2, Biome.DLAZDICE / 2);   // střed dlaždice (0, 0)
        const float HRANICE_OSTROVA = (Biome.POLOMER_OSTROVA - 2) * Biome.DLAZDICE;    // dál hráč nedojde (pod ním je pevná zem)

        bool v_endu;
        bool HracVEndu => v_endu;

        // oba světy (aktivní je vždycky ten ve "svet" a "moby")
        Dictionary<Point, Biome> svet_hore;
        Dictionary<Point, Biome> svet_endu;
        List<Mob> moby_hore;

        // zřícenina s portálem
        bool zricenina_vybrana;
        bool zricenina_postavena;
        Point klic_zriceniny;
        HashSet<Point> oka = new HashSet<Point>();     // rámy s okem, (sloupec, řádek) ve zřícenině
        bool PortalAktivni => oka.Count == POCET_RAMU;

        List<Vector2> krystaly = new List<Vector2>();  // středy krystalů ve světě
        int krystal_leci = -1;                         // který krystal teď léčí draka (kvůli paprsku)
        Vector2 odhoz_hrace;
        float cas_endu;                                // pro animaci portálu

        Vector2 PoziceZriceniny => new Vector2(klic_zriceniny.X * Biome.VELIKOST, klic_zriceniny.Y * Biome.VELIKOST);

        Rectangle PortalZriceniny => new Rectangle(
            (int)PoziceZriceniny.X + Biome.PORTAL_ZACATEK * Biome.DLAZDICE,
            (int)PoziceZriceniny.Y + Biome.PORTAL_ZACATEK * Biome.DLAZDICE,
            3 * Biome.DLAZDICE, 3 * Biome.DLAZDICE);

        // vnitřek výstupního portálu 3x3 kolem dlaždice (0, 0)
        static readonly Rectangle VYSTUPNI_PORTAL = new Rectangle(-Biome.DLAZDICE, -Biome.DLAZDICE, 3 * Biome.DLAZDICE, 3 * Biome.DLAZDICE);

        partial void AktualizujEnd(float dt)
        {
            cas_endu += dt;

            if (!HracVEndu) AktualizujZricenu();
            else AktualizujOstrov(dt);
        }

        // ---------- normální svět ----------

        void AktualizujZricenu()
        {
            // zřícenina leží náhodným směrem 5 biomů od startu
            if (!zricenina_vybrana)
            {
                zricenina_vybrana = true;
                double smer = nahoda.NextDouble() * Math.PI * 2;
                klic_zriceniny = new Point((int)Math.Round(Math.Cos(smer) * 5), (int)Math.Round(Math.Sin(smer) * 5));
            }

            // postaví se, jakmile se vygeneruje její biom (ještě než se nakreslí)
            if (!zricenina_postavena && svet.TryGetValue(klic_zriceniny, out Biome biom))
            {
                zricenina_postavena = true;
                biom.PostavZricenu();

                // pár rámů už oko má (ale nikdy všechny)
                for (int r = 0; r < Biome.POCET; r++)
                    for (int s = 0; s < Biome.POCET; s++)
                        if (biom.JeRamPortalu(r, s) && nahoda.NextDouble() < 0.25 && oka.Count < POCET_RAMU - 1)
                            oka.Add(new Point(s, r));
            }

            // pravé tlačítko na rám = vložit oko
            MouseState mys = Mouse.GetState();
            bool prave = mys.RightButton == ButtonState.Pressed && predchozi_mys.RightButton == ButtonState.Released;
            if (prave && IsActive && !obrazovka_inventare.Otevreno && ma_cil && zricenina_postavena &&
                cil_biom == svet[klic_zriceniny])
                VlozOko(cil_r, cil_s);

            if (PortalAktivni && PortalZriceniny.Contains(StredHrace()))
                VstupDoEndu();
        }

        // vrátí true, když se oko vložilo
        bool VlozOko(int r, int s)
        {
            Biome biom = svet[klic_zriceniny];
            if (!biom.JeRamPortalu(r, s) || inventar.VybranySlot.Predmet != Predmet.OkoEndu) return false;

            if (!oka.Add(new Point(s, r)))
            {
                UkazZpravu("V tomhle rámu už oko je.");
                return false;
            }

            inventar.OdeberZVybraneho(1);
            if (PortalAktivni) UkazZpravu("Portál do Endu se otevřel!", 4f);
            else UkazZpravu("Oko vloženo. Zbývá " + (POCET_RAMU - oka.Count) + ".");
            return true;
        }

        void VstupDoEndu()
        {
            // End se vygeneruje celý najednou a s rezervou, aby GenerujOkoli nepřidalo normální biomy
            if (svet_endu == null)
            {
                svet_endu = new Dictionary<Point, Biome>();
                for (int by = -5; by <= 4; by++)
                    for (int bx = -6; bx <= 5; bx++)
                    {
                        Biome biom = new Biome(textury_vsech_biomu, Katalog.TypBiomu.End, new Vector2(bx * Biome.VELIKOST, by * Biome.VELIKOST));
                        biom.UdelejOstrov();
                        svet_endu[new Point(bx, by)] = biom;
                    }

                foreach (Point p in Biome.SloupyEndu())
                    krystaly.Add(new Vector2((p.X + 0.5f) * Biome.DLAZDICE, (p.Y + 0.5f) * Biome.DLAZDICE));
            }

            svet_hore = svet;
            moby_hore = moby;
            svet = svet_endu;
            moby = new List<Mob>();     // v Endu jsou jen drak a krystaly
            v_endu = true;
            odhoz_hrace = Vector2.Zero;
            pozice_hrace = STRED_ENDU + new Vector2(0, 10 * Biome.DLAZDICE) - velikost_hrace / 2;
            UkazZpravu(drak.Zivy ? "Vítej v Endu! Znič krystaly a poraz draka." : "Vítej zpátky v Endu.", 4f);
        }

        void OpustEnd()
        {
            svet = svet_hore;
            moby = moby_hore;
            v_endu = false;
            odhoz_hrace = Vector2.Zero;

            // vedle portálu, ne na něj (jinak by tě hned poslal zpátky)
            Vector2 vedle = PoziceZriceniny + new Vector2(4.5f, 7.5f) * Biome.DLAZDICE;
            pozice_hrace = vedle - velikost_hrace / 2;
        }

        // ---------- End ----------

        void AktualizujOstrov(float dt)
        {
            // odhození od draka + hráč nesmí spadnout z ostrova
            pozice_hrace += odhoz_hrace;
            odhoz_hrace *= 0.85f;
            Vector2 od_stredu = StredHrace() - STRED_ENDU;
            if (od_stredu.Length() > HRANICE_OSTROVA)
                pozice_hrace = STRED_ENDU + Vector2.Normalize(od_stredu) * HRANICE_OSTROVA - velikost_hrace / 2;

            // levé tlačítko na krystal = rozbít
            MouseState mys = Mouse.GetState();
            bool leve = mys.LeftButton == ButtonState.Pressed && predchozi_mys.LeftButton == ButtonState.Released;
            if (leve && IsActive && !obrazovka_inventare.Otevreno)
            {
                Vector2 mys_svet = mys.Position.ToVector2() + Kamera();
                for (int i = 0; i < krystaly.Count; i++)
                    if (Vector2.Distance(krystaly[i], mys_svet) < 26 && Vector2.Distance(krystaly[i], StredHrace()) <= DOSAH)
                    {
                        ZnicKrystal(i);
                        break;
                    }
            }

            if (drak.Zivy)
            {
                // nejbližší krystal (do 10 bloků) draka pomalu léčí
                krystal_leci = -1;
                for (int i = 0; i < krystaly.Count; i++)
                    if (Vector2.Distance(krystaly[i], drak.Pozice) < 10 * Biome.DLAZDICE &&
                        (krystal_leci < 0 || Vector2.Distance(krystaly[i], drak.Pozice) < Vector2.Distance(krystaly[krystal_leci], drak.Pozice)))
                        krystal_leci = i;
                if (krystal_leci >= 0)
                    drak.Zdravi = Math.Min(Drak.MAX_ZDRAVI, drak.Zdravi + 2 * dt);

                float utok = drak.Aktualizuj(dt, StredHrace());
                if (utok > 0)
                {
                    odhoz_hrace = drak.OdhozHrace;
                    ZranHrace(utok, "Zabil tě Ender drak!");    // může tě zabít a poslat domů
                }
            }
            else if (VYSTUPNI_PORTAL.Contains(StredHrace()))
            {
                OpustEnd();
                UkazZpravu("Jsi zpátky doma.");
            }
        }

        void ZnicKrystal(int i)
        {
            krystaly.RemoveAt(i);
            UkazZpravu(krystaly.Count > 0 ? "Krystal zničen! Zbývá " + krystaly.Count + "." : "Všechny krystaly jsou zničené!");
        }

        // ---------- kreslení ----------

        // tmavý portál s poletujícími hvězdičkami (kam = dlaždice ve světě)
        void KresliPortal(Rectangle kam, Vector2 kamera)
        {
            Rectangle naObrazovce = kam;
            naObrazovce.Offset(-(int)kamera.X, -(int)kamera.Y);
            hud.Obdelnik(_spriteBatch, naObrazovce, new Color(8, 4, 22));

            Color[] barvy = { new Color(120, 230, 210), new Color(200, 120, 255), Color.White };
            for (int i = 0; i < 6; i++)
            {
                // každá hvězda má svoje místo a pomalu pluje dolů
                int h = (kam.X * 31 + kam.Y * 17 + i * 101) & 0xFFFF;
                int x = h % (kam.Width - 4);
                int y = (int)((h / 7 + cas_endu * (12 + i * 5)) % (kam.Height - 4));
                hud.Obdelnik(_spriteBatch, new Rectangle(naObrazovce.X + x, naObrazovce.Y + y, 4, 4), barvy[i % 3] * 0.8f);
            }
        }

        partial void KresliSvetEnd(Vector2 kamera)
        {
            if (!HracVEndu)
            {
                if (!zricenina_postavena) return;
                Biome biom = svet[klic_zriceniny];

                // oka v rámech
                foreach (Point p in oka)
                {
                    Rectangle kus = biom.RectKusu(p.Y, p.X);
                    kus.Offset(-(int)kamera.X, -(int)kamera.Y);
                    kus.Inflate(-16, -16);
                    _spriteBatch.Draw(Textury.Predmety[Predmet.OkoEndu], kus, Color.White);
                }

                if (PortalAktivni)
                    for (int r = 0; r < 3; r++)
                        for (int s = 0; s < 3; s++)
                            KresliPortal(biom.RectKusu(Biome.PORTAL_ZACATEK + r, Biome.PORTAL_ZACATEK + s), kamera);
                return;
            }

            // výstupní portál: dokud drak žije, je to jen tmavý kámen
            for (int r = -1; r <= 1; r++)
                for (int s = -1; s <= 1; s++)
                {
                    Rectangle kus = new Rectangle(s * Biome.DLAZDICE, r * Biome.DLAZDICE, Biome.DLAZDICE, Biome.DLAZDICE);
                    if (!drak.Zivy && (r != 0 || s != 0))
                        KresliPortal(kus, kamera);
                    else
                    {
                        kus.Offset(-(int)kamera.X, -(int)kamera.Y);
                        hud.Obdelnik(_spriteBatch, kus, new Color(55, 55, 60));
                        hud.Ramecek(_spriteBatch, kus, new Color(35, 35, 40), 3);
                    }
                }

            // dračí vejce na sloupku uprostřed
            if (!drak.Zivy)
            {
                Rectangle vejce = new Rectangle(12, 8, 40, 48);
                vejce.Offset(-(int)kamera.X, -(int)kamera.Y);
                _spriteBatch.Draw(Textury.Predmety[Predmet.DraciVejce], vejce, Color.White);
            }

            // krystaly na sloupech (pomalu se vznáší) + paprsek k drakovi
            for (int i = 0; i < krystaly.Count; i++)
            {
                Vector2 k = krystaly[i] - kamera + new Vector2(0, (float)Math.Sin(cas_endu * 2 + i) * 4);
                if (i == krystal_leci && drak.Zivy)
                {
                    Vector2 k_drakovi = drak.Pozice - kamera - k;
                    _spriteBatch.Draw(Textury.Pixel, k, null, new Color(255, 150, 255) * 0.7f,
                                      (float)Math.Atan2(k_drakovi.Y, k_drakovi.X), new Vector2(0, 0.5f),
                                      new Vector2(k_drakovi.Length(), 3), SpriteEffects.None, 0);
                }
                _spriteBatch.Draw(Textury.Krystal, new Rectangle((int)k.X - 22, (int)k.Y - 22, 44, 44), Color.White);
            }
        }

        partial void KresliUIEnd()
        {
            // s okem Endu v ruce ukazuje šipka cestu k portálu
            if (HracVEndu || !zricenina_vybrana || inventar.VybranySlot.Predmet != Predmet.OkoEndu) return;

            Vector2 k_portalu = PortalZriceniny.Center.ToVector2() - StredHrace();
            hud.KresliSipkuKEndu(_spriteBatch, (float)Math.Atan2(k_portalu.X, -k_portalu.Y),
                                 (int)(k_portalu.Length() / Biome.DLAZDICE));
        }
    }
}
