using System;

namespace SeeNone
{
    internal sealed class IslandHeight
    {
        private readonly FastNoiseLite broad = new FastNoiseLite(72631);
        private readonly FastNoiseLite detail = new FastNoiseLite(4289);

        public IslandHeight()
        {
            broad.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
            broad.SetFrequency(0.048f);
            broad.SetFractalType(FastNoiseLite.FractalType.FBm);
            broad.SetFractalOctaves(3);
            detail.SetFrequency(0.16f);
            detail.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        }

        public float ColorVariation(float x, float z) => broad.GetNoise(x, z);

        public float Sample(float x, float z)
        {
            float rounded = MathF.Sqrt(MathF.Pow((x + 13f) / 61f, 2f) + MathF.Pow((z - 0.5f) / 49f, 2f));
            float shoreline = rounded + broad.GetNoise(x, z) * 0.15f;
            float body = -3.8f + 17.5f * MathF.Pow(Math.Clamp(1f - shoreline, 0f, 1f), 1.3f);
            float peak = 8.5f * MathF.Exp(-MathF.Pow((x + 31f) / 16f, 2f) - MathF.Pow((z - 16f) / 19f, 2f));
            body += peak + detail.GetNoise(x, z) * (0.15f + 0.8f * Math.Clamp((body + 2f) / 9f, 0f, 1f));
            float pathZ = 6f + MathF.Sin((x - 19f) * 0.105f) * 2.2f;
            float ridge = 1.13f + detail.GetNoise(x, z) * 0.17f
                - MathF.Pow((z - pathZ) / 4.45f, 2f) * 1.22f;
            if (x < 24f || x > 69f)
                ridge -= MathF.Pow(MathF.Max(24f - x, x - 69f) / 4f, 2f);
            float islet = -3.7f + 7.6f * Math.Clamp(1f -
                MathF.Sqrt(MathF.Pow((x - 67f) / 8f, 2f) + MathF.Pow((z - 7f) / 8.7f, 2f)), 0f, 1f);
            body = MathF.Max(body, Landform(x, z, -54f, 17f, 46f, 39f, 16f));
            body = MathF.Max(body, Landform(x, z, -28f, 38f, 51f, 31f, 18f));
            body = MathF.Max(body, Landform(x, z, -17f, -34f, 48f, 35f, 15f));
            body = Flatten(body, x, z, 13f, -10f, 7f, 17f, 3.55f);
            body = Flatten(body, x, z, -7f, -15f, 10f, 18.5f, 6.4f);
            // Lower the overlap from the neighboring plateau without raising low shoreline cells.
            body = MathF.Min(body, Flatten(body, x, z, 13f, -10f, 7f, 11f, 3.55f));
            body = Flatten(body, x, z, -23f, 42f, 7f, 17f, 8.1f);
            body = Flatten(body, x, z, -48f, -28f, 6f, 15f, 5.7f);
            body = Flatten(body, x, z, -69f, 15f, 5f, 13f, 5.15f);
            body = Flatten(body, x, z, -31f, 16f, 4f, 10f, 17.5f);
            return MathF.Max(MathF.Max(-4.2f, body), MathF.Max(ridge, islet));
        }

        private float Landform(float x, float z, float cx, float cz, float rx, float rz, float rise)
        {
            float radius = MathF.Sqrt(MathF.Pow((x - cx) / rx, 2f) + MathF.Pow((z - cz) / rz, 2f));
            float cover = Math.Clamp(1f - radius + broad.GetNoise(x, z) * 0.09f, 0f, 1f);
            return -3.8f + rise * cover + detail.GetNoise(x, z) * 0.31f;
        }

        private static float Flatten(float height, float x, float z, float cx, float cz,
            float inner, float outer, float target)
        {
            float distance = MathF.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
            float blend = Math.Clamp((outer - distance) / (outer - inner), 0f, 1f);
            blend *= blend * (3f - 2f * blend);
            return height + (target - height) * blend;
        }
    }
}
