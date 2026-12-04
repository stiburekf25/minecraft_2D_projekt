using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Minecraft
{
    // Kniha receptů jako v Minecraftu (zelená knížka u craftingu):
    //  - vlevo od inventáře mřížka se všemi věcmi, které jdou vyrobit
    //  - co teď vyrobit jde = normálně, co ne = ztmavené s červeným pozadím
    //  - LMB = naskládá suroviny do mřížky, Shift + LMB = kolik se vejde
    //  - LMB na recept, na který nemám = průhledná ukázka tvaru v mřížce
    internal partial class InventarObrazovka
    {
        const int KNIHA_SLOUPCU = 5;
        const int KNIHA_RADKU = 5;
        const int KNIHA_SIRKA = KNIHA_SLOUPCU * KROK - MEZERA + 2 * OKRAJ;
        const int KNIHA_MEZERA = 8;

        bool knihaOtevrena = false;     // pamatuje se i mezi otevřeními inventáře
        bool jenVyrobitelne = false;    // tlačítko "Jen co můžu vyrobit"
        int stranka = 0;
        Recept duch;                    // recept ukázaný průhledně v mřížce (null = žádný)
        string duchOtisk;               // jak vypadala mřížka, když se duch ukázal

        // recepty seskupené podle výsledku (prkna mají víc receptů, ale v knize jsou jednou)
        static List<List<Recept>> skupiny;

        static List<List<Recept>> Skupiny()
        {
            if (skupiny != null) return skupiny;
            skupiny = new List<List<Recept>>();
            foreach (Recept r in Crafting.Recepty)
            {
                List<Recept> skupina = skupiny.Find(s => s[0].Vysledek == r.Vysledek);
                if (skupina == null) skupiny.Add(new List<Recept> { r });
                else skupina.Add(r);
            }
            return skupiny;
        }

        // kniha jde jen u craftingu, ne u truhly a pece
        bool KnihaVidet => knihaOtevrena && !JeTruhla && !JePec;

        int KnihaX => PanelX - KNIHA_MEZERA - KNIHA_SIRKA;
        Rectangle PanelKnihy => new Rectangle(KnihaX, PanelY, KNIHA_SIRKA, VYSKA);
        Rectangle TlacitkoKnihy => new Rectangle(RectVystupu.X + 5, RectVystupu.Bottom + 10, 40, 36);
        Rectangle TlacitkoFiltru => new Rectangle(KnihaX + OKRAJ, PanelY + OKRAJ + 28, KNIHA_SIRKA - 2 * OKRAJ, 28);
        Rectangle SipkaZpet => new Rectangle(KnihaX + OKRAJ, PanelY + VYSKA - OKRAJ - 32, 44, 32);
        Rectangle SipkaDal => new Rectangle(KnihaX + KNIHA_SIRKA - OKRAJ - 44, PanelY + VYSKA - OKRAJ - 32, 44, 32);

        Rectangle RectReceptu(int i) =>
            new Rectangle(KnihaX + OKRAJ + (i % KNIHA_SLOUPCU) * KROK, PanelY + OKRAJ + 70 + (i / KNIHA_SLOUPCU) * KROK, SLOT, SLOT);

        // ---------- co jde vyrobit ----------

        bool VejdeSeDoMrizky(Recept r) => r.Sirka <= n && r.Vyska <= n;

        // kolik kusů od každé suroviny recept potřebuje
        static Dictionary<Predmet, int> Suroviny(Recept r)
        {
            var suroviny = new Dictionary<Predmet, int>();
            foreach (Predmet p in r.Vzor)
                if (p != Predmet.Nic)
                    suroviny[p] = suroviny.GetValueOrDefault(p) + 1;
            return suroviny;
        }

        // počítá se inventář i to, co už leží v mřížce
        int Mam(Predmet p)
        {
            int pocet = inv.Spocitej(p);
            for (int i = 0; i < n * n; i++)
                if (mrizka[i].Predmet == p) pocet += mrizka[i].Pocet;
            return pocet;
        }

        bool MuzuVyrobit(Recept r)
        {
            if (!VejdeSeDoMrizky(r)) return false;
            foreach (var s in Suroviny(r))
                if (Mam(s.Key) < s.Value) return false;
            return true;
        }

        Recept Vyrobitelny(List<Recept> skupina) => skupina.Find(MuzuVyrobit);

        // který recept ze skupiny ukázat (v bublině a jako ducha)
        Recept Ukazkovy(List<Recept> skupina) => Vyrobitelny(skupina) ?? skupina.Find(VejdeSeDoMrizky) ?? skupina[0];

        List<List<Recept>> Zobrazene() =>
            jenVyrobitelne ? Skupiny().FindAll(s => Vyrobitelny(s) != null) : Skupiny();

        int PocetStran => Math.Max(1, (Zobrazene().Count + KNIHA_SLOUPCU * KNIHA_RADKU - 1) / (KNIHA_SLOUPCU * KNIHA_RADKU));

        // skupina receptů pod myší (null = žádná)
        List<Recept> SkupinaPodMysi(Point mys)
        {
            List<List<Recept>> zobrazene = Zobrazene();
            for (int i = 0; i < KNIHA_SLOUPCU * KNIHA_RADKU; i++)
            {
                int index = stranka * KNIHA_SLOUPCU * KNIHA_RADKU + i;
                if (index < zobrazene.Count && RectReceptu(i).Contains(mys))
                    return zobrazene[index];
            }
            return null;
        }

        // ---------- ovládání ----------

        // vrátí true, když klik patřil knize
        bool KlikNaKnihu(Point mys, bool shift)
        {
            if (JeTruhla || JePec) return false;

            if (TlacitkoKnihy.Contains(mys))
            {
                knihaOtevrena = !knihaOtevrena;
                return true;
            }
            if (!knihaOtevrena || !PanelKnihy.Contains(mys)) return false;

            if (TlacitkoFiltru.Contains(mys))
                jenVyrobitelne = !jenVyrobitelne;
            else if (SipkaZpet.Contains(mys))
                stranka--;
            else if (SipkaDal.Contains(mys))
                stranka++;
            else
            {
                List<Recept> skupina = SkupinaPodMysi(mys);
                if (skupina != null) KlikNaRecept(skupina, shift);
            }

            // stránka musí existovat i po zapnutí filtru
            stranka = Math.Clamp(stranka, 0, PocetStran - 1);
            return true;
        }

        void KlikNaRecept(List<Recept> skupina, bool shift)
        {
            Recept r = Vyrobitelny(skupina);
            if (r != null)
            {
                Napln(r, shift);
                return;
            }

            // nemám suroviny: jen se ukáže tvar receptu, nic se nepřesouvá
            duch = skupina.Find(VejdeSeDoMrizky);
            duchOtisk = OtiskMrizky();
        }

        // text s obsahem mřížky, podle něj se pozná, že se mřížka změnila
        string OtiskMrizky()
        {
            string otisk = "";
            foreach (Slot slot in mrizka) otisk += slot.Predmet + ":" + slot.Pocet + ",";
            return otisk;
        }

        // vrátí věci z mřížky do inventáře; když by se nevešly, nevrátí nic (nic se neztratí)
        bool VratMrizku()
        {
            Inventar zkouska = inv.Kopie();
            for (int i = 0; i < n * n; i++)
                if (!mrizka[i].JePrazdny && !zkouska.Pridej(mrizka[i].Predmet, mrizka[i].Pocet))
                    return false;

            for (int i = 0; i < n * n; i++)
                VratDoInventare(mrizka[i]);
            return true;
        }

        // naskládá suroviny z inventáře do mřížky ve tvaru receptu
        void Napln(Recept r, bool vsechno)
        {
            if (!VratMrizku()) return;

            int sad = 1;
            if (vsechno)
            {
                // kolik sad dovolí suroviny a kolik se vejde do jednoho políčka
                sad = int.MaxValue;
                foreach (var s in Suroviny(r))
                    sad = Math.Min(sad, Math.Min(inv.Spocitej(s.Key) / s.Value, InfoPredmetu.MaxVStacku(s.Key)));
            }

            for (int radek = 0; radek < r.Vyska; radek++)
                for (int sloupec = 0; sloupec < r.Sirka; sloupec++)
                {
                    Predmet p = r.Vzor[radek, sloupec];
                    if (p == Predmet.Nic) continue;
                    Odeber(p, sad);
                    mrizka[radek * n + sloupec].Nastav(p, sad);
                }

            PrepocitejVystup();
        }

        // vezme z inventáře daný počet kusů (nejdřív z batohu, hotbar až nakonec)
        void Odeber(Predmet p, int pocet)
        {
            for (int i = Inventar.POCET_SLOTU - 1; i >= 0 && pocet > 0; i--)
            {
                Slot slot = inv.Sloty[i];
                if (slot.Predmet != p) continue;
                int kolik = Math.Min(slot.Pocet, pocet);
                slot.Nastav(p, slot.Pocet - kolik);
                pocet -= kolik;
            }
        }

        // ---------- kreslení ----------

        void KresliKnihu(SpriteBatch sb, Point mys)
        {
            if (JeTruhla || JePec) return;

            KresliDucha(sb);
            KresliTlacitkoKnihy(sb, mys);
            if (!knihaOtevrena) return;

            Color sedyText = new Color(60, 60, 60);
            hud.Obdelnik(sb, PanelKnihy, new Color(198, 198, 198));
            hud.Ramecek(sb, PanelKnihy, new Color(40, 40, 40), 3);
            sb.DrawString(hud.Pismo, "Recepty", new Vector2(KnihaX + OKRAJ, PanelY + OKRAJ), sedyText);

            // zaškrtávátko filtru
            Rectangle f = TlacitkoFiltru;
            Rectangle ctverec = new Rectangle(f.X, f.Y + 4, 20, 20);
            hud.Obdelnik(sb, ctverec, new Color(139, 139, 139));
            hud.Ramecek(sb, ctverec, new Color(55, 55, 55), 2);
            if (jenVyrobitelne) hud.Obdelnik(sb, new Rectangle(ctverec.X + 5, ctverec.Y + 5, 10, 10), new Color(40, 140, 50));
            sb.DrawString(hud.Pismo, "Jen co můžu vyrobit", new Vector2(f.X + 28, f.Y + 3), f.Contains(mys) ? Color.Black : sedyText);

            // ikonky receptů
            List<List<Recept>> zobrazene = Zobrazene();
            for (int i = 0; i < KNIHA_SLOUPCU * KNIHA_RADKU; i++)
            {
                int index = stranka * KNIHA_SLOUPCU * KNIHA_RADKU + i;
                if (index >= zobrazene.Count) break;

                Rectangle r = RectReceptu(i);
                bool jde = Vyrobitelny(zobrazene[index]) != null;
                KresliPozadiSlotu(sb, r, mys);
                if (!jde) hud.Obdelnik(sb, r, new Color(170, 40, 40) * 0.45f);

                int o = SLOT / 6;
                Predmet vysledek = zobrazene[index][0].Vysledek;
                if (Textury.Predmety.TryGetValue(vysledek, out Texture2D textura))
                    sb.Draw(textura, new Rectangle(r.X + o, r.Y + o, SLOT - 2 * o, SLOT - 2 * o), jde ? Color.White : Color.White * 0.45f);
            }

            // stránky
            if (PocetStran > 1)
            {
                KresliTlacitko(sb, SipkaZpet, "<", mys, stranka > 0);
                KresliTlacitko(sb, SipkaDal, ">", mys, stranka < PocetStran - 1);
                string text = (stranka + 1) + " / " + PocetStran;
                Vector2 rozmer = hud.Pismo.MeasureString(text);
                sb.DrawString(hud.Pismo, text, new Vector2(KnihaX + (KNIHA_SIRKA - rozmer.X) / 2, SipkaZpet.Y + 5), sedyText);
            }

            // bublina se surovinami (jen když hráč nic nedrží)
            List<Recept> podMysi = SkupinaPodMysi(mys);
            if (podMysi != null && kurzor.JePrazdny)
                KresliBublinuReceptu(sb, Ukazkovy(podMysi), mys);
        }

        // zelená knížka pod výsledkem craftingu
        void KresliTlacitkoKnihy(SpriteBatch sb, Point mys)
        {
            Rectangle t = TlacitkoKnihy;
            KresliPozadiSlotu(sb, t, mys);
            if (knihaOtevrena) hud.Ramecek(sb, t, Color.White, 2);

            Rectangle desky = new Rectangle(t.X + 8, t.Y + 5, 24, 26);
            hud.Obdelnik(sb, new Rectangle(desky.X + 3, desky.Y + 3, desky.Width - 3, desky.Height - 4), new Color(235, 230, 210));   // stránky
            hud.Obdelnik(sb, new Rectangle(desky.X, desky.Y, desky.Width - 3, desky.Height - 3), new Color(50, 140, 60));              // desky
            hud.Obdelnik(sb, new Rectangle(desky.X, desky.Y, 4, desky.Height - 3), new Color(30, 90, 40));                             // hřbet
            hud.Obdelnik(sb, new Rectangle(desky.X + 9, desky.Y + 7, 9, 3), new Color(220, 200, 80));                                  // štítek
        }

        void KresliTlacitko(SpriteBatch sb, Rectangle r, string text, Point mys, bool aktivni)
        {
            hud.Obdelnik(sb, r, aktivni && r.Contains(mys) ? new Color(160, 160, 160) : new Color(139, 139, 139));
            hud.Ramecek(sb, r, new Color(55, 55, 55), 2);
            Vector2 rozmer = hud.Pismo.MeasureString(text);
            sb.DrawString(hud.Pismo, text, new Vector2(r.Center.X - rozmer.X / 2, r.Center.Y - rozmer.Y / 2),
                          aktivni ? Color.White : new Color(90, 90, 90));
        }

        // průhledné věci v prázdných políčkách mřížky (recept, na který nemám)
        void KresliDucha(SpriteBatch sb)
        {
            if (duch == null) return;
            int o = SLOT / 6;
            for (int radek = 0; radek < duch.Vyska; radek++)
                for (int sloupec = 0; sloupec < duch.Sirka; sloupec++)
                {
                    Predmet p = duch.Vzor[radek, sloupec];
                    Rectangle r = RectMrizky(radek * n + sloupec);
                    if (p == Predmet.Nic || !mrizka[radek * n + sloupec].JePrazdny) continue;

                    // chybějící suroviny mají červené pozadí jako v MC
                    if (Mam(p) < Suroviny(duch)[p]) hud.Obdelnik(sb, r, new Color(200, 40, 40) * 0.35f);
                    if (Textury.Predmety.TryGetValue(p, out Texture2D textura))
                        sb.Draw(textura, new Rectangle(r.X + o, r.Y + o, SLOT - 2 * o, SLOT - 2 * o), Color.White * 0.4f);
                }
        }

        void KresliBublinuReceptu(SpriteBatch sb, Recept r, Point mys)
        {
            var radky = new List<(string Text, Color Barva)>();
            radky.Add((InfoPredmetu.Nazev(r.Vysledek) + (r.Pocet > 1 ? " ×" + r.Pocet : ""), Color.White));
            foreach (var s in Suroviny(r))
                radky.Add(("  " + InfoPredmetu.Nazev(s.Key) + " × " + s.Value,
                           Mam(s.Key) >= s.Value ? new Color(190, 190, 190) : new Color(255, 90, 90)));
            if (r.Sirka == 3 || r.Vyska == 3)
                radky.Add(("Potřeba pracovní stůl", n == 3 ? new Color(190, 190, 190) : new Color(255, 90, 90)));

            int sirka = 0, vyskaRadku = (int)hud.Pismo.MeasureString("A").Y;
            foreach (var radek in radky)
                sirka = Math.Max(sirka, (int)hud.Pismo.MeasureString(radek.Text).X);

            Rectangle bublina = new Rectangle(mys.X + 14, mys.Y - 26, sirka + 12, radky.Count * vyskaRadku + 6);
            hud.Obdelnik(sb, bublina, new Color(20, 5, 30) * 0.95f);
            hud.Ramecek(sb, bublina, new Color(70, 20, 140), 2);
            for (int i = 0; i < radky.Count; i++)
                sb.DrawString(hud.Pismo, radky[i].Text, new Vector2(bublina.X + 6, bublina.Y + 3 + i * vyskaRadku), radky[i].Barva);
        }
    }
}
