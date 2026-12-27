using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PurringTale.Content.Buffs
{
    public class Jackpot : ModBuff
    {
        public override void Update(Player player, ref int buffIndex)
        {
            player.GetDamage(DamageClass.Generic) *= 3f;
        }
    }
}
