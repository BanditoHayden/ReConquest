using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.Creative;
using Terraria.ID;
using Terraria.ModLoader;
using ReConquest.Assets.GUI.SkillTree;

namespace ReConquest.Items.Consumable
{
    internal class EightTrigramsMirror : ModItem
    {
       
        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.MagicMirror);
            Item.useAnimation = 30;
            Item.value = 0;
            Item.rare = -11;
            Item.maxStack = 1;

        }
        public override bool AltFunctionUse(Player player)
        {
            return true;
        }
        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2 && player.whoAmI == Main.myPlayer)
            {
              
            }
            else if (player.altFunctionUse == 0 && player.whoAmI == Main.myPlayer)
            {
                 Tree.SkillTreeOpen  = true;
            }
            return base.CanUseItem(player);
        }
        public override void AddRecipes()
        {
            CreateRecipe(1)
                .AddIngredient(ItemID.MagicMirror, 1)
                .AddIngredient(ItemID.CopperBar, 8)
                .AddTile(TileID.DemonAltar)
                .Register();

            CreateRecipe(1)
                .AddIngredient(ItemID.MagicMirror, 1)
                .AddIngredient(ItemID.TinBar, 8)
                .AddTile(TileID.DemonAltar)
                .Register();


        }
    }
}
