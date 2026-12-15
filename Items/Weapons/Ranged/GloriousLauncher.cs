using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Items.Weapons.Ranged;
using ReConquest.Projectiles.HeldProjectiles;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ReConquest.Items.Weapons.Ranged
{
    public class GloriousLauncher : ModItem
    {
        private const int MagazineSize = 6;
        public const int ReloadTime = 90;

        public int bullets = MagazineSize;
        public int reloadCooldown = 0;
        public bool IsReloading => reloadCooldown > 0;

        private bool wasMouseRight;

        private static readonly SoundStyle ReloadSound = SoundID.Unlock with { Volume = 0.9f, PitchVariance = 0.1f, MaxInstances = 3 };

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
        }

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 20;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(gold: 5);
            Item.noMelee = true;
            Item.noUseGraphic = true;  
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.UseSound = SoundID.Item41;
            Item.autoReuse = false;
            Item.damage = 24;
            Item.crit = 4;
            Item.knockBack = 3.5f;
            Item.DamageType = DamageClass.Ranged;
            Item.shoot = ProjectileID.Bullet;
            Item.shootSpeed = 12f;
            Item.useAmmo = AmmoID.Bullet;
        }

    
        public override void HoldItem(Player player)
        {
            int type = ModContent.ProjectileType<HeldRevolver>();
            if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[type] < 1)
            {
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Center, Vector2.Zero,
                    type, 0, 0f, player.whoAmI);
            }
        }

        public override bool CanUseItem(Player player)
        {
            return bullets > 0 && reloadCooldown <= 0 && player.ChooseAmmo(Item) != null;
        }

        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            HeldRevolver held = HeldRevolver.Find(player);
            if (held == null)
                return;

            Vector2 muzzle = held.Muzzle;
            if (!Collision.CanHit(player.Center, 0, 0, muzzle, 0, 0))  
                muzzle = player.Center;

            position = muzzle;
            velocity = (Main.MouseWorld - muzzle).SafeNormalize(Vector2.UnitX * player.direction) * velocity.Length();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            bullets--;
            HeldRevolver.Find(player)?.RegisterShot(); 
            return true;
        }

        public override void UpdateInventory(Player player)
        {
            Item.SetNameOverride("Glorious Revolver - " + bullets + "/" + MagazineSize);

            if (player.whoAmI != Main.myPlayer)
                return;

            bool rightClicked = Main.mouseRight && !wasMouseRight;
            wasMouseRight = Main.mouseRight;

            if (player.HeldItem == Item)
            {

                bool manualReload = rightClicked && bullets < MagazineSize
                    && !Main.playerInventory && !player.mouseInterface;
                bool autoReload = bullets <= 0 && player.itemAnimation <= 0;

                if (reloadCooldown <= 0 && (manualReload || autoReload) && player.ChooseAmmo(Item) != null)
                {
                    reloadCooldown = ReloadTime;
                    SoundEngine.PlaySound(ReloadSound, player.Center);
                }

                if (reloadCooldown > 0)
                {
                    reloadCooldown--;
                    if (reloadCooldown == 0)
                        bullets = MagazineSize;
                }
            }
            else
            {
                reloadCooldown = 0;   
            }
        }

        public override void SaveData(TagCompound tag)
        {
            tag["bullets"] = bullets;
        }

        public override void LoadData(TagCompound tag)
        {
            if (tag.ContainsKey("bullets"))
                bullets = tag.GetInt("bullets");
        }
    }
}

namespace ReConquest.Projectiles.HeldProjectiles
{
    public class HeldRevolver : ModProjectile
    {
        private int reloadTick;
        private const float GripX = 10f;         
        private const float GripYFraction = 0.6f; 
        private const float GripForward = 6f;      
        private const float MuzzleLength = 26f;   
        private const float RecoilBack = 6f;       
        private const float RecoilKick = 0.35f;    

        private float recoil;
        private float lastShot;

        public override string Texture => "ReConquest/Items/Weapons/Ranged/GloriousLauncher";

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.netImportant = true;
            Projectile.aiStyle = -1;
        }

        public override bool? CanDamage() => false;

        public static HeldRevolver Find(Player player)
        {
            int type = ModContent.ProjectileType<HeldRevolver>();
            foreach (Projectile p in Main.projectile)
            {
                if (p.active && p.owner == player.whoAmI && p.type == type)
                    return p.ModProjectile as HeldRevolver;
            }
            return null;
        }

        public Vector2 Muzzle
        {
            get
            {
                Player player = Main.player[Projectile.owner];
                Vector2 hand = player.RotatedRelativePoint(player.MountedCenter, true);
                return hand + Projectile.velocity.SafeNormalize(Vector2.UnitX) * (GripForward + MuzzleLength);
            }
        }

        public void RegisterShot()
        {
            Projectile.ai[0]++;
            Projectile.netUpdate = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Player player = Main.player[Projectile.owner];
            Projectile.rotation = new Vector2(player.direction * 0.45f, 1f).ToRotation();
            lastShot = Projectile.ai[0];
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            bool owner = Projectile.owner == Main.myPlayer;

            if (!player.active || player.dead ||
                (owner && player.HeldItem.type != ModContent.ItemType<GloriousLauncher>()))
            {
                if (owner || !player.active)
                    Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            player.heldProj = Projectile.whoAmI;
            Vector2 hand = player.RotatedRelativePoint(player.MountedCenter, true);

            if (owner)
            {
                Vector2 aim = (Main.MouseWorld - hand).SafeNormalize(Vector2.UnitX * player.direction);
                if (Vector2.Dot(aim, Projectile.velocity.SafeNormalize(aim)) < 0.995f)
                    Projectile.netUpdate = true;
                Projectile.velocity = aim;

                float reloading = (player.HeldItem.ModItem is GloriousLauncher r && r.IsReloading) ? 1f : 0f;
                if (Projectile.ai[1] != reloading)
                {
                    Projectile.ai[1] = reloading;
                    Projectile.netUpdate = true;
                }
            }
            else
            {
                Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX * player.direction);
            }

            if (Projectile.ai[0] != lastShot)
            {
                lastShot = Projectile.ai[0];
                recoil = 1f;
                MuzzleFlash();
            }
            recoil = Math.Max(0f, recoil - 0.07f);

            bool aiming = player.itemAnimation > 0;
            bool reloadingNow = Projectile.ai[1] == 1f;
            int dir = player.direction;

            reloadTick = reloadingNow ? reloadTick + 1 : 0;

            float basePose = aiming ? Projectile.velocity.ToRotation() : new Vector2(dir * 0.8f, 0.6f).ToRotation();
            float upPose = new Vector2(dir * 0.7f, -1f).ToRotation();  

            float lift = reloadingNow
                ? Utils.GetLerpValue(0f, 15f, reloadTick, true)
                  * Utils.GetLerpValue(GloriousLauncher.ReloadTime, GloriousLauncher.ReloadTime - 15f, reloadTick, true)
                : 0f;

            float target = Utils.AngleLerp(basePose, upPose, lift) + (float)Math.Sin(reloadTick * 0.5f) * 0.06f * lift;
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, target, (aiming && lift <= 0f) ? 0.6f : 0.3f);

            Vector2 forward = Projectile.rotation.ToRotationVector2();

            float armRotation = Projectile.rotation - MathHelper.PiOver2;
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
            Vector2 grip = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armRotation);

            Projectile.Center = grip + forward * (GripForward - recoil * RecoilBack);
        }

        private void MuzzleFlash()
        {
            if (Main.dedServ) return;
            Vector2 muzzle = Muzzle;
            Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < 6; i++)
            {
                Dust d = Dust.NewDustPerfect(muzzle, DustID.Torch,
                    aim.RotatedByRandom(0.4f) * Main.rand.NextFloat(2f, 5f), 100, default, 1.4f);
                d.noGravity = true;
            }
            Lighting.AddLight(muzzle, 0.9f, 0.6f, 0.2f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Projectile.type].Value;
            float rot = Projectile.rotation;
            bool facingLeft = Math.Cos(rot) < 0;

            float kick = recoil * RecoilKick * (facingLeft ? 1f : -1f);

            SpriteEffects fx = facingLeft ? SpriteEffects.FlipVertically : SpriteEffects.None;
            float gripY = tex.Height * GripYFraction;
            Vector2 origin = new Vector2(GripX, facingLeft ? tex.Height - gripY : gripY);

            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, lightColor,
                rot + kick, origin, Projectile.scale, fx, 0);
            return false;
        }
    }
}
