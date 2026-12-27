using Microsoft.Xna.Framework.Graphics;
using PurringTale.Content.NPCs.BossNPCs.Greed;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace PurringTale
{
    public class PurringTail : Mod
    {
        public override void Load()
        {
            if (!Main.dedServ)
            {
                Ref<Effect> Shockwave = new Ref<Effect>(ModContent.Request<Effect>("PurringTale/CatBoss/Assets/Shockwave", AssetRequestMode.ImmediateLoad).Value);

                Filters.Scene["Shockwave"] = new Filter(new ScreenShaderData(Shockwave, "Shockwave"), EffectPriority.VeryHigh);
            }
        }
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            int heal = reader.ReadInt32();
            long taken = reader.ReadInt64();
            int i = NPC.FindFirstNPC(ModContent.NPCType<GreedBoss>());
            if (Main.netMode != NetmodeID.Server || i == -1) return;

            NPC boss = Main.npc[i];
            ((GreedBoss)boss.ModNPC).stolen += taken;
            boss.life = Math.Min(boss.lifeMax, boss.life + heal);
            boss.HealEffect(heal);
            boss.netUpdate = true;
        }
    }
}

