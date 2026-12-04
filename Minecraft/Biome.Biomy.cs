using System;

namespace Minecraft
{
    // Generování krajiny: biom se určuje pro každé políčko zvlášť (ne pro celý kus 10x10),
    // takže hranice biomů jsou nerovné jako v Minecraftu.
    internal partial class Biome
    {
        // podrobnější než TypBiomu: les je louka s hustými stromy, tajga je sníh se smrky
        enum Krajina { Louka, Les, Hory, Snih, Tajga, Poust, Plaz, Voda, Led }

        Katalog.TypBiomu[,] typy;      // biom každého políčka (určuje, které textury a bloky platí)

        // převažující biom kusu (podle něj se spawnují zvířata)
        public Katalog.TypBiomu Typ => MujTyp;

        // smíchaný šum (velké oblasti + menší zvlnění) je moc blízko 0.5, tak ho roztáhneme zpátky na 0..1
        const double ROZTAZENI = 1.4;

        // dvě vrstvy šumu: velké oblasti + drobné zvlnění, ať hranice nejsou rovné ani dokonale kulaté
        static double Sum2(int x, int y, double meritko, int kanal)
        {
            double v = 0.75 * Sum.Hodnota(x, y, meritko, kanal) + 0.25 * Sum.Hodnota(x, y, meritko / 5, kanal + 1);
            return Math.Clamp((v - 0.5) * ROZTAZENI + 0.5, 0, 1);
        }

        // co je na políčku světa (x, y v dlaždicích)
        static Krajina KrajinaNa(int x, int y)
        {
            double teplota = Sum2(x, y, 40, 10);
            double vlhkost = Sum2(x, y, 40, 20);
            double reka = Math.Abs(Sum2(x, y, 60, 30) - 0.5);    // řeka = úzký pruh, kde šum přechází přes 0.5
            double jezero = Sum2(x, y, 20, 40);
            bool zima = teplota < 0.3;

            if (reka < 0.018 || jezero > 0.87) return zima ? Krajina.Led : Krajina.Voda;     // v zimě voda zamrzne
            if (zima) return vlhkost > 0.55 ? Krajina.Tajga : Krajina.Snih;
            if (reka < 0.035 || jezero > 0.83) return Krajina.Plaz;                         // písečný břeh u vody
            if (teplota > 0.7) return Krajina.Poust;
            if (vlhkost < 0.34) return Krajina.Hory;
            if (vlhkost > 0.64) return Krajina.Les;
            return Krajina.Louka;
        }

        static Katalog.TypBiomu TypKrajiny(Krajina k)
        {
            switch (k)
            {
                case Krajina.Hory: return Katalog.TypBiomu.Doly;
                case Krajina.Snih: case Krajina.Tajga: case Krajina.Led: return Katalog.TypBiomu.Snezny;
                case Krajina.Poust: case Krajina.Plaz: return Katalog.TypBiomu.Poust;
                default: return Katalog.TypBiomu.Louka;     // louka, les i voda
            }
        }

        // biom na políčku světa (x, y v dlaždicích)
        public static Katalog.TypBiomu BiomNa(int x, int y) => TypKrajiny(KrajinaNa(x, y));

        void GenerujKrajinu()
        {
            int[] pocty = new int[Enum.GetValues<Katalog.TypBiomu>().Length];
            int louky = 0;
            bool voda = false;

            for (int r = 0; r < POCET; r++)
                for (int s = 0; s < POCET; s++)
                {
                    int x = svetX + s, y = svetY + r;
                    Krajina k = KrajinaNa(x, y);
                    typy[r, s] = TypKrajiny(k);
                    double hod = nahoda.NextDouble();
                    int kus = 0;
                    bool paseka = Sum.Hodnota(x, y, 5, 60) < 0.4;     // v lese a tajze jsou mýtiny bez stromů

                    switch (k)
                    {
                        case Krajina.Louka:
                            louky++;
                            if (hod < 0.006) kus = (int)Katalog.Louka.Drevo;      // na louce jen sem tam strom
                            else if (hod < 0.06) kus = (int)Katalog.Louka.Kvetina;
                            else if (hod < 0.14) kus = (int)Katalog.Louka.VysokaTrava;
                            else if (Sum.Hodnota(x, y, 3, 2) > 0.8) kus = (int)Katalog.Louka.Pole;   // políčka pšenice
                            break;
                        case Krajina.Les:
                            if (paseka) { if (hod < 0.1) kus = (int)Katalog.Louka.VysokaTrava; }
                            else if (hod < 0.17) kus = (int)Katalog.Louka.Drevo;
                            else if (hod < 0.25) kus = (int)Katalog.Louka.Briza;
                            else if (hod < 0.33) kus = (int)Katalog.Louka.VysokaTrava;
                            break;
                        case Krajina.Snih:
                            if (hod < 0.015) kus = (int)Katalog.Snezny.Dyne;
                            break;
                        case Krajina.Tajga:
                            if (!paseka && hod < 0.18) kus = (int)Katalog.Snezny.Smrk;
                            break;
                        case Krajina.Poust:
                            // kaktus nesmí mít souseda kaktus (jako v MC)
                            if (hod < 0.06 && !SousediS(r, s, (int)Katalog.Poust.Kaktus)) kus = (int)Katalog.Poust.Kaktus;
                            else if (hod > 0.96) kus = (int)Katalog.Poust.Krovi;
                            break;
                        case Krajina.Voda:
                            kus = (int)Katalog.Louka.Voda;
                            voda = true;
                            break;
                        case Krajina.Led:
                            kus = (int)Katalog.Snezny.Led;
                            break;
                    }
                    kusy_biomu[r, s] = kus;
                    if (k != Krajina.Voda) pocty[(int)typy[r, s]]++;
                }

            // převažující biom (kus celý z vody bude louka)
            MujTyp = Katalog.TypBiomu.Louka;
            for (int i = 0; i < pocty.Length; i++)
                if (pocty[i] > pocty[(int)MujTyp]) MujTyp = (Katalog.TypBiomu)i;

            // rudy v žilách: uhlí časté, železo méně, zlato vzácně, diamanty skoro vůbec
            for (int r = 0; r < POCET; r++)
                for (int s = 0; s < POCET; s++)
                {
                    if (typy[r, s] != Katalog.TypBiomu.Doly || kusy_biomu[r, s] != (int)Katalog.Doly.Kamen) continue;

                    double hod = nahoda.NextDouble();
                    if (hod < 0.02) UdelejZilu(r, s, (int)Katalog.Doly.Uhli, 3 + nahoda.Next(4));
                    else if (hod < 0.032) UdelejZilu(r, s, (int)Katalog.Doly.Zelezo, 2 + nahoda.Next(4));
                    else if (hod < 0.037) UdelejZilu(r, s, (int)Katalog.Doly.Zlato, 2 + nahoda.Next(3));
                    else if (hod < 0.0395) UdelejZilu(r, s, (int)Katalog.Doly.Diamanty, 1 + nahoda.Next(3));
                }

            // vesnice jen na kusu, který je skoro celý louka a není v něm voda
            if (louky >= 60 && !voda && nahoda.NextDouble() < SANCE_NA_VESNICI)
                UdelejVesnici();
        }

        // políčko, na které se dá pokládat i bez vytěžení (květiny, vysoká tráva)
        bool JeOzdoba(int r, int s)
        {
            int kus = kusy_biomu[r, s];
            return typy[r, s] == Katalog.TypBiomu.Louka &&
                   (kus == (int)Katalog.Louka.Kvetina || kus == (int)Katalog.Louka.VysokaTrava);
        }

        public bool JeVoda(int r, int s)
        {
            return polozene[r, s] == Predmet.Nic && typy[r, s] == Katalog.TypBiomu.Louka &&
                   kusy_biomu[r, s] == (int)Katalog.Louka.Voda;
        }
    }
}
