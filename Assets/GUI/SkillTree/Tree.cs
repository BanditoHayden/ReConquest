using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.UI.Elements;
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
            SkillTreeBG = new UIImage(ModContent.Request<Texture2D>("ReConquest/Assets/GUI/SkillTree/SkillTree"));
            SetRectangle(SkillTreeBG, left: 320, top: 0f, width: 980f, height: 960f);
            Append(SkillTreeElement);
            SkillTreeElement.Append(SkillTreeElement);


            Asset<Texture2D> CloseUIButton = ModContent.Request<Texture2D>("ReConquest/Assets/GUI/SkillTree/Close");
            Button playButton = new Button(CloseUIButton, "Button0");
            SetRectangle(playButton, left: 399f, top: 77f, width: 84f, height: 84f);
            playButton.OnLeftClick += new MouseEvent(playbutton_OnClick);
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
            if (SkillTreeOpen != true)
                return;

        }
        private void playbutton_OnClick(UIMouseEvent evt, UIElement listeningElement)
        {
            SkillTreeOpen = false;
        }
    }
    class TreeUi : ModSystem
    {
        private UserInterface TreeInterface;
        internal Tree Tree;
        public override void Load()
        {
            if (!Main.dedServ)
            {
                Tree = new();
                TreeInterface = new();
                TreeInterface.SetState(Tree);
            }
        }
        public override void UpdateUI(GameTime gameTime)
        {
            Tree?.Update(gameTime);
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
        }
    }
    public class TreePlayer : ModPlayer
    {
        /// Visual
        public static bool disableBlur;
        public float gaussianBlurProgress;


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
}
