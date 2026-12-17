using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Items.BossBags;
using ReConquest.Items.Weapons.Magic;
using ReConquest.Items.Weapons.Melee;
using ReConquest.Items.Weapons.Ranged;
using ReConquest.Items.Weapons.Summon;
using ReConquest.NPCs.Bosses.Anubis;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs.Bosses.FinalAnubis
{
    internal class FinalAnubis : ModNPC
    {
        private enum ActionState
        {
            Notice,
            Move,
            Attack,
            Move2,
        }

        private const int IdleFrames = 3;
        private readonly SigilAttack sigil = new SigilAttack();
        private readonly bool phase2 = false;
        private int side = 1;

        public ref float AI_State => ref NPC.ai[0];
        public ref float AI_Timer => ref NPC.ai[1];
        public ref float AI_Seed => ref NPC.ai[2];

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 9;
        }

        public override void SetDefaults()
        {
            NPC.width = 72;
            NPC.height = 116;
            NPC.damage = 66;
            NPC.defense = 25;
            NPC.lifeMax = 55000;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath9;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.lavaImmune = true;
        }
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(side);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            side = reader.ReadInt32();
        }

        private void Drift(Player target, float speedMultiplier)
        {
            Vector2 desired = target.Center + new Vector2(side * 300f, -170f + (float)Math.Sin(Main.GameUpdateCount * 0.04f) * 25f);
            Vector2 want = (desired - NPC.Center) * 0.05f;
            float max = 7f * speedMultiplier;
            if (want.Length() > max)
                want = Vector2.Normalize(want) * max;
            NPC.velocity = Vector2.Lerp(NPC.velocity, want, 0.07f);
        }

        public void ChooseMove()
        {
            if (Main.rand.NextBool()) AI_State = (float)ActionState.Move2;
            else AI_State = (float)ActionState.Move;
            AI_Timer = 0;
            AI_Seed = Main.rand.Next(1000);
            NPC.netUpdate = true;
        }

        private void Notice()
        {
            if (Main.player[NPC.target].Distance(NPC.Center) < 1250f)
            {
                AI_Timer++;

                if (AI_Timer >= 20)
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        ChooseMove();
                    AI_Timer = 0;
                }
            }
            else
            {
                NPC.TargetClosest(true);

                if (!NPC.HasValidTarget || Main.player[NPC.target].Distance(NPC.Center) > 500f)
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        ChooseMove();
                    AI_Timer = 0;
                }
            }
        }

        private void Move()
        {
            Drift(Main.player[NPC.target], 1f);

            AI_Timer++;
            if (AI_Timer >= 60 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                AI_State = (float)ActionState.Attack;
                AI_Timer = 0;
                NPC.netUpdate = true;
            }
        }

        private void Move2()
        {
            Drift(Main.player[NPC.target], 1f);

            AI_Timer++;
            if (AI_Timer >= 90 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                AI_State = (float)ActionState.Move;
                AI_Timer = 0;
                NPC.netUpdate = true;
            }
        }
        private void Attack()
        {
            NPC.velocity *= 0.92f;

            bool done = sigil.Update(NPC, Main.player[NPC.target], (int)AI_Timer, (int)AI_Seed, phase2);
            AI_Timer++;

            if (done && Main.netMode != NetmodeID.MultiplayerClient)
            {
                side = -side;
                ChooseMove();
            }
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<AnubisBossBag>()));

            LeadingConditionRule notExpert = new LeadingConditionRule(new Conditions.NotExpert());
            notExpert.OnSuccess(ItemDropRule.OneFromOptions(1, ModContent.ItemType<AnubisCannon>(), ModContent.ItemType<AnubisStaff>(), ModContent.ItemType<EmeraldSlate>(), ModContent.ItemType<AnubisHammer>()));
            npcLoot.Add(notExpert);
        }
        public override void AI()
        {
            NPC.TargetClosest(true);
            Player player = Main.player[NPC.target];

            if (!player.active || player.dead)
            {
                NPC.EncourageDespawn(30);
                return;
            }

            NPC.direction = player.Center.X >= NPC.Center.X ? 1 : -1;
            NPC.spriteDirection = NPC.direction;

            switch (AI_State)
            {
                case (float)ActionState.Notice:
                    Notice();
                    break;
                case (float)ActionState.Move:
                    Move();
                    break;
                case (float)ActionState.Attack:
                    Attack();
                    break;
                case (float)ActionState.Move2:
                    Move2();
                    break;
            }

            NPC.rotation = NPC.velocity.X * 0.02f;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[Type].Value;
            Vector2 origin = NPC.frame.Size() / 2f;
            Vector2 position = NPC.Bottom - screenPos + new Vector2(0f, NPC.gfxOffY + 4f - NPC.frame.Height * 0.5f * NPC.scale);
            SpriteEffects effects = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Color color = Color.White * ((255 - NPC.alpha) / 255f);

            spriteBatch.Draw(texture, position, NPC.frame, color, NPC.rotation, origin, NPC.scale, effects, 0f);
            return false;
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter++;
            NPC.frame.Y = (int)(NPC.frameCounter / 8) % IdleFrames * frameHeight;
        }
    }
}
