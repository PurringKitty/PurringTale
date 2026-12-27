using PurringTale.Content.NPCs.BossNPCs.Greed;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace PurringTale.Common.Players
{
    public class GreedPlayer : ModPlayer
    {
        private int timer;
        private int drained;
        private bool draining;

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer) return;

            int boss = NPC.FindFirstNPC(ModContent.NPCType<GreedBoss>());
            if (boss == -1) // fight over, reset everything
            {
                timer = 0;
                drained = 0;
                draining = false;
                return;
            }
            if (Player.dead) return;

            timer++;

            if (timer == 10500)
                Main.NewText("Avaritia is eyeing your wallet...", Color.Gold);

            if (timer >= 10800) // 3 minutes
            {
                timer -= 7200; // next one in 2 minutes
                TakeToll(Main.npc[boss]);
            }

            // Lose 1 max health every half second while broke
            if (draining && Main.GameUpdateCount % 30 == 0 &&
                drained < Player.statLifeMax / 2 && CountCoins() == 0)
                drained++;
        }

        private void TakeToll(NPC boss)
        {
            long coins = CountCoins();
            if (coins == 0)
            {
                draining = true;
                Main.NewText("No coins? I shall sap your lifeforce instead!", Color.DarkGoldenrod);
                return;
            }

            long taken = Math.Max(1, coins / 10);
            if (!Player.BuyItem(taken)) return;
            draining = false;

            // 1 health per 50 copper, up to 10% of the boss shared between players
            int players = 0;
            foreach (Player p in Main.ActivePlayers) players++;
            // 1 health per 10 copper, between 2% and 10% of max health
            long amount = taken >= 100000 // took 10 gold or more
            ? boss.lifeMax / 2
            : Math.Min(Math.Max(taken / 10, boss.lifeMax / 50), boss.lifeMax / 10);
            int heal = Math.Max(1, (int)amount / players);

            Main.NewText("Ahahaha what's yours is now mine, MINE ALL MINE!", Color.DarkGoldenrod);

            if (Main.netMode == NetmodeID.SinglePlayer)
            {
                ((GreedBoss)boss.ModNPC).stolen += taken;
                boss.life = Math.Min(boss.lifeMax, boss.life + heal);
                boss.HealEffect(heal);
            }
            else
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write(heal);
                packet.Write(taken);
                packet.Send();
            }
        }

        private long CountCoins()
        {
            long total = Count(Player.inventory) + Count(Player.bank.item)
                + Count(Player.bank2.item) + Count(Player.bank3.item);
            if (Player.useVoidBag()) total += Count(Player.bank4.item);
            return total;
        }

        private static long Count(Item[] items)
        {
            long total = 0;
            for (int i = 0; i < items.Length && i < 58; i++)
            {
                Item item = items[i];
                if (item.type == ItemID.CopperCoin) total += item.stack;
                if (item.type == ItemID.SilverCoin) total += item.stack * 100L;
                if (item.type == ItemID.GoldCoin) total += item.stack * 10000L;
                if (item.type == ItemID.PlatinumCoin) total += item.stack * 1000000L;
            }
            return total;
        }

        public override void ModifyMaxStats(out StatModifier health, out StatModifier mana)
        {
            health = StatModifier.Default;
            mana = StatModifier.Default;
            health.Flat -= drained;
        }

        public override void UpdateDead()
        {
            drained = 0;
            draining = false;
        }
    }
}
