using Microsoft.Xna.Framework;
using PurringTale.Common.Systems;
using PurringTale.Content.Items.Consumables.Bags;
using PurringTale.Content.Items.MobLoot;
using PurringTale.Content.Items.Placeables.Furniture.Relics;
using PurringTale.Content.Items.Placeables.Furniture.Trophies;
using PurringTale.Content.NPCs.BossNPCs.Envy.Projectiles;
using PurringTale.Content.NPCs.BossNPCs.Greed.Projectiles;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace PurringTale.Content.NPCs.BossNPCs.Greed
{
    [AutoloadBossHead]
    public class GreedBoss : ModNPC
    {
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 6;
            NPCID.Sets.TrailCacheLength[NPC.type] = 12;
            NPCID.Sets.TrailingMode[NPC.type] = 3;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Poisoned] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;

            NPCID.Sets.NPCBestiaryDrawModifiers drawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 0.7f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifiers);
        }

        public override void SetDefaults()
        {
            NPC.aiStyle = -1;
            NPC.width = 182;
            NPC.height = 176;
            NPC.damage = 22;
            NPC.defense = 10;
            NPC.lifeMax = 5000;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath6;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.value = Item.buyPrice(gold: 1);
            NPC.boss = true;
            NPC.npcSlots = 30f;
            NPC.SpawnWithHigherTime(30);

            if (!Main.dedServ)
            {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Music/Greed");
            }
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Times.DayTime,
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface,
                new FlavorTextBestiaryInfoElement("A greedy merchant whose love of gold has corrupted him beyond redemption. He'll sell you anything... for the right price. - Rukuka"),
            });
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = (int)(NPC.lifeMax * balance * bossAdjustment);
        }
        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter++;

            if (NPC.frameCounter >= 8) // ticks per frame; lower = faster
            {
                NPC.frameCounter = 0;
                NPC.frame.Y += frameHeight;

                if (NPC.frame.Y >= frameHeight * Main.npcFrameCount[Type])
                    NPC.frame.Y = 0;
            }
        }
        private bool hasSaw, hasFire;
        private int passiveTimer;

        private bool GivePassive()
        {
            if (hasSaw && hasFire) return false; // already has both

            if (!hasSaw && (hasFire || Main.rand.NextBool()))
            {
                hasSaw = true;
                Announce("Avaritia won Invidia's arm?????");
            }
            else
            {
                hasFire = true;
                Announce("Avaritia won Invidia's cursed flames!");
            }
            return true;
        }

        private void UsePassives(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            passiveTimer++;

            if (hasSaw && passiveTimer % 360 == 0) // every 6 seconds
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero,
                    ModContent.ProjectileType<ArmSaw>(), 10, 2f, Main.myPlayer,
                    NPC.whoAmI, Main.rand.NextBool() ? 1 : -1);

            if (hasFire && passiveTimer % 300 == 180) // every 5 seconds
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                    NPC.DirectionTo(player.Center) * 7f,
                    ProjectileID.CursedFlameHostile, 10, 1f, Main.myPlayer);
        }
        public override void AI()
        {
            if (NPC.ai[0] == 0) NPC.TargetClosest();
            Player player = Main.player[NPC.target];

            if (!player.active || player.dead)
            {
                NPC.TargetClosest();
                NPC.velocity.Y -= 0.2f;
                NPC.EncourageDespawn(10);
                return;
            }

            if (Restless(player)) return;
            NPC.direction = player.Center.X > NPC.Center.X ? 1 : -1;
            NPC.spriteDirection = NPC.direction;
            NPC.ai[0]++; // timer
            int attack = (int)NPC.ai[1]; // 0 toss, 1 slam, 2 rain, 3 ring

            if (attack == 1) // slam
            {
                if (NPC.ai[0] < 60) Hover(player, 220);
                else if (NPC.ai[0] < 90)
                    NPC.velocity = new Vector2(NPC.ai[0] % 4 < 2 ? 3 : -3, -1);
                else if (NPC.ai[0] < 150) Slam(player);
                else
                {
                    if (NPC.ai[0] > 201 || NPC.ai[0] < 200) NPC.velocity = Vector2.Zero;
                    if (NPC.ai[0] >= 260) NextAttack();
                }
            }
            else if (attack == 2) // coin rain
            {
                Hover(player, 350);

                if (NPC.ai[0] < 150 && NPC.ai[0] % 8 == 0)
                {
                    SoundEngine.PlaySound(SoundID.CoinPickup, player.Center);
                    Coin(new Vector2(0, 7),
                        player.Center + new Vector2(Main.rand.Next(-500, 501), -450));
                }
                if (NPC.ai[0] >= 180) NextAttack();
            }
            else if (attack == 3) // coin ring
            {
                Hover(player, 350);

                if (NPC.ai[0] == 30)
                {
                    SoundEngine.PlaySound(SoundID.Coins, player.Center);
                    int gap = Main.rand.Next(24);

                    for (int i = 0; i < 24; i++)
                    {
                        if ((i - gap + 24) % 24 < 4) continue;
                        Vector2 direction = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24);
                        Coin(direction * -3f, player.Center + direction * 300f);
                    }
                }
                if (NPC.ai[0] >= 150) NextAttack();
            }
            else if (attack == 4) // gold rush
            {
                GoldRush(player);
            }
            else // coin toss
            {
                Hover(player, 220);
                int rate = boostTime > 0 && boostType == 2 ? 30
                    : NPC.life <= NPC.lifeMax / 2 ? 45 : 60;

                if (NPC.ai[0] < 180 && NPC.ai[0] % rate == 0)
                {
                    SoundEngine.PlaySound(SoundID.CoinPickup, NPC.Center);
                    for (int i = -2; i <= 2; i++)
                        Coin(NPC.DirectionTo(player.Center).RotatedBy(i * 0.2f) * 7f);
                }
                if (NPC.ai[0] >= 210) NextAttack();
            }
        }

        private void Hover(Player player, float height)
        {
            Vector2 desired = (player.Center + new Vector2(0, -height) - NPC.Center) / 25f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.08f);
        }

        private void Slam(Player player)
        {
            NPC.velocity = new Vector2(0, 14);
            bool landed = false;

            if (NPC.Bottom.Y >= player.Top.Y)
            {
                Vector2 allowed = Collision.TileCollision(NPC.position, NPC.velocity,
                    NPC.width, NPC.height);
                if (allowed.Y < NPC.velocity.Y)
                {
                    NPC.velocity = allowed;
                    landed = true;
                }
            }

            if (!landed && NPC.Center.Y <= player.Center.Y + 300) return;

            SoundEngine.PlaySound(SoundID.Coins, NPC.Center);

            if (landed)
                for (int i = 0; i < 50; i++)
                {
                    Dust dust = Dust.NewDustDirect(
                        new Vector2(NPC.position.X - 30, NPC.Bottom.Y + NPC.velocity.Y - 8),
                        NPC.width + 60, 8, DustID.Smoke);
                    dust.velocity = new Vector2(Main.rand.NextFloat(-5f, 5f),
                        Main.rand.NextFloat(-3f, 0f));
                    dust.scale = Main.rand.NextFloat(1.2f, 2.2f);
                    dust.noGravity = true;
                }

            for (int i = 1; i <= 3; i++)
            {
                Coin(new Vector2(i * 3, -2));
                Coin(new Vector2(-i * 3, -2));
            }
            NPC.ai[0] = 200; // start resting
            NPC.netUpdate = true;
        }
        private void GoldRush(Player player)
        {
            if (NPC.ai[0] > 390) // three charges done
            {
                NextAttack();
                return;
            }

            int pass = (int)(NPC.ai[0] - 1) / 130;
            int t = (int)(NPC.ai[0] - 1) % 130;

            if (NPC.ai[0] == 1) // start on whichever side Greed is already on
                NPC.ai[2] = NPC.Center.X > player.Center.X ? 1 : -1;

            float side = pass % 2 == 0 ? NPC.ai[2] : -NPC.ai[2];

            if (t < 70) // line up beside the player
            {
                Vector2 target = player.Center + new Vector2(side * 500, 0);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (target - NPC.Center) / 10f, 0.15f);
            }
            else if (t < 85) // shake as a warning
            {
                NPC.velocity = new Vector2(0, t % 4 < 2 ? 4 : -4);
            }
            else // charge
            {
                if (t == 85)
                {
                    NPC.velocity = new Vector2(-side * 18f, 0);
                    SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                    NPC.netUpdate = true;
                }

                for (int i = 0; i < 3; i++)
                {
                    Dust dust = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height,
                        DustID.GoldCoin);
                    dust.velocity *= 0.3f;
                    dust.scale = 1.6f;
                    dust.noGravity = true;
                }
            }
        }
        private void NextAttack()
        {
            NPC.ai[0] = 0;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            int next;
            do next = Main.rand.Next(5);
            while (next == (int)NPC.ai[1]);

            NPC.ai[1] = next;
            NPC.netUpdate = true;
        }
        private void Coin(Vector2 velocity, Vector2? from = null)
        {
            int damage = boostTime > 0 && boostType == 1 ? 15 : 10;
            Vector2 spot = from ?? NPC.Center;

            for (int i = 0; i < 6; i++)
            {
                Dust dust = Dust.NewDustDirect(spot - new Vector2(6, 6), 12, 12, DustID.GoldCoin);
                dust.velocity *= 2f;
                dust.scale = 1.3f;
                dust.noGravity = true;
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), from ?? NPC.Center, velocity,
                    ModContent.ProjectileType<GreedCoin>(), damage, 1f, Main.myPlayer);
        }
        private Vector2 stage;
        private int restlessTimer, boostType, boostTime;

        private bool Restless(Player player)
        {
            if (stage == Vector2.Zero) stage = player.Center;

            if (boostTime > 0) boostTime--;
            NPC.damage = boostTime > 0 && boostType == 1 ? (int)(NPC.defDamage * 1.5f) : NPC.defDamage;
            UsePassives(player);
            if (NPC.life > NPC.lifeMax / 2) return false;

            int type = ModContent.ProjectileType<PachinkoMachine>();
            if (++restlessTimer >= 1800 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                restlessTimer = 0;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), FindMachineSpot(player), Vector2.Zero,
                    type, 0, 0f, Main.myPlayer);
                Announce("The pachinko machine is spinning!");
            }

            foreach (Projectile machine in Main.ActiveProjectiles)
            {
                if (machine.type == type && machine.timeLeft < 720) // 3 second head start
                {
                    NPC.velocity = NPC.DirectionTo(machine.Center) * 4f;
                    NPC.ai[0] = 1;
                    return true; // skip normal attacks
                }

            }
            return false;
        }
        private static Vector2 FindMachineSpot(Player player)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                // 10 to 35 tiles to the left or right
                int offset = Main.rand.Next(10, 36) * (Main.rand.NextBool() ? 1 : -1);
                int x = (int)(player.Center.X / 16) + offset;
                int startY = (int)(player.Center.Y / 16) - 10;

                for (int y = startY; y < startY + 60; y++)
                {
                    if (!WorldGen.InWorld(x, y, 10)) break;

                    Tile tile = Main.tile[x, y];
                    bool ground = tile.HasUnactuatedTile &&
                        (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType]);

                    Vector2 bottom = new Vector2(x * 16 + 8, y * 16);

                    if (ground && !Collision.SolidCollision(bottom - new Vector2(24, 64), 48, 64))
                        return bottom - new Vector2(0, 32);
                }
            }
            return player.Center; // no floor found
        }
        public void Reward()
        {
            int roll = Main.rand.Next(4);
            if (roll == 3 && GivePassive()) { }
            else if (roll == 0 || roll == 3)
            {
                int heal = NPC.lifeMax / 10;
                NPC.life = System.Math.Min(NPC.lifeMax, NPC.life + heal);
                NPC.HealEffect(heal);
                Announce("Avaritia wins a heal!");
            }
            else
            {
                boostType = roll;
                boostTime = 1200; // 20 seconds
                Announce(roll == 1 ? "Avaritia wins more damage!" : "Avaritia wins faster attacks!");
            }
            NPC.netUpdate = true;
        }

        public static void Announce(string text)
        {
            if (Main.netMode == NetmodeID.SinglePlayer)
                Main.NewText(text, Color.Gold);
            else if (Main.netMode == NetmodeID.Server)
                ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(text), Color.Gold);
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(boostType);
            writer.Write(boostTime);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            boostType = reader.ReadInt32();
            boostTime = reader.ReadInt32();
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<AvaritiaBossTrophy>(), 6, 1, 1));
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<AvaritiaBossRelic>()));
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<GreedBossBag>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<CoreOfValhalla>(), 2, 10, 50));
        }
        public long stolen; // in copper coins

        public override void OnKill()
        {
            DropStolen(ItemID.PlatinumCoin, 1000000);
            DropStolen(ItemID.GoldCoin, 10000);
            DropStolen(ItemID.SilverCoin, 100);
            DropStolen(ItemID.CopperCoin, 1);
        }

        private void DropStolen(int type, long worth)
        {
            int count = (int)(stolen / worth);
            stolen %= worth;
            int pile = System.Math.Max(1, count / 8); // split into several piles

            while (count > 0)
            {
                int stack = System.Math.Min(pile, count);
                count -= stack;

                int i = Item.NewItem(NPC.GetSource_Death(), NPC.Hitbox, type, stack);
                Main.item[i].velocity = new Vector2(Main.rand.NextFloat(-7f, 7f),
                    Main.rand.NextFloat(-9f, -3f));

                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncItem, number: i);
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (NPC.life > 0 || Main.netMode == NetmodeID.Server) return;

            SoundEngine.PlaySound(SoundID.Item14, NPC.Center); // boom
            SoundEngine.PlaySound(SoundID.Coins, NPC.Center);

            for (int i = 0; i < 120; i++)
            {
                int type = i % 2 == 0 ? DustID.GoldCoin : DustID.Smoke;
                Dust dust = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, type);
                dust.velocity = Main.rand.NextVector2Circular(10f, 10f);
                dust.scale = 1.8f;
            }

            NPC.SetEventFlagCleared(ref DownedBossSystem.downedGreed, -1);

            Main.NewText("My... my precious... no....", Color.DarkGoldenrod);

            for (int i = 0; i < 50; i++)
            {
                Vector2 velocity = Main.rand.NextVector2Circular(15f, 15f);
                Dust dust = Dust.NewDustPerfect(NPC.Center, DustID.GoldCoin, velocity);
                dust.noGravity = true;
                dust.scale = 2f;
            }
        }
    }
}