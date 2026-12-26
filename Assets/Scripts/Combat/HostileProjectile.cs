using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Water bolts splash and slow the hero, fire bolts leave a burning patch, plain ones just hurt.</summary>
    public enum HostileElement { Plain, Water, Fire }

    /// <summary>Enemy or boss bolt that flies toward a point and hurts the hero. Blocked by obstacles.</summary>
    public class HostileProjectile : MonoBehaviour
    {
        public float speed = 9f;
        public float hitRadius = 0.4f;
        public float lifetime = 3.2f;
        public string hitSfx = "rangedhit";
        public string hitVfx = "hit";
        public HostileElement element;

        int damage;
        float age;
        Vector3 velocity;
        Transform spinner;

        public static HostileProjectile Launch(GameObject prefab, Vector3 origin, Vector3 target, int damage, float speed = -1f)
        {
            if (prefab == null)
                return null;
            var instance = Object.Instantiate(prefab, origin, Quaternion.identity);
            var projectile = instance.GetComponent<HostileProjectile>();
            if (projectile == null)
                projectile = instance.AddComponent<HostileProjectile>();
            if (speed > 0f)
                projectile.speed = speed;
            projectile.Begin(target, damage);
            return projectile;
        }

        void Begin(Vector3 target, int amount)
        {
            damage = amount;
            Vector3 to = target - transform.position;
            if (to.sqrMagnitude < 0.001f)
                to = Vector3.forward;
            velocity = to.normalized * speed;
            transform.rotation = Quaternion.LookRotation(velocity);
            spinner = transform.childCount > 0 ? transform.GetChild(0) : null;
        }

        void Update()
        {
            if (!GameFlowController.IsPlaying)
                return;
            age += Time.deltaTime;
            if (age > lifetime)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 delta = velocity * Time.deltaTime;
            if (Obstacles.Cast(transform.position, delta, 0.12f, out var blocked))
            {
                Burst(blocked.point);
                return;
            }
            transform.position += delta;
            if (spinner != null)
                spinner.Rotate(0f, 0f, 360f * Time.deltaTime, Space.Self);

            var player = PlayerHealth.Instance;
            if (player == null || player.IsDead)
                return;
            Vector3 point = player.transform.position + Vector3.up * 0.7f;
            if ((point - transform.position).sqrMagnitude <= hitRadius * hitRadius + 0.35f)
            {
                // The bolt's own sound replaces "playerhit". It only plays when the hit lands, so the invulnerability
                // window after a hit keeps a crowd of ranged slimes from drowning out the music.
                player.TakeDamage(damage, hitSfx);
                if (element == HostileElement.Water)
                    player.Chill(0.6f, 1.3f);
                Burst(transform.position);
            }
        }

        /// <summary>Recolours the glow, trail and tail for bosses that share one bolt prefab.</summary>
        public void Tint(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 1.2f);
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>())
                renderer.SetPropertyBlock(block);
            var trail = GetComponent<TrailRenderer>();
            if (trail != null)
            {
                trail.startColor = Color.Lerp(color, Color.white, 0.4f);
                trail.endColor = new Color(color.r, color.g, color.b, 0f);
            }
        }

        void Burst(Vector3 point)
        {
            VfxPlayer.Instance?.Play(hitVfx, point);
            if (element == HostileElement.Fire)
                HazardZone.Drop(point, new Color(1f, 0.45f, 0.1f), Mathf.Max(1, damage / 3), 0.95f, 2.2f);
            else if (element == HostileElement.Water)
                GroundMark.Patch(point, 0.8f, 1.6f, new Color(0.25f, 0.6f, 1f));
            Destroy(gameObject);
        }
    }
}
