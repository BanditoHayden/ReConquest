using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria;
using Terraria.ModLoader;
using Mono.Cecil;
using ReConquest.Assets.Common;
using ReConquest.Assets.Particles;

namespace ReConquest.Projectiles.Melee
{
    public class StygianBladeProj : ModProjectile
    {
        private float SWINGRANGE = 1f * (float)Math.PI; 
        private const float FIRSTHALFSWING = 0.5f; 
        private const float WINDUP = 0.15f; 
        private const float UNWIND = 0.5f; 

        private const float SwingDamageMult = 1f;       
        private const float ReverseDamageMult = 1.2f;   
        private const float NovaDamageMult = 2.5f;      
        private const int HitStopNormal = 3;           
        private const int HitStopFinisher = 5;
        private int hitStop;

        private enum AttackType 
        {
           
            Swing,
            Reverse,
            Nova, 
        }

        private enum AttackStage
        {
            Prepare,
            Execute,
            Unwind
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Main.player[Main.myPlayer].GetModPlayer<MyPlayer>().ScreenShake = 3;
            hitStop = Math.Max(hitStop, HitStopNormal);   
            target.AddBuff(BuffID.OnFire, 60);
        }
        private AttackType CurrentAttack
        {
            get => (AttackType)Projectile.ai[0];
            set => Projectile.ai[0] = (float)value;
        }

        private AttackStage CurrentStage
        {
            get => (AttackStage)Projectile.localAI[0];
            set
            {
                Projectile.localAI[0] = (float)value;
                Timer = 0; 
            }
        }
        private ref float InitialAngle => ref Projectile.ai[1]; 
        private ref float Timer => ref Projectile.ai[2];
        private ref float Progress => ref Projectile.localAI[1];

        
        private Player Owner => Main.player[Projectile.owner];

        public float prepTime => 12f / Owner.GetTotalAttackSpeed(Projectile.DamageType);
        public float execTime => 8f / Owner.GetTotalAttackSpeed(Projectile.DamageType);
        public float unwindExecTime => 8f / Owner.GetTotalAttackSpeed(Projectile.DamageType);
        public float hideTime => 12f / Owner.GetTotalAttackSpeed(Projectile.DamageType);
        public float novaWindup => 16f / Owner.GetTotalAttackSpeed(Projectile.DamageType);
        public float novaSlamTime => 6f / Owner.GetTotalAttackSpeed(Projectile.DamageType);
        public float novaRecover => 16f / Owner.GetTotalAttackSpeed(Projectile.DamageType);

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.HeldProjDoesNotUsePlayerGfxOffY[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 80; 
            Projectile.height = 80; 
            Projectile.friendly = true;
            Projectile.timeLeft = 180; 
            Projectile.penetrate = -1; 
            Projectile.tileCollide = false; 
            Projectile.usesLocalNPCImmunity = true; 
            Projectile.localNPCHitCooldown = -1; 
            Projectile.ownerHitCheck = true; 
            Projectile.DamageType = DamageClass.Melee; 
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.spriteDirection = Main.MouseWorld.X > Owner.MountedCenter.X ? 1 : -1;
            float targetAngle = (Main.MouseWorld - Owner.MountedCenter).ToRotation();

            if (Projectile.spriteDirection == 1)
            {
                targetAngle = MathHelper.Clamp(targetAngle, (float)-Math.PI * 1 / 3, (float)Math.PI * 1 / 6);
            }
            else
            {
                if (targetAngle < 0)
                {
                    targetAngle += 2 * (float)Math.PI; 
                }

                targetAngle = MathHelper.Clamp(targetAngle, (float)Math.PI * 5 / 6, (float)Math.PI * 4 / 3);
            }

            
            CurrentAttack = (AttackType)((int)Projectile.ai[0]);
            if (CurrentAttack == AttackType.Swing)
            {
                InitialAngle = targetAngle - FIRSTHALFSWING * SWINGRANGE * Projectile.spriteDirection; 
                
            }
            else if (CurrentAttack == AttackType.Reverse)
            {
                SWINGRANGE = MathHelper.Pi * 0.8f;
                InitialAngle = targetAngle - FIRSTHALFSWING * SWINGRANGE * Projectile.spriteDirection + MathHelper.ToRadians(72) * Projectile.spriteDirection; 
                
            }
else if (CurrentAttack == AttackType.Nova)
            {
                SWINGRANGE = 3.2f;  
                InitialAngle = Projectile.spriteDirection == 1 ? -2.2f : MathHelper.Pi + 2.2f;
            }

        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write((sbyte)Projectile.spriteDirection);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            Projectile.spriteDirection = reader.ReadSByte();
        }
        public override void AI()
        {
            Owner.itemAnimation = 2;
            Owner.itemTime = 2;

            

            if (!Owner.active || Owner.dead || Owner.noItems || Owner.CCed)
            {
                Projectile.Kill();
                return;
            }

            if (hitStop > 0)
            {
                hitStop--;
                Projectile.timeLeft++;  
                SetSwordPosition();
                return;
            }

         
            if (CurrentAttack == AttackType.Nova)
                DoNova();
            else
            switch (CurrentStage)
            {
                case AttackStage.Prepare:
                    PrepareStrike();
                    break;
                case AttackStage.Execute:
                    ExecuteStrike();
                    break;
                default:
                    UnwindStrike();
                    break;
            }

            SetSwordPosition();
            Timer++;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 origin;
            float rotationOffset;
            SpriteEffects effects;

            if (Projectile.spriteDirection > 0)
            {
                origin = new Vector2(0, Projectile.height);
                rotationOffset = MathHelper.ToRadians(45f);
                effects = SpriteEffects.None;
            }
            else
            {
                origin = new Vector2(Projectile.width, Projectile.height);
                rotationOffset = MathHelper.ToRadians(135f);
                effects = SpriteEffects.FlipHorizontally;
            }

            Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;

            Main.spriteBatch.Draw(texture, Projectile.Center - Main.screenPosition, default, lightColor * Projectile.Opacity, Projectile.rotation + rotationOffset, origin, Projectile.scale, effects, 0);

            return false;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 start = Owner.MountedCenter;
            Vector2 end = start + Projectile.rotation.ToRotationVector2() * ((Projectile.Size.Length()) * Projectile.scale);
            float collisionPoint = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), start, end, 15f * Projectile.scale, ref collisionPoint);
        }

        public override void CutTiles()
        {
            Vector2 start = Owner.MountedCenter;
            Vector2 end = start + Projectile.rotation.ToRotationVector2() * (Projectile.Size.Length() * Projectile.scale);
            Utils.PlotTileLine(start, end, 15 * Projectile.scale, DelegateMethods.CutTiles);
        }

        public override bool? CanDamage()
        {
            if (CurrentStage == AttackStage.Prepare || CurrentAttack == AttackType.Nova)
                return false;
            return base.CanDamage();
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = target.position.X > Owner.MountedCenter.X ? 1 : -1;

            switch (CurrentAttack)
            {
                case AttackType.Swing:
                    modifiers.FinalDamage *= SwingDamageMult;
                    break;
                case AttackType.Reverse:
                    modifiers.FinalDamage *= ReverseDamageMult;
                    break;
}

        }

        public void SetSwordPosition()
        {
            if (CurrentAttack == AttackType.Reverse || CurrentAttack == AttackType.Swing || CurrentAttack == AttackType.Nova)
            {
                Projectile.rotation = InitialAngle + Projectile.spriteDirection * Progress;
            }
            else
            {
                Projectile.rotation = InitialAngle;
            }

            Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.ToRadians(90f)); 
            Vector2 armPosition = Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, Projectile.rotation - (float)Math.PI / 2); 

            armPosition.Y += Owner.gfxOffY;
            Projectile.Center = armPosition;
            Projectile.scale = Owner.GetAdjustedItemScale(Owner.HeldItem); 

            Owner.heldProj = Projectile.whoAmI;
        }

        private Vector2 SwordTip => Projectile.Center + Projectile.rotation.ToRotationVector2() * (Projectile.Size.Length() * Projectile.scale);

        private void DoNova()
        {
            switch (CurrentStage)
            {
                case AttackStage.Prepare:
                    Progress = 0f;
                    if (Timer == 0)
                        SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.4f }, Owner.Center);

                    if (!Main.dedServ && Main.rand.NextBool(3))
                    {
                        Dust d = Dust.NewDustPerfect(SwordTip, DustID.Torch, new Vector2(0f, -1.5f), 0, default, 1.3f);
                        d.noGravity = true;
                    }

                    if (Timer >= novaWindup)
                        CurrentStage = AttackStage.Execute;
                    break;

                case AttackStage.Execute:
                    Progress = MathHelper.SmoothStep(0, SWINGRANGE, Timer / novaSlamTime);

                    if (!Main.dedServ)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 along = Projectile.Center + Projectile.rotation.ToRotationVector2() * Main.rand.NextFloat(30f, Projectile.Size.Length() * Projectile.scale);
                            Dust d = Dust.NewDustPerfect(along, DustID.Torch, Vector2.Zero, 0, default, 1.5f);
                            d.noGravity = true;
                        }
                    }
                    if (Timer >= novaSlamTime)
                    {
                        NovaImpact();
                        CurrentStage = AttackStage.Unwind;
                    }
                    break;

                default:
                    Progress = SWINGRANGE;  
                    if (Timer >= novaRecover)
                        Projectile.Kill();
                    break;
            }
        }

        private void NovaImpact()
        {
            hitStop = HitStopFinisher;   
            NovaImpactSpawn();
        }

        private void NovaImpactSpawn()
        {
            if (Main.myPlayer != Projectile.owner)
                return;

            Projectile.NewProjectile(Projectile.GetSource_FromThis(), SwordTip, Vector2.Zero,
                ModContent.ProjectileType<StygianNova>(), (int)(Projectile.damage * NovaDamageMult), Projectile.knockBack, Projectile.owner);

            Owner.GetModPlayer<MyPlayer>().ScreenShake = 8;
        }

        private void PrepareStrike()
        {
            var source = Projectile.GetSource_FromAI();
            if (CurrentAttack == AttackType.Swing)
            {
                Progress = 0; 
                SoundEngine.PlaySound(SoundID.Item1); 
                if (Main.rand.NextBool())
                {
                    CurrentStage = AttackStage.Execute;
                    var proj = Projectile.NewProjectileDirect(source, Owner.MountedCenter, new Vector2(Owner.direction, 0f), ModContent.ProjectileType<SBS>(), Projectile.damage, Projectile.knockBack, Owner.whoAmI, Owner.direction * Owner.gravDir, execTime + hideTime, Projectile.scale);
                    if (proj.ModProjectile is SBS modProj)
                    {
                        modProj.startRotation = InitialAngle;
                    }
                }
            }
            if (CurrentAttack == AttackType.Reverse)
            {
                Progress = 1f;
                SoundEngine.PlaySound(SoundID.Item1);
                if (Main.rand.NextBool())
                {
                    CurrentStage = AttackStage.Execute; 
                    var proj = Projectile.NewProjectileDirect(source, Owner.MountedCenter, new Vector2(Owner.direction, 0f), ModContent.ProjectileType<SBS>(), Projectile.damage, Projectile.knockBack, Owner.whoAmI, Owner.direction * Owner.gravDir, unwindExecTime + hideTime, Projectile.scale);
                    if (proj.ModProjectile is SBS modProj)
                    {
                        modProj.startRotation = InitialAngle;
                        modProj.reverseRot = true;
                    }
                }
            }

        }

        private void ExecuteStrike()
        {
            
            if (CurrentAttack == AttackType.Swing)
            {
                Progress = MathHelper.SmoothStep(0, SWINGRANGE, (1f - UNWIND) * Timer / execTime);

                

                if (Timer >= execTime)
                {
                    CurrentStage = AttackStage.Unwind;
                }
            }
            else if (CurrentAttack == AttackType.Reverse)
            {
                Progress = 1f - MathHelper.SmoothStep(0, SWINGRANGE, (UNWIND) * Timer / unwindExecTime);
                if (Timer >= unwindExecTime)
                {
                    CurrentStage = AttackStage.Unwind;
                }
            }

        }

        private void UnwindStrike()
        {
            if (CurrentAttack == AttackType.Swing)
            {
                Progress = MathHelper.SmoothStep(0, SWINGRANGE, (1f - UNWIND) + UNWIND * Timer / hideTime);

                if (Timer >= hideTime)
                {
                    Projectile.Kill();

                }
            }
            else if (CurrentAttack == AttackType.Reverse)
            {
                Progress = 1f - MathHelper.SmoothStep(0, SWINGRANGE, (1f - UNWIND) + UNWIND * Timer / hideTime);

                if (Timer >= hideTime)
                {
                    Projectile.Kill();
                }

            }

        }
        public override void OnKill(int timeLeft)
        {
            base.OnKill(timeLeft);
        }
    }
    public class StygianNova : ModProjectile
    {
        private const float Radius = 130f;
        private const bool UseScreenShockwave = true;   

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.EyeLaser;

        public override void SetDefaults()
        {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 8;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1; 
            Projectile.DamageType = DamageClass.Melee;
        }

        public override void AI()
        {
            if (Projectile.localAI[0] == 0f)
            {
                Projectile.localAI[0] = 1f;
                Burst();
            }
            Lighting.AddLight(Projectile.Center, 1f, 0.5f, 0.2f);
        }

        private void Burst()
        {
            SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
            if (Main.dedServ)
                return;

            for (int i = 0; i < 40; i++)
            {
                Vector2 v = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 40f) * Main.rand.NextFloat(6f, 11f);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Torch, v, 0, default, 1.8f);
                d.noGravity = true;
            }
            for (int i = 0; i < 16; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, Main.rand.NextVector2Circular(4f, 4f) + new Vector2(0f, -1.5f), 100, default, 1.6f);
                d.noGravity = true;
            }

            BeholderRayParticles.Flare(Projectile.Center, new Color(255, 210, 160), 380f, 14);


            if (UseScreenShockwave)
                ShockwaveSystem.Start(Projectile.Center, 450f, 20, 0.4f, 0f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.DistanceSquared(Projectile.Center, closest) < Radius * Radius;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = target.Center.X > Projectile.Center.X ? 1 : -1;
            modifiers.Knockback *= 2.5f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.OnFire, 120);
        }

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
