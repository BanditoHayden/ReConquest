
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Buffs;
using ReConquest.Items.Weapons.Magic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;
using static ReConquest.Biomes.BeastiaryFakeBiomes;

namespace ReConquest.NPCs
{
    public class CRTZombie : ModNPC
    {
        // changed by Goose
        // now a bit laggy
        // ~~Attacking the CRT Zombie lags the player~~
        // someone didn't want an interesting npc >:(
        // now only getting hit will inflict Lag
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Zombie];
            NPCID.Sets.NPCBestiaryDrawModifiers drawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                Velocity = 1f,
                Direction = -1
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifiers);
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Times.NightTime,
                ModContent.GetInstance<PostEyeBiome>().ModBiomeBestiaryInfoElement,
                new FlavorTextBestiaryInfoElement("wadap"),
            });
        }
        public override void SetDefaults()
        {
            NPC.width = 34;
            NPC.height = 46;
            NPC.damage = 20;
            NPC.defense = 30;
            NPC.lifeMax = 100;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.value = 500f;
            NPC.knockBackResist = 0f;
            AIType = NPCID.Zombie;
            AnimationType = NPCID.Zombie;
            NPC.aiStyle = NPCAIStyleID.Fighter;
        }
        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            if (NPC.downedBoss3)
            {
                return SpawnCondition.OverworldNightMonster.Chance * 0.2f;
            }
            else return 0f;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            target.AddBuff(ModContent.BuffType<Lag>(), 120);
        }

        public override void AI()
        {
            base.AI();
            NPC.AddBuff(ModContent.BuffType<Lag>(), 60);
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (NPC.life <= 0)
            {
                Gore.NewGore(NPC.GetSource_Death(), NPC.position, NPC.velocity, Mod.Find<ModGore>("crtgore").Type, 1f);
            }
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<CRTGun>(), 11));

        }
        private Vector2 lagShift;
        private int lagTimer;
        private uint lastTick;
        private bool shifted;

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (!NPC.IsABestiaryIconDummy)
                return true;

            if (Main.GameUpdateCount != lastTick)
            {
                lastTick = Main.GameUpdateCount;

                if (lagTimer > 0)
                {
                    lagTimer--;
                    if (lagTimer == 0)
                        lagShift = Vector2.Zero;         
                }
                else if (Main.rand.NextBool(40))        
                {
                    lagTimer = Main.rand.Next(4, 10);     
                    lagShift = Main.rand.NextVector2Circular(14f, 14f);
                }
            }

            NPC.position += lagShift;
            shifted = true;
            return true;
        }

        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (shifted)
            {
                NPC.position -= lagShift;                
                shifted = false;
            }
        }
    }
}
