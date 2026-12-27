using PurringTale.Content.Buffs;
using PurringTale.Content.NPCs.BossNPCs.Greed;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PurringTale.Content.NPCs.BossNPCs.Greed.Projectiles
{
    public class PachinkoMachine : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 48;
            Projectile.height = 64;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 900;
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.GoldCoin);
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            foreach (Player player in Main.ActivePlayers)
            {
                if (player.dead || !player.Hitbox.Intersects(Projectile.Hitbox)) continue;

                int[] buffs = { ModContent.BuffType<Jackpot>(), BuffID.Ironskin,
                    BuffID.Weak, BuffID.Silenced };
                int buff = Main.rand.Next(buffs);

                if (Main.netMode == NetmodeID.SinglePlayer)
                    player.AddBuff(buff, 1200);
                else
                    NetMessage.SendData(MessageID.AddPlayerBuff, number: player.whoAmI,
                        number2: buff, number3: 1200);

                GreedBoss.Announce(player.name + "is going for the JACKPOT!");
                Projectile.Kill();
                return;
            }

            int i = NPC.FindFirstNPC(ModContent.NPCType<GreedBoss>());
            if (i == -1) Projectile.Kill();
            else if (Main.npc[i].Hitbox.Intersects(Projectile.Hitbox))
            {
                ((GreedBoss)Main.npc[i].ModNPC).Reward();
                Projectile.Kill();
            }
        }
    }
}
