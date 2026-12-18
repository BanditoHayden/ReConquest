
using Microsoft.Xna.Framework;
using ReConquest.Buffs;
using ReConquest.Projectiles.Ranged;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Creative;
using Terraria.ID;
using Terraria.ModLoader;


namespace ReConquest.Items.Weapons.Ranged
{
    public class PainTrain : ModItem
    {
        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
        }
        public override void SetDefaults()
        {
            // Common Properties
            Item.width = 30;
            Item.height = 30;
            //Item.rare = ItemRarityID.Master;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(gold: 12);
            Item.noMelee = true;
            // Use Properties
            Item.useTime = 9;
            Item.useAnimation = 9;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noUseGraphic = false;
            Item.UseSound = SoundID.Item11;
            Item.autoReuse = true;
            // Weapon Properties
            Item.damage = 6;
            Item.knockBack = 3f;
            Item.DamageType = DamageClass.Ranged;
            // Projectile Properties
            Item.shoot = ProjectileID.Bullet;
            Item.shootSpeed = 10f;
            Item.useAmmo = AmmoID.Bullet;
        }
        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-6, 0);
        }
        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                Item.useAmmo = AmmoID.None;
                Item.shoot = ProjectileID.None;
                Item.UseSound = null;
                return !player.HasBuff<SteamyCooldown>();
            }

            Item.useAmmo = AmmoID.Bullet;
            Item.shoot = ProjectileID.Bullet;
            Item.UseSound = SoundID.Item11;
            return base.CanUseItem(player);
        }
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            return player.altFunctionUse != 2;
        }
        public override bool AltFunctionUse(Player player) => true;
        public override bool? UseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                SoundStyle TrainBro = new SoundStyle($"{nameof(ReConquest)}/Assets/Sounds/Train");
                SoundEngine.PlaySound(TrainBro);
                if (player.whoAmI == Main.myPlayer)
                {
                    player.AddBuff(ModContent.BuffType<Steamy>(), 60 * 10);         
                    player.AddBuff(ModContent.BuffType<SteamyCooldown>(), 60 * 60); 
                }
            }

            return true;
        }
        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            if (player.HasBuff(ModContent.BuffType<Steamy>()))
            {
                velocity = velocity.RotatedBy(MathHelper.ToRadians(Main.rand.NextFloat(-10f, 10f)));
                velocity *= 2;
                type = ModContent.ProjectileType<FireBullet>();
            }
        }
    }
}
