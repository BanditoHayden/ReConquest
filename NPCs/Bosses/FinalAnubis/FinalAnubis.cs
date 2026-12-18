using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Items.BossBags;
using ReConquest.Items.Weapons.Magic;
using ReConquest.Items.Weapons.Melee;
using ReConquest.Items.Weapons.Ranged;
using ReConquest.Items.Weapons.Summon;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.NPCs.Bosses.AttackIndex;

namespace ReConquest.NPCs.Bosses.FinalAnubis
{
    internal class FinalAnubis : ModNPC
    {
       
        private const int IdleFrames = 3;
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
 
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<AnubisBossBag>()));

            LeadingConditionRule notExpert = new LeadingConditionRule(new Conditions.NotExpert());
            notExpert.OnSuccess(ItemDropRule.OneFromOptions(1, ModContent.ItemType<AnubisCannon>(), ModContent.ItemType<AnubisStaff>(), ModContent.ItemType<EmeraldSlate>(), ModContent.ItemType<AnubisHammer>()));
            npcLoot.Add(notExpert);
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
