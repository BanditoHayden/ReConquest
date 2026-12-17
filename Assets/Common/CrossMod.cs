using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.ModLoader;

namespace ReConquest.Assets.Common
{
    public class FancyBossIntrosCompat : ModSystem
    {
        private const string PackName = "AnubisPack";

        private const string ShaderPath = "Assets/Shaders/Golden";   
        private const string GoldenBarPath = "Assets/Textures/Golden";

        public override void PostSetupContent()
        {
            if (!ModLoader.TryGetMod("FancyBossIntros", out Mod fbi))
                return;

            byte[] fontBytes = Mod.GetFileBytes("Assets/Fonts/Cinzel.ttf");
            fbi.Call("RegisterFont", Mod.Name, "Cinzel", fontBytes);

            Asset<Texture2D> goldenBar = Mod.Assets.Request<Texture2D>(GoldenBarPath, AssetRequestMode.ImmediateLoad);
            fbi.Call("RegisterTexture", Mod.Name, "GoldenBar", goldenBar);

            Asset<Effect> golden = Mod.Assets.Request<Effect>(ShaderPath, AssetRequestMode.ImmediateLoad);
            fbi.Call("RegisterTextShader", Mod.Name, "Golden", golden, "Pass0");

            fbi.Call("RegisterPack", Mod.Name, PackName,
                "Anubis Intros", "Intro for Anubis.");

            byte[] introJson = Mod.GetFileBytes("Assets/Intros/AnubisIntro.json");
            fbi.Call("RegisterIntro", Mod.Name, introJson, PackName);

#if DEBUG
            fbi.Call("HotReloadShaders", Mod.Name);
#endif

        }
    }
}
