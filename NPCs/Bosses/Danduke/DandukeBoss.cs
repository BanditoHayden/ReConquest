
using Microsoft.Xna.Framework;
using ReConquest.Assets.Common;
using ReConquest.Assets.Particles;
using ReConquest.Assets.Systems;
using ReConquest.Items.BossBags;
using ReConquest.Items.Tiles;
using ReConquest.Items.Weapons.Magic;
using ReConquest.Items.Weapons.Melee;
using ReConquest.Items.Weapons.Ranged;
using ReConquest.Projectiles.Hostile;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs.Bosses.Danduke
{
    [AutoloadBossHead]

    public class DandukeBoss : ModNPC
    {
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 6;
        }
        public override void SetDefaults()
        {
            NPC.lifeMax = 5500;
            NPC.damage = 0;
            NPC.defense = 26;
            NPC.knockBackResist = 0f;
            NPC.width = 30;
            NPC.height = 38;
            NPC.velocity.X *= 10f;
            NPC.velocity.Y *= 10f;
            NPC.boss = true;
            NPC.lavaImmune = false;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.BossBar = ModContent.GetInstance<BossBar.DandukeBossBar>();

            NPCDebuffImmunityData debuffData = new NPCDebuffImmunityData
            {
                SpecificallyImmuneTo = new int[]
                {
                    BuffID.ChaosState
                }
            };


            if (!Main.dedServ)
            {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Music/DandukeTheme");
            }
        }
        private int frameCounter = 0;
        public static bool dandukeAlive = false;

      
      
        public override void OnKill()
        {
            NPC.SetEventFlagCleared(ref DownedBossSystem.DownedDuke, -1);
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<DandukeBossBag>()));
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<DandukeRelic>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<DandukeTrophy>(), 10));
            npcLoot.Add(ItemDropRule.OneFromOptions(1, ModContent.ItemType<WindSong>(), ModContent.ItemType<DesertDandelion>(), ModContent.ItemType<Petal>(), ModContent.ItemType<BombingStaff>()));

        }
        private bool stage2;
       
        private TelegraphLine seedTelegraph;
      
        private Vector2 seedDir;
        
        public override void AI()
        {
            Main.windSpeedCurrent = 0.8f;
            dandukeAlive = true;
            Player player = Main.player[NPC.target];
            if (player.dead)
            {
                NPC.velocity.Y -= 0.1f;
                NPC.EncourageDespawn(10);
                return;
            }

            if (++frameCounter >= 5 && !stage2)
            {
                frameCounter = 0;
                NPC.frame.Y += NPC.frame.Height;
                if (NPC.frame.Y >= NPC.frame.Height * 3)
                {
                    NPC.frame.Y = 0;
                }
            }
            if (++frameCounter >= 5 && stage2)
            {
                frameCounter = 0;
                NPC.frame.Y += NPC.frame.Height;
                if (NPC.frame.Y >= NPC.frame.Height * 6)
                {
                    NPC.frame.Y = NPC.frame.Height * 3;
                }
            }
            if (NPC.life <= (NPC.lifeMax / 2) && NPC.life != NPC.lifeMax)
            {
                stage2 = true;

            }

            switch (AI_State)
            {

               

            }
            if (AI_State != (float)ActionState.Attack6 && NPC.Center.Distance(player.Center) > 500)
            {
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                //Main.NewText("Get back here!", 176, 224, 230);
                NPC.Center = player.Center + new Vector2(0, -100) + new Vector2(Main.rand.Next(-50, 50), Main.rand.Next(-50, 50));
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
            }





        }
        public ref float AI_State => ref NPC.ai[0];
        public ref float AI_Timer => ref NPC.ai[1];
        private enum ActionState
        {
            Attack,
            Attack2,
            Attack3,
            Attack4,
            Attack5,
            Attack6,
            Attack7,
        }
        private enum Frame
        {
            Idle1,
            Idle2,
            Idle3,
            Idle4,
            Idle5,
            Idle6,
            
        }
       
    }
}


    

