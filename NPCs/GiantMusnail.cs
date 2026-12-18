using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Items.Accessory;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Assets.Common.Helpers;

namespace ReConquest.NPCs
{
    public class GiantMusnail : ModNPC, IOutlineDrawer
    {
        private enum State { Walk, Shell, Roll, Stunned }

        private const int BaseDefense = 15;
        private const int ShellDefense = 90;

        private ref float AIState => ref NPC.ai[0];
        private ref float Timer => ref NPC.ai[1];

        private int lastLife;
        private int cooldown;
        private float lastState;
        private bool hitWall;
        private static Asset<Texture2D> shellTexture;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 3;
            NPCID.Sets.NPCBestiaryDrawModifiers drawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers
            {
                Velocity = 1f,
                Direction = -1

            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifiers);
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.UndergroundMushroom,

                new FlavorTextBestiaryInfoElement("It's shell is extremely durable, but its rather heavy, causing the Musnail to be very slow."),

            });
        }
        public override void SetDefaults()
        {
            NPC.width = 76;
            NPC.height = 36;
            NPC.damage = 20;
            NPC.defense = BaseDefense;
            NPC.lifeMax = 195;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = NPCAIStyleID.Fighter;
            NPC.npcSlots = 1;
            NPC.noGravity = false;
            AIType = NPCID.ZombieMushroom;
            AnimationType = NPCID.ZombieMushroom;
        }

        public override void OnSpawn(IEntitySource source)
        {
            lastLife = NPC.life;
        }

        private void Enter(State s)
        {
            AIState = (float)s;
            Timer = 0;
            hitWall = false;
            NPC.netUpdate = true;
        }

        private void OnStateChanged(State s)
        {
            switch (s)
            {
                case State.Shell:
                    OutlineNPC.AddOutline(NPC, 30, Color.Yellow);       
                    break;
                case State.Roll:
                    OutlineNPC.AddOutline(NPC, 50, Color.Red);         
                    break;
                case State.Stunned:
                    OutlineNPC.AddOutline(NPC, 90, Color.LimeGreen);   
                    break;
            }
        }

        public override bool PreAI()
        {
            if (AIState != lastState)
            {
                OnStateChanged((State)(int)AIState);
                lastState = AIState;
            }

            bool wasHit = NPC.life < lastLife;
            lastLife = NPC.life;
            bool server = Main.netMode != NetmodeID.MultiplayerClient;

            bool armored = (State)(int)AIState == State.Shell || (State)(int)AIState == State.Roll;
            NPC.HitSound = armored ? SoundID.NPCHit4 : SoundID.NPCHit1;   

            switch ((State)(int)AIState)
            {
                case State.Walk:
                    NPC.defense = BaseDefense;
                    NPC.rotation = 0f;
                    if (cooldown > 0) cooldown--;
                    if (server && cooldown <= 0 && wasHit)
                        Enter(State.Shell);
                    return true;  

                case State.Shell:
                    NPC.defense = ShellDefense;
                    NPC.velocity.X = 0f;
                    Timer++;
                    if (Timer % 8 == 0)
                        Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Smoke, 0f, -1f);

                    if (Timer >= 30 && server)
                    {
                        NPC.TargetClosest();
                        NPC.direction = Main.player[NPC.target].Center.X > NPC.Center.X ? 1 : -1;
                        Enter(State.Roll);
                    }
                    return false;

                case State.Roll:
                    NPC.defense = ShellDefense;
                    Timer++;
                    NPC.velocity.X = NPC.direction * 7f;
                    NPC.rotation += NPC.direction * 0.35f;
                    if (Main.rand.NextBool(2))
                    {
                        Dust d = Dust.NewDustDirect(NPC.BottomLeft, NPC.width, 4, DustID.GlowingMushroom, -NPC.direction * 2f, -1f);
                        d.noGravity = true;
                    }
                    if (NPC.collideX && !hitWall && Timer > 3)
                    {
                        hitWall = true;
                        SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.5f, Volume = 0.7f }, NPC.Center);
                        Collision.HitTiles(NPC.position, new Vector2(NPC.direction * 7f, 0f), NPC.width, NPC.height);  
                    }
                    if (server && (Timer >= 50 || NPC.collideX))
                        Enter(State.Stunned);
                    return false;

                case State.Stunned:
                    NPC.defense = 0;             
                    NPC.rotation = 0f;
                    NPC.velocity.X *= 0.85f;
                    Timer++;
                    if (Timer % 10 == 0)
                        Dust.NewDust(NPC.Top - new Vector2(10f, 6f), 20, 4, DustID.YellowStarDust);   

                    if (Timer >= 90 && server)
                    {
                        cooldown = 240;
                        Enter(State.Walk);
                    }
                    return false;
            }

            return true;
        }

        public override void PostAI()
        {
            if (Main.rand.NextBool(12))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GlowingMushroom, 0f, -0.5f, 150, default, 0.9f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
            Lighting.AddLight(NPC.Center, 0.05f, 0.12f, 0.3f);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            State s = (State)(int)AIState;
            if (s != State.Shell && s != State.Roll)
                return true;   // normal snail sprite

            shellTexture ??= ModContent.Request<Texture2D>(Texture + "Shell");
            Texture2D tex = shellTexture.Value;

            Vector2 origin = tex.Size() / 2f;
            Vector2 pos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY + (NPC.height - tex.Height) / 2f);

            spriteBatch.Draw(tex, pos, null, drawColor, NPC.rotation, origin, NPC.scale, SpriteEffects.None, 0f);
            return false;      
        }

        public void DrawOutlineSilhouette(SpriteBatch sb, Vector2 screenPos, Color color)
        {
            State s = (State)(int)AIState;
            Vector2 pos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);

            if (s == State.Shell || s == State.Roll)
            {
                shellTexture ??= ModContent.Request<Texture2D>(Texture + "Shell");
                Texture2D tex = shellTexture.Value;
                pos.Y += (NPC.height - tex.Height) / 2f;
                sb.Draw(tex, pos, null, color, NPC.rotation, tex.Size() / 2f, NPC.scale, SpriteEffects.None, 0f);
            }
            else
            {
                Texture2D tex = TextureAssets.Npc[NPC.type].Value;
                Rectangle frame = NPC.frame;
                SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                sb.Draw(tex, pos, frame, color, NPC.rotation, frame.Size() / 2f, NPC.scale, fx, 0f);
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (NPC.life <= 0)
            {
                Gore.NewGore(NPC.GetSource_Death(), NPC.Center, Main.rand.NextVector2Circular(2f, 2f), Mod.Find<ModGore>("Snail1").Type, 1f);
                Gore.NewGore(NPC.GetSource_Death(), NPC.Center, Main.rand.NextVector2Circular(2f, 2f), Mod.Find<ModGore>("Snail2").Type, 1f);
            }
        }
        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            if (spawnInfo.SpawnTileType == TileID.MushroomGrass && NPC.CountNPCS(ModContent.NPCType<GiantMusnail>()) != 3)
            {
                return 0.1f;
            }
            else return 0f;
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<SnailShell>(), 30));
        }
    }
}
