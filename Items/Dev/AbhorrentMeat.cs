using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ReConquest.Assets.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Items.Dev
{
    public class AbhorrentMeat : ModItem
    {
        public override void SetStaticDefaults()
        {
            ItemID.Sets.ItemNoGravity[Item.type] = true;
        }

        public override void SetDefaults()
        {
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.width = 18;
            Item.height = 22;
            Item.maxStack = 999;
            Item.value = Item.sellPrice(copper: 33);
        }

        public override bool CanUseItem(Player player)
        {
            var arena = ModContent.GetInstance<ArenaSystem>();
            return arena != null && !arena.Active;
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI != Main.myPlayer)
                return true;

            var info = new ArenaSpawnInfo(new List<int[]>(), 0);
            info.Enemies.Add(new int[] { NPCID.Zombie, NPCID.Zombie, NPCID.Zombie, NPCID.Zombie });
            info.Enemies.Add(new int[] { NPCID.Skeleton, NPCID.Skeleton, NPCID.Skeleton, NPCID.Skeleton });
            info.Enemies.Add(new int[] { NPCID.GiantWalkingAntlion, NPCID.GiantWalkingAntlion, NPCID.GlowingSnail, NPCID.Squirrel });

            Vector2 c = player.Center;
            var spawners = new[] { c + Vector2.UnitX * 200, c - Vector2.UnitX * 200, c + Vector2.UnitX * 350 };

            ModContent.GetInstance<ArenaSystem>().RequestActivate(player.Bottom, info, spawners, 50 * 16, 50 * 16);
            return true;
        }
    }
}
