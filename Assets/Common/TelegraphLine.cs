using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Assets.Common
{
    public class TelegraphLine
    {
        public Vector2 Start;
        public Vector2 End;
        public Color Color = new Color(255, 70, 60, 0);
        public float Width = 3f;
        public bool Dashed = true;
        public int Duration;
        public int Age;

        public Func<Vector2> StartFollow;
        public Func<Vector2> EndFollow;

        private const int FadeIn = 8;
        private const int FadeOut = 10;
        public int LockAfter = -1;
        public bool Dead => Age >= Duration;

        public float Alpha =>
            MathHelper.Clamp(Age / (float)FadeIn, 0f, 1f) *
            MathHelper.Clamp((Duration - Age) / (float)FadeOut, 0f, 1f);

        public void Kill() => Duration = Math.Min(Duration, Age + FadeOut);

        public void Lock()
        {
            if (StartFollow != null)
            {
                Vector2 offset = End - Start;
                Func<Vector2> follow = StartFollow;
                EndFollow = () => follow() + offset;
            }
            else
            {
                EndFollow = null;
            }
        }
    }

    public class TelegraphSystem : ModSystem
    {
        private static readonly List<TelegraphLine> lines = new();

        public static TelegraphLine Create(Vector2 start, Vector2 end, int duration, Color? color = null, float width = 3f)
        {
            var line = new TelegraphLine
            {
                Start = start,
                End = end,
                Duration = duration,
                Width = width
            };
            if (color.HasValue) line.Color = color.Value;

            if (!Main.dedServ)
                lines.Add(line);
            return line;
        }

        public static TelegraphLine Follow(Func<Vector2> start, Func<Vector2> end, int duration, Color? color = null, float width = 3f, int lockAfter = -1)
        {
            var line = Create(start(), end(), duration, color, width);
            line.StartFollow = start;
            line.EndFollow = end;
            line.LockAfter = lockAfter;
            return line;
        }

        public static Vector2 RayToTile(Vector2 start, Vector2 dir, float maxLength)
        {
            dir = dir.SafeNormalize(Vector2.UnitX);
            Vector2 pos = start;
            for (float d = 0; d < maxLength; d += 8f)
            {
                pos = start + dir * d;
                if (Collision.SolidCollision(pos, 1, 1))
                    return pos;
            }
            return start + dir * maxLength;
        }

        public override void PostUpdateEverything()
        {
            if (Main.dedServ) return;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i];
                if (l.StartFollow != null) l.Start = l.StartFollow();
                if (l.EndFollow != null) l.End = l.EndFollow();

                l.Age++;
                if (l.LockAfter >= 0 && l.Age == l.LockAfter)
                    l.Lock();
                if (l.Dead)
                    lines.RemoveAt(i);
               
            }
        }

        public override void OnWorldUnload() => lines.Clear();

        public override void PostDrawTiles()
        {
            if (lines.Count == 0) return;

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

            Texture2D px = TextureAssets.MagicPixel.Value;
            Rectangle src = new Rectangle(0, 0, 1, 1);
            Texture2D glow = TextureAssets.Extra[ExtrasID.SharpTears].Value;

            foreach (var line in lines)
            {
                float alpha = line.Alpha;
                if (alpha <= 0f) continue;

                Vector2 delta = line.End - line.Start;
                float len = delta.Length();
                if (len < 1f) continue;

                Vector2 dir = delta / len;
                float rot = delta.ToRotation();
                Color c = line.Color * alpha;
                Vector2 origin = new Vector2(0f, 0.5f);

                if (!line.Dashed)
                {
                    Main.spriteBatch.Draw(px, line.Start - Main.screenPosition, src, c, rot, origin,
                        new Vector2(len, line.Width), SpriteEffects.None, 0f);
                }
                else
                {
                    const float dash = 14f;
                    const float gap = 10f;
                    const float period = dash + gap;
                    float phase = (line.Age * 0.8f) % period;   // dashes march toward the end

                    for (float s = phase - period; s < len; s += period)
                    {
                        float a0 = MathF.Max(s, 0f);
                        float a1 = MathF.Min(s + dash, len);
                        if (a1 <= a0) continue;

                        Main.spriteBatch.Draw(px, line.Start + dir * a0 - Main.screenPosition, src, c, rot, origin,
                            new Vector2(a1 - a0, line.Width), SpriteEffects.None, 0f);
                    }
                }

                // endpoint glows: small at the start, larger and pulsing at the end
                float pulse = 1f + 0.15f * MathF.Sin(line.Age * 0.2f);
                DrawGlow(glow, line.Start - Main.screenPosition, 18f, c);
                DrawGlow(glow, line.End - Main.screenPosition, 34f * pulse, c);
            }

            Main.spriteBatch.End();
        }

        private static void DrawGlow(Texture2D glow, Vector2 pos, float sizePixels, Color color)
        {
            float scale = sizePixels / glow.Width;
            Main.spriteBatch.Draw(glow, pos, null, color, 0f, glow.Size() * 0.5f, scale, SpriteEffects.None, 0f);
        }
    }
}