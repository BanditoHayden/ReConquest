using ReConquest.Assets.Common;
using ReConquest.Assets.GUI.SkillTree;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Buffs
{
    public class StardustLightning : ModBuff
    {
        public override void SetStaticDefaults()
        {
            // DisplayName.SetDefault("Electrified");
            // Description.SetDefault("bzzzz");
            Main.debuff[Type] = true;
            Main.pvpBuff[Type] = true;
            Main.buffNoSave[Type] = true;
            BuffID.Sets.LongerExpertDebuff[Type] = true;
        }
        public override void Update(NPC npc, ref int buffIndex)
        {
            npc.GetGlobalNPC<TreeNPC>().electrifiedTier = 3;
        }
    }
}