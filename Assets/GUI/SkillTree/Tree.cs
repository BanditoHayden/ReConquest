using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Assets.Common;
using ReConquest.Projectiles.Summoner;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;

namespace ReConquest.Assets.GUI.SkillTree
{
    public class Tree : UIState
    {
       
        private UIElement SkillTreeElement;
        private UIImage SkillTreeBG;
        public static bool SkillTreeOpen = false;
        private SkillConnections connections;
        private List<SkillNode> nodes; private UIText pointsText;
        public static string ActiveTree = "magic";   // "magic" or "melee"

        private readonly Dictionary<string, UIElement> layers = new();
        private readonly Dictionary<string, List<SkillNode>> treeNodes = new();
        private string shownTree;
        private UIElement currentLayer;
      
        private void Connect(SkillNode parent, SkillNode child)
        {
            connections.Link(parent, child);
            child.Prereqs.Add(parent);
        }
        private void BeginTree(string key)
        {
            currentLayer = new UIElement();
            SetRectangle(currentLayer, 0f, 0f, 1300f, 960f);

            connections = new SkillConnections();
            SetRectangle(connections, 0f, 0f, 1300f, 960f);
            currentLayer.Append(connections);         

            nodes = new List<SkillNode>();
            layers[key] = currentLayer;
            treeNodes[key] = nodes;
        }
        private void ConnectBoth(SkillNode a, SkillNode b)
        {
            connections.Link(a, b, both: true);
            a.Prereqs.Add(b);
            b.Prereqs.Add(a);
        }
        private void ShowTree(string key)
        {
            if (!layers.ContainsKey(key)) return;

            if (shownTree != null)
                SkillTreeElement.RemoveChild(layers[shownTree]);

            SkillTreeElement.Append(layers[key]);
            SkillTreeElement.Append(pointsText);     
            shownTree = key;
        }
        public int RespecAll()
        {
            var mp = Main.LocalPlayer.GetModPlayer<TreePlayer>();
            int refunded = 0;

            foreach (var list in treeNodes.Values)
            {
                foreach (var node in list)
                {
                    if (!mp.UnlockedNodes.Remove(node.Id)) continue;
                    refunded += node.Cost;
                    node.SetUnlocked(false);
                }
            }

            mp.SkillPoints += refunded;
            return refunded;
        }
        private void BuildBullseye()
        {
            BeginTree("ranged");

            const float cx = 490f;
            const float cy = 400f;
            const float half = 42f;
            const float outerR = 345f;
            const float midR = 235f;
            const float innerR = 130f;

            Vector2 Pos(float radius, float angleDeg)
            {
                float a = MathHelper.ToRadians(angleDeg);
                return new Vector2(
                    cx + radius * (float)Math.Cos(a) - half,
                    cy + radius * (float)Math.Sin(a) - half);
            }

            SkillNode Place(string id, string title, string desc, float radius, float angleDeg, int cost = 1)
            {
                Vector2 p = Pos(radius, angleDeg);
                return AddNode(id, title, desc, p.X, p.Y, cost);
            }

            // outer ring: index 0 is the top, then clockwise every 45 degrees
            string[] outerTitles = { "Apex Predator", "Perfect Form", "Quick Draw", "Light Step", "Flow State", "Land Locked  ", "Escape Plan", "Bounty Hunter" };
            string[] outerDescs = { "Perfect Form hits mark the target\nHitting a marked enemy builds\n1 extra streak stack", "At 10 streak stacks, your next hit is a guaranteed\ncrit and costs 5 stacks\nWith Bullseye, it is a Super Crit", "+4% ranged attack speed", "+4% movement speed",
                            "Each ranged projectile that hits an enemy builds a streak, up to 10.\nEach stack grants +2% damage.\nA projectile that misses breaks the streak", "While grappled, take 10% less damage\nand ignore knockback", "Releasing a grapple grants\n+7% ranged damage and +10% movement\nspeed for 3 seconds\n3 second cooldown", "Killing a marked enemy grants\n+4% ranged crit chance for 8 seconds\nStacks up to 5 times" };
            // middle ring: the four diagonals, starting upper right, clockwise
            string[] midTitles = { "Soul Harvest", "Patience", "Charged Shot", "Holding Position" };
            string[] midDescs = { "Killing a marked enemy sends your\nSoul Bow into a frenzy for 3 seconds\nDoubling its fire rate", "Slower firing weapons gain 25% more damage", "The longer you go without firing your weapon, the stronger it becomes", "While grappled, missed shots\ndon't break your streak" };
            // crosshair: top, right, bottom, left
            string[] innerTitles = { "Sharpshooter", "Soul Bow", "Hunter's Mark", "Camper" };
            string[] innerDescs = { "Hits from slow weapons always\nmark the target", "Summons a Soul Bow to fight for you", "Ranged hits have a 20% chance to mark an enemy for 5 seconds.\nMarked enemies take 15% more damage from your ranged attacks", "While grappled, increases\nCrit Chance by 17%\nCritical Damage by 12%" };

            var outer = new SkillNode[8];
            var mid = new SkillNode[4];
            var inner = new SkillNode[4];

            for (int i = 0; i < 8; i++)
                outer[i] = Place($"ranged_outer_{i}", outerTitles[i], outerDescs[i], outerR, -90f + 45f * i);

            for (int k = 0; k < 4; k++)
                mid[k] = Place($"ranged_mid_{k}", midTitles[k], midDescs[k], midR, -45f + 90f * k);

            for (int j = 0; j < 4; j++)
                inner[j] = Place($"ranged_inner_{j}", innerTitles[j], innerDescs[j], innerR, -90f + 90f * j, cost: 2);

            var center = AddNode("ranged_center", "Bullseye", "Critical hit chance over 100% enables Super Critting doing 3x damage", cx - half, cy - half, cost: 3);

            // start sits below the target and feeds the bottom of the outer ring
            var start = AddNode("ranged_start", "Path of The Ranger", "+4% ranged damage", cx - half, cy + outerR + 110f - half);
            Connect(start, outer[4]);

            // outer ring: walkable both ways
            for (int i = 0; i < 8; i++)
                ConnectBoth(outer[i], outer[(i + 1) % 8]);
                outer[0].RequireAll = true;
            // each diagonal outer node opens the middle node on its spoke
            for (int k = 0; k < 4; k++)
                Connect(outer[2 * k + 1], mid[k]);

            // each crosshair node opens from either middle node beside it
            for (int j = 0; j < 4; j++)
            {
                Connect(mid[(j + 3) % 4], inner[j]);
                Connect(mid[j], inner[j]);
                Connect(inner[j], center);
            }

            center.RequireAll = true;   // all four crosshair nodes
        }
        private void BuildSkull()
        {
            BeginTree("melee");

            // place a node by its CENTER point
            SkillNode N(string id, string title, string desc, float cx, float cy, int cost = 1)
                => AddNode(id, title, desc, cx - 42f, cy - 42f, cost);

            // jaw and teeth (the start is the chin)
            var chin = N("melee_chin", "Clenched Jaw", "+3% melee damage", 490, 805);
            var jawL = N("melee_jaw_l", "Grinding Teeth", "+4 armor penetration", 340, 705);
            var jawR = N("melee_jaw_r", "Hardened Bone", "+3 defense", 640, 705);
            var toothL = N("melee_tooth_l", "Left Fang", "+3% melee crit chance", 370, 600);
            var toothC = N("melee_tooth_c", "Gnash", "+4% melee speed", 490, 600);
            var toothR = N("melee_tooth_r", "Right Fang", "+3% melee crit chance", 610, 600);

            // cheekbones, nose, eyes
            var cheekL = N("melee_cheek_l", "Marrow", "+20 max life", 250, 545);
            var cheekR = N("melee_cheek_r", "Sinew", "+20 max life", 730, 545);
            var nose = N("melee_nose", "Hollow Breath", "+6% melee damage", 490, 470, cost: 2);
            var eyeL = N("melee_eye_l", "Cold Stare", "+15% melee knockback", 365, 345, cost: 2);
            var eyeR = N("melee_eye_r", "Hungering Gaze", "+5% melee crit chance", 615, 345, cost: 2);

            // cranium
            var wideL = N("melee_wide_l", "Thick Skull", "+4 defense", 165, 400);
            var wideR = N("melee_wide_r", "Heavy Blows", "+4% melee damage", 815, 400);
            var tempL = N("melee_temple_l", "Temple Pulse", "+4% melee speed", 200, 250);
            var tempR = N("melee_temple_r", "Temple Strike", "+4 armor penetration", 780, 250);
            var upL = N("melee_up_l", "Crown Guard", "+3 defense", 330, 130);
            var upR = N("melee_up_r", "Crown Edge", "+4% melee damage", 650, 130);
            var crown = N("melee_crown", "Death's Head", "+12% melee damage, +40 max life", 490, 95, cost: 3);

            // jaw
            Connect(chin, jawL);
            Connect(chin, jawR);

            // teeth: the middle one opens from either side
            Connect(jawL, toothL);
            Connect(jawR, toothR);
            Connect(toothL, toothC);
            Connect(toothR, toothC);

            // face
            Connect(toothC, nose);
            Connect(nose, eyeL);
            Connect(nose, eyeR);

            // outer ring, up each side
            Connect(jawL, cheekL); Connect(jawR, cheekR);
            Connect(cheekL, wideL); Connect(cheekR, wideR);
            Connect(wideL, tempL); Connect(wideR, tempR);
            Connect(eyeL, tempL); Connect(eyeR, tempR);     // eyes are a shortcut to the temples
            Connect(tempL, upL); Connect(tempR, upR);
            Connect(upL, crown); Connect(upR, crown);

            crown.RequireAll = true;   // both sides of the cranium must be unlocked
        }
        private void BuildPentagram()
        {
            BeginTree("magic");

            const float cx = 490f;
            const float cy = 420f;
            const float outerR = 310f;                  // center to the star points
            const float innerR = outerR * 0.381966f;    // where the strokes cross
            const float valleyR = outerR * 0.809017f;   // outer ring, midway between two points
            const float half = 42f;

            Vector2 Pos(float radius, float angleDeg)
            {
                float a = MathHelper.ToRadians(angleDeg);
                return new Vector2(
                    cx + radius * (float)Math.Cos(a) - half,
                    cy + radius * (float)Math.Sin(a) - half);
            }

            string[] tipTitles = { "Arcane Mastery", "Spell Haste", "Eldritch Focus", "Mana Font", "Mana Surge" };
            string[] tipDescs = { "+8% magic damage", "+8% magic attack speed", "+6% magic crit chance", "-10% mana cost", "+40 max mana" };
            string[] innerTitles = { "Keen Mind", "Quickened Mind", "Mana Well", "Efficient Casting", "Spark of Magic" };
            string[] innerDescs = { "+3% magic crit chance", "+4% magic attack speed", "+20 max mana", "-5% mana cost", "+4% magic damage" };
            string[] valleyTitles = { "Ward of Starlight", "Mana Siphon", "First Spark", "Spell Pierce", "Arcane Reach" };
            string[] valleyDescs = { "+3 defense", "+mana regeneration", "+2% magic damage", "+5 armor penetration", "+10% magic knockback" };

            var tips = new SkillNode[5];
            var inner = new SkillNode[5];
            var valleys = new SkillNode[5];

            for (int i = 0; i < 5; i++)
            {
                // tips start at the top and go clockwise
                Vector2 t = Pos(outerR, -90f + 72f * i);
                tips[i] = AddNode($"magic_tip_{i}", tipTitles[i], tipDescs[i], t.X, t.Y, cost: 2);

                // inner node i and valley i both sit between tip i and tip i+1
                Vector2 n = Pos(innerR, -54f + 72f * i);
                inner[i] = AddNode($"magic_inner_{i}", innerTitles[i], innerDescs[i], n.X, n.Y);

                Vector2 v = Pos(valleyR, -54f + 72f * i);
                valleys[i] = AddNode($"magic_valley_{i}", valleyTitles[i], valleyDescs[i], v.X, v.Y);
            }

            var center = AddNode("magic_center", "Convergence", "+10% magic damage, +50 max mana", cx - half, cy - half, cost: 3);

            float valleyBottomY = cy + valleyR;
            var path = AddNode("magic_path", "Attunement", "+10 max mana", cx - half, valleyBottomY + 109f - half);
            var start = AddNode("magic_start", "Awakening", "+3% magic damage", cx - half, valleyBottomY + 214f - half);

            Connect(start, path);
            Connect(path, valleys[2]);
            Connect(valleys[2], inner[2]);

            Connect(inner[2], inner[1]);
            Connect(inner[1], inner[0]);
            Connect(inner[2], inner[3]);
            Connect(inner[3], inner[4]);
            Connect(inner[0], inner[4]);

            for (int i = 0; i < 5; i++)
            {
                Connect(inner[i], tips[i]);
                Connect(inner[(i + 4) % 5], tips[i]);

                if (i != 2)
                    Connect(inner[i], valleys[i]);
                Connect(tips[i], valleys[i]);
                Connect(tips[(i + 1) % 5], valleys[i]);

                Connect(inner[i], center);
            }

            center.RequireAll = true;
        }
        private void SetRectangle(UIElement uiElmt, float left, float top, float width, float height)
        {
            uiElmt.Left.Set(left, 0f);
            uiElmt.Top.Set(top, 0f);
            uiElmt.Width.Set(width, 0f);
            uiElmt.Height.Set(height, 0f);
        }

        private SkillNode AddNode(string id, string title, string description, float x, float y, int cost = 1, Action<SkillNode> onActivate = null)
        {
            var node = new SkillNode(id, title, description) { Cost = cost, OnActivate = onActivate };

            SetRectangle(node, x, y, 84f, 84f);

            node.OnLeftClick += (evt, element) =>
            {
                if (node.Unlocked) return;

                var mp = Main.LocalPlayer.GetModPlayer<TreePlayer>();

                if (!node.PrereqsMet)
                {
                    Main.NewText(node.RequireAll
                        ? "Unlock all connected nodes first."
                        : "Unlock a connected node first.", Color.OrangeRed);
                    return;
                }
                if (mp.SkillPoints < node.Cost)
                {
                    Main.NewText("Not enough skill points.", Color.OrangeRed);
                    return;
                }

                mp.SkillPoints -= node.Cost;
                mp.UnlockedNodes.Add(node.Id);
                node.SetUnlocked(true);
                node.OnActivate?.Invoke(node);
            };

            nodes.Add(node);
            currentLayer.Append(node);    
            return node;
        }
        public override void OnInitialize()
        {
            SkillTreeElement = new UIElement();
            SetRectangle(SkillTreeElement, left: 320f, top: 0f, width: 1300f, height: 960f);
            Append(SkillTreeElement);

            SkillTreeBG = new UIImage(ModContent.Request<Texture2D>("ReConquest/Assets/GUI/SkillTree/SkillTree"));
            SetRectangle(SkillTreeBG, left: 0f, top: 0f, width: 980f, height: 960f);
            SkillTreeElement.Append(SkillTreeBG);

            pointsText = new UIText("Skill Points: 0", 1f);
            pointsText.Left.Set(20f, 0f);
            pointsText.Top.Set(20f, 0f);
            SkillTreeElement.Append(pointsText);

            BuildPentagram();   
            BuildSkull();       
            BuildBullseye(); 
            ShowTree(ActiveTree);
        }
        public override void Draw(SpriteBatch spriteBatch)
        {
            if (SkillTreeOpen != true)
                return;
            Main.LocalPlayer.mouseInterface = true;
            base.Draw(spriteBatch);
        }
        public override void Update(GameTime gameTime)
        {
            if (!SkillTreeOpen) return;

            if (shownTree != ActiveTree)
                ShowTree(ActiveTree);
            if (shownTree == null) return;

            var mp = Main.LocalPlayer.GetModPlayer<TreePlayer>();
            foreach (var node in treeNodes[shownTree])
            {
                bool has = mp.HasNode(node.Id);
                if (node.Unlocked != has)
                    node.SetUnlocked(has);
            }
            pointsText.SetText($"Skill Points: {mp.SkillPoints}");

            base.Update(gameTime);
        }

    }
    internal class SkillConnections : UIElement
    {
        private readonly List<(SkillNode a, SkillNode b, bool both)> links = new();

        public SkillConnections()
        {
            IgnoresMouseInteraction = true;
        }

        public void Link(SkillNode parent, SkillNode child, bool both = false) => links.Add((parent, child, both));

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            foreach (var (parent, child, both) in links)
            {
                CalculatedStyle p = parent.GetDimensions();
                CalculatedStyle c = child.GetDimensions();

                Vector2 pCenter = p.Center();
                Vector2 cCenter = c.Center();

                Vector2 dir = cCenter - pCenter;
                if (dir == Vector2.Zero) continue;
                dir.Normalize();

                const float gap = 0f;

                Vector2 start = pCenter + dir * (p.Width / 2f + gap);
                Vector2 end = cCenter - dir * (c.Width / 2f + gap);

                if (Vector2.Dot(end - start, dir) <= 0f) continue;

                bool lit = parent.Unlocked || (both && child.Unlocked);
                Color color = lit ? new Color(255, 215, 120) : new Color(120, 120, 140);
                DrawLine(spriteBatch, start, end, color, 4f);
            }
        }

        private static void DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float thickness)
        {
            Vector2 edge = end - start;
            spriteBatch.Draw(
                TextureAssets.MagicPixel.Value,
                start,
                new Rectangle(0, 0, 1, 1),
                color,
                edge.ToRotation(),
                new Vector2(0f, 0.5f),
                new Vector2(edge.Length(), thickness),
                SpriteEffects.None,
                0f);
        }
    }
    class TreeUi : ModSystem
    {
        private UserInterface TreeInterface;
        private UserInterface ui;
        private SlideInState state;
        private GameTime lastUpdate;
        internal Tree Tree;
        public static ModKeybind testui { get; private set; }
        public override void Load()
        {
            testui = KeybindLoader.RegisterKeybind(Mod, "Open Skill Tree", "N");

            if (Main.dedServ) return;

            Tree = new();
            TreeInterface = new();
            TreeInterface.SetState(Tree);

            state = new SlideInState(); 
            state.Activate();
            ui = new UserInterface();     
        }
        public override void OnWorldUnload()
        {
            if (Main.dedServ) return;

            Tree.SkillTreeOpen = false;      
            ui?.SetState(null);              
            state?.ResetSlide();            
                if (Filters.Scene["GaussianBlur"].IsActive())
                Filters.Scene.Deactivate("GaussianBlur");
        }
        public override void Unload()
        {
            SkillNode.UnloadTextures();
            testui = null;
            ui = null;
            state = null;
            TreeInterface = null;
            Tree = null;
        }
        public void ToggleSlideUI()
        {
            if (ui == null || state == null) return;

            if (ui.CurrentState == null)
            {
                state.ResetSlide();      
                ui.SetState(state);
            }
            else if (!state.Closing)
            {
                state.Closing = true;   
            }
            else
            {
                state.Closing = false;    
            }
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (Tree.SkillTreeOpen)
                TreeInterface?.Update(gameTime);
            lastUpdate = gameTime;
            ui?.Update(gameTime);
            if (ui?.CurrentState != null && state.FinishedClosing)
                ui.SetState(null);
        }
        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int etIdx = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Resource Bars")) + 9;

            if (etIdx != -1)
            {
                layers.Insert(etIdx, new LegacyGameInterfaceLayer(
                    "ReConquest: Tree",
                    delegate
                    {
                        if (lastUpdate != null)
                            TreeInterface.Draw(Main.spriteBatch, lastUpdate);
                        return true;
                    },
                    InterfaceScaleType.UI
                    )
                );
            }
            int index = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
            if (index == -1) return;

            layers.Insert(index, new LegacyGameInterfaceLayer(
                "ReConquest: SlideInState",
                () =>
                {
                    if (lastUpdate != null)
                        ui.Draw(Main.spriteBatch, lastUpdate);
                    return true;
                },
                InterfaceScaleType.UI));
        }
    }
    internal class SkillNode : UIElement
    {
        public string Id;
        public string Title;
        public string Description;
        public int Cost = 1;
        public bool Unlocked;
        public bool RequireAll;
        public List<SkillNode> Prereqs = new();
        public Action<SkillNode> OnActivate;

        private static Texture2D fillTex;
        private static Texture2D ringTex;

        public SkillNode(string id, string title, string description)
        {
            Id = id;
            Title = title;
            Description = description;
        }

        public bool PrereqsMet
        {
            get
            {
                if (Prereqs.Count == 0) return true;

                if (RequireAll)
                {
                    foreach (var p in Prereqs)
                        if (!p.Unlocked) return false;
                    return true;
                }

                foreach (var p in Prereqs)
                    if (p.Unlocked) return true;
                return false;
            }
        }

        public void SetUnlocked(bool value) => Unlocked = value;

        public override bool ContainsPoint(Vector2 point)
        {
            CalculatedStyle d = GetDimensions();
            return Vector2.Distance(point, d.Center()) <= d.Width / 2f;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            EnsureTextures();

            CalculatedStyle d = GetDimensions();
            Rectangle rect = d.ToRectangle();

            bool available = !Unlocked && PrereqsMet;

            Color fill, ring;
            if (Unlocked) { fill = new Color(110, 85, 25); ring = new Color(255, 215, 120); }
            else if (available) { fill = new Color(45, 45, 60); ring = new Color(200, 170, 90); }
            else { fill = new Color(25, 25, 30); ring = new Color(80, 80, 80); }

            if (IsMouseHovering)
            {
                fill = Color.Lerp(fill, Color.White, 0.15f);
                ring = Color.Lerp(ring, Color.White, 0.3f);
            }

            spriteBatch.Draw(fillTex, rect, fill);
            spriteBatch.Draw(ringTex, rect, ring);

            if (IsMouseHovering)
            {
                string status = Unlocked ? "Unlocked"
                    : PrereqsMet ? $"Cost: {Cost} skill point(s)"
                    : RequireAll ? "Locked: unlock all connected nodes first"
                    : "Locked: unlock a connected node first";
             // for when no more testing needs to be done  Main.hoverItemName = $"{Title}\n{Description}\n{status}";
                Main.hoverItemName = $"{Title}\n{Description}\n{status}\n[{Id}]";
            }
          
        }

        private static void EnsureTextures()
        {
            if (fillTex != null) return;
            fillTex = MakeDisc(128, 0f);  
            ringTex = MakeDisc(128, 6f);    
        }

        private static Texture2D MakeDisc(int size, float thickness)
        {
            var tex = new Texture2D(Main.instance.GraphicsDevice, size, size);
            var data = new Color[size * size];
            float r = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = MathHelper.Clamp(r - dist, 0f, 1f);                      
                    if (thickness > 0f)
                        a *= MathHelper.Clamp(dist - (r - thickness), 0f, 1f);          
                    data[y * size + x] = new Color(a, a, a, a);                        
                }
            }

            tex.SetData(data);
            return tex;
        }

        public static void UnloadTextures()
        {
            Main.QueueMainThreadAction(() =>
            {
                fillTex?.Dispose();
                ringTex?.Dispose();
                fillTex = null;
                ringTex = null;
            });
        }
    }
    public class SlideInState : UIState
    {
        private UIElement panel;
        private UIImage background;
        private SoundlessButton button;
       

        private const float Duration = 0.45f;
        private float t;
        public bool Closing;
        private int respecConfirmTimer;
        public bool FinishedClosing => Closing && t <= 0f;
        public override void OnInitialize()
        {
            var bgTex = ModContent.Request<Texture2D>("ReConquest/Assets/GUI/SkillTree/Border", AssetRequestMode.ImmediateLoad);
            background = new UIImage(bgTex);
            IgnoresMouseInteraction = true; 

            panel = new UIElement();
            panel.Width.Set(bgTex.Width(), 0f);
            panel.Height.Set(bgTex.Height(), 0f);
            panel.HAlign = 0.5f;
            panel.Top.Set(-bgTex.Height(), 0f);
            Append(panel);

            panel.Append(background);

            string[] icons = { "bard", "healer", "rogue", "utility", "melee", "ranged", "summoner", "magic", };
            const int PerColumn = 4;  
            float y = 0f;

            for (int i = 0; i < icons.Length; i++)
            {
                string name = icons[i]; 

                if (i == PerColumn)
                    y = 0f;

                var b = new SoundlessButton(ModContent.Request<Texture2D>($"ReConquest/Assets/GUI/SkillTree/{name}", AssetRequestMode.ImmediateLoad));
                b.SetVisibility(1f, 0.6f);

                if (i < PerColumn)
                    b.HAlign = 1f;        
                else
                    b.Left.Set(0f, 0f);   

                b.Top.Set(y, 0f);

                b.OnLeftClick += (evt, element) =>
                {
                    switch (name)
                    {
                        case "melee":
                            Tree.ActiveTree = "melee";
                            Tree.SkillTreeOpen = true;
                            ModContent.GetInstance<TreeUi>().ToggleSlideUI();
                            break;
                        case "ranged":
                            Tree.ActiveTree = "ranged";
                            Tree.SkillTreeOpen = true;
                            ModContent.GetInstance<TreeUi>().ToggleSlideUI();
                            break;

                        case "summoner":
                            Main.NewText("Summoner pressed!");
                            break;

                        case "magic":
                            Tree.ActiveTree = "magic";
                            Tree.SkillTreeOpen = true;
                            ModContent.GetInstance<TreeUi>().ToggleSlideUI();
                            break;

                        case "bard":
                            Main.NewText("Bard pressed!");
                            break;

                        case "healer":
                            Main.NewText("Healer pressed!");
                            break;

                        case "rogue":
                            Main.NewText("Rogue pressed!");
                            break;

                        case "utility":
                            if (respecConfirmTimer <= 0)
                            {
                                respecConfirmTimer = 180;   // 3 seconds to confirm
                                Main.NewText("Click again to respec ALL skill trees.", Color.Orange);
                                break;
                            }

                            int refunded = ModContent.GetInstance<TreeUi>().Tree.RespecAll();
                            respecConfirmTimer = 0;
                            SoundEngine.PlaySound(SoundID.MenuTick);
                            Main.NewText($"Respec complete. Refunded {refunded} skill point(s).", Color.LightGreen);
                            break;
                    }
                };

                y += b.Height.Pixels;
                panel.Append(b);
                
            }

        }

        public void ResetSlide()
        {
            t = 0f;
            Closing = false;
            panel?.Top.Set(-panel.Height.Pixels, 0f);
            respecConfirmTimer = 0;
        }

        private static float EaseInOut(float x) => x * x * (3f - 2f * x);

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (respecConfirmTimer > 0) respecConfirmTimer--;
            float step = (float)gameTime.ElapsedGameTime.TotalSeconds / Duration;
            t = MathHelper.Clamp(t + (Closing ? -step : step), 0f, 1f);

            float h = panel.Height.Pixels;
            float restingTop = (Main.screenHeight - h) / 2f;
            panel.Top.Set(MathHelper.Lerp(-h, restingTop, EaseInOut(t)), 0f);
            panel.Recalculate();

            // Stop items from swinging when clicking on the panel
            if (!Closing && panel.ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;
        }
    }
    

   
   


}