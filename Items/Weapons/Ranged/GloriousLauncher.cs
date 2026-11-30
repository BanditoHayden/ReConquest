using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Projectiles.HeldProjectiles;
using ReConquest.Projectiles.Ranged;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Items.Weapons.Ranged
{
    public class GloriousLauncher : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 44;
            Item.height = 18;
            Item.rare = ItemRarityID.Green;
            Item.useTime = 28;
            Item.useAnimation = 55;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.autoReuse = true;
            Item.reuseDelay = 14;
            Item.UseSound = SoundID.Item36; 
            Item.DamageType = DamageClass.Ranged;
            Item.damage = 22;
            Item.knockBack = 6f;
            Item.noMelee = true;
            Item.shoot = ProjectileID.PurificationPowder;
            Item.shootSpeed = 10f;
            Item.useAmmo = AmmoID.Bullet;
            Item.consumeAmmoOnLastShotOnly = true;
        }
     
        public override bool? UseItem(Player player)
        {
            if (player.grapCount > 0)
            {
                Item.damage = 100;
                Item.shootSpeed = 14;

            }
            else Item.damage = 22;
            return base.UseItem(player);
        }
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            const int NumProjectiles = 8;
            const int GrappleProj = 6;
            if (player.grapCount > 0)
            {
                for (int i = 0; i < GrappleProj; i++)
                {
                    Vector2 NewVelocity = velocity.RotatedByRandom(MathHelper.ToRadians(15));
                    NewVelocity *= 1f - Main.rand.NextFloat(0.3f);
                    Projectile.NewProjectile(source, position, NewVelocity, ModContent.ProjectileType<AntlionRocket>(), damage, knockback, player.whoAmI);
                }
            }
            else if (player.grapCount <= 0)
                for (int i = 0; i < NumProjectiles; i++)
                {
                    Vector2 NewVelocity = velocity.RotatedByRandom(MathHelper.ToRadians(15));
                    NewVelocity *= 1f - Main.rand.NextFloat(0.3f);
                    Projectile.NewProjectile(source, position, NewVelocity, type, damage, knockback, player.whoAmI);
                }
            return false;
        }
       
        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-2f, -2f);
        }

        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            Vector2 muzzleOffset = Vector2.Normalize(velocity) * 25f;
            if (Collision.CanHit(position, 0, 0, position + muzzleOffset, 0, 0))
            {
                position += muzzleOffset;
            }
        }
    }
}
