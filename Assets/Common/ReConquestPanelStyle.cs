using System;
using Daybreak.Common.Features.ModPanel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;

namespace ReConquest.Assets.Common
{
    [Autoload(Side = ModSide.Client)]
    public class ReConquestPanelStyle : ModPanelStyle
    {
        private const string EyeTexturePath = "ReConquest/Assets/Textures/EyeBeam";

        private static readonly Color GoldAdditive = new Color(255, 205, 120, 0);

        private static Asset<Texture2D> eyeAsset;

        private sealed class EyeIcon : UIImage
        {
            private float hover;

            public EyeIcon() : base(TextureAssets.MagicPixel.Value)
            {
                OverrideSamplerState = SamplerState.PointClamp;
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                eyeAsset ??= ModContent.Request<Texture2D>(EyeTexturePath);
                Texture2D texture = eyeAsset.Value;

                CalculatedStyle dims = GetDimensions();
                bool hovered = Parent != null && Parent.IsMouseHovering;
                hover = MathHelper.Lerp(hover, hovered ? 1f : 0f, 0.15f);

                float time = Main.GlobalTimeWrappedHourly;
                float fit = Math.Min(dims.Width, dims.Height) / texture.Width;
                float scale = fit * (1f + 0.12f * hover + 0.03f * MathF.Sin(time * 2f));
                float rotation = time * (0.25f + 0.5f * hover);

                Vector2 center = dims.Center();
                Vector2 origin = texture.Size() / 2f;

                spriteBatch.Draw(texture, center, null, GoldAdditive * (0.35f + 0.45f * hover), -rotation * 0.7f, origin, scale * 1.18f, SpriteEffects.None, 0f);
                spriteBatch.Draw(texture, center, null, Color.White, rotation, origin, scale, SpriteEffects.None, 0f);
            }
        }

        public override void Unload()
        {
            eyeAsset = null;
            base.Unload();
        }

        public override UIImage ModifyModIcon(UIPanel element, UIImage modIcon, ref int modIconAdjust)
        {
            return new EyeIcon
            {
                Left = modIcon.Left,
                Top = modIcon.Top,
                Width = modIcon.Width,
                Height = modIcon.Height,
            };
        }
    }
}
