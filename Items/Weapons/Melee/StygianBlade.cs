using Microsoft.Xna.Framework;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria;
using Terraria.DataStructures;
using ReConquest.Projectiles.Melee;

namespace ReConquest.Items.Weapons.Melee
{
    public class StygianBlade : ModItem
    {
        private const int ComboResetTicks = 75;      // not swinging for this long restarts the combo

        public int attackType = 0; // keeps track of which attack it is
        public int comboExpireTimer = 0; // we want the attack pattern to reset if the weapon is not used for certain period of time
        int Counter;

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
        }
        public override void SetDefaults()
        {
            Item.width = 80;
            Item.height = 80;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(silver: 1);
            Item.noMelee = false;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noUseGraphic = false;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.damage = 125;
            Item.knockBack = 2f;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Melee;
            Item.channel = true;
            Item.shoot = ModContent.ProjectileType<StygianBladeProj>();
            Item.shootSpeed = 1;
            Item.reuseDelay = 6;
        }

        public override void HoldItem(Player player)
        {
            // restart the 3-hit combo if the player stops attacking for a while
            if (++comboExpireTimer > ComboResetTicks)
                Counter = 0;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // attack types in StygianBladeProj: 0 = Swing, 1 = Reverse, 2 = Nova (the slam finisher)
            Counter++;
            if (Counter == 1)
            {
                attackType = 0;
            }
            if (Counter == 2)
            {
                attackType = 1;
            }
            if (Counter == 3)
            {
                attackType = 2;
                Counter = 0;
            }
            comboExpireTimer = 0;

            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, Main.myPlayer, attackType);

            return false;
        }

    }
}
