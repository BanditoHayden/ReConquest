
using ReConquest.Projectiles.Summoner;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Buffs
{
    public class StarSpirit : ModBuff
    {
            public override void SetStaticDefaults()
            {
                Main.buffNoSave[Type] = true;
                Main.buffNoTimeDisplay[Type] = true;
            }

            public override void Update(Player player, ref int buffIndex)
            {
                if (player.ownedProjectileCounts[ModContent.ProjectileType<SupportStar>()] > 0)
                {
                    player.buffTime[buffIndex] = 18000;
                }
                else
                {
                    player.DelBuff(buffIndex);
                    buffIndex--;
                }
            bool unused = false;
            player.BuffHandle_SpawnPetIfNeededAndSetTime(buffIndex, ref unused, ModContent.ProjectileType<SupportStar>());
        }

    }
}
