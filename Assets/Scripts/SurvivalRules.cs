using System;

namespace SeeNone
{
    public enum Supply { Wood, Stone, Fiber, Fruit, Water, Flare, Scrap, Fuse, Key, Rope, Bandage }
    public enum BuildKind { Fire, Shelter, Wall, Platform, Collector, Garden }

    [Serializable]
    public sealed partial class SurvivalState
    {
        public const int CurrentVersion = 3;
        public int version = CurrentVersion;
        public float time;
        public float health = 100f;
        public float warmth = 85f;
        public float thirst = 95f;
        public float hunger = 95f;
        public int wood, stone, fiber, fruit, water, flare;
        public bool fireBuilt, shelterBuilt, crossed;
        public float fireX, fireZ, shelterX, shelterZ, shelterYaw;
        public float playerX, playerZ, playerYaw;
        public int[] collected = Array.Empty<int>();

        public int Amount(Supply supply)
        {
            switch (supply)
            {
                case Supply.Wood: return wood;
                case Supply.Stone: return stone;
                case Supply.Fiber: return fiber;
                case Supply.Fruit: return fruit;
                case Supply.Water: return water;
                case Supply.Flare: return flare;
                case Supply.Scrap: return scrap;
                case Supply.Fuse: return fuse;
                case Supply.Key: return key;
                case Supply.Rope: return rope;
                case Supply.Bandage: return bandage;
                default: throw new ArgumentOutOfRangeException(nameof(supply));
            }
        }

        public void Collect(Supply supply, int count)
        {
            switch (supply)
            {
                case Supply.Wood: wood += count; break;
                case Supply.Stone: stone += count; break;
                case Supply.Fiber: fiber += count; break;
                case Supply.Fruit: fruit += count; break;
                case Supply.Water: water += count; break;
                case Supply.Flare: flare += count; crossed = true; break;
                case Supply.Scrap: scrap += count; break;
                case Supply.Fuse: fuse += count; break;
                case Supply.Key: key += count; break;
                case Supply.Rope: rope += count; break;
                case Supply.Bandage: bandage += count; break;
                default: throw new ArgumentOutOfRangeException(nameof(supply));
            }
        }

        public bool Use(Supply supply)
        {
            if (supply == Supply.Water && water > 0 && thirst < 99f)
            {
                water--;
                thirst = Math.Min(thirst + 43f, 100f);
                return true;
            }
            if (supply == Supply.Fruit && fruit > 0 && hunger < 99f)
            {
                fruit--;
                hunger = Math.Min(hunger + 37f, 100f);
                return true;
            }

            return false;
        }
    }

    public static class SurvivalRules
    {
        public const float Dawn = 208f;
        public const float HighestWater = 2.35f;
        public const float DayLength = 288f;
        public const float DawnWindow = 48f;

        public static float Tide(float time)
        {
            return 1.34f + 1.01f * (float)Math.Cos((time + 12f) * Math.PI * 2d / 190d);
        }

        public static float Night(float time)
        {
            float phase = time % DayLength;
            float untilDawn = Math.Min((phase - 91f) / 25f, (Dawn - phase) / 27f);
            return Math.Clamp(untilDawn, 0f, 1f);
        }

        public static void Advance(SurvivalState state, float dt, bool swimming,
            bool nearFire, bool sheltered, bool sprinting, bool submerged)
        {
            state.time += dt;
            float night = Night(state.time);
            float staminaRate = sprinting ? -12f : swimming ? 1.4f : nearFire ? 21f : 14f;
            state.stamina = Math.Clamp(state.stamina + staminaRate * dt, 0f, 100f);
            if (state.stamina <= 6f)
                state.exhausted = true;
            else if (state.stamina >= 26f)
                state.exhausted = false;
            float waterChill = swimming ? 2.5f : 0f;
            float heat = nearFire ? 5f : sheltered ? 0.78f : 0.38f - 0.83f * night;
            state.warmth = Math.Clamp(state.warmth + (heat - waterChill) * dt, 0f, 100f);
            state.thirst = Math.Max(0f, state.thirst - (sprinting ? 0.25f : 0.12f) * dt);
            state.hunger = Math.Max(0f, state.hunger - (sprinting ? 0.19f : 0.09f) * dt);
            float damage = (state.warmth <= 0f ? 2.2f : 0f)
                + (state.thirst <= 0f ? 1.8f : 0f)
                + (state.hunger <= 0f ? 1.2f : 0f)
                + (submerged ? 5f : 0f);
            state.health = Math.Clamp(state.health - damage * dt, 0f, 100f);
        }

        public static bool IsDawn(float time)
        {
            float phase = time % DayLength;
            return phase >= Dawn && phase < Dawn + DawnWindow;
        }

        public static bool CanSignal(SurvivalState state)
        {
            return state.crossed && state.flare > 0 && state.fireBuilt && state.shelterBuilt
                && state.relayReady && IsDawn(state.time) && state.health > 0f && !state.completed;
        }
    }
}
