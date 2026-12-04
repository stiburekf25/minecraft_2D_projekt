using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Minecraft
{
    // pece a pochodně položené v biomu
    internal partial class Biome
    {
        Dictionary<Point, Pec> pece = new Dictionary<Point, Pec>();   // klíč = (sloupec, řádek), jako u truhel

        public Rectangle Oblast => new Rectangle((int)pozice.X, (int)pozice.Y, VELIKOST, VELIKOST);

        public bool JePec(int r, int s)
        {
            return polozene[r, s] == Predmet.Pec;
        }

        public Pec DejPec(int r, int s)
        {
            pece.TryGetValue(new Point(s, r), out Pec pec);
            return pec;
        }

        // pece pečou pořád, i když je hráč nemá otevřené
        public void AktualizujPece(float dt)
        {
            foreach (Pec pec in pece.Values)
                pec.Aktualizuj(dt);
        }

        // středy políček s pochodní (ve světových souřadnicích)
        public void PridejPochodne(List<Vector2> seznam)
        {
            for (int r = 0; r < POCET; r++)
                for (int s = 0; s < POCET; s++)
                    if (polozene[r, s] == Predmet.Pochoden)
                        seznam.Add(RectKusu(r, s).Center.ToVector2());
        }
    }
}
