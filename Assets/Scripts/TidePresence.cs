using UnityEngine;
using UnityEngine.Rendering;

namespace SeeNone
{
    internal sealed class TidePresence
    {
        private readonly Transform wake;
        private readonly Material material;
        private readonly AudioSource sound;
        private Vector2 position;
        private float attention;
        private bool alerted;

        public TidePresence(Transform root, Mesh surface)
        {
            material = new Material(Resources.Load<Shader>("WaterWake"));
            var renderer = IslandMeshes.CreateRenderer("Suda beliren iz", root, surface, material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            wake = renderer.transform;

            sound = renderer.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0.63f;
            sound.rolloffMode = AudioRolloffMode.Linear;
            sound.minDistance = 2f;
            sound.maxDistance = 23f;
            sound.clip = Resources.Load<AudioClip>("Audio/Wake");
            Reset();
        }

        public void Reset()
        {
            alerted = false;
            attention = 0f;
            position = new Vector2(47f, 9f);
            sound.Stop();
            wake.gameObject.SetActive(false);
        }

        public float Tick(Vector3 traveler, bool swimming, bool sprinting, bool nearFire,
            float time, float night, float tide, float dt, IslandTerrain terrain, out bool warning)
        {
            warning = false;
            float distanceAboveWater = traveler.y - tide;
            bool vulnerable = night > 0.49f && distanceAboveWater < 1.13f && !nearFire;
            var target = new Vector2(traveler.x, traveler.z);
            if (!vulnerable)
            {
                attention = Mathf.Max(0f, attention - dt * 0.55f);
                if (alerted && attention <= 0f)
                    Reset();
            }
            else
            {
                attention = Mathf.Min(1f, attention + dt * (swimming || sprinting ? 0.28f : 0.12f));
                if (!alerted && attention >= 0.53f)
                {
                    position = target + new Vector2(6.8f, Mathf.Sin(time * 0.2f) * 5f + 3.5f);
                    alerted = true;
                    wake.gameObject.SetActive(true);
                    warning = true;
                    if (sound.clip != null)
                        sound.Play();
                }
            }
            if (!alerted)
                return 0f;

            if (vulnerable && swimming)
                position = Vector2.MoveTowards(position, target, (1.05f + attention * 0.82f) * dt);
            else
            {
                var orbit = new Vector2(Mathf.Cos(time * 0.28f), Mathf.Sin(time * 0.28f)) * 5.2f;
                position = Vector2.MoveTowards(position, target + orbit, 1.8f * dt);
            }

            wake.position = new Vector3(position.x, tide + 0.045f, position.y);
            wake.localScale = Vector3.one * (5.2f + 1.3f * Mathf.Sin(time * 1.45f));
            bool waterThere = terrain.At(position.x, position.y) < tide - 0.07f;
            float opacity = waterThere ? attention * 0.73f : 0f;
            material.SetColor("_Color", new Color(0.53f, 0.78f, 0.80f, opacity));
            return vulnerable && swimming && waterThere && Vector2.Distance(target, position) < 2.15f
                ? 13f * dt : 0f;
        }
    }
}
