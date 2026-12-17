using Microsoft.Xna.Framework;
using ReConquest.Assets.Common;
using SubworldLibrary;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Assets.Common.Helpers;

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
        protected override Point TriggerTile => new Point(421, 436);
        protected override int TriggerWidth => 5;
        protected override int TriggerHeight => 2;
        protected override void OnStepOn()
        {

            Main.NewText("Worked.", Color.Orange);

            TileBarrierSystem.RequestSpawn("EntranceGate");
            TileBarrierSystem.RequestSpawn("EntranceGate2");
           
        StartArena();
        }

        private static readonly Point ArenaCenterTile = new Point(421, 436);
        private const int ArenaWidthTiles = 40;
        private const int ArenaHeightTiles = 2;

        private static void StartArena()
        {
            var arena = ModContent.GetInstance<ArenaSystem>();

            if (TempleFlags.ArenaTriggered || arena == null || arena.Active)
                return;
            TempleFlags.ArenaTriggered = true;

            var info = new ArenaSpawnInfo(new List<int[]>(), 0);
            info.Enemies.Add(new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye });
            info.Enemies.Add(new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye });
            info.Enemies.Add(new int[] { NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye, NPCID.DemonEye });

            Vector2 center = ArenaCenterTile.ToWorldCoordinates();

            Vector2[] spawners =
            {
                center + new Vector2(-8, 0) * 16,
                center + new Vector2(8, 0) * 16,
                center
            };

            arena.RequestActivate(center, info, spawners, ArenaWidthTiles * 16, ArenaHeightTiles * 16, cameraFocus: new Point(420, 437).ToWorldCoordinates());
        }
    }

    public static class TempleFlags
    {
        public static bool GateOpen;
        public static bool ArenaTriggered;
        public static bool FirstArenaDone;
    }
    public class TempleProgress : ModSystem
    {
        public override void Load() => ArenaSystem.ArenaEnded += OnArenaEnded;
        public override void Unload() => ArenaSystem.ArenaEnded -= OnArenaEnded;

        private static void OnArenaEnded(bool completed)
        {
            if (!SubworldSystem.IsActive<DesertTemple>())
                return;

            if (completed)
            {
                TempleFlags.FirstArenaDone = true;
                return;
            }

            // The arena ended without being cleared (everyone died, or it timed out):
            // let the trigger start it again, and open the gates that locked the player in.
            TempleFlags.ArenaTriggered = false;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                TileBarrierSystem.ResetAll();
        }
    }
    public class TileBarrier
    {
        public readonly string Name;
        public readonly Rectangle Area;      
        public readonly ushort TileType;
        public readonly Func<bool> OpenWhen; 
        public readonly bool StartRaised;  

        internal bool Raised;
        internal bool Open;
        internal readonly List<Point> Placed = new List<Point>();

        public TileBarrier(string name, Rectangle area, ushort tileType, Func<bool> openWhen, bool startRaised = true)
        {
            Name = name;
            Area = area;
            TileType = tileType;
            OpenWhen = openWhen;
            StartRaised = startRaised;
        }
    }

    public class TileBarrierSystem : ModSystem
    {
        private static readonly List<TileBarrier> Barriers = new List<TileBarrier>
        {
            new TileBarrier("EntranceGate",  new Rectangle(418, 409, 8, 1), TileID.GrayBrick, () => TempleFlags.FirstArenaDone, startRaised: false),
            new TileBarrier("EntranceGate2", new Rectangle(447, 436, 1, 6), TileID.GrayBrick, () => TempleFlags.FirstArenaDone, startRaised: false)
        };

        private static readonly HashSet<long> Protected = new HashSet<long>();
        private static bool initialized;

        private static long Key(int x, int y) => ((long)x << 32) | (uint)y;

        public static bool IsBarrierTile(int x, int y) => Protected.Contains(Key(x, y));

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
        // Puts every barrier back to its starting state so the arena can be triggered again.
        public static void ResetAll()
        {
            foreach (TileBarrier b in Barriers)
            {
                if (!b.Raised || b.Open)
                    continue;   // not raised right now, nothing to undo

                Lower(b);          // removes the tiles and syncs them
                b.Raised = false;  // so Spawn() is allowed to raise it again
                b.Open = false;

                if (b.StartRaised)
                    Raise(b);      // permanent barriers go straight back up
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

        public override void OnWorldUnload()
        {
            initialized = false;
            Protected.Clear();
            TempleFlags.ArenaTriggered = false;
            TempleFlags.FirstArenaDone = false;
            foreach (TileBarrier b in Barriers)
            {
                b.Raised = false;
                b.Open = false;
                b.Placed.Clear();
            }
        }

        public override void PreUpdateWorld()
        {
            if (!SubworldSystem.IsActive<DesertTemple>())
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

            if (Main.GameUpdateCount % 20 != 0)
                return;

            foreach (TileBarrier b in Barriers)
            {
                if (b.Raised && !b.Open && b.OpenWhen())
                    Lower(b);
            }
        }

        private static void Raise(TileBarrier b)
        {
            b.Raised = true;
            b.Placed.Clear();

            for (int x = b.Area.Left; x < b.Area.Right; x++)
                for (int y = b.Area.Top; y < b.Area.Bottom; y++)
                {
                    if (!WorldGen.InWorld(x, y, 10))
                        continue;

                    Tile t = Main.tile[x, y];
                    if (t.HasTile)
                        continue;

                    t.HasTile = true;
                    t.TileType = b.TileType;
                    WorldGen.SquareTileFrame(x, y, true);

                    b.Placed.Add(new Point(x, y));
                    Protected.Add(Key(x, y));
                }

            Sync(b);
        }

        private static void Lower(TileBarrier b)
        {
            b.Open = true;

            foreach (Point p in b.Placed)
                Protected.Remove(Key(p.X, p.Y));

            foreach (Point p in b.Placed)
                WorldGen.KillTile(p.X, p.Y, false, false, true);

            b.Placed.Clear();
            Sync(b);
        }

        private static void Sync(TileBarrier b)
        {
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendTileSquare(-1, b.Area.X, b.Area.Y, b.Area.Width, b.Area.Height);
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
