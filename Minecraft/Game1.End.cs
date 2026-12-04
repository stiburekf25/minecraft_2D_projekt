using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Minecraft
{
    // End jako v Minecraftu:
    //  - v normálním světě je hodně zřícenin s portálem (12 rámů), hozené oko Endu ukazuje cestu k nejbližší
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

        // zříceniny s portálem: klíč kusu -> rámy s okem, (sloupec, řádek) ve zřícenině
        // (klíč ve slovníku = zřícenina už je postavená)
        Dictionary<Point, HashSet<Point>> oka_zricenin = new Dictionary<Point, HashSet<Point>>();
        Point posledni_zricenina;                      // odkud hráč vstoupil do Endu (tam se vrátí)
        bool PortalAktivni(Point klic) => oka_zricenin.TryGetValue(klic, out HashSet<Point> oka) && oka.Count == POCET_RAMU;

        // hozené oko Endu
        const float LET_OKA = 1.2f;                    // sekund letu
        const float VZNASENI_OKA = 1f;                 // sekund vznášení na konci
        bool oko_leti;
        float cas_oka;
        Vector2 oko_odkud, oko_kam;
        Point oko_zricenina;                           // ke které zřícenině letí (kvůli šipce)

        List<Vector2> krystaly = new List<Vector2>();  // středy krystalů ve světě
        int krystal_leci = -1;                         // který krystal teď léčí draka (kvůli paprsku)
        Vector2 odhoz_hrace;
        float cas_endu;                                // pro animaci portálu

        static Vector2 PoziceZriceniny(Point klic) => new Vector2(klic.X * Biome.VELIKOST, klic.Y * Biome.VELIKOST);

        static Rectangle PortalZriceniny(Point klic) => new Rectangle(
            (int)PoziceZriceniny(klic).X + Biome.PORTAL_ZACATEK * Biome.DLAZDICE,
            (int)PoziceZriceniny(klic).Y + Biome.PORTAL_ZACATEK * Biome.DLAZDICE,
            3 * Biome.DLAZDICE, 3 * Biome.DLAZDICE);

        // klíč kusu, ve kterém je bod světa (Floor kvůli záporným souřadnicím)
        static Point KusNa(Vector2 bod) => new Point((int)Math.Floor(bod.X / Biome.VELIKOST), (int)Math.Floor(bod.Y / Biome.VELIKOST));

        // vnitřek výstupního portálu 3x3 kolem dlaždice (0, 0)
        static readonly Rectangle VYSTUPNI_PORTAL = new Rectangle(-Biome.DLAZDICE, -Biome.DLAZDICE, 3 * Biome.DLAZDICE, 3 * Biome.DLAZDICE);

        partial void AktualizujEnd(float dt)
        {
            cas_endu += dt;

            if (!HracVEndu) AktualizujZricenu(dt);
            else AktualizujOstrov(dt);
        }

        // ---------- normální svět ----------

        void AktualizujZricenu(float dt)
        {
            // zříceniny v okolních oblastech se postaví, jakmile se vygeneruje jejich kus (ještě než se nakreslí)
            Point oblast = Biome.OblastKusu(KusNa(StredHrace()));
            for (int oy = oblast.Y - 1; oy <= oblast.Y + 1; oy++)
                for (int ox = oblast.X - 1; ox <= oblast.X + 1; ox++)
                {
                    Point? klic = Biome.ZriceninaVOblasti(ox, oy);
                    if (klic != null && !oka_zricenin.ContainsKey(klic.Value) && svet.TryGetValue(klic.Value, out Biome biom))
                        PostavZricenu(klic.Value, biom);
                }

            // pravé tlačítko s okem v ruce: na rám = vložit oko, jinam = hodit oko
            MouseState mys = Mouse.GetState();
            bool prave = mys.RightButton == ButtonState.Pressed && predchozi_mys.RightButton == ButtonState.Released;
            if (prave && IsActive && !obrazovka_inventare.Otevreno && inventar.VybranySlot.Predmet == Predmet.OkoEndu)
            {
                if (ma_cil && cil_biom.JeRamPortalu(cil_r, cil_s))
                    VlozOko(KusNa(cil_biom.RectKusu(0, 0).Location.ToVector2()), cil_r, cil_s);
                else if (!(ma_cil && cil_biom.JePostel(cil_r, cil_s)))     // na posteli se jen spí
                    HodOko();
            }

            if (oko_leti) AktualizujOko(dt);

            Point kus_hrace = KusNa(StredHrace());
            if (PortalAktivni(kus_hrace) && PortalZriceniny(kus_hrace).Contains(StredHrace()))
            {
                posledni_zricenina = kus_hrace;
                VstupDoEndu();
            }
        }

        void PostavZricenu(Point klic, Biome biom)
        {
            biom.PostavZricenu();

            // pár rámů už oko má (ale nikdy všechny)
            HashSet<Point> oka = new HashSet<Point>();
            for (int r = 0; r < Biome.POCET; r++)
                for (int s = 0; s < Biome.POCET; s++)
                    if (biom.JeRamPortalu(r, s) && nahoda.NextDouble() < 0.25 && oka.Count < POCET_RAMU - 1)
                        oka.Add(new Point(s, r));
            oka_zricenin[klic] = oka;
        }

        // vrátí true, když se oko vložilo
        bool VlozOko(Point klic, int r, int s)
        {
            if (!oka_zricenin.TryGetValue(klic, out HashSet<Point> oka) || !svet[klic].JeRamPortalu(r, s) ||
                inventar.VybranySlot.Predmet != Predmet.OkoEndu) return false;

            if (!oka.Add(new Point(s, r)))
            {
                UkazZpravu("V tomhle rámu už oko je.");
                return false;
            }

            inventar.OdeberZVybraneho(1);
            if (PortalAktivni(klic)) UkazZpravu("Portál do Endu se otevřel!", 4f);
            else UkazZpravu("Oko vloženo. Zbývá " + (POCET_RAMU - oka.Count) + ".");
            return true;
        }

        // nejbližší zřícenina (podle generátoru, nemusí být ještě postavená)
        bool NajdiZricenu(out Point nejblizsi)
        {
            nejblizsi = Point.Zero;
            float nejmene = float.MaxValue;
            Point oblast = Biome.OblastKusu(KusNa(StredHrace()));
            for (int oy = oblast.Y - 2; oy <= oblast.Y + 2; oy++)
                for (int ox = oblast.X - 2; ox <= oblast.X + 2; ox++)
                {
                    Point? klic = Biome.ZriceninaVOblasti(ox, oy);
                    if (klic == null) continue;
                    float d = Vector2.Distance(PortalZriceniny(klic.Value).Center.ToVector2(), StredHrace());
                    if (d < nejmene)
                    {
                        nejmene = d;
                        nejblizsi = klic.Value;
                    }
                }
            return nejmene < float.MaxValue;
        }

        // oko vyletí 6 bloků směrem k nejbližší zřícenině (když je blízko, doletí přímo nad portál)
        void HodOko()
        {
            if (oko_leti) return;       // jedno oko naráz
            if (!NajdiZricenu(out oko_zricenina))
            {
                UkazZpravu("Oko Endu nic necítí.");
                return;
            }

            inventar.OdeberZVybraneho(1);
            oko_leti = true;
            cas_oka = 0;
            oko_odkud = StredHrace();
            Vector2 k_portalu = PortalZriceniny(oko_zricenina).Center.ToVector2() - oko_odkud;
            if (k_portalu.Length() < 1.5f * Biome.VELIKOST) oko_kam = oko_odkud + k_portalu;
            else oko_kam = oko_odkud + Vector2.Normalize(k_portalu) * 6 * Biome.DLAZDICE;
        }

        void AktualizujOko(float dt)
        {
            cas_oka += dt;
            if (cas_oka >= LET_OKA + VZNASENI_OKA) DopadOka();
        }

        // jako v Minecraftu: 80 % oko spadne a vezmeš si ho zpátky, 20 % se rozbije
        void DopadOka()
        {
            oko_leti = false;
            if (nahoda.NextDouble() < 0.2) UkazZpravu("Oko Endu se rozbilo");
            else if (!inventar.Pridej(Predmet.OkoEndu, 1)) UkazZpravu("Oko Endu spadlo, ale máš plný inventář.");
        }

        // kde oko je (na obrazovce shora: "výška" = posun nahoru) a jak je velké
        Vector2 PoziceOka(float cas, out float vyska)
        {
            float t = Math.Min(1, cas / LET_OKA);
            // vyletí obloukem nahoru a klesne přesně nad cíl, pak se jen trochu pohupuje
            vyska = (float)Math.Sin(t * Math.PI) * 40 + (cas > LET_OKA ? (float)Math.Abs(Math.Sin(cas * 6)) * 6 : 0);
            return Vector2.Lerp(oko_odkud, oko_kam, 1 - (1 - t) * (1 - t));    // zpomaluje ke konci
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

            // vedle portálu, ze kterého jsi přišel, ne na něj (jinak by tě hned poslal zpátky)
            Vector2 vedle = PoziceZriceniny(posledni_zricenina) + new Vector2(4.5f, 7.5f) * Biome.DLAZDICE;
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
                foreach (KeyValuePair<Point, HashSet<Point>> zricenina in oka_zricenin)
                {
                    // jen zříceniny poblíž obrazovky
                    if (Vector2.Distance(PoziceZriceniny(zricenina.Key), kamera) > 3 * Biome.VELIKOST) continue;
                    Biome biom = svet[zricenina.Key];

                    // oka v rámech
                    foreach (Point p in zricenina.Value)
                    {
                        Rectangle kus = biom.RectKusu(p.Y, p.X);
                        kus.Offset(-(int)kamera.X, -(int)kamera.Y);
                        kus.Inflate(-16, -16);
                        _spriteBatch.Draw(Textury.Predmety[Predmet.OkoEndu], kus, Color.White);
                    }

                    if (PortalAktivni(zricenina.Key))
                        for (int r = 0; r < 3; r++)
                            for (int s = 0; s < 3; s++)
                                KresliPortal(biom.RectKusu(Biome.PORTAL_ZACATEK + r, Biome.PORTAL_ZACATEK + s), kamera);
                }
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
            // hozené oko se kreslí až nad Stevem a tmou (svítí)
            if (HracVEndu || !oko_leti) return;
            Vector2 kamera = Kamera();

            // jiskřičky za okem = kde bylo před chvílí
            for (int i = 6; i >= 1; i--)
            {
                float cas = cas_oka - i * 0.05f;
                if (cas < 0) continue;
                Vector2 jiskra = PoziceOka(cas, out float v) - kamera - new Vector2(0, v);
                int velikost = 8 - i;
                Color barva = i % 2 == 0 ? new Color(200, 120, 255) : new Color(120, 230, 210);
                hud.Obdelnik(_spriteBatch, new Rectangle((int)jiskra.X - velikost / 2 + (i * 7 % 5 - 2), (int)jiskra.Y - velikost / 2, velikost, velikost),
                             barva * (1 - i / 7f));
            }

            // oko se při stoupání zmenšuje (je dál od kamery)
            Vector2 oko = PoziceOka(cas_oka, out float vyska) - kamera - new Vector2(0, vyska);
            int rozmer = (int)(36 - vyska * 0.3f);
            _spriteBatch.Draw(Textury.Predmety[Predmet.OkoEndu], new Rectangle((int)oko.X - rozmer / 2, (int)oko.Y - rozmer / 2, rozmer, rozmer), Color.White);

            // dokud oko letí, nahoře je i šipka ke zřícenině
            Vector2 k_portalu = PortalZriceniny(oko_zricenina).Center.ToVector2() - StredHrace();
            hud.KresliSipkuKEndu(_spriteBatch, (float)Math.Atan2(k_portalu.X, -k_portalu.Y),
                                 (int)(k_portalu.Length() / Biome.DLAZDICE));
        }
    }
}
