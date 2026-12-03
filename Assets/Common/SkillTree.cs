using JetBrains.Annotations;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Buffs;
using ReConquest.Projectiles.Magic;
using ReConquest.Projectiles.Summoner;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;
using static ReConquest.Assets.Common.SkillTreeSystem;

namespace ReConquest.Assets.Common
{
    public class SkillNode
    {

        public string Id;
       
        public string CostText = null;
        public string Name;
        public string Description;
        public Vector2 Position;              
        public string[] Requires = new string[0];
        public int Cost = 1;
        public int IconItem = 0;
        public string Icon;
        public System.Action<Player> Apply;
        public static readonly Dictionary<string, SkillNode> All = new();
        public string Tree = "combat";
        public static void Register(SkillNode n) => All[n.Id] = n;
        const float Spacing = 120f;


        public static readonly List<(string Id, string Name)> Trees = new()
        { ("combat",  "Combat"),  };
        static Vector2 Ring(string centerId, int slot, int count = 8, float dist = Spacing)
        {
            float rad = MathHelper.ToRadians(slot * 360f / count);
            return All[centerId].Position + new Vector2((float)Math.Cos(rad), (float)Math.Sin(rad)) * dist;
        }
        static Vector2 Split(string parentId, float angleDeg, float dist = Spacing)
        {
            float rad = MathHelper.ToRadians(angleDeg);
            return All[parentId].Position + new Vector2((float)Math.Cos(rad), (float)Math.Sin(rad)) * dist;
        }
        static Vector2 Branch(float angleDeg, int tier)
        {
            float rad = MathHelper.ToRadians(angleDeg);
            return new Vector2((float)Math.Cos(rad), (float)Math.Sin(rad)) * Spacing * tier;
        }
        // protactor coming in clutch
        public int CostItem = ItemID.FallenStar; // Base Item
        const float MeleeAngle = -180;  
        const float RangedAngle = -90f;  
        const float MagicAngle = 0; 
        const float SummonAngle = 90f;
        const float Misc1Angle = 45;
        const float Misc2angle = 215;
        private readonly Dictionary<string, UITextPanel<string>> tabButtons = new();
        public int ItemCostType = 0;     // 0 = no item cost
        public int ItemCostAmount = 0;
        public bool UsesItemCost => ItemCostType > 0 && ItemCostAmount > 0;
        public bool IsFree => Cost == 0 && !UsesItemCost;   
        public static void Load(bool v)
        {
            All.Clear();
            Register(new SkillNode
            {
                Id = "root",
                Tree = "combat",
                Name = "Awakening",
                Description = "Unlocks the skill tree",
                Icon = "ReConquest/Assets/Common/Icons/Awakening",
                Position = new Vector2(0, 0),
                CostItem = 0,
                Cost = 0,
            });
            Register(new SkillNode
            {
                Id = "melee1",
                Tree = "combat",
                Name = "Path of the Warrior",
                Description = "+8% melee damage",
                IconItem = ItemID.WoodenSword,
                Position = Branch(MeleeAngle, 1),
                Requires = new[] { "root" },
                Cost = 1,
                CostItem = 0,
                Apply = p => p.GetDamage(DamageClass.Melee) += 0.04f
            });
            Register(new SkillNode
            {
                Id = "melee2",
                Tree = "combat",
                Name = "Deadly Rythm",
                Description = "Attacking the same target increases melee speed",
                Position = Branch(MeleeAngle, 2),
                Requires = new[] { "melee1" },
                Cost = 2,
                CostItem = 0,
                Apply = p => p.GetModPlayer<SkillPlayer>().DeadlyRhythm = true

            });
            Register(new SkillNode
            {
                Id = "melee3a",
                Tree = "combat",
                Name = "Warlord",
                Description = "+10% melee crit",
                Position = Split("melee2", MeleeAngle + 35f),
                CostItem = 0,
                Requires = new[] { "melee2" },
                Cost = 2,
            });
            Register(new SkillNode
            {
                Id = "melee3b",
                Tree = "combat",
                Name = "Warlord",
                Description = "+10% melee crit",
                Position = Split("melee2", MeleeAngle + -35f),
                CostItem = 0,
                Requires = new[] { "melee2" },
                Cost = 2,
            });
            Register(new SkillNode
            {
                Id = "melee4",
                Tree = "combat",
                Name = "Warlord",
                Description = "+10% melee crit",
                Position = Split("melee3b",MeleeAngle),
                Requires = new[] { "melee3b" },
                CostItem = 0,
                Cost = 2,
            });
            Register(new SkillNode
            {
                Id = "magic1",
                Tree = "combat",
                Name = "Path of The Mage",
                Description = "+40 max mana",
                Position = Branch(MagicAngle, 1),
                Requires = new[] { "root" },
                Cost = 1,
                CostItem = 0,
                Apply = p => p.statManaMax2 += 40
            });
            Register(new SkillNode
            {
                Id = "magic2",
                Tree = "combat",
                Name = "Path of The Mage",
                Description = "+40 max mana",
                Position = Branch(MagicAngle, 2),
                Requires = new[] { "root" },
                Cost = 2,
                CostItem = 0,
                Apply = p => p.statManaMax2 += 40
            });
            Register(new SkillNode
            {
                Id = "ranged1",
                Tree = "combat",
                Name = "Path of The Ranger",
                Description = "+4% ranged damage",
                Position = Branch(RangedAngle, 1),
                Cost = 1,
                CostItem = 0,
                Requires = new[] { "root" },
            });
            Register(new SkillNode
            {
                Id = "ranged2",
                Tree = "combat",
                Name = "Path of The Ranger",
                Description = "+8% ranged damage",
                Position = Branch(RangedAngle, 2),
                Cost = 2,
                CostItem = 0,
                Requires = new[] { "root" },
            });
            Register(new SkillNode
            {
                Id = "summon1",
                Tree = "combat",
                Name = "Path of the Summoner",
                Description = "+4% summon damage",
                Position = Branch(SummonAngle, 1),
                Requires = new[] { "root" },
                Cost = 1,
                CostItem = 0,
                Apply = p => p.GetModPlayer<SkillPlayer>().StarlashMines = true
            });
            Register(new SkillNode
            {
                Id = "summon2",
                Tree = "combat",
                Name = "Path of the Summoner",
                Description = "+10% move speed",
                Position = Branch(SummonAngle, 2),
                Requires = new[] { "root" },
                Cost = 2,
                CostItem = 0,
                Apply = p => p.moveSpeed += 0.10f

            });
            Register(new SkillNode
            {
                Id = "potion_root",
                Tree = "combat",
                Name = "Alchemy",
                Description = "Unlocks permanent potion effects",
                IconItem = ItemID.BottledWater,
                Position = new Vector2(-450, -300), 
                Cost = 0,
                CostItem = 0,
            });
            Register(new SkillNode
            {
                Id = "potion_root2",
                Tree = "combat",
                Name = "Alchemy",
                Description = "Unlocks permanent potion effects",
                IconItem = ItemID.BottledWater,
                Position = new Vector2(-750, -300),  
                Cost = 0,
                CostItem = 0,
            });
            Register(new SkillNode
            {
                Id = "potion_root3",
                Tree = "combat",
                Name = "Alchemy",
                Description = "Unlocks permanent potion effects",
                IconItem = ItemID.BottledWater,
                Position = new Vector2(-750, -600),   
                Cost = 0,
                CostItem = 0,
            });
            Register(new SkillNode
            {
                Id = "potion_root4",
                Tree = "combat",
                Name = "Alchemy",
                Description = "Unlocks permanent potion effects",
                IconItem = ItemID.BottledWater,
                Position = new Vector2(-450, -600),  
                Cost = 0,
                CostItem = 0,
            });
            Register(new SkillNode
            {
                Id = "potion_ironskin",
                Tree = "combat",
                Name = "Ironskin Potion",
                Description = "Gives the Ironskin Potion effect permanently",
                IconItem = ItemID.IronskinPotion,
                Position = Ring("potion_root", 1),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.IronskinPotion}]",
                ItemCostType = ItemID.IronskinPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermIronskin = true
            });
            Register(new SkillNode
            {
                Id = "potion_swift",
                Tree = "combat",
                Name = "Swiftness Potion",
                Description = "Gives the Swiftness Potion effect permanently",
                IconItem = ItemID.SwiftnessPotion,
                Position = Ring("potion_root", 2),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.SwiftnessPotion}]",
                ItemCostType = ItemID.SwiftnessPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermSwift = true
            });
            Register(new SkillNode
            {
                Id = "potion_regen",
                Tree = "combat",
                Name = "Regeneration Potion",
                Description = "Gives the Regeneration Potion effect permanently",
                IconItem = ItemID.RegenerationPotion,
                Position = Ring("potion_root", 3),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.RegenerationPotion}]",
                ItemCostType = ItemID.RegenerationPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermRegen = true
            });
            Register(new SkillNode
            {
                Id = "potion_mining",
                Tree = "combat",
                Name = "Mining Potion",
                Description = "Gives the Mining Potion effect permanently",
                IconItem = ItemID.MiningPotion,
                Position = Ring("potion_root2", 1),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.MiningPotion}]",
                ItemCostType = ItemID.MiningPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermMining = true
            });
            Register(new SkillNode
            {
                Id = "potion_gills",
                Tree = "combat",
                Name = "Gills Potion",
                Description = "Gives the Gills Potion effect permanently",
                IconItem = ItemID.GillsPotion,
                Position = Ring("potion_root2", 2),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.GillsPotion}]",
                ItemCostType = ItemID.GillsPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermGills = true
            });
            Register(new SkillNode
            {
                Id = "potion_shine",
                Tree = "combat",
                Name = "Shine Potion",
                Description = "Gives the Shine Potion effect permanently",
                IconItem = ItemID.ShinePotion,
                Position = Ring("potion_root2", 3),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.ShinePotion}]",
                ItemCostType = ItemID.ShinePotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermShine = true
            });
            Register(new SkillNode
            {
                Id = "potion_magicpower",
                Tree = "combat",
                Name = "Magic Power Potion",
                Description = "Gives the Magic Power Potion effect permanently",
                IconItem = ItemID.MagicPowerPotion,
                Position = Ring("potion_root", 4),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.MagicPowerPotion}]",
                ItemCostType = ItemID.MagicPowerPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermMagicPower = true
            });
            Register(new SkillNode
            {
                Id = "potion_thorns",
                Tree = "combat",
                Name = "Thorns Potion",
                Description = "Gives the Thorns Potion effect permanently",
                IconItem = ItemID.ThornsPotion,
                Position = Ring("potion_root", 5),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.ThornsPotion}]",
                ItemCostType = ItemID.ThornsPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermThorns = true
            });
            Register(new SkillNode
            {
                Id = "potion_Archery",
                Tree = "combat",
                Name = "Archery Potion",
                Description = "Gives the Archery Potion effect permanently",
                IconItem = ItemID.ArcheryPotion,
                Position = Ring("potion_root", 6),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.ArcheryPotion}]",
                ItemCostType = ItemID.ArcheryPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermArchery = true
            });
            Register(new SkillNode
            {
                Id = "potion_Titan",
                Tree = "combat",
                Name = "Titan Potion",
                Description = "Gives the Titan Potion effect permanently",
                IconItem = ItemID.TitanPotion,
                Position = Ring("potion_root", 7),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.TitanPotion}]",
                ItemCostType = ItemID.TitanPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermTitan = true
            });
            Register(new SkillNode
            {
                Id = "potion_Heartreach",
                Tree = "combat",
                Name = "Heartreach Potion",
                Description = "Gives the Heartreach Potion effect permanently",
                IconItem = ItemID.HeartreachPotion,
                Position = Ring("potion_root", 8),
                Requires = new[] { "potion_root" },
                CostText = $"Cost: 10 [i:{ItemID.HeartreachPotion}]",
                ItemCostType = ItemID.HeartreachPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermHeart = true
            });

            Register(new SkillNode
            {
                Id = "potion_Summoning",
                Tree = "combat",
                Name = "Summoning Potion",
                Description = "Gives the Summoning Potion effect permanently",
                IconItem = ItemID.SummoningPotion,
                Position = Ring("potion_root3", 1),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.SummoningPotion}]",
                ItemCostType = ItemID.SummoningPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermSummoning = true
            });
            Register(new SkillNode
            {
                Id = "potion_calming",
                Tree = "combat",
                Name = "Calming Potion",
                Description = "Gives the Calming Potion effect permanently",
                IconItem = ItemID.SummoningPotion,
                Position = Ring("potion_root4", 1),
                Requires = new[] { "potion_root4" },
                CostText = $"Cost: 10 [i:{ItemID.CalmingPotion}]",
                ItemCostType = ItemID.CalmingPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermCalm = true
            });
            Register(new SkillNode
            {
                Id = "potion_ammo",
                Tree = "combat",
                Name = "Ammo Reservation Potion",
                Description = "Gives the Ammo Reservation Potion effect permanently",
                IconItem = ItemID.AmmoReservationPotion,
                Position = Ring("potion_root4", 2),
                Requires = new[] { "potion_root4" },
                CostText = $"Cost: 10 [i:{ItemID.AmmoReservationPotion}]",
                ItemCostType = ItemID.AmmoReservationPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermAmmo = true
            });
            Register(new SkillNode
            {
                Id = "potion_lifeforce",
                Tree = "combat",
                Name = "Lifeforce Potion",
                Description = "Gives the Lifeforce Potion effect permanently",
                IconItem = ItemID.LifeforcePotion,
                Position = Ring("potion_root4", 3),
                Requires = new[] { "potion_root4" },
                CostText = $"Cost: 10 [i:{ItemID.LifeforcePotion}]",
                ItemCostType = ItemID.LifeforcePotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermLifeforce = true
            });

            Register(new SkillNode
            {
                Id = "potion_endurance",
                Tree = "combat",
                Name = "Endurance Potion",
                Description = "Gives the Endurance Potion effect permanently",
                IconItem = ItemID.EndurancePotion,
                Position = Ring("potion_root4", 4),
                Requires = new[] { "potion_root4" },
                CostText = $"Cost: 10 [i:{ItemID.EndurancePotion}]",
                ItemCostType = ItemID.EndurancePotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermEndurance = true
            });
            Register(new SkillNode
            {
                Id = "potion_inferno",
                Tree = "combat",
                Name = "Inferno Potion",
                Description = "Gives the Inferno Potion effect permanently",
                IconItem = ItemID.InfernoPotion,
                Position = Ring("potion_root4", 5),
                Requires = new[] { "potion_root4" },
                CostText = $"Cost: 10 [i:{ItemID.InfernoPotion}]",
                ItemCostType = ItemID.InfernoPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermEndurance = true
            });
            Register(new SkillNode
            {
                Id = "potion_rage",
                Tree = "combat",
                Name = "Rage Potion",
                Description = "Gives the Rage Potion effect permanently",
                IconItem = ItemID.RagePotion,
                Position = Ring("potion_root4", 6),
                Requires = new[] { "potion_root4" },
                CostText = $"Cost: 10 [i:{ItemID.RagePotion}]",
                ItemCostType = ItemID.RagePotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermRage = true
            });
            Register(new SkillNode
            {
                Id = "potion_wrath",
                Tree = "combat",
                Name = "Wrath Potion",
                Description = "Gives the Wrath Potion effect permanently",
                IconItem = ItemID.WrathPotion,
                Position = Ring("potion_root4", 7),
                Requires = new[] { "potion_root4" },
                CostText = $"Cost: 10 [i:{ItemID.WrathPotion}]",
                ItemCostType = ItemID.WrathPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermWrath = true
            });
            Register(new SkillNode
            {
                Id = "potion_waterwalking",
                Tree = "combat",
                Name = "Water Walking Potion",
                Description = "Gives the Water Walking Potion effect permanently",
                IconItem = ItemID.WaterWalkingPotion,
                Position = Ring("potion_root3", 2),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.WaterWalkingPotion}]",
                ItemCostType = ItemID.WaterWalkingPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermWater = true
            });
            Register(new SkillNode
            {
                Id = "potion_Hunter",
                Tree = "combat",
                Name = "Hunter Potion",
                Description = "Gives the Hunter Potion effect permanently",
                IconItem = ItemID.HunterPotion,
                Position = Ring("potion_root3", 3),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.HunterPotion}]",
                ItemCostType = ItemID.HunterPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermHunter = true
            });
            Register(new SkillNode
            {
                Id = "potion_Gravity",
                Tree = "combat",
                Name = "Gravitation Potion",
                Description = "Gives the Gravitation Potion effect permanently",
                IconItem = ItemID.GravitationPotion,
                Position = Ring("potion_root3", 4),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.GravitationPotion}]",
                ItemCostType = ItemID.GravitationPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermGrav = true
            });
            Register(new SkillNode
            {
                Id = "potion_Fishing",
                Tree = "combat",
                Name = "Fishing Potion",
                Description = "Gives the Fishing Potion effect permanently",
                IconItem = ItemID.FishingPotion,
                Position = Ring("potion_root3", 5),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.FishingPotion}]",
                ItemCostType = ItemID.FishingPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermFish = true
            });
            Register(new SkillNode
            {
                Id = "potion_crate",
                Tree = "combat",
                Name = "Crate Potion",
                Description = "Gives the Crate Potion effect permanently",
                IconItem = ItemID.CratePotion,
                Position = Ring("potion_root3", 6),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.CratePotion}]",
                ItemCostType = ItemID.CratePotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermCrate = true
            });
            Register(new SkillNode
            {
                Id = "potion_builder",
                Tree = "combat",
                Name = "Builder Potion",
                Description = "Gives the Builder Potion effect permanently",
                IconItem = ItemID.BuilderPotion,
                Position = Ring("potion_root3", 7),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.BuilderPotion}]",
                ItemCostType = ItemID.BuilderPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermBuilder = true
            });
            Register(new SkillNode
            {
                Id = "potion_danger",
                Tree = "combat",
                Name = "Dangersense Potion",
                Description = "Gives the Dangersense Potion effect permanently",
                IconItem = ItemID.TrapsightPotion,
                Position = Ring("potion_root3", 8),
                Requires = new[] { "potion_root3" },
                CostText = $"Cost: 10 [i:{ItemID.TrapsightPotion}]",
                ItemCostType = ItemID.TrapsightPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermDanger = true
            });

            Register(new SkillNode
            {
                Id = "potion_feather",
                Tree = "combat",
                Name = "Feather Falling",
                Description = "Gives the Feather Falling effect permanently",
                IconItem = ItemID.FeatherfallPotion,
                Position = Ring("potion_root2", 4),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.FeatherfallPotion}]",
                ItemCostType = ItemID.FeatherfallPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermFeather = true
            });
            Register(new SkillNode
            {
                Id = "potion_invis",
                Tree = "combat",
                Name = "Invisibility",
                Description = "Gives the Invisibility effect permanently",
                IconItem = ItemID.InvisibilityPotion,
                Position = Ring("potion_root2", 5),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.InvisibilityPotion}]",
                ItemCostType = ItemID.InvisibilityPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermInvis = true
            });
            Register(new SkillNode
            {
                Id = "potion_Spelunker",
                Tree = "combat",
                Name = "Invisibility",
                Description = "Gives the Spelunker effect permanently",
                IconItem = ItemID.SpelunkerPotion,
                Position = Ring("potion_root2", 6),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.SpelunkerPotion}]",
                ItemCostType = ItemID.SpelunkerPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermSpelunker = true
            });
            Register(new SkillNode
            {
                Id = "potion_nightowl",
                Tree = "combat",
                Name = "Night Owl",
                Description = "Gives the Night Owl effect permanently",
                IconItem = ItemID.NightOwlPotion,
                Position = Ring("potion_root2", 7),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.NightOwlPotion}]",
                ItemCostType = ItemID.NightOwlPotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermNightOwl = true
            });
            Register(new SkillNode
            {
                Id = "potion_battle",
                Tree = "combat",
                Name = "Battle",
                Description = "Gives the Battle effect permanently",
                IconItem = ItemID.BattlePotion,
                Position = Ring("potion_root2", 8),
                Requires = new[] { "potion_root2" },
                CostText = $"Cost: 10 [i:{ItemID.BattlePotion}]",
                ItemCostType = ItemID.BattlePotion,
                ItemCostAmount = 10,
                Cost = 0,
                Apply = p => PermPotions.PermBattle = true
            });
            Register(new SkillNode
            {
                Id = "test_root",
                Tree = "combat",
                Name = "Alchemy",
                Description = "Unlocks permanent potion effects",
                IconItem = ItemID.BottledWater,
                Position = new Vector2(450, -300),    // top-left of the canvas
                Cost = 0,
                CostItem = 0,
            });
            Register(new SkillNode
            {
                Id = "test2_root",
                Tree = "combat",
                Name = "Alchemy",
                Description = "Unlocks permanent potion effects",
                IconItem = ItemID.BottledWater,
                Position = new Vector2(-450, 300),    // top-left of the canvas
                Cost = 0,
                CostItem = 0,
            });
            Register(new SkillNode
            {
                Id = "test3_root",
                Tree = "combat",
                Name = "Alchemy",
                Description = "Unlocks permanent potion effects",
                IconItem = ItemID.BottledWater,
                Position = new Vector2(450, 300),    // top-left of the canvas
                Cost = 0,
                CostItem = 0,
            });
        }


    }
    public class PermPotions : ModPlayer
    {
        public static bool PermSpelunker;
        public static bool PermInvis;
        public static bool PermObsidian;
        public static bool PermRegen;
        public static bool PermSwift;
        public static bool PermGills;
        public static bool PermIronskin;
        public static bool PermManaRegen;
        public static bool PermMagicPower;
        public static bool PermFeather;
        public static bool PermShine;
        public static bool PermNightOwl;
        public static bool PermBattle;
        public static bool PermThorns;
        public static bool PermWater;
        public static bool PermArchery;
        public static bool PermHunter;
        public static bool PermGrav;
        public static bool PermAle;
        public static bool PermMining;
        public static bool PermHeart;
        public static bool PermCalm;
        public static bool PermBuilder;
        public static bool PermTitan;
        public static bool PermFlipper;
        public static bool PermSummoning;
        public static bool PermDanger;
        public static bool PermAmmo;
        public static bool PermLifeforce;
        public static bool PermEndurance;
        public static bool PermRage;
        public static bool PermInferno;
        public static bool PermWrath;
        public static bool PermFish;
        public static bool PermSonar;
        public static bool PermCrate;
        public static bool PermWarmth;
       
        public override void ResetEffects()
        {
            
            if (PermSpelunker)
            {
                Player.findTreasure = true;
            }
            if (PermInvis)
            {
                Player.invis = true;
            }
            if (PermGills)
            {
                Player.gills = true;
            }
            if (PermObsidian)
            {
                Player.lavaImmune = true;
                Player.fireWalk = true;
                Player.buffImmune[BuffID.OnFire] = true;
            }
            if (PermFeather)
            {
                Player.slowFall = true;

            }
            if (PermShine)
            {
                Lighting.AddLight((int)(Player.Center.X / 16), (int)(Player.Center.Y / 16), 0.8f, 0.95f, 1f);

            }
            if (PermManaRegen)
            {
                Player.manaRegenBuff = true;
            }
            if (PermNightOwl)
            {
                Player.nightVision = true;
            }
            if (PermBattle)
            {
                Player.enemySpawns = true;
            }
            if (PermWater)
            {
                Player.waterWalk = true;
            }
            if (PermThorns)
            {
                if (Player.thorns < 1f)
                {
                    Player.thorns = 1f;
                }
            }
            if (PermHunter)
            {
                Player.detectCreature = true;
            }
            if (PermGrav)
            {
                Player.gravControl = true;
            }
            if (PermMining)
            {
                Player.pickSpeed -= 0.25f;
            }
            if (PermHeart)
            {
                Player.lifeMagnet = true;
            }
            if (PermCalm)
            {
                Player.calmed = true;
            }
            if (PermBuilder)
            {
                Player.tileSpeed += 0.25f;
                Player.wallSpeed += 0.25f;
                Player.blockRange++;
            }
            if (PermTitan)
            {
                Player.kbBuff = true;
            }
            if (PermFlipper)
            {
                Player.accFlipper = true;
                Player.ignoreWater = true;
            }
            if (PermDanger)
            {
                Player.dangerSense = true;
            }
            if (PermAmmo)
            {
                Player.ammoPotion = true;
            }
            if (PermLifeforce)
            {
                Player.lifeForce = true;
                Player.statLifeMax2 += Player.statLifeMax / 5 / 20 * 20;
            }
            if (PermEndurance)
            {
                Player.endurance += 0.1f;
            }
            if (PermInferno)
            {
                Player.inferno = true;
                Lighting.AddLight((int)(Player.Center.X / 16f), (int)(Player.Center.Y / 16f), 0.65f, 0.4f, 0.1f);
                int num = 24;
                float num12 = 200f;
                bool flag = Player.infernoCounter % 60 == 0;
                int damage = 10;
                if (Player.whoAmI == Main.myPlayer)
                {
                    for (int l = 0; l < 200; l++)
                    {
                        NPC nPC = Main.npc[l];
                        if (nPC.active && !nPC.friendly && nPC.damage > 0 && !nPC.dontTakeDamage && !nPC.buffImmune[num] && Vector2.Distance(Player.Center, nPC.Center) <= num12)
                        {
                            if (nPC.FindBuffIndex(num) == -1)
                            {
                                nPC.AddBuff(num, 120);
                            }
                            if (flag)
                            {
                                Player.ApplyDamageToNPC(nPC, damage, 0f, 0, crit: false);
                            }
                        }
                    }
                }
            }
            if (PermFish)
            {
                Player.fishingSkill += 15;
            }
            if (PermSonar)
            {
                Player.sonarPotion = true;
            }
            if (PermCrate)
            {
                Player.cratePotion = true;
            }
            if (PermWarmth)
            {
                Player.resistCold = true;
            }
        }

        public override void PostUpdate()
        {
            if (PermIronskin)
            {
                Player.statDefense += 8;
            }
            if (PermAle)
            {
                Player.statDefense -= 4;
            }
        }
        public override void PostUpdateEquips()
        {
            if (PermSummoning)
            {
                Player.maxMinions += 1;
            }
        }
        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {
            if (PermMagicPower)
            {
                Player.GetDamage(DamageClass.Magic) += 0.2f;
            }
            if (PermArchery)
            {
                Player.archery = true;
                Player.arrowDamage *= 1.1f;
            }
            if (PermAle)
            {
                Player.GetDamage(DamageClass.Melee) += 0.1f;
                Player.GetAttackSpeed(DamageClass.Melee) += 0.1f;
                Player.GetDamage(DamageClass.SummonMeleeSpeed) += 0.1f;
            }
            if (PermWrath)
            {
                Player.GetDamage(DamageClass.Generic) += 0.1f;
            }
        }
        public override void ModifyWeaponCrit(Item item, ref float crit)
        {
            if (PermAle)
            {
                Player.GetCritChance(DamageClass.Melee) += 2;
            }
            if (PermRage)
            {
                Player.GetCritChance(DamageClass.Generic) += 10;
            }
        }
        public override void UpdateLifeRegen()
        {
            if (PermRegen)
            {
                Player.lifeRegen += 4;
            }
        }

        public override void PostUpdateMiscEffects()
        {
            if (PermSwift)
            {
                Player.moveSpeed += 0.25f;
            }
        }
    }


public class SkillNpc : GlobalNPC
    {
        public int speedMelee = 0;
        public int speedMeleeClear = 0;
        public override bool InstancePerEntity => true;
        public int electrifiedTier = 0;
        public int whipTagTime = 0;

        public override void ResetEffects(NPC npc)
        {
            electrifiedTier = 0;

        }
        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (ProjectileID.Sets.IsAWhip[projectile.type])
                whipTagTime = 240;  
        }
        public override void PostAI(NPC npc)
        {
            if (whipTagTime > 0) whipTagTime--;
        }
        public override void UpdateLifeRegen(NPC npc, ref int damage)
        {
            if (electrifiedTier > 0)
            {
                if (npc.lifeRegen > 0)
                {
                    npc.lifeRegen = 0;
                }
                npc.lifeRegen -= 70 * electrifiedTier;
                if (damage < 10 * electrifiedTier)
                {
                    damage = 10 * electrifiedTier;
                }
            }
        }
        public override void DrawEffects(NPC npc, ref Color drawColor)
        {
            if (electrifiedTier > 0)
            {
                for (int i = 0; i < electrifiedTier; i++)
                {
                    int dust = Dust.NewDust(npc.position, npc.width, npc.height, 226, npc.velocity.X * 0f, npc.velocity.Y * 0f, 100, default(Color), .4f);
                    Main.dust[dust].noGravity = true;
                }
            }
        }
    }
    
   
    public class SkillPlayer : ModPlayer
    {
        public bool DeadlyRhythm;
        public bool SummonerMines;
        public bool StarlashMines;
        public int starlashCooldown;
        public override void ResetEffects()
        {
            DeadlyRhythm = false;
            StarlashMines = false;
            if (starlashCooldown > 0) starlashCooldown--;
        }
        public HashSet<string> Disabled = new();

        public bool IsEnabled(string id) => IsUnlocked(id) && !Disabled.Contains(id);

        public bool ToggleEnabled(SkillNode n)
        {
            if (!IsUnlocked(n.Id) || n.Apply == null) return false;
            if (!Disabled.Remove(n.Id)) Disabled.Add(n.Id);
            return true;
        }
        public override void Initialize()
        {
            foreach (var n in SkillNode.All.Values)
                if (n.IsFree) Unlocked.Add(n.Id);
        }
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
           
        }
        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
           
        }

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {
            if (DeadlyRhythm == true)
            {

            }
        }
        public int CountItem(int type)
        {
            int total = 0;
            for (int i = 0; i < 58; i++)   // inventory, coins, ammo (58 is the mouse item)
            {
                Item it = Player.inventory[i];
                if (!it.IsAir && it.type == type) total += it.stack;
            }
            return total;
        }

        private void ConsumeItems(int type, int amount)
        {
            for (int i = 0; i < 58 && amount > 0; i++)
            {
                Item it = Player.inventory[i];
                if (it.IsAir || it.type != type) continue;

                int take = Math.Min(it.stack, amount);
                it.stack -= take;
                amount -= take;
                if (it.stack <= 0) it.TurnToAir();
            }
        }

        public bool HasItemCost(SkillNode n) =>
            !n.UsesItemCost || CountItem(n.ItemCostType) >= n.ItemCostAmount;
        public HashSet<string> Unlocked = new();
        public int SkillPoints = 1;
        // Starting points, add more when boss dies. mod compat one day im to lazy to do that rn 
      
        public bool IsUnlocked(string id) => Unlocked.Contains(id);

        public bool CanUnlock(SkillNode n) =>
        !IsUnlocked(n.Id) && SkillPoints >= n.Cost && HasItemCost(n) && n.Requires.All(IsUnlocked);
         
   

        public bool TryUnlock(SkillNode n)
        {
            if (!CanUnlock(n)) return false;
            SkillPoints -= n.Cost;
            if (n.UsesItemCost) ConsumeItems(n.ItemCostType, n.ItemCostAmount);
            Unlocked.Add(n.Id);
            return true;

        }

        public void Respec()
        {
            /* ( foreach (var id in Unlocked)
                 if (SkillNode.All.TryGetValue(id, out var n)) SkillPoints += n.Cost;
             Unlocked.Clear();'
            */
            foreach (var id in Unlocked.ToList())
            {
                if (!SkillNode.All.TryGetValue(id, out var n)) { Unlocked.Remove(id); continue; }
                if (n.IsFree) continue;

                SkillPoints += n.Cost;
                if (n.UsesItemCost)
                    Player.QuickSpawnItem(Player.GetSource_Misc("SkillRespec"), n.ItemCostType, n.ItemCostAmount);
                Unlocked.Remove(id);
                Disabled.Remove(id);
            }
        }

        public override void PostUpdateEquips()
        {
            foreach (var id in Unlocked)
            {
                if (Disabled.Contains(id)) continue;
                if (SkillNode.All.TryGetValue(id, out var n)) n.Apply?.Invoke(Player);
            }
        }

        public override void SaveData(TagCompound tag)
        {
            tag["unlocked"] = Unlocked.ToList();
            tag["points"] = SkillPoints;
            tag["disabled"] = Disabled.ToList();
        }

        public override void LoadData(TagCompound tag)
        {
            Unlocked = new HashSet<string>(tag.GetList<string>("unlocked"));
            foreach (var n in SkillNode.All.Values)
                if (n.IsFree) Unlocked.Add(n.Id);
            SkillPoints = tag.ContainsKey("points") ? tag.GetInt("points") : SkillPoints;
            Disabled = tag.ContainsKey("disabled")
             ? new HashSet<string>(tag.GetList<string>("disabled"))
             : new HashSet<string>();
        }
    }
    public class SkillProjectile : GlobalProjectile
    {
        public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (projectile.owner != Main.myPlayer) return;

            var sp = Main.player[projectile.owner].GetModPlayer<SkillPlayer>();

            if (sp.StarlashMines
                && sp.starlashCooldown <= 0
                && (projectile.minion || ProjectileID.Sets.MinionShot[projectile.type])
                && !ProjectileID.Sets.IsAWhip[projectile.type]
                && projectile.type != ModContent.ProjectileType<EchoingStarlashMine>()
                && target.GetGlobalNPC<SkillNpc>().whipTagTime > 0)
            {
                sp.starlashCooldown = 30;   // at most 2 mines per second
                Vector2 vel = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(8f, 16f);
                Projectile.NewProjectile(
                    projectile.GetSource_FromThis(),
                    target.Center,
                    vel,
                    ModContent.ProjectileType<EchoingStarlashMine>(),
                    Math.Max(1, projectile.damage / 2),
                    0f,
                    projectile.owner);
            }
        }

    }
    public class SkillNodeElement : UIElement
    {
        public readonly SkillNode Node;
        private readonly Asset<Texture2D> icon;
        private Asset<Texture2D> itemIcon;
        public const int Size = 48;
        public Func<Vector2> GetCenter;  

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
             if (GetCenter == null || Parent == null) return;

    CalculatedStyle parent = Parent.GetDimensions();
    Vector2 pos = GetCenter() + Node.Position - new Vector2(Size / 2f) - parent.Position();
    Left.Set(pos.X, 0f);
    Top.Set(pos.Y, 0f);
    Recalculate();
        }
        public SkillNodeElement(SkillNode node)

        {

            Node = node;
            Width.Set(Size, 0f);
            Height.Set(Size, 0f);
            if (!string.IsNullOrEmpty(node.Icon) && ModContent.HasAsset(node.Icon))
                icon = ModContent.Request<Texture2D>(node.Icon);
            if (!string.IsNullOrEmpty(node.Icon))
            {
                if (ModContent.HasAsset(node.Icon))
                    icon = ModContent.Request<Texture2D>(node.Icon, AssetRequestMode.ImmediateLoad);
                else
                    ModLoader.GetMod("ReConquest").Logger.Warn($"Skill icon not found: {node.Icon}");
            }
            if (node.IconItem > 0)
            {
                Main.instance.LoadItem(node.IconItem);
                itemIcon = TextureAssets.Item[node.IconItem];
            }
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            SoundStyle Selected = new SoundStyle($"{nameof(ReConquest)}/Assets/Sounds/Selected");
            SoundStyle Failed = new SoundStyle($"{nameof(ReConquest)}/Assets/Sounds/Failed");
            var sp = Main.LocalPlayer.GetModPlayer<SkillPlayer>();
            if (sp.TryUnlock(Node))
                SoundEngine.PlaySound(Selected);
            else if (!Node.Requires.All(sp.IsUnlocked))
            {
                SoundEngine.PlaySound(Failed);
            }
            else
            {
                SoundEngine.PlaySound(Failed);
            }
        }
        public override void RightClick(UIMouseEvent evt)
        {
            var sp = Main.LocalPlayer.GetModPlayer<SkillPlayer>();
            if (sp.ToggleEnabled(Node))
                SoundEngine.PlaySound(new SoundStyle($"{nameof(ReConquest)}/Assets/Sounds/Switch"));
            else
                SoundEngine.PlaySound(new SoundStyle($"{nameof(ReConquest)}/Assets/Sounds/Failed"));
        }
        protected override void DrawSelf(SpriteBatch sb)
        {
            var sp = Main.LocalPlayer.GetModPlayer<SkillPlayer>();
            CalculatedStyle d = GetDimensions();
            Rectangle r = d.ToRectangle();

            bool unlocked = sp.IsUnlocked(Node.Id);
            bool canUnlock = sp.CanUnlock(Node);

            Color frame =
                unlocked && sp.Disabled.Contains(Node.Id) ? new Color(190, 60, 60) :
                unlocked ? new Color(255, 215, 0) :
                canUnlock ? new Color(240, 240, 200) :
                new Color(60, 60, 70);
            sb.Draw(TextureAssets.MagicPixel.Value, r, frame);
            Rectangle inner = new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
            sb.Draw(TextureAssets.MagicPixel.Value, inner, new Color(15, 15, 25));

            Asset<Texture2D> asset = (icon != null && icon.IsLoaded) ? icon
                           : (itemIcon != null && itemIcon.IsLoaded) ? itemIcon
                           : null;

            if (asset != null)
            {
                Texture2D tex = asset.Value;
                float scale = Math.Min(inner.Width / (float)tex.Width, inner.Height / (float)tex.Height);
                Vector2 pos = inner.Center.ToVector2();
                Color tint = unlocked ? Color.White : canUnlock ? new Color(200, 200, 200) : new Color(90, 90, 90);
                sb.Draw(tex, pos, null, tint, 0f, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
            }
            else
            {
                var font = FontAssets.MouseText.Value;
                string letter = Node.Name.Substring(0, 1);
                Vector2 sz = font.MeasureString(letter);
                Utils.DrawBorderString(sb, letter, d.Center() - sz / 2f, Color.White);
            }
            if (IsMouseHovering)
            {
                var sp2 = Main.LocalPlayer.GetModPlayer<SkillPlayer>();
                string costLine = "";
                if (Node.CostText != null)
                {
                    costLine = "\n" + Node.CostText;            
                }
                else
                {
                    if (Node.Cost > 0)
                        costLine += $"\nCost: {Node.Cost} skill point(s)";
                    if (Node.UsesItemCost)
                    {
                        string color = sp2.HasItemCost(Node) ? "FFFFFF" : "FF5555";
                        costLine += $"\n[c/{color}:Cost: {Node.ItemCostAmount}] [i:{Node.ItemCostType}]";
                    }
                }

                string status = "";
                if (unlocked)
                {
                    status = "\n[Unlocked]";
                    if (Node.Apply != null)
                    {
                        status += sp2.IsEnabled(Node.Id)
                            ? "\n[c/55FF55:Effect: ON] (right click to turn off)"
                            : "\n[c/FF5555:Effect: OFF] (right click to turn on)";
                    }
                }

                Main.hoverItemName = $"{Node.Name}\n{Node.Description}{costLine}{status}";
                /*
                Main.hoverItemName =
                    $"{Node.Name}\n{Node.Description}\nCost: {Node.Cost}" +
                    (unlocked ? "\n[Unlocked]" : "");

                string costIcon = Node.CostItem > 0 ? $" [i:{Node.CostItem}]" : "";
                Main.hoverItemName =
                    $"{Node.Name}\n{Node.Description}\nCost: {Node.Cost}{costIcon}" +
                    (unlocked ? "\n[Unlocked]" : "");
                */
            }
        }
    }

    public class SkillTreeState : UIState
    {
        private Vector2 CanvasCenter() => canvas.GetDimensions().Center() + pan;

        private UIPanel panel;
        private UIElement canvas;       
        private UIText pointsText;
        private readonly Dictionary<string, SkillNodeElement> elements = new();
        private bool dragging;
        private Vector2 dragStart, canvasStart;
        private Vector2 pan = Vector2.Zero;
        private string activeTree = "combat";
        private readonly Dictionary<string, UITextPanel<string>> tabButtons = new();
        SoundStyle Switch = new SoundStyle($"{nameof(ReConquest)}/Assets/Sounds/Switch");
        public override void OnActivate()
        {
            dragging = false;
            pan = Vector2.Zero;
        }
        private void SwitchTree(string treeId)
        {
            activeTree = treeId;
            pan = Vector2.Zero;               // recenter each tab
            canvas.RemoveAllChildren();

            canvas.Append(new SkillTreeSystem.SkillLinesElement(elements, () => activeTree));
            foreach (var n in SkillNode.All.Values)
                if (n.Tree == treeId)
                    canvas.Append(elements[n.Id]);

            foreach (var kv in tabButtons)
                kv.Value.BackgroundColor = kv.Key == treeId
                    ? new Color(73, 94, 171)
                    : new Color(40, 44, 80) * 0.8f;

            SoundEngine.PlaySound(Switch);
        }
        public override void OnInitialize()
        {
            panel = new UIPanel();
            panel.Width.Set(1280, 0f);
            panel.Height.Set(1040, 0f);
            panel.HAlign = panel.VAlign = 0.5f;
            panel.BackgroundColor = new Color(20, 22, 38) * 0.95f;
            Append(panel);

            var title = new UIText("Skill Tree", 0.9f, true);
            title.Left.Set(10, 0f); title.Top.Set(6, 0f);
            panel.Append(title);

            pointsText = new UIText("");
            pointsText.Left.Set(10, 0f); pointsText.Top.Set(46, 0f);
            panel.Append(pointsText);

            var respec = new UITextPanel<string>("Respec");
            respec.Width.Set(90, 0f); respec.Height.Set(32, 0f);
            respec.Left.Set(-100, 1f); respec.Top.Set(8, 0f);
            respec.OnLeftClick += (_, _) => Main.LocalPlayer.GetModPlayer<SkillPlayer>().Respec();
            panel.Append(respec);

          /*  lets you change the canvas background to a shader of your choosing
            var bg = new ShaderBackground("ReConquest/Assets/Shaders/Gradient");
            bg.Width.Set(-20, 1f); bg.Height.Set(-100, 1f);
            bg.Left.Set(10, 0f); bg.Top.Set(90, 0f);
            panel.Append(bg);
          */

            var view = new UIElement { OverflowHidden = true };
            view.Width.Set(-20, 1f); view.Height.Set(-100, 1f);
            view.Left.Set(10, 0f); view.Top.Set(90, 0f);
            panel.Append(view);

            canvas = new UIElement();
            canvas.Width.Set(0, 1f); canvas.Height.Set(0, 1f);
            view.Append(canvas);

            int tabX = 230;
            foreach (var (id, name) in SkillNode.Trees)
            {
                string treeId = id;
                var tab = new UITextPanel<string>(name);
                tab.Width.Set(120, 0f); tab.Height.Set(32, 0f);
                tab.Left.Set(tabX, 0f); tab.Top.Set(8, 0f);
                tab.OnLeftClick += (_, _) => SwitchTree(treeId);
                panel.Append(tab);
                tabButtons[id] = tab;
                tabX += 130;
            }
            foreach (var n in SkillNode.All.Values)
                elements[n.Id] = new SkillNodeElement(n) { GetCenter = CanvasCenter };

            SwitchTree(activeTree);
            /*
            foreach (var n in SkillNode.All.Values)
            {
                var el = new SkillNodeElement(n);
                el.HAlign = el.VAlign = 0.5f;
                el.Left.Set(n.Position.X - SkillNodeElement.Size / 2f, 0.5f - 0.5f);
                el.Top.Set(n.Position.Y, 0f);
                elements[n.Id] = el;
                canvas.Append(el);
            }
            */
            /*
            foreach (var kv in elements)
            {
                var n = SkillNode.All[kv.Key];
                kv.Value.HAlign = 0f; kv.Value.VAlign = 0f;
                kv.Value.Left.Set(0, 0f); kv.Value.Top.Set(0, 0f);
            }
            */
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            if (evt.Target == panel || evt.Target == canvas || evt.Target.Parent == canvas.Parent)
            {
                dragging = true;
                dragStart = evt.MousePosition;
                canvasStart = pan;
            }
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            dragging = false;
        }

        public override void Update(GameTime gameTime)
        {
            Main.hoverItemName = "";   // optional: clears a stuck tooltip, nodes re-set it while hovered
            base.Update(gameTime);

            if (panel.ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;

            if (dragging)
                pan = canvasStart + (Main.MouseScreen - dragStart);

            var sp = Main.LocalPlayer.GetModPlayer<SkillPlayer>();
            pointsText.SetText($"Skill points: {sp.SkillPoints}");
        }


        private static void DrawLine(SpriteBatch sb, Vector2 a, Vector2 b, Color c)
        {
            Vector2 d = b - a;
            sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), c,
                d.ToRotation(), Vector2.Zero, new Vector2(d.Length(), 3f), SpriteEffects.None, 0f);
        }
    }
    public class SkillTreeSystem : ModSystem
    {
        public bool ui_IsOpen() => ui?.CurrentState != null;
        public static ModKeybind ToggleKey;
        private UserInterface ui;
        private SkillTreeState state;

        public override void Load()
        {
            SkillNode.Load(true
);
            ToggleKey = KeybindLoader.RegisterKeybind(Mod, "Toggle Skill Tree", "K");
            if (!Main.dedServ)
            {
                state = new SkillTreeState();
                state.Activate();
                ui = new UserInterface();
            }
        }

        public override void Unload() { ToggleKey = null; state = null; ui = null; }

        public void Show() => ui?.SetState(state);
        public void Hide() => ui?.SetState(null);

        public override void UpdateUI(GameTime gameTime)
        {
            if (ui?.CurrentState != null) ui.Update(gameTime);
        }
        public class SkillLinesElement : UIElement
        {
            private readonly Dictionary<string, SkillNodeElement> elements;
            private readonly Func<string> activeTree;

            public SkillLinesElement(Dictionary<string, SkillNodeElement> elements, Func<string> activeTree)
            {
                this.elements = elements;
                this.activeTree = activeTree;
                Width.Set(0, 1f);
                Height.Set(0, 1f);
                IgnoresMouseInteraction = true;
            }

           
            protected override void DrawSelf(SpriteBatch sb)
            {
                var sp = Main.LocalPlayer.GetModPlayer<SkillPlayer>();
                string tree = activeTree();
                Color gold = new Color(230, 190, 70);

                foreach (var n in SkillNode.All.Values)
                {
                    if (n.Tree != tree) continue;

                    foreach (var req in n.Requires)
                    {
                        if (!elements.TryGetValue(n.Id, out var a) || !elements.TryGetValue(req, out var b)) continue;

                        Color c = sp.IsUnlocked(req) && sp.IsUnlocked(n.Id) ? gold                
                         : sp.IsUnlocked(req) ? gold * 0.65f        
                         : gold * 0.25f;

                        DrawLine(sb, a.GetDimensions().Center(), b.GetDimensions().Center(), c);
                    }
                }
            }

            private static void DrawLine(SpriteBatch sb, Vector2 a, Vector2 b, Color c)
            {
                Vector2 d = b - a;
                sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), c,
                    d.ToRotation(), Vector2.Zero, new Vector2(d.Length(), 3f), SpriteEffects.None, 0f);
            }
        }
        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int i = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
            if (i == -1) return;
            layers.Insert(i, new LegacyGameInterfaceLayer("SkillTree: Tree", () =>
            {
                if (ui?.CurrentState != null) ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            }, InterfaceScaleType.UI));
        }
    }
    public class ShaderBackground : UIElement
    {
        private readonly Asset<Effect> fx;
        public float Speed = 0.4f;
        public float Dim = 0.75f;

        public ShaderBackground(string effectPath)
        {
            IgnoresMouseInteraction = true;
            if (ModContent.HasAsset(effectPath))
                fx = ModContent.Request<Effect>(effectPath, AssetRequestMode.ImmediateLoad);
        }

        protected override void DrawSelf(SpriteBatch sb)
        {
            Rectangle r = GetDimensions().ToRectangle();
            Texture2D px = TextureAssets.MagicPixel.Value;

            if (fx != null && fx.IsLoaded)
            {
                Effect e = fx.Value;
                e.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly * Speed);

                sb.End();
                sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
                         DepthStencilState.None, RasterizerState.CullNone, e, Main.UIScaleMatrix);
                sb.Draw(px, r, Color.White);
                sb.End();
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                         DepthStencilState.None, RasterizerState.CullNone, null, Main.UIScaleMatrix);
            }

            sb.Draw(px, r, Color.Black * Dim);
        }
    }
    public class SkillKeyPlayer : ModPlayer
    {
        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape)  && !Main.oldKeyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape))
            {
                ModContent.GetInstance<SkillTreeSystem>().Hide();
            }
            if (SkillTreeSystem.ToggleKey.JustPressed)
            {
                var sys = ModContent.GetInstance<SkillTreeSystem>();
                if (sys.ui_IsOpen()) sys.Hide(); else sys.Show();
            }
        }
    }

}
