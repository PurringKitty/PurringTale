
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace PurringTale.Content.NPCs.BossNPCs.Envy.Projectiles
{
    public class ArmSaw : ModProjectile
    {
        public override string Texture => "PurringTale/Content/NPCs/BossNPCs/Envy/EnvyBoss_Arm";

        public override void SetDefaults()
        {
            Projectile.width = 60;
            Projectile.height = 60;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 150;
        }

        public override void AI()
        {
            NPC boss = Main.npc[(int)Projectile.ai[0]];
            if (!boss.active || (boss.type != ModContent.NPCType<NPCs.BossNPCs.Envy.EnvyBoss>()
            && boss.type != ModContent.NPCType<NPCs.BossNPCs.Greed.GreedBoss>()))
            {
                Projectile.Kill();
                return;
            }

            Vector2 shoulder = boss.Center + new Vector2(40 * Projectile.ai[1], 0);
            Projectile.rotation += 0.9f * Projectile.ai[1];
            Projectile.localAI[0]++;

            if (Projectile.localAI[0] < 40) // spin up
            {
                Projectile.Center = shoulder;
            }
            else if (Projectile.localAI[0] == 40) // launch
            {
                Projectile.velocity = shoulder.DirectionTo(Main.player[boss.target].Center) * 13f;
                Projectile.netUpdate = true;
            }
            else if (Projectile.localAI[0] > 90) // return
            {
                Projectile.velocity = Projectile.DirectionTo(shoulder) * 16f;
                if (Projectile.Distance(shoulder) < 20f)
                    Projectile.Kill();
            }

            if (Projectile.localAI[0] % 8 == 0)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item22, Projectile.Center);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D arm = TextureAssets.Projectile[Type].Value;
            Rectangle source = new Rectangle(0, 0, arm.Width, arm.Height / 3);

            for (int i = 0; i < 3; i++) // three blades
            {
                for (int blur = 0; blur < 3; blur++) // trail for each blade
                {
                    float rotation = Projectile.rotation
                        + MathHelper.TwoPi / 3 * i
                        - blur * 0.25f * Projectile.ai[1];

                    Main.EntitySpriteDraw(arm, Projectile.Center - Main.screenPosition, source,
                        lightColor * (1f - blur * 0.3f), rotation,
                        source.Size() / 2f, Projectile.scale, SpriteEffects.None);
                }
            }

            return false;
        }
    }
}