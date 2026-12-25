using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Short-lived burning, icy or toxic patch that hurts the hero while they stand in it.</summary>
    public class HazardZone : MonoBehaviour
    {
        public int damage = 4;
        public float radius = 1.2f;
        public float interval = 0.45f;
        public float lifetime = 3.2f;
        public bool chill;

        Color color;
        float age;
        float tick;
        float puff;

        public static HazardZone Drop(Vector3 position, Color color, int damage, float radius, float lifetime, bool chill = false)
        {
            var zone = new GameObject("Hazard").AddComponent<HazardZone>();
            zone.transform.position = new Vector3(position.x, 0f, position.z);
            zone.damage = damage;
            zone.radius = radius;
            zone.lifetime = lifetime;
            zone.chill = chill;
            zone.color = color;
            GroundMark.Patch(position, radius, lifetime, color);
            return zone;
        }

        void Update()
        {
            if (!GameFlowController.IsPlaying)
                return;
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }
            puff -= Time.deltaTime;
            if (puff <= 0f && age < lifetime - 0.3f)
            {
                puff = 0.22f;
                Vector2 spot = Random.insideUnitCircle * radius * 0.75f;
                VfxPlayer.Instance?.Play(chill ? "splash" : "ember", transform.position + new Vector3(spot.x, 0.1f, spot.y), color);
            }
            tick -= Time.deltaTime;
            if (tick > 0f)
                return;
            tick = interval;
            var player = PlayerHealth.Instance;
            if (player == null || player.IsDead)
                return;
            Vector3 flat = player.transform.position - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > radius * radius)
                return;
            player.TakeDamage(damage);
            if (chill)
                player.Chill(0.55f, 1.4f);
        }
    }
}
