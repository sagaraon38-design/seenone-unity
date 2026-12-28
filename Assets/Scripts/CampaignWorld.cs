using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeeNone
{
    internal enum StationKind { CaveMouth, CaveExit, Spring, Outpost, Logbook, Relay, Shelter, Collector, Garden }
    
    internal sealed class IslandStation
    {
        public readonly StationKind Kind;
        public readonly Vector3 Target;
        public readonly CampPiece Piece;

        public IslandStation(StationKind kind, Vector3 target, CampPiece piece = null)
        {
            Kind = kind;
            Target = target;
            Piece = piece;
        }
    }

    internal sealed class HarvestTree
    {
        public readonly int Id;
        public readonly GameObject Model;
        public readonly Collider Collider;
        public GameObject Stump;
        public float Fall = -1f;
        public Quaternion Upright;
        public Vector3 Axis;
        public int Hits;

        public HarvestTree(int id, GameObject model, Collider collider)
        {
            Id = id;
            Model = model;
            Collider = collider;
            Upright = model.transform.rotation;
        }

        public void Reset(bool cut)
        {
            Hits = cut ? 3 : 0;
            Fall = -1f;
            Model.transform.rotation = Upright;
            Model.SetActive(!cut);
            Collider.enabled = !cut;
            if (Stump != null)
                Stump.SetActive(cut);
        }

        public void StartFall(Vector3 away)
        {
            away.y = 0f;
            Axis = Vector3.Cross(Vector3.up, away.normalized);
            Fall = 0f;
            Collider.enabled = false;
        }

        public bool Tick(float dt)
        {
            Fall += dt * 0.82f;
            Model.transform.rotation = Quaternion.AngleAxis(Mathf.SmoothStep(0f, 88f, Fall), Axis) * Upright;
            if (Fall < 1f)
                return true;
            Reset(true);
            return false;
        }
    }

    internal static class CampaignWorld
    {
        public static readonly Vector2 Mouth = new Vector2(-48f, -28f);
        public static readonly Vector2 Outpost = new Vector2(-23f, 42f);
        public static readonly Vector2 Spring = new Vector2(-69f, 15f);
        public static readonly Vector2 Relay = new Vector2(-35f, 13f);
        public static readonly Vector2 Clearing = new Vector2(-7f, -15f);
        public const float CaveFloor = -22f;
        private static readonly Vector2 Start = new Vector2(13f, -10f);
        private static readonly Vector2 Summit = new Vector2(-31f, 16f);
        
        private static readonly string[] Tunnels =
        {
            "#########",
            "#####...#",
            "###...#.#",
            "###.###.#",
            "#...#...#",
            "#.#...###",
            "#.#######",
            "#########"
        };

        public static Vector3 Cell(int x, int z) => new Vector3((x - 4) * 4f, CaveFloor, (6 - z) * 4f);
        public static Vector3 CaveSpawn => Cell(1, 6) + Vector3.forward * 0.55f;
        public static Vector3 CaveFuse => Cell(7, 1);
        public static Vector3 CaveRecord => Cell(3, 5);

        public static bool ClearArea(float x, float z)
        {
            var p = new Vector2(x, z);
            return (p - Mouth).sqrMagnitude < 39f || (p - Outpost).sqrMagnitude < 65f
                || (p - Spring).sqrMagnitude < 24f || (p - Relay).sqrMagnitude < 10f
                || (p - Clearing).sqrMagnitude < 64f || (p - Start).sqrMagnitude < 49f
                || (p - Summit).sqrMagnitude < 24f;
        }

        public static IEnumerable<Vector2Int> Walkable()
        {
            for (int z = 1; z < Tunnels.Length - 1; z++)
                for (int x = 1; x < Tunnels[z].Length - 1; x++)
                    if (Open(x, z))
                        yield return new Vector2Int(x, z);
        }

        public static bool Open(int x, int z) => Tunnels[z][x] == '.';
        
        public static bool InCave(float x, float z)
        {
            int column = Mathf.RoundToInt(x / 4f) + 4;
            int row = 6 - Mathf.RoundToInt(z / 4f);
            return row > 0 && row < Tunnels.Length - 1 && column > 0 && column < Tunnels[row].Length - 1
                && Open(column, row);
        }
    }
}
