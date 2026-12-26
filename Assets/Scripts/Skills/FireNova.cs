using System.Collections.Generic;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// Ring of fire that rolls outward from the hero: a standing curtain of flames, a burning band on the ground, flame
    /// tongues and sparks along the front, and scorched earth behind it. Enemies are hit the moment the front reaches them.
    /// </summary>
    public class FireNova : MonoBehaviour
    {
        static readonly int Fade = Shader.PropertyToID("_Fade");

        /// <summary>Unit-radius meshes on SlimeBreaker/Fire (see <see cref="BuildWall"/> and <see cref="BuildBand"/>).</summary>
        public Transform wall;
        public Transform band;
        public ParticleSystem flames;
        public ParticleSystem embers;
        public Light glow;
        public float duration = 0.6f;
        /// <summary>The ring keeps burning at full size for this long before it goes out.</summary>
        public float afterglow = 0.55f;
        public float radius = 2.6f;
        public float height = 1.15f;

        int damage;
        int burnDamage;
        float age;
        bool armed;
        Renderer wallRenderer;
        Renderer bandRenderer;
        MaterialPropertyBlock block;
        readonly HashSet<EnemyHealth> hit = new HashSet<EnemyHealth>();

        /// <summary>Open cylinder that leans outward a little; U runs round it, V from the ground up.</summary>
        public static Mesh BuildWall(int segments, string name)
        {
            return BuildStrip(segments, name, (circle, v) => new Vector3(circle.x * (1f + 0.10f * v), v, circle.y * (1f + 0.10f * v)));
        }

        /// <summary>Flat annulus; U runs round it, V from the inner to the outer edge.</summary>
        public static Mesh BuildBand(int segments, float inner, string name)
        {
            return BuildStrip(segments, name, (circle, v) => new Vector3(circle.x, 0f, circle.y) * Mathf.Lerp(inner, 1.06f, v));
        }

        static Mesh BuildStrip(int segments, string name, System.Func<Vector2, float, Vector3> point)
        {
            var vertices = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var circle = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (int v = 0; v < 2; v++)
                {
                    vertices[i * 2 + v] = point(circle, v);
                    uv[i * 2 + v] = new Vector2((float)i / segments, v);
                }
                if (i < segments)
                {
                    int a = i * 2;
                    new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }.CopyTo(triangles, i * 6);
                }
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        void Awake()
        {
            wallRenderer = wall.GetComponent<Renderer>();
            bandRenderer = band.GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            Place(0.05f, 0f);
        }

        public void Begin(float targetRadius, int hitDamage, int burnPerTick)
        {
            radius = Mathf.Max(0.5f, targetRadius);
            damage = hitDamage;
            burnDamage = burnPerTick;
            armed = true;
            flames.Play();
            embers.Play();
            GroundMark.Patch(transform.position, radius * 0.95f, duration + afterglow + 1.4f, new Color(0.12f, 0.04f, 0.02f));
        }

        void Update()
        {
            if (Time.timeScale <= 0f)
                return;
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            float front = radius * (1f - (1f - t) * (1f - t));
            float burnt = Mathf.Clamp01((age - duration) / afterglow);
            Place(front, burnt);
            if (armed && age <= duration + 0.05f)
                Sweep(front);
            if (burnt >= 0.6f)
            {
                flames.Stop();
                embers.Stop();
            }
            if (age >= duration + afterglow + 0.8f)
                Destroy(gameObject);
        }

        void Place(float front, float burnt)
        {
            float flicker = 1f + 0.06f * Mathf.Sin(age * 31f);
            wall.localScale = new Vector3(front, height * (0.55f + 0.45f * Mathf.Clamp01(age * 5f)) * flicker, front);
            band.localScale = new Vector3(front, 1f, front);
            block.SetFloat(Fade, burnt);
            wallRenderer.SetPropertyBlock(block);
            bandRenderer.SetPropertyBlock(block);
            wallRenderer.enabled = bandRenderer.enabled = burnt < 1f;
            glow.intensity = 5f * (1f - burnt) * flicker;
            glow.range = front + 3f;
            var ringOfFlames = flames.shape;
            ringOfFlames.radius = front;
            var ringOfEmbers = embers.shape;
            ringOfEmbers.radius = front;
        }

        void Sweep(float front)
        {
            Vector3 center = transform.position;
            for (int i = 0; i < EnemyHealth.Active.Count; i++)
            {
                var enemy = EnemyHealth.Active[i];
                if (enemy == null || enemy.IsDead || hit.Contains(enemy))
                    continue;
                Vector3 flat = enemy.transform.position - center;
                flat.y = 0f;
                float distance = flat.magnitude - enemy.HitRadius;
                if (distance > front || distance > radius)
                    continue;
                hit.Add(enemy);
                if (Obstacles.Blocked(center + Vector3.up * 0.5f, enemy.transform.position + Vector3.up * enemy.HitHeight))
                    continue;
                bool crit;
                int rolled = CombatMath.ApplyCrit(damage, out crit);
                if (!enemy.TakeSkillDamage(rolled, crit))
                    continue;
                if (burnDamage > 0)
                    enemy.ApplyBurn(burnDamage, 3, 0.5f);
                VfxPlayer.Instance?.Play("ember", enemy.transform.position + Vector3.up * enemy.HitHeight);
            }
        }
    }
}
