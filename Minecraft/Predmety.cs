namespace Minecraft
{
    // Všechny věci, které může hráč mít v inventáři
    public enum Predmet
    {
        Nic,

        // bloky, které se dají vytěžit
        Drevo, Psenice, Kamen, Zlato, Diamant, Snih, Led, Dyne, Pisek, Kaktus, Cesta,
        EndKamen, Obsidian, DraciVejce,

        // věci, které se vyrábí craftingem
        Prkna, Tycka, Chleba, PracovniStul, Truhla, Postel, Vlna,
        DrevenyKrumpac, KamennyKrumpac, DiamantovyKrumpac,
        DrevenyMec, KamennyMec, DiamantovyMec,

        // z mobů a zvířat
        Veprove, Hovezi, Kureci, ShnileMaso, Provazek,

        // brnění
        ZlataHelma, ZlatyKyrys, ZlateKalhoty, ZlateBoty,
        DiamantovaHelma, DiamantovyKyrys, DiamantoveKalhoty, DiamantoveBoty,

        // --- výroba (sekery, železo, pec, pochodně) ---
        Uhli, ZeleznaRuda, ZeleznyIngot, Sklo, Pec, Pochoden,
        DrevenaSekera, KamennaSekera, ZeleznaSekera, DiamantovaSekera,
        ZeleznyKrumpac, ZeleznyMec,
        ZeleznaHelma, ZeleznyKyrys, ZelezneKalhoty, ZelezneBoty,
        PeceneVeprove, PeceneHovezi, PeceneKureci,

        // --- End ---
        EnderPerla, OkoEndu, EndPortalRam,

        // --- biomy ---
        BrezoveDrevo,
    }

    // na co je nástroj (a jaký nástroj blok zrychlí)
    public enum TypNastroje { Zadny, Krumpac, Sekera }

    // pořadí slotů na brnění (shora dolů jako v MC)
    public enum TypBrneni { Zadne = -1, Helma = 0, Kyrys = 1, Kalhoty = 2, Boty = 3 }

    public static class InfoPredmetu
    {
        public static string Nazev(Predmet p)
        {
            switch (p)
            {
                case Predmet.Drevo: return "Dřevo";
                case Predmet.Psenice: return "Pšenice";
                case Predmet.Kamen: return "Kámen";
                case Predmet.Zlato: return "Zlato";
                case Predmet.Diamant: return "Diamant";
                case Predmet.Snih: return "Sníh";
                case Predmet.Led: return "Led";
                case Predmet.Dyne: return "Dýně";
                case Predmet.Pisek: return "Písek";
                case Predmet.Kaktus: return "Kaktus";
                case Predmet.Cesta: return "Cesta";
                case Predmet.Prkna: return "Prkna";
                case Predmet.Tycka: return "Tyčka";
                case Predmet.Chleba: return "Chleba";
                case Predmet.PracovniStul: return "Pracovní stůl";
                case Predmet.Truhla: return "Truhla";
                case Predmet.Postel: return "Postel";
                case Predmet.Vlna: return "Vlna";
                case Predmet.EndKamen: return "End kámen";
                case Predmet.Obsidian: return "Obsidián";
                case Predmet.DraciVejce: return "Dračí vejce";
                case Predmet.DrevenyKrumpac: return "Dřevěný krumpáč";
                case Predmet.KamennyKrumpac: return "Kamenný krumpáč";
                case Predmet.DiamantovyKrumpac: return "Diamantový krumpáč";
                case Predmet.DrevenyMec: return "Dřevěný meč";
                case Predmet.KamennyMec: return "Kamenný meč";
                case Predmet.DiamantovyMec: return "Diamantový meč";
                case Predmet.Veprove: return "Vepřové";
                case Predmet.Hovezi: return "Hovězí";
                case Predmet.Kureci: return "Kuřecí";
                case Predmet.ShnileMaso: return "Shnilé maso";
                case Predmet.Provazek: return "Provázek";
                case Predmet.ZlataHelma: return "Zlatá helma";
                case Predmet.ZlatyKyrys: return "Zlatý kyrys";
                case Predmet.ZlateKalhoty: return "Zlaté kalhoty";
                case Predmet.ZlateBoty: return "Zlaté boty";
                case Predmet.DiamantovaHelma: return "Diamantová helma";
                case Predmet.DiamantovyKyrys: return "Diamantový kyrys";
                case Predmet.DiamantoveKalhoty: return "Diamantové kalhoty";
                case Predmet.DiamantoveBoty: return "Diamantové boty";
                case Predmet.Uhli: return "Uhlí";
                case Predmet.ZeleznaRuda: return "Železná ruda";
                case Predmet.ZeleznyIngot: return "Železný ingot";
                case Predmet.Sklo: return "Sklo";
                case Predmet.Pec: return "Pec";
                case Predmet.Pochoden: return "Pochodeň";
                case Predmet.DrevenaSekera: return "Dřevěná sekera";
                case Predmet.KamennaSekera: return "Kamenná sekera";
                case Predmet.ZeleznaSekera: return "Železná sekera";
                case Predmet.DiamantovaSekera: return "Diamantová sekera";
                case Predmet.ZeleznyKrumpac: return "Železný krumpáč";
                case Predmet.ZeleznyMec: return "Železný meč";
                case Predmet.ZeleznaHelma: return "Železná helma";
                case Predmet.ZeleznyKyrys: return "Železný kyrys";
                case Predmet.ZelezneKalhoty: return "Železné kalhoty";
                case Predmet.ZelezneBoty: return "Železné boty";
                case Predmet.PeceneVeprove: return "Pečené vepřové";
                case Predmet.PeceneHovezi: return "Steak";
                case Predmet.PeceneKureci: return "Pečené kuřecí";
                case Predmet.EnderPerla: return "Ender perla";
                case Predmet.OkoEndu: return "Oko Endu";
                case Predmet.EndPortalRam: return "Rám End portálu";
                case Predmet.BrezoveDrevo: return "Březové dřevo";
                default: return "";
            }
        }

        // síla krumpáče: 0 = ruka, 1 = dřevěný, 2 = kamenný, 3 = železný, 4 = diamantový
        public static int SilaKrumpace(Predmet p)
        {
            return Nastroj(p) == TypNastroje.Krumpac ? Uroven(p) : 0;
        }

        // úroveň nástroje: 1 = dřevo, 2 = kámen, 3 = železo, 4 = diamant (0 = není nástroj)
        public static int Uroven(Predmet p)
        {
            switch (p)
            {
                case Predmet.DrevenyKrumpac: case Predmet.DrevenaSekera: return 1;
                case Predmet.KamennyKrumpac: case Predmet.KamennaSekera: return 2;
                case Predmet.ZeleznyKrumpac: case Predmet.ZeleznaSekera: return 3;
                case Predmet.DiamantovyKrumpac: case Predmet.DiamantovaSekera: return 4;
                default: return 0;
            }
        }

        public static TypNastroje Nastroj(Predmet p)
        {
            switch (p)
            {
                case Predmet.DrevenyKrumpac: case Predmet.KamennyKrumpac:
                case Predmet.ZeleznyKrumpac: case Predmet.DiamantovyKrumpac:
                    return TypNastroje.Krumpac;
                case Predmet.DrevenaSekera: case Predmet.KamennaSekera:
                case Predmet.ZeleznaSekera: case Predmet.DiamantovaSekera:
                    return TypNastroje.Sekera;
                default: return TypNastroje.Zadny;
            }
        }

        // kolikrát rychleji se s tímhle v ruce těží blok, který chce daný nástroj
        // (krumpáč zrychlí kámen a rudy, sekera dřevo; špatný nástroj = jako ruka)
        public static float RychlostTezeni(Predmet p, TypNastroje potrebny)
        {
            if (potrebny == TypNastroje.Zadny || Nastroj(p) != potrebny) return 1f;
            switch (Uroven(p))
            {
                case 1: return 2f;
                case 2: return 4f;
                case 3: return 6f;
                case 4: return 8f;
                default: return 1f;
            }
        }

        // kolik hladu jídlo doplní (0 = není to jídlo)
        public static int Nasyceni(Predmet p)
        {
            switch (p)
            {
                case Predmet.Dyne: return 4;
                case Predmet.Chleba: return 6;
                case Predmet.Veprove: return 4;
                case Predmet.Hovezi: return 4;
                case Predmet.Kureci: return 2;
                case Predmet.ShnileMaso: return 2;
                case Predmet.PeceneVeprove: return 8;
                case Predmet.PeceneHovezi: return 8;
                case Predmet.PeceneKureci: return 6;
                default: return 0;
            }
        }

        // kolik ubere úder (ruka = 1, jako v MC)
        public static float Poskozeni(Predmet p)
        {
            switch (p)
            {
                case Predmet.DrevenyMec: return 4;
                case Predmet.KamennyMec: return 5;
                case Predmet.DiamantovyMec: return 7;
                case Predmet.DrevenyKrumpac: return 2;
                case Predmet.KamennyKrumpac: return 3;
                case Predmet.DiamantovyKrumpac: return 5;
                case Predmet.ZeleznyMec: return 6;
                case Predmet.ZeleznyKrumpac: return 4;
                case Predmet.DrevenaSekera: return 3;
                case Predmet.KamennaSekera: return 4;
                case Predmet.ZeleznaSekera: return 5;
                case Predmet.DiamantovaSekera: return 6;
                default: return 1;
            }
        }

        public static bool JeMec(Predmet p)
        {
            return p == Predmet.DrevenyMec || p == Predmet.KamennyMec || p == Predmet.DiamantovyMec ||
                   p == Predmet.ZeleznyMec;
        }

        // dá se to položit na zem jako blok?
        public static bool JeBlok(Predmet p)
        {
            switch (p)
            {
                case Predmet.Drevo:
                case Predmet.Prkna:
                case Predmet.PracovniStul:
                case Predmet.Truhla:
                case Predmet.Postel:
                case Predmet.Vlna:
                case Predmet.EndKamen:
                case Predmet.Obsidian:
                case Predmet.DraciVejce:
                case Predmet.Kamen:
                case Predmet.Snih:
                case Predmet.Led:
                case Predmet.Dyne:
                case Predmet.Pisek:
                case Predmet.Kaktus:
                case Predmet.Cesta:
                case Predmet.Pec:
                case Predmet.Pochoden:
                case Predmet.Sklo:
                case Predmet.BrezoveDrevo:
                    return true;
                default:
                    return false;
            }
        }

        public static TypBrneni TypBrneni(Predmet p)
        {
            switch (p)
            {
                case Predmet.ZlataHelma: case Predmet.DiamantovaHelma: return Minecraft.TypBrneni.Helma;
                case Predmet.ZlatyKyrys: case Predmet.DiamantovyKyrys: return Minecraft.TypBrneni.Kyrys;
                case Predmet.ZlateKalhoty: case Predmet.DiamantoveKalhoty: return Minecraft.TypBrneni.Kalhoty;
                case Predmet.ZlateBoty: case Predmet.DiamantoveBoty: return Minecraft.TypBrneni.Boty;
                case Predmet.ZeleznaHelma: return Minecraft.TypBrneni.Helma;
                case Predmet.ZeleznyKyrys: return Minecraft.TypBrneni.Kyrys;
                case Predmet.ZelezneKalhoty: return Minecraft.TypBrneni.Kalhoty;
                case Predmet.ZelezneBoty: return Minecraft.TypBrneni.Boty;
                default: return Minecraft.TypBrneni.Zadne;
            }
        }

        // body brnění jako v MC (max 20 = plné diamantové)
        public static int BodyBrneni(Predmet p)
        {
            switch (p)
            {
                case Predmet.ZlataHelma: return 2;
                case Predmet.ZlatyKyrys: return 5;
                case Predmet.ZlateKalhoty: return 3;
                case Predmet.ZlateBoty: return 1;
                case Predmet.DiamantovaHelma: return 3;
                case Predmet.DiamantovyKyrys: return 8;
                case Predmet.DiamantoveKalhoty: return 6;
                case Predmet.DiamantoveBoty: return 3;
                case Predmet.ZeleznaHelma: return 2;
                case Predmet.ZeleznyKyrys: return 6;
                case Predmet.ZelezneKalhoty: return 5;
                case Predmet.ZelezneBoty: return 2;
                default: return 0;
            }
        }

        public static bool JeDiamantove(Predmet p)
        {
            return p == Predmet.DiamantovaHelma || p == Predmet.DiamantovyKyrys ||
                   p == Predmet.DiamantoveKalhoty || p == Predmet.DiamantoveBoty;
        }

        // nástroje a brnění se nestackují
        public static int MaxVStacku(Predmet p)
        {
            if (Nastroj(p) != TypNastroje.Zadny || JeMec(p) || TypBrneni(p) != Minecraft.TypBrneni.Zadne) return 1;
            return 64;
        }
    }
}
