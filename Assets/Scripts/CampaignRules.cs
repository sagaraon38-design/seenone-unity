using System;
using System.Collections.Generic;

namespace SeeNone
{
    public enum CraftKind { Axe, Rope, Bandage, Lantern }

    [Serializable]
    public sealed class CampPiece
    {
        public BuildKind kind;
        public float x, z, yaw, readyAt;
    }

    public sealed partial class SurvivalState
    {
        public const int CampPieceLimit = 32;
        public const float CollectorInterval = 42f;
        public const float GardenInterval = 64f;
        public bool axe, lantern, inCave, relayReady, completed;
        public int scrap, fuse, key, rope, bandage;
        public float stamina = 100f;
        public bool exhausted;
        public float caveX, caveZ, caveYaw, checkpointTime, surfaceY;
        public int[] felled = Array.Empty<int>();
        public List<CampPiece> pieces = new List<CampPiece>();
        public bool savedHeight;
        public bool hasRested;

        public void Migrate()
        {
            if (version == 1)
                stamina = 100f;
            pieces ??= new List<CampPiece>();
            collected ??= Array.Empty<int>();
            felled ??= Array.Empty<int>();
            if (version < CurrentVersion && felled.Length > 0)
            {
                // In v2, cutting awarded the wood immediately.
                var savedPickups = new HashSet<int>(collected);
                foreach (int treeId in felled)
                    savedPickups.Add(TimberPickupId(treeId));
                collected = new int[savedPickups.Count];
                savedPickups.CopyTo(collected);
                Array.Sort(collected);
            }
            version = CurrentVersion;
        }

        internal static int TimberPickupId(int treeId) => -1 - treeId;

        public bool CanCraft(CraftKind kind)
        {
            switch (kind)
            {
                case CraftKind.Axe: return !axe && wood >= 2 && stone >= 2 && fiber >= 1;
                case CraftKind.Rope: return fiber >= 3;
                case CraftKind.Bandage: return fiber >= 2;
                case CraftKind.Lantern: return !lantern && scrap >= 2 && rope >= 1;
                default: return false;
            }
        }

        public bool Craft(CraftKind kind)
        {
            if (!CanCraft(kind))
                return false;
            switch (kind)
            {
                case CraftKind.Axe: wood -= 2; stone -= 2; fiber--; axe = true; break;
                case CraftKind.Rope: fiber -= 3; rope++; break;
                case CraftKind.Bandage: fiber -= 2; bandage++; break;
                case CraftKind.Lantern: scrap -= 2; rope--; lantern = true; break;
            }
            return true;
        }

        public bool Heal()
        {
            if (bandage == 0 || health >= 99f)
                return false;
            bandage--;
            health = Math.Min(100f, health + 38f);
            return true;
        }

        public bool CanBuild(BuildKind kind)
        {
            if (kind > BuildKind.Shelter && pieces.Count >= CampPieceLimit)
                return false;
            switch (kind)
            {
                case BuildKind.Fire: return !fireBuilt && wood >= 3 && stone >= 2;
                case BuildKind.Shelter: return !shelterBuilt && wood >= 5 && fiber >= 3;
                case BuildKind.Wall: return wood >= 4;
                case BuildKind.Platform: return wood >= 5 && rope >= 1;
                case BuildKind.Collector: return wood >= 3 && rope >= 1 && scrap >= 1;
                case BuildKind.Garden: return wood >= 3 && stone >= 2 && fruit >= 1;
                default: return false;
            }
        }

        public bool Build(BuildKind kind, float x, float z, float yaw = 0f)
        {
            if (!CanBuild(kind))
                return false;
            switch (kind)
            {
                case BuildKind.Fire:
                    wood -= 3; stone -= 2; fireBuilt = true; fireX = x; fireZ = z;
                    return true;
                case BuildKind.Shelter:
                    wood -= 5; fiber -= 3; shelterBuilt = true; shelterX = x; shelterZ = z; shelterYaw = yaw;
                    return true;
                case BuildKind.Wall: wood -= 4; break;
                case BuildKind.Platform: wood -= 5; rope--; break;
                case BuildKind.Collector: wood -= 3; rope--; scrap--; break;
                case BuildKind.Garden: wood -= 3; stone -= 2; fruit--; break;
            }
            float wait = kind == BuildKind.Collector ? CollectorInterval : kind == BuildKind.Garden ? GardenInterval : 0f;
            pieces.Add(new CampPiece { kind = kind, x = x, z = z, yaw = yaw, readyAt = time + wait });
            return true;
        }

        public bool Harvest(CampPiece piece)
        {
            if (piece.readyAt > time)
                return false;
            switch (piece.kind)
            {
                case BuildKind.Collector:
                    water += 2;
                    piece.readyAt = time + CollectorInterval;
                    return true;
                case BuildKind.Garden:
                    fruit += 3;
                    piece.readyAt = time + GardenInterval;
                    return true;
                default: return false;
            }
        }

        public bool RepairRelay()
        {
            if (relayReady || fuse <= 0 || key <= 0)
                return false;
            fuse--;
            relayReady = true;
            return true;
        }

        public bool Complete()
        {
            if (!SurvivalRules.CanSignal(this))
                return false;
            flare--;
            completed = true;
            return true;
        }
    }
}
