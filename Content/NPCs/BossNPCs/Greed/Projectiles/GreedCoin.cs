using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PurringTale.Content.NPCs.BossNPCs.Greed.Projectiles
{
        public class GreedCoin : ModProjectile
        {
            public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.GoldCoin;

            public override void SetDefaults()
            {
                Projectile.width = 12;
                Projectile.height = 12;
                Projectile.hostile = true;
                Projectile.tileCollide = false;
                Projectile.timeLeft = 180;
            }

            public override void AI() => Projectile.rotation += 0.3f;
        }
    }