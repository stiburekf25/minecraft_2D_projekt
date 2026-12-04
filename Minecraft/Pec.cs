namespace Minecraft
{
    // Jedna položená pec: vstup, palivo, výstup. Peče i když je zavřená.
    public class Pec
    {
        public const float DOBA_PECENI = 5f;    // sekund na jeden kus (jako v MC 10 s, tady rychleji)

        public Slot Vstup = new Slot();
        public Slot Palivo = new Slot();
        public Slot Vystup = new Slot();

        public float Postup = 0;        // 0..1 pečení aktuálního kusu
        public float Hori = 0;          // kolik sekund ještě hoří palivo
        public float HoriCelkem = 1;    // na kolik sekund bylo poslední palivo (na plamínek v UI)

        public bool HoriTed => Hori > 0;

        // co z čeho vznikne (Nic = nedá se péct)
        public static Predmet Vysledek(Predmet p)
        {
            switch (p)
            {
                case Predmet.ZeleznaRuda: return Predmet.ZeleznyIngot;
                case Predmet.Pisek: return Predmet.Sklo;
                case Predmet.Veprove: return Predmet.PeceneVeprove;
                case Predmet.Hovezi: return Predmet.PeceneHovezi;
                case Predmet.Kureci: return Predmet.PeceneKureci;
                default: return Predmet.Nic;
            }
        }

        // kolik sekund palivo hoří (počet upečených kusů * doba pečení)
        public static float DobaHoreni(Predmet p)
        {
            switch (p)
            {
                case Predmet.Uhli: return 8 * DOBA_PECENI;
                case Predmet.Drevo: case Predmet.Prkna: return 1.5f * DOBA_PECENI;
                case Predmet.Tycka: return 0.5f * DOBA_PECENI;
                default: return 0;
            }
        }

        // dá se právě teď něco upéct? (je co a výstup má místo)
        bool MuzePect()
        {
            if (Vstup.JePrazdny) return false;
            Predmet v = Vysledek(Vstup.Predmet);
            if (v == Predmet.Nic) return false;
            return Vystup.JePrazdny || (Vystup.Predmet == v && Vystup.Pocet < InfoPredmetu.MaxVStacku(v));
        }

        public void Aktualizuj(float dt)
        {
            if (Hori > 0) Hori -= dt;

            bool muze = MuzePect();

            // nové palivo se zapálí, jen když je co péct (jako v MC)
            if (Hori <= 0 && muze && !Palivo.JePrazdny && DobaHoreni(Palivo.Predmet) > 0)
            {
                HoriCelkem = DobaHoreni(Palivo.Predmet);
                Hori = HoriCelkem;
                Palivo.Nastav(Palivo.Predmet, Palivo.Pocet - 1);
            }

            if (Hori > 0 && muze)
            {
                Postup += dt / DOBA_PECENI;
                if (Postup >= 1)
                {
                    Postup = 0;
                    Vystup.Nastav(Vysledek(Vstup.Predmet), Vystup.Pocet + 1);
                    Vstup.Nastav(Vstup.Predmet, Vstup.Pocet - 1);
                }
            }
            else Postup = 0;    // bez ohně nebo bez věci se pečení přeruší
        }
    }
}
