using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Projectiles.Summoner;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ReConquest.Assets.GUI.SkillTree
{
    public class Tree : UIState
    {
        internal class Button : SoundlessButton
        {
            internal string IsHovering;
            public Button(Asset<Texture2D> texture, string hoverText) : base(texture)
            {
                IsHovering = hoverText;
            }
        }
        private UIElement SkillTreeElement;
        private UIImage SkillTreeBG;
        public static bool SkillTreeOpen = false;
        public static UIText text1 = new UIText("", 1, false);
        private void SetRectangle(UIElement uiElmt, float left, float top, float width, float height)
        {
            uiElmt.Left.Set(left, 0f);
            uiElmt.Top.Set(top, 0f);
            uiElmt.Width.Set(width, 0f);
            uiElmt.Height.Set(height, 0f);
        }
        public override void OnInitialize()
        {
            SkillTreeElement = new UIElement();
            SetRectangle(SkillTreeElement, left: 320f, top: 0f, width: 1300f, height: 960f);
            Append(SkillTreeElement);

            SkillTreeBG = new UIImage(ModContent.Request<Texture2D>("ReConquest/Assets/GUI/SkillTree/SkillTree"));
            SetRectangle(SkillTreeBG, left: 0f, top: 0f, width: 980f, height: 960f);
            SkillTreeElement.Append(SkillTreeBG);      // was Append(SkillTreeBG)

            Asset<Texture2D> CloseUIButton = ModContent.Request<Texture2D>("ReConquest/Assets/GUI/SkillTree/Close");
            Button playButton = new Button(CloseUIButton, "Button0");
            SetRectangle(playButton, left: 399f, top: 77f, width: 84f, height: 84f);
            playButton.OnLeftClick += new MouseEvent(playbutton_OnClick);
            SkillTreeElement.Append(playButton);     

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
            base.Update(gameTime);
        }
        private void playbutton_OnClick(UIMouseEvent evt, UIElement listeningElement)
        {
            SkillTreeOpen = false;
        }
    }

    class TreeUi : ModSystem
    {
        private UserInterface TreeInterface;
        private UserInterface ui;
        private SlideInState state;
        private GameTime lastUpdate;
        internal Tree Tree;
        public static ModKeybind ToggleTreeKey { get; private set; }
        public static ModKeybind testui { get; private set; }
        public override void Load()
        {
            ToggleTreeKey = KeybindLoader.RegisterKeybind(Mod, "ToggleSkillTree", "K");
            testui = KeybindLoader.RegisterKeybind(Mod, "test", "N");

            if (Main.dedServ) return;

            Tree = new();
            TreeInterface = new();
            TreeInterface.SetState(Tree);

            state = new SlideInState();   // assign the FIELD, no "var"
            state.Activate();
            ui = new UserInterface();     // starts hidden, the hotkey will SetState
        }
        public override void Unload()
        {
            ToggleTreeKey = null;
            testui = null;
            ui = null;
            state = null;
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
                Tree?.Update(gameTime);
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
                        TreeInterface.Draw(Main.spriteBatch, new GameTime());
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
    public class SlideInState : UIState
    {
        private UIElement panel;
        private UIImage background;
        private SoundlessButton button;
       

        private const float Duration = 0.45f;
        private float t;
        public bool Closing;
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
            const int PerColumn = 4;   // how many buttons per column
            float y = 0f;

            for (int i = 0; i < icons.Length; i++)
            {
                string name = icons[i]; // local copy so each lambda captures its own value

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
                            Main.NewText("Melee pressed!");
                            break;

                        case "ranged":
                            Main.NewText("Ranged pressed!");
                            break;

                        case "summoner":
                            Main.NewText("Summoner pressed!");
                            break;

                        case "magic":
                            Main.NewText("Magic pressed!");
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
                            Main.NewText("Utility pressed!"); 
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
        }

        private static float EaseInOut(float x) => x * x * (3f - 2f * x);

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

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
    public class TreePlayer : ModPlayer
    {
        public static bool disableBlur;
        public float gaussianBlurProgress;
        public bool SummonerMines;
        public bool StarlashMines;
        public int starlashCooldown;
        public override void ResetEffects()
        {
            StarlashMines = false;
            if (starlashCooldown > 0) starlashCooldown--;
        }
        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (TreeUi.ToggleTreeKey.JustPressed)
                Tree.SkillTreeOpen = !Tree.SkillTreeOpen;
            if (TreeUi.testui.JustPressed)
                ModContent.GetInstance<TreeUi>().ToggleSlideUI();
        }
        public override void PreUpdate()
        {
            GaussianBlur();
            if (Tree.SkillTreeOpen == true)
            {
                gaussianBlurProgress += 0.2f;
            }
        }
        private void GaussianBlur()
        {
            if (disableBlur)
            {
                if (Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
                {
                    Filters.Scene.Deactivate("GaussianBlur");

                }
                return;
            }
            gaussianBlurProgress -= 0.1f;
            if (Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
            {
                Filters.Scene["GaussianBlur"].GetShader().UseColor((float)(gaussianBlurProgress), 1, 1);

            }

            if (gaussianBlurProgress > 0f)
            {
                if (!Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
                {
                    Filters.Scene.Activate("GaussianBlur").GetShader().UseColor(1, 1, 1);

                }
            }
            else if (gaussianBlurProgress <= 0f)
            {
                if (Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
                {
                    Filters.Scene.Deactivate("GaussianBlur");

                }
            }
            gaussianBlurProgress = MathHelper.Clamp(gaussianBlurProgress, 0f, 1f);
        }
    }

    public class TreeNPC : GlobalNPC
    {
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
    public class TreeProjectile : GlobalProjectile
    {
        public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (projectile.owner != Main.myPlayer) return;

            var sp = Main.player[projectile.owner].GetModPlayer<TreePlayer>();

            if (sp.StarlashMines
                && sp.starlashCooldown <= 0
                && (projectile.minion || ProjectileID.Sets.MinionShot[projectile.type])
                && !ProjectileID.Sets.IsAWhip[projectile.type]
                && projectile.type != ModContent.ProjectileType<EchoingStarlashMine>()
                && target.GetGlobalNPC<TreeNPC>().whipTagTime > 0)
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


}