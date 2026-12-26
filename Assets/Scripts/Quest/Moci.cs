using System;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// The slime that got away: hides in town, later plays tag. It hurts nobody, runs from the hero a little slower than she does,
    /// catches its breath now and then, and flees for good (until the next floor) when one of her bolts hits it.
    /// </summary>
    public class Moci : MonoBehaviour
    {
        public const float TouchRange = 1.7f;
        static readonly Color Mint = new Color(0.62f, 1f, 0.86f);

        Action touched;
        Action struck;
        bool hiding;
        Animator animator;
        DashController dash;
        float shy;
        float breath = 3f;
        Vector3 heading = Vector3.forward;

        public static Moci Create(GameObject slime, Vector3 position, bool hiding, Action touched, Action struck)
        {
            var body = Instantiate(slime, position, Quaternion.Euler(0f, 180f, 0f));
            body.name = "Moci";
            body.transform.localScale *= 0.72f;
            Destroy(body.GetComponent<EnemyChaseAI>());
            var moci = body.AddComponent<Moci>();
            moci.hiding = hiding;
            moci.touched = touched;
            moci.struck = struck;
            moci.animator = body.GetComponentInChildren<Animator>();
            moci.dash = PlayerHealth.Instance.GetComponent<DashController>();
            var health = body.GetComponent<EnemyHealth>();
            health.TintBody(Mint);
            health.Struck = moci.Hit;
            // A faint shine, so it can be found at night and behind a house.
            var shine = new GameObject("Shine").AddComponent<Light>();
            shine.transform.SetParent(body.transform, false);
            shine.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            shine.type = LightType.Point;
            shine.color = Mint;
            shine.range = 5f;
            shine.intensity = 2.2f;
            shine.shadows = LightShadows.None;
            // Nobody aims at it while it hides in a safe town.
            health.enabled = !hiding;
            return moci;
        }

        void Hit()
        {
            VfxPlayer.Instance?.Play("splash", transform.position + Vector3.up * 0.4f, Mint);
            struck?.Invoke();
            Leave();
        }

        public void Leave()
        {
            VfxPlayer.Instance?.Play("dash", transform.position + Vector3.up * 0.3f);
            Destroy(gameObject);
        }

        void Update()
        {
            if (!GameFlowController.IsPlaying)
                return;
            var hero = PlayerHealth.Instance;
            Vector3 away = transform.position - hero.transform.position;
            away.y = 0f;
            float distance = away.magnitude;
            shy -= Time.deltaTime;
            if (hiding)
            {
                breath -= Time.deltaTime;
                if (breath < 0f)
                {
                    breath = 1.5f;
                    VfxPlayer.Instance?.Play("pickup", transform.position + Vector3.up * 0.9f, Mint);
                }
                transform.rotation = Quaternion.LookRotation(-away, Vector3.up);
                if (distance < TouchRange)
                {
                    enabled = false;
                    touched();
                }
                return;
            }
            if (dash.IsDashing && distance < TouchRange && shy <= 0f)
            {
                shy = 1.6f;
                breath = 3f;
                VfxPlayer.Instance?.Play("powerup", transform.position + Vector3.up * 0.4f, Mint);
                touched();
            }
            breath -= Time.deltaTime;
            if (breath < -0.9f)
                breath = UnityEngine.Random.Range(2.5f, 4f);
            bool runs = distance < 7f && breath > 0f || shy > 0f;
            if (runs)
            {
                // Away from her, but along the wall instead of into it.
                Vector3 inward = -transform.position / RunRules.ArenaRadius;
                Vector3 want = away.normalized + inward * (1.8f * Mathf.InverseLerp(0.55f, 0.95f, inward.magnitude));
                if (Vector3.Dot(want.normalized, away.normalized) < 0.2f)
                    want = Vector3.Cross(Vector3.up, away.normalized) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, away), inward) + 0.001f);
                heading = Vector3.Slerp(heading, want.normalized, 1f - Mathf.Exp(-7f * Time.deltaTime));
                heading.y = 0f;
                var stats = GameFlowController.Instance.Stats;
                float speed = stats.TotalMoveSpeed * (shy > 0f ? 1.25f : 0.92f);
                Vector3 step = Obstacles.Steer(transform.position, heading.normalized, 0.34f, 1.5f);
                transform.position = Vector3.ClampMagnitude(Obstacles.Resolve(transform.position + step * speed * Time.deltaTime, 0.34f), RunRules.ArenaRadius - 1f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(step, Vector3.up), 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            animator.SetFloat("Speed", runs ? 1f : 0f);
        }
    }
}
