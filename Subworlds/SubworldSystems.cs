using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Assets.Common;
using SubworldLibrary;
using System;
using System.IO;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Assets.Common.Helpers;
using ReConquest.NPCs;
using ReConquest.NPCs.Bosses.Anubis;
using ReConquest.NPCs.Bosses.FinalAnubis;

namespace ReConquest.Subworlds
{
    internal class SubworldSystems : ModSystem
    {
        public override void PreUpdateWorld()
        {
            if (!SubworldSystem.IsActive<DesertTemple>())
                return;
            Main.dayTime = false;
            Main.time = 16200;

            Wiring.UpdateMech();

            TileEntity.UpdateStart();
            foreach (TileEntity te in TileEntity.ByID.Values)
                te.Update();
            TileEntity.UpdateEnd();

            if (++Liquid.skipCount > 1)
            {
                Liquid.UpdateLiquid();
                Liquid.skipCount = 0;
            }

            for (int n = 0; n < 20; n++)
            {
                int i = Main.rand.Next(10, Main.maxTilesX - 10);
                int j = Main.rand.Next(10, Main.maxTilesY - 10);
                TileLoader.GetTile(Main.tile[i, j].TileType)?.RandomUpdate(i, j);
            }
        }
    }
  
    public class TempleMessageTrigger : TileTriggerPlayer
    {
        protected override Point TriggerTile => new Point(409, 420);
        protected override int TriggerWidth => 40;
        protected override int TriggerHeight => 20;

        private static readonly int[][] Waves =
        {
            new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye },
            new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye },
            new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye }
        };

        protected override void OnStepOn()
        {
            Main.NewText("Worked.", Color.Orange);

            TileBarrierSystem.RequestSpawn("EntranceGate");
            TileBarrierSystem.RequestSpawn("EntranceGate2");
            TempleArenaStarter.Start(1, new Point(421, 436), 40, 2, new Point(420, 437), Waves);
        }
    }

    public class TempleSecondArenaTrigger : TileTriggerPlayer
    {
        protected override Point TriggerTile => new Point(519, 417);
        protected override int TriggerWidth => 55;
        protected override int TriggerHeight => 20;

        private static readonly int[][] Waves =
        {
            new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye },
            new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye },
            new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye }
        };

        protected override void OnStepOn()
        {
            TileBarrierSystem.RequestSpawn("SecondArenaGateLeft");
            TileBarrierSystem.RequestSpawn("SecondArenaGateRight");
            TempleArenaStarter.Start(2, new Point(536, 434), 40, 2, new Point(536, 435), Waves);
        }
    }

    public static class TempleArenaStarter
    {
        public static void Start(int arenaNumber, Point centerTile, int widthTiles, int heightTiles, Point cameraTile, int[][] waves)
        {
            var arena = ModContent.GetInstance<ArenaSystem>();

            if (TempleFlags.IsTriggered(arenaNumber) || arena == null || arena.Active)
                return;
            TempleFlags.SetTriggered(arenaNumber, true);
            TempleFlags.ActiveArena = arenaNumber;

            var info = new ArenaSpawnInfo(new List<int[]>(waves), 0);

            Vector2 center = centerTile.ToWorldCoordinates();

            Vector2[] spawners =
            {
                center + new Vector2(-8, 0) * 16,
                center + new Vector2(8, 0) * 16,
                center
            };

            arena.RequestActivate(center, info, spawners, widthTiles * 16, heightTiles * 16, cameraFocus: cameraTile.ToWorldCoordinates());
        }
    }

    public class TempleThirdArenaTrigger : TileTriggerPlayer
    {
        protected override Point TriggerTile => new Point(644, 575);
        protected override int TriggerWidth => 50;
        protected override int TriggerHeight => 40;

        private static readonly int[][] Waves =
        {
            new int[] {ModContent.NPCType<Beholder>()}
        };

        protected override void OnStepOn()
        {
            TileBarrierSystem.RequestSpawn("ThirdArenaGateTop");
            TileBarrierSystem.RequestSpawn("ThirdArenaGateBottom");
            TempleArenaStarter.Start(3, new Point(654, 576), 40, 2, new Point(654, 577), Waves);
        }
    }

    public class TempleFourthArenaTrigger : TileTriggerPlayer
    {
        protected override Point TriggerTile => new Point(406, 553);
        protected override int TriggerWidth => 45;
        protected override int TriggerHeight => 30;

        private static readonly int[][] Waves =
        {
            new int[] { ModContent.NPCType<FinalAnubis>()}
        };

        protected override void OnStepOn()
        {
            TileBarrierSystem.RequestSpawn("FourthArenaGate");
            TempleArenaStarter.Start(4, new Point(418, 567), 40, 2, new Point(418, 568), Waves);
        }
    }

    public static class TempleFlags
    {
        public static bool GateOpen;
        public static bool ArenaTriggered;
        public static bool FirstArenaDone;
        public static bool SecondArenaTriggered;
        public static bool SecondArenaDone;
        public static bool ThirdArenaTriggered;
        public static bool ThirdArenaDone;
        public static bool FourthArenaTriggered;
        public static bool FourthArenaDone;
        public static int ActiveArena;

        public static int ClearedCount
        {
            get
            {
                int count = 0;
                if (FirstArenaDone) count++;
                if (SecondArenaDone) count++;
                if (ThirdArenaDone) count++;
                if (FourthArenaDone) count++;
                return count;
            }
        }

        public static bool IsTriggered(int arena)
        {
            switch (arena)
            {
                case 2: return SecondArenaTriggered;
                case 3: return ThirdArenaTriggered;
                case 4: return FourthArenaTriggered;
                default: return ArenaTriggered;
            }
        }

        public static void SetTriggered(int arena, bool value)
        {
            switch (arena)
            {
                case 2: SecondArenaTriggered = value; break;
                case 3: ThirdArenaTriggered = value; break;
                case 4: FourthArenaTriggered = value; break;
                default: ArenaTriggered = value; break;
            }
        }

        public static void MarkDone(int arena)
        {
            switch (arena)
            {
                case 2: SecondArenaDone = true; break;
                case 3: ThirdArenaDone = true; break;
                case 4: FourthArenaDone = true; break;
                default: FirstArenaDone = true; break;
            }
        }
    }
    public class TempleProgress : ModSystem
    {
        public override void Load() => ArenaSystem.ArenaEnded += OnArenaEnded;
        public override void Unload() => ArenaSystem.ArenaEnded -= OnArenaEnded;

        private static void OnArenaEnded(bool completed)
        {
            if (!SubworldSystem.IsActive<DesertTemple>())
                return;

            int which = TempleFlags.ActiveArena;
            if (which == 0)
            {
                if (TileBarrierSystem.IsRaised("FourthArenaGate"))
                    which = 4;
                else if (TileBarrierSystem.IsRaised("ThirdArenaGateTop"))
                    which = 3;
                else if (TileBarrierSystem.IsRaised("SecondArenaGateLeft"))
                    which = 2;
                else
                    which = 1;
            }
            TempleFlags.ActiveArena = 0;

            if (completed)
            {
                TempleFlags.MarkDone(which);
                return;
            }

            TempleFlags.SetTriggered(which, false);

            if (Main.netMode != NetmodeID.MultiplayerClient)
                TileBarrierSystem.ResetAll();
        }
    }
    public class TempleCheckpoints : ModSystem
    {
        private static readonly Point[] Checkpoints =
        {
            Point.Zero,
            new Point(452, 434),
            new Point(594, 434),
            new Point(659, 594),
            new Point(395, 550)
        };

        private static Point defaultSpawn;
        private static bool captured;
        private static int applied = -1;

        public override void OnWorldUnload()
        {
            captured = false;
            applied = -1;
        }

        public override void PostUpdateWorld()
        {
            if (!SubworldSystem.IsActive<DesertTemple>() || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (!captured)
            {
                defaultSpawn = new Point(Main.spawnTileX, Main.spawnTileY);
                captured = true;
            }

            int cleared = TempleFlags.ClearedCount;
            if (cleared == applied)
                return;
            applied = cleared;

            Point spawn = cleared <= 0 ? defaultSpawn : Checkpoints[Math.Min(cleared, Checkpoints.Length - 1)];
            Main.spawnTileX = spawn.X;
            Main.spawnTileY = spawn.Y;

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.WorldData);
        }
    }

    public class TileBarrier
    {
        public readonly string Name;
        public readonly Rectangle Area;
        public readonly Func<bool> OpenWhen;
        public readonly bool StartRaised;

        internal bool Raised;
        internal bool Open;

        public bool Active => Raised && !Open;

        public Rectangle WorldArea => new Rectangle(Area.X * 16, Area.Y * 16, Area.Width * 16, Area.Height * 16);

        public TileBarrier(string name, Rectangle area, Func<bool> openWhen, bool startRaised = true)
        {
            Name = name;
            Area = area;
            OpenWhen = openWhen;
            StartRaised = startRaised;
        }
    }

    public class TileBarrierSystem : ModSystem
    {
        public const byte PacketId = 20;

        private static readonly List<TileBarrier> Barriers = new List<TileBarrier>
        {
            new TileBarrier("EntranceGate",  new Rectangle(419, 402, 4, 1), () => TempleFlags.FirstArenaDone, startRaised: false),
            new TileBarrier("EntranceGate2", new Rectangle(447, 430, 1, 6), () => TempleFlags.FirstArenaDone, startRaised: false),
            new TileBarrier("SecondArenaGateLeft",  new Rectangle(506, 429, 1, 6), () => TempleFlags.SecondArenaDone, startRaised: false),
            new TileBarrier("SecondArenaGateRight", new Rectangle(566, 429, 1, 6), () => TempleFlags.SecondArenaDone, startRaised: false),
            new TileBarrier("ThirdArenaGateTop",    new Rectangle(654, 570, 10, 1), () => TempleFlags.ThirdArenaDone, startRaised: false),
            new TileBarrier("ThirdArenaGateBottom", new Rectangle(654, 604, 10, 1), () => TempleFlags.ThirdArenaDone, startRaised: false),
            new TileBarrier("FourthArenaGate",      new Rectangle(418, 511, 7, 1), () => TempleFlags.FourthArenaDone, startRaised: false)
        };

        private static bool initialized;

        public static bool IsBarrierTile(int x, int y) => false;

        public static IReadOnlyList<TileBarrier> All => Barriers;

        public static bool IsRaised(string name)
        {
            foreach (TileBarrier b in Barriers)
            {
                if (b.Name == name)
                    return b.Active;
            }
            return false;
        }

        public static void RequestSpawn(string name)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = ModContent.GetInstance<ReConquest>().GetPacket();
                packet.Write((byte)0);
                packet.Write(name);
                packet.Send();
            }
            else
            {
                Spawn(name);
            }
        }

        public static void ResetAll()
        {
            foreach (TileBarrier b in Barriers)
            {
                if (!b.Raised || b.Open)
                    continue;

                Lower(b);
                b.Raised = false;
                b.Open = false;

                if (b.StartRaised)
                    Raise(b);
            }
        }

        public static void Spawn(string name)
        {
            foreach (TileBarrier b in Barriers)
            {
                if (b.Name == name && !b.Raised && !b.Open)
                    Raise(b);
            }
        }

        public static void ReceiveState(BinaryReader reader)
        {
            string name = reader.ReadString();
            bool active = reader.ReadBoolean();

            foreach (TileBarrier b in Barriers)
            {
                if (b.Name != name)
                    continue;

                b.Raised = true;
                b.Open = !active;
            }
        }

        public override void OnWorldUnload()
        {
            initialized = false;
            TempleFlags.ArenaTriggered = false;
            TempleFlags.FirstArenaDone = false;
            TempleFlags.SecondArenaTriggered = false;
            TempleFlags.SecondArenaDone = false;
            TempleFlags.ThirdArenaTriggered = false;
            TempleFlags.ThirdArenaDone = false;
            TempleFlags.FourthArenaTriggered = false;
            TempleFlags.FourthArenaDone = false;
            TempleFlags.ActiveArena = 0;
            foreach (TileBarrier b in Barriers)
            {
                b.Raised = false;
                b.Open = false;
            }
        }

        public override void PreUpdateWorld()
        {
            if (!SubworldSystem.IsActive<DesertTemple>())
                return;

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (!initialized)
            {
                foreach (TileBarrier b in Barriers)
                {
                    if (b.StartRaised)
                        Raise(b);
                }
                initialized = true;
            }

            if (Main.netMode == NetmodeID.Server && Main.GameUpdateCount % 300 == 0)
            {
                foreach (TileBarrier b in Barriers)
                {
                    if (b.Raised)
                        Sync(b);
                }
            }

            if (Main.GameUpdateCount % 20 != 0)
                return;

            foreach (TileBarrier b in Barriers)
            {
                if (b.Raised && !b.Open && b.OpenWhen())
                    Lower(b);
            }
        }

        private const bool DrawBox = false;

        public override void PostDrawTiles()
        {
            if (!DrawBox || Main.dedServ || !SubworldSystem.IsActive<DesertTemple>())
                return;

            bool any = false;
            foreach (TileBarrier b in Barriers)
            {
                if (b.Active)
                    any = true;
            }
            if (!any)
                return;

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            float pulse = 0.6f + 0.4f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 6f);
            Color glow = new Color(255, 120, 40);

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);

            foreach (TileBarrier b in Barriers)
            {
                if (!b.Active)
                    continue;

                Rectangle world = b.WorldArea;
                Vector2 pos = world.Location.ToVector2() - Main.screenPosition;
                Rectangle box = new Rectangle((int)pos.X, (int)pos.Y, world.Width, world.Height);

                Main.spriteBatch.Draw(pixel, box, glow * (0.18f * pulse));
                Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, box.Width, 2), glow * pulse);
                Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Bottom - 2, box.Width, 2), glow * pulse);
                Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, 2, box.Height), glow * pulse);
                Main.spriteBatch.Draw(pixel, new Rectangle(box.Right - 2, box.Y, 2, box.Height), glow * pulse);
            }

            Main.spriteBatch.End();
        }

        private static void Raise(TileBarrier b)
        {
            b.Raised = true;
            b.Open = false;
            Sync(b);
        }

        private static void Lower(TileBarrier b)
        {
            b.Open = true;
            Sync(b);
        }

        private static void Sync(TileBarrier b)
        {
            if (Main.netMode != NetmodeID.Server)
                return;

            ModPacket packet = ModContent.GetInstance<ReConquest>().GetPacket();
            packet.Write(PacketId);
            packet.Write(b.Name);
            packet.Write(b.Active);
            packet.Send();
        }
    }

    public class BarrierPlayer : ModPlayer
    {
        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer || Player.dead || !SubworldSystem.IsActive<DesertTemple>())
                return;

            Vector2 oldCenter = Player.oldPosition + Player.Size / 2f;
            bool teleported = (Player.Center - oldCenter).LengthSquared() > 120f * 120f;

            foreach (TileBarrier b in TileBarrierSystem.All)
            {
                if (!b.Active)
                    continue;

                Rectangle wall = b.WorldArea;
                Rectangle hit = Player.getRect();
                Vector2 wallCenter = wall.Center.ToVector2();
                bool vertical = wall.Height >= wall.Width;

                bool crossed = false;
                if (!teleported)
                {
                    if (vertical)
                        crossed = (oldCenter.X < wallCenter.X) != (Player.Center.X < wallCenter.X) && hit.Bottom > wall.Top && hit.Top < wall.Bottom;
                    else
                        crossed = (oldCenter.Y < wallCenter.Y) != (Player.Center.Y < wallCenter.Y) && hit.Right > wall.Left && hit.Left < wall.Right;
                }

                if (!hit.Intersects(wall) && !crossed)
                    continue;

                if (vertical)
                {
                    Player.position.X = oldCenter.X < wallCenter.X ? wall.Left - Player.width : wall.Right;
                    Player.velocity.X = 0f;
                }
                else
                {
                    Player.position.Y = oldCenter.Y < wallCenter.Y ? wall.Top - Player.height : wall.Bottom;
                    Player.velocity.Y = 0f;
                }
            }
        }
    }
    public class BarrierNPC : GlobalNPC
    {
        public override void PostAI(NPC npc)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || !SubworldSystem.IsActive<DesertTemple>())
                return;

            foreach (TileBarrier b in TileBarrierSystem.All)
            {
                if (!b.Active)
                    continue;

                Rectangle wall = b.WorldArea;
                Rectangle next = new Rectangle((int)(npc.position.X + npc.velocity.X), (int)(npc.position.Y + npc.velocity.Y), npc.width, npc.height);
                if (!Rectangle.Union(npc.Hitbox, next).Intersects(wall))
                    continue;

                Vector2 wallCenter = wall.Center.ToVector2();

                if (wall.Height >= wall.Width)
                {
                    if (npc.Center.X < wallCenter.X)
                    {
                        npc.position.X = wall.Left - npc.width;
                        if (npc.velocity.X > 0f)
                            npc.velocity.X = 0f;
                    }
                    else
                    {
                        npc.position.X = wall.Right;
                        if (npc.velocity.X < 0f)
                            npc.velocity.X = 0f;
                    }
                }
                else
                {
                    if (npc.Center.Y < wallCenter.Y)
                    {
                        npc.position.Y = wall.Top - npc.height;
                        if (npc.velocity.Y > 0f)
                            npc.velocity.Y = 0f;
                    }
                    else
                    {
                        npc.position.Y = wall.Bottom;
                        if (npc.velocity.Y < 0f)
                            npc.velocity.Y = 0f;
                    }
                }
            }
        }
    }

    public class BarrierProjectile : GlobalProjectile
    {
        public override void PostAI(Projectile projectile)
        {
            if (!SubworldSystem.IsActive<DesertTemple>())
                return;

            if (projectile.minion || projectile.sentry || projectile.aiStyle == ProjAIStyleID.Spear || projectile.aiStyle == ProjAIStyleID.Yoyo || projectile.aiStyle == ProjAIStyleID.Hook || ProjectileID.Sets.IsAWhip[projectile.type])
                return;

            if (projectile.velocity.LengthSquared() < 2.25f)
                return;

            Vector2 start = projectile.Center;
            Vector2 end = start + projectile.velocity;

            foreach (TileBarrier b in TileBarrierSystem.All)
            {
                if (!b.Active)
                    continue;

                Rectangle wall = b.WorldArea;
                Vector2 wallPos = new Vector2(wall.X, wall.Y);
                Vector2 wallSize = new Vector2(wall.Width, wall.Height);

                if (projectile.Hitbox.Intersects(wall) || Collision.CheckAABBvLineCollision(wallPos, wallSize, start, end))
                {
                    projectile.Kill();
                    return;
                }
            }
        }
    }

    public class SubworldPlayer : ModPlayer
    {
        
    }
    public class SubworldTile : GlobalTile
    {
        public override bool CanKillTile(int i, int j, int type, ref bool blockDamaged)
        {
            if (SubworldSystem.AnyActive<ReConquest>())
            {
                return false;
            }
            else return base.CanKillTile(i, j, type, ref blockDamaged);

        }
        public override bool CanExplode(int i, int j, int type)
        {
            if (SubworldSystem.AnyActive<ReConquest>())
            {
                return false;
            }
            else return base.CanExplode(i, j, type);
        }
        public override bool CanPlace(int i, int j, int type)
        {
            if (SubworldSystem.AnyActive<ReConquest>())
            {
                return false;
            }
            else return base.CanPlace(i, j, type);
        }
    }
    public class SubworldNPC : GlobalNPC
    {
        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            if (SubworldSystem.IsActive<DesertTemple>())
            {
                pool.Clear();
            }
        }

        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            base.EditSpawnRate(player, ref spawnRate, ref maxSpawns);
        }
    }
}
