using System;
using Microsoft.Xna.Framework;

namespace Minecraft
{
    public partial class Game1
    {
        // stojí Steve (jeho střed) ve vodě? Ve vodě chodí pomaleji.
        bool VeVode()
        {
            Vector2 stred = StredHrace();
            int bx = (int)Math.Floor(stred.X / Biome.VELIKOST);
            int by = (int)Math.Floor(stred.Y / Biome.VELIKOST);
            if (!svet.TryGetValue(new Point(bx, by), out Biome biom)) return false;

            int s = Math.Clamp((int)((stred.X - bx * Biome.VELIKOST) / Biome.DLAZDICE), 0, Biome.POCET - 1);
            int r = Math.Clamp((int)((stred.Y - by * Biome.VELIKOST) / Biome.DLAZDICE), 0, Biome.POCET - 1);
            return biom.JeVoda(r, s);
        }
    }
}
