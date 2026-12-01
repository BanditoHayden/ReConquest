using JetBrains.Annotations;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
        public string Icon;
        public System.Action<Player> Apply;
        public static readonly Dictionary<string, SkillNode> All = new();
        public string Tree = "combat";
        public static void Register(SkillNode n) => All[n.Id] = n;
        const float Spacing = 120f;

        public static readonly List<(string Id, string Name)> Trees = new()
        { ("combat",  "Combat"),  };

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
        private readonly Dictionary<string, UITextPanel<string>> tabButtons = new();
        public int ItemCostType = 0;     // 0 = no item cost
        public int ItemCostAmount = 0;
        public bool UsesItemCost => ItemCostType > 0 && ItemCostAmount > 0;
        public bool IsFree => Cost == 0 && !UsesItemCost;   
        public static void Load()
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
                Icon = "ReConquest/Assets/Common/Icons/Wooden_Sword",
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
                Apply = p => p.GetDamage(DamageClass.Summon) += 0.04f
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
                Id = "potion",
                Tree = "combat",
                Name = "Ironskin",
                Description = "Gives the Ironskin buff Permanently",
                Icon = "Terraria/Images/Item_{ItemID.MagicMirror}",
                Position = Branch(Misc1Angle, 2),
                Requires = new[] { "root" },
                CostText = $"Cost: 30 [i:{ItemID.IronskinPotion}]",

                ItemCostType = ItemID.IronskinPotion,
                Cost = 0,
                ItemCostAmount = 30,
            });
        }


    }
    public class SkillNpc : GlobalNPC
    {
        public int speedMelee = 0;
        public int speedMeleeClear = 0;
        public override bool InstancePerEntity => true;

        public override void ResetEffects(NPC npc)
        {
           
        }
    }
    

    public class SkillPlayer : ModPlayer
    {
        public bool DeadlyRhythm;
        public override void ResetEffects()
        {
            DeadlyRhythm = false;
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
            }
        }

        public override void PostUpdateEquips()
        {
            foreach (var id in Unlocked)
                if (SkillNode.All.TryGetValue(id, out var n)) n.Apply?.Invoke(Player);
        }

        public override void SaveData(TagCompound tag)
        {
            tag["unlocked"] = Unlocked.ToList();
            tag["points"] = SkillPoints;
        }

        public override void LoadData(TagCompound tag)
        {
            Unlocked = new HashSet<string>(tag.GetList<string>("unlocked"));
            foreach (var n in SkillNode.All.Values)
                if (n.IsFree) Unlocked.Add(n.Id);
            SkillPoints = tag.ContainsKey("points") ? tag.GetInt("points") : SkillPoints;
        }
    }
    public class SkillNodeElement : UIElement
    {
        public readonly SkillNode Node;
        public const int Size = 48;
        private readonly Asset<Texture2D> icon;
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

        protected override void DrawSelf(SpriteBatch sb)
        {
            var sp = Main.LocalPlayer.GetModPlayer<SkillPlayer>();
            CalculatedStyle d = GetDimensions();
            Rectangle r = d.ToRectangle();

            bool unlocked = sp.IsUnlocked(Node.Id);
            bool canUnlock = sp.CanUnlock(Node);

            Color frame =
                unlocked ? new Color(80, 200, 110) :
                canUnlock ? new Color(230, 190, 70) :
                            new Color(60, 60, 70);

            sb.Draw(TextureAssets.MagicPixel.Value, r, frame);
            Rectangle inner = new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
            sb.Draw(TextureAssets.MagicPixel.Value, inner, new Color(15, 15, 25));

            if (icon != null && icon.IsLoaded)
            {
                Texture2D tex = icon.Value;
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
                    costLine = "\n" + Node.CostText;                 // fully custom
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

                Main.hoverItemName = $"{Node.Name}\n{Node.Description}{costLine}" + (unlocked ? "\n[Unlocked]" : "");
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
            SkillNode.Load();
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

                foreach (var n in SkillNode.All.Values)
                {
                    if (n.Tree != tree) continue;

                    foreach (var req in n.Requires)
                    {
                        if (!elements.TryGetValue(n.Id, out var a) || !elements.TryGetValue(req, out var b)) continue;

                        Color c = sp.IsUnlocked(req) && sp.IsUnlocked(n.Id) ? new Color(80, 200, 110)
                                : sp.IsUnlocked(req) ? new Color(230, 190, 70)
                                : new Color(70, 70, 85);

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
