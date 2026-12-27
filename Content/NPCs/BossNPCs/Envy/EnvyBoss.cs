using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PurringTale.Common.Systems;
using PurringTale.Content.Items.Consumables.Bags;
using PurringTale.Content.Items.MobLoot;
using PurringTale.Content.Items.Placeables.Furniture.Relics;
using PurringTale.Content.Items.Placeables.Furniture.Trophies;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace PurringTale.Content.NPCs.BossNPCs.Envy
{
    [AutoloadBossHead]
    public class EnvyBoss : ModNPC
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
                NPC.width = 116;
                NPC.height = 80;
                NPC.damage = 15;
                NPC.defense = 6;
                NPC.lifeMax = 1500;
                NPC.knockBackResist = 0f;
                NPC.aiStyle = -1;
                NPC.boss = true;
                NPC.npcSlots = 10f;
                NPC.noGravity = true;
                NPC.noTileCollide = true;
                NPC.HitSound = SoundID.NPCHit1;
                NPC.DeathSound = SoundID.NPCDeath1;
                NPC.value = Item.buyPrice(gold: 2);
            {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Music/Envy");
            }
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

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D arm = ModContent.Request<Texture2D>(Texture + "_Arm").Value;

            int frameHeight = arm.Height / 3;
            int frame = (int)(Main.GameUpdateCount / 10 % 3); // 10 ticks per frame
            Rectangle source = new Rectangle(0, frame * frameHeight, arm.Width, frameHeight);

            for (int side = -1; side <= 1; side += 2) // -1 = left, 1 = right
            {
                if (side == (int)NPC.ai[3]) continue;
                Vector2 offset = new Vector2(40 * side, 0); // shoulder position
                Vector2 origin = new Vector2(arm.Width - 8, 8); // joint within one frame
                SpriteEffects effects = SpriteEffects.None;

                if (side == 1) // mirror the right arm
                {
                    origin.X = arm.Width - origin.X;
                    effects = SpriteEffects.FlipHorizontally;
                }

                Vector2 position = NPC.Center + offset - screenPos + new Vector2(0, NPC.gfxOffY);
                // Trail behind when moving sideways
                float drag = MathHelper.Clamp(NPC.velocity.X * 0.04f, -0.6f, 0.6f);

                // Gentle idle swing, mirrored between the two arms
                float idle = (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 3f) * 0.1f * side;

                // Lift slightly when falling, lower when rising
                float lift = MathHelper.Clamp(NPC.velocity.Y * 0.03f, -0.3f, 0.3f) * -side;

                float armRotation = drag + idle + lift;
                float t = NPC.ai[1];

                if (side == (int)NPC.ai[2] && t > 0 && t < 40)
                {
                    float raised = -side * 2.2f;
                    float swung = side * 0.9f;

                    if (t < 20)      // raise arm (warning)
                        armRotation = MathHelper.Lerp(0f, raised, t / 20f);
                    else if (t < 30) // swipe
                        armRotation = MathHelper.Lerp(raised, swung, (t - 20) / 10f);
                    else             // return to rest
                        armRotation = MathHelper.Lerp(swung, 0f, (t - 30) / 10f);
                }
                spriteBatch.Draw(arm, position, source, NPC.GetAlpha(drawColor), armRotation,
                    origin, NPC.scale, effects, 0f);
            }
            return true;
        }

        public override void AI()
        {
            if (NPC.target < 0 || NPC.target >= Main.maxPlayers ||
            !Main.player[NPC.target].active || Main.player[NPC.target].dead ||
            NPC.ai[0] == 0)
            {
                NPC.TargetClosest();
            }
            Player player = Main.player[NPC.target];

            if (!player.active || player.dead)
            {
                NPC.velocity.Y -= 0.2f;
                NPC.EncourageDespawn(10);
                NPC.ai[1] = 0;
                NPC.ai[3] = 0;
                return;
            }

            NPC.direction = player.Center.X > NPC.Center.X ? 1 : -1;
            NPC.spriteDirection = NPC.direction;

            bool enraged = NPC.life < NPC.lifeMax / 2;
            NPC.ai[0]++; // chase and dash timer

            if (NPC.ai[0] < 240) // chase
            {
                float speed = enraged ? 7f : 5f;
                Vector2 desired = NPC.DirectionTo(player.Center) * speed;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.07f);
            }
            else if (NPC.ai[0] < 270) // slow down as a warning
            {
                NPC.velocity *= 0.9f;
            }
            else if (NPC.ai[0] == 270) // dash
            {
                NPC.velocity = NPC.DirectionTo(player.Center) * (enraged ? 18f : 13f);
                NPC.netUpdate = true;
            }
            else if (NPC.ai[0] >= 300)
            {
                if (enraged)
                    PhaseTwo(player);
                else
                    NPC.ai[0] = 0;
            }

            // Start a swipe: ai[1] = swipe timer, ai[2] = which arm
            if (NPC.ai[1] == 0 && NPC.ai[0] < 210)
            {
                foreach (Player other in Main.ActivePlayers)
                {
                    if (!other.dead && NPC.Distance(other.Center) < 160f)
                    {
                        NPC.ai[1] = 1;
                        NPC.ai[2] = other.Center.X > NPC.Center.X ? 1 : -1;
                        NPC.netUpdate = true;
                        break;
                    }
                }
            }

            if (NPC.ai[1] > 0)
            {
                NPC.ai[1]++;

                // Damage only during the actual swing
                if (NPC.ai[1] >= 20 && NPC.ai[1] <= 30 && Main.netMode != NetmodeID.Server)
                {
                    Player local = Main.LocalPlayer;
                    Vector2 shoulder = NPC.Center + new Vector2(40 * NPC.ai[2], 0);
                    bool onSide = (local.Center.X - NPC.Center.X) * NPC.ai[2] > -20;

                    if (local.active && !local.dead && onSide && local.Distance(shoulder) < 130f)
                        local.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), NPC.damage, (int)NPC.ai[2]);
                }

                if (NPC.ai[1] >= (enraged ? 60 : 80)) // cooldown over
                    NPC.ai[1] = 0;
            }
        }
        private void PhaseTwo(Player player)
        {
            bool server = Main.netMode != NetmodeID.MultiplayerClient;
            NPC.velocity *= 0.92f; // slow down while attacking

            if (NPC.ai[0] == 300) // throw an arm
            {
                NPC.ai[3] = NPC.direction; // which arm is gone
                if (server)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.ArmSaw>(), 8, 2f, Main.myPlayer,
                        NPC.whoAmI, NPC.ai[3]);
                NPC.netUpdate = true;
            }

            if (NPC.ai[0] == 450)
                NPC.ai[3] = 0; // arm is back

            if (NPC.ai[0] > 450 && NPC.ai[0] < 480) // green warning dust
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.CursedTorch);

            if (NPC.ai[0] == 480 && server)
            {
                foreach (Player target in Main.ActivePlayers)
                {
                    if (target.dead) continue;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                        NPC.DirectionTo(target.Center) * 7f,
                        ProjectileID.CursedFlameHostile, 8, 1f, Main.myPlayer);
                }
            }

            if (NPC.ai[0] >= 510)
            {
                NPC.ai[0] = 0;
                NPC.netUpdate = true;
            }
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Times.NightTime,
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface,
                new FlavorTextBestiaryInfoElement("Blasphemer who Envied the Gods, cursed to have a grotesque appearence. - Rukuka"),
            });
        }
        public override void OnKill()
        {
            NPC.SetEventFlagCleared(ref DownedBossSystem.downedEnvy, -1);
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<InvidiaBossTrophy>(), 6, 1, 1));
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<InvidiaBossRelic>()));
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<EnvyBossBag>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<CoreOfValhalla>(), 2, 10, 50));
        }
    }
}