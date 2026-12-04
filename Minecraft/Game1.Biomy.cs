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

        // ---------- vzduch pod vodou (jako v MC) ----------

        const float MAX_VZDUCH = 10;        // 10 bublinek
        const float DOBA_POD_VODOU = 12;    // za kolik sekund dojde vzduch
        float vzduch = MAX_VZDUCH;
        float cas_topeni = 0;

        partial void AktualizujBiomy(float dt)
        {
            if (!VeVode())
            {
                vzduch = Math.Min(MAX_VZDUCH, vzduch + dt * 5);     // na vzduchu se doplní za 2 s
                cas_topeni = 0;
                return;
            }

            vzduch = Math.Max(0, vzduch - dt * MAX_VZDUCH / DOBA_POD_VODOU);
            if (vzduch > 0) return;

            // bez vzduchu 2 body za sekundu, brnění nepomáhá (jako v MC)
            cas_topeni += dt;
            if (cas_topeni >= 1)
            {
                cas_topeni -= 1;
                zdravi -= 2;
                cas_bolesti = 0.3f;
                if (zdravi <= 0)
                {
                    vzduch = MAX_VZDUCH;
                    Zemri("Utopil ses!");
                }
            }
        }

        partial void KresliUIBiomy()
        {
            if (!VeVode() && vzduch >= MAX_VZDUCH) return;

            // modrý nádech pod vodou (háček se volá až po HUD, proto jen slabý)
            if (VeVode())
                hud.Obdelnik(_spriteBatch, new Rectangle(0, 0, _graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight),
                             new Color(20, 60, 200) * 0.3f);
            hud.KresliVzduch(_spriteBatch, (int)Math.Ceiling(vzduch));
        }
    }
}
