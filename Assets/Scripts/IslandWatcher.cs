using UnityEngine;

namespace SeeNone
{
    internal sealed class IslandWatcher
    {
        private readonly Transform figure;
        private readonly IslandTerrain terrain;
        private float restUntil, attackAt, retreatUntil, heading;

        public IslandWatcher(Transform figure, IslandTerrain terrain)
        {
            this.figure = figure;
            this.terrain = terrain;
            Reset();
        }

        public bool Active => figure.gameObject.activeSelf;
        public Vector3 Target => figure.position + Vector3.up * 1.22f;

        public void Reset()
        {
            figure.gameObject.SetActive(false);
            restUntil = 0f;
            attackAt = 0f;
            retreatUntil = 0f;
            heading = 0f;
        }

        public void Tick(float dt, SurvivalState state, IslandPlayer player, bool nearFire, out bool arrived, out bool struck)
        {
            arrived = false;
            struck = false;
            if (state.inCave || player.Swimming || SurvivalRules.Night(state.time) < 0.53f)
            {
                if (Active)
                {
                    figure.gameObject.SetActive(false);
                    restUntil = state.time + 12f;
                }
                return;
            }

            if (!Active)
            {
                if (state.time < restUntil || nearFire)
                    return;
                arrived = Appear(player.Position, state.time);
                restUntil = state.time + (arrived ? 20f : 3f);
                return;
            }

            var toPlayer = player.Position - figure.position;
            float elevation = Mathf.Abs(toPlayer.y);
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance > 31f)
            {
                figure.gameObject.SetActive(false);
                restUntil = state.time + 9f;
                return;
            }
            if (distance < 0.01f)
                toPlayer = figure.forward;
            bool clear = elevation < 2.25f && HasLineOfSight(player);
            bool fleeing = nearFire || retreatUntil > state.time;
            if (!fleeing && distance < 1.38f && clear && attackAt <= state.time)
            {
                attackAt = state.time + 3.5f;
                struck = true;
                state.health = Mathf.Max(0f, state.health - 12f);
                state.warmth = Mathf.Max(0f, state.warmth - 7f);
                return;
            }

            Vector3 direction = (fleeing ? -toPlayer : toPlayer).normalized;
            if (!fleeing && distance < 7f && (player.TorchOn || !clear) && !player.Sprinting)
            {
                heading += dt * 0.42f;
                direction = Vector3.Cross(Vector3.up, direction) * Mathf.Sign(Mathf.Sin(heading));
            }
            float stride = dt * (fleeing ? 4.1f : player.Sprinting ? 3.7f : 2.65f);
            if (!Move(direction, stride))
            {
                float side = Mathf.Cos(heading) > 0f ? 65f : -65f;
                Move(Quaternion.Euler(0f, side, 0f) * direction, stride);
            }
        }

        public void Repel(float time, bool axe)
        {
            retreatUntil = time + (axe ? 16f : 6f);
            attackAt = Mathf.Max(attackAt, time + 2f);
        }

        private bool HasLineOfSight(IslandPlayer player)
        {
            bool hit = Physics.Linecast(Target, player.Position + Vector3.up * 0.6f, out RaycastHit obstacle,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return !hit || obstacle.collider == player.BodyCollider;
        }

        private bool Appear(Vector3 player, float time)
        {
            for (int i = 0; i < 12; i++)
            {
                float angle = time * 0.53f + i * Mathf.PI / 6f;
                Vector3 position = player + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 13f;
                position.y = terrain.At(position.x, position.z);
                if (position.y < SurvivalRules.HighestWater + 0.45f || Mathf.Abs(position.y - player.y) > 5f
                    || Physics.CheckSphere(position + Vector3.up, 0.47f))
                    continue;
                figure.position = position;
                figure.gameObject.SetActive(true);
                attackAt = time + 2f;
                return true;
            }
            return false;
        }

        private bool Move(Vector3 direction, float step)
        {
            Vector3 next = figure.position + direction * step;
            next.y = terrain.At(next.x, next.z);
            if (next.y < SurvivalRules.HighestWater + 0.30f || Mathf.Abs(next.y - figure.position.y) > 0.13f + step * 1.2f
                || Physics.CheckSphere(next + Vector3.up * 0.78f, 0.33f))
                return false;
            figure.SetPositionAndRotation(next, Quaternion.LookRotation(direction));
            return true;
        }
    }
}
