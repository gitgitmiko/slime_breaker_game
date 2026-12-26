using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Slime behaviour: move, wind up (with a mark on the ground), strike, recover. See <see cref="AttackStyle"/>.</summary>
    public class EnemyChaseAI : MonoBehaviour
    {
        enum Phase { Move, Windup, Strike, Recover }

        const float LeapReach = 3.4f;
        const float LeapRadius = 0.95f;
        const float ChargeReach = 6f;
        const float ChargeSpeed = 11f;
        const float SlamRadius = 2.2f;
        const float BombRadius = 2.3f;
        const float ShootReach = 11f;

        public float arenaRadius = RunRules.ArenaRadius;
        public GameObject boltPrefab;

        Animator animator;
        EnemyHealth health;
        Transform visual;
        Vector3 visualScale;
        Phase phase;
        float timer;
        float cooldown;
        Vector3 from;
        Vector3 aim;
        bool landed;
        GroundMark mark;

        public bool IsAttacking => phase == Phase.Windup || phase == Phase.Strike;

        void Awake()
        {
            health = GetComponent<EnemyHealth>();
            animator = GetComponentInChildren<Animator>();
            visual = animator != null ? animator.transform : null;
            if (visual != null)
                visualScale = visual.localScale;
            cooldown = Random.Range(0.2f, 0.8f);
            PickWander();
        }

        void OnDisable()
        {
            // Dying in mid-air or while swollen: drop back to the ground in the normal shape.
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            if (visual != null)
                visual.localScale = visualScale;
            if (mark != null)
                Destroy(mark.gameObject);
        }

        void Update()
        {
            if (!GameFlowController.IsPlaying || health == null || health.IsDead || health.definition == null)
                return;
            var player = PlayerHealth.Instance;
            if (player == null || player.IsDead)
                return;

            float dt = Time.deltaTime * health.SpeedMultiplier;
            Vector3 to = Flat(player.transform.position - transform.position);
            timer -= dt;
            cooldown -= dt;
            switch (phase)
            {
                case Phase.Move:
                    TickMove(to);
                    break;
                case Phase.Windup:
                    TickWindup(to);
                    break;
                case Phase.Strike:
                    TickStrike(player, dt);
                    break;
                default:
                    Idle();
                    Shape(0f);
                    if (timer <= 0f)
                    {
                        phase = Phase.Move;
                        PickWander();
                    }
                    break;
            }
            ClampArena();
        }

        // ---------------------------------------------------------------- moving

        void TickMove(Vector3 to)
        {
            Shape(0f);
            float distance = to.magnitude;
            float speed = health.definition.moveSpeed * health.SpeedMultiplier;
            if (health.definition.style == AttackStyle.Shoot)
            {
                MoveToward(aim, speed);
                if (timer > 0f)
                    return;
                bool clear = distance <= ShootReach && !Obstacles.Blocked(Eye, transform.position + to + Vector3.up * 0.7f);
                if (clear)
                    BeginWindup(to);
                else
                    PickWander();
                return;
            }

            if (distance <= Reach && cooldown <= 0f && (health.definition.style != AttackStyle.Charge || !Obstacles.Blocked(Eye, transform.position + to + Vector3.up * 0.5f)))
                BeginWindup(to);
            else if (distance > health.definition.contactRange * 0.85f)
                MoveToward(to / Mathf.Max(0.01f, distance), speed);
            else
                Idle();
        }

        /// <summary>Random heading for shooters, nudged to stay within sight of the hero but out of arm's reach.</summary>
        void PickWander()
        {
            timer = Random.Range(0.9f, 1.9f);
            Vector2 random = Random.insideUnitCircle.normalized;
            aim = new Vector3(random.x, 0f, random.y);
            var player = PlayerHealth.Instance;
            if (player == null)
                return;
            Vector3 to = Flat(player.transform.position - transform.position);
            float distance = to.magnitude;
            if (distance > 8f)
                aim += to.normalized * 1.2f;
            else if (distance < 4f)
                aim -= to.normalized * 1.2f;
            aim = aim.sqrMagnitude > 0.01f ? aim.normalized : Vector3.forward;
        }

        float Reach => health.definition.style switch
        {
            AttackStyle.Leap => LeapReach,
            AttackStyle.Charge => ChargeReach,
            AttackStyle.Slam => SlamRadius * 0.8f,
            _ => 1.5f
        };

        // ---------------------------------------------------------------- attacking

        void BeginWindup(Vector3 to)
        {
            phase = Phase.Windup;
            Idle();
            var color = health.definition.signColor;
            aim = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward;
            switch (health.definition.style)
            {
                case AttackStyle.Leap:
                    timer = 0.5f;
                    from = transform.position;
                    aim = Obstacles.Resolve(Inside(transform.position + Vector3.ClampMagnitude(to, LeapReach)), 0.4f);
                    mark = GroundMark.Circle(aim, LeapRadius, timer + 0.42f, color);
                    break;
                case AttackStyle.Charge:
                    timer = 0.6f;
                    mark = GroundMark.Line(transform.position, aim, ChargeReach, 0.9f, timer, color);
                    break;
                case AttackStyle.Slam:
                    timer = 0.85f;
                    mark = GroundMark.Circle(transform.position, SlamRadius, timer, color);
                    break;
                case AttackStyle.Bomb:
                    timer = 0.95f;
                    mark = GroundMark.Circle(transform.position, BombRadius, timer, color);
                    break;
                default:
                    timer = 0.45f;
                    break;
            }
            windup = timer;
        }

        float windup;

        void TickWindup(Vector3 to)
        {
            float t = 1f - Mathf.Clamp01(timer / windup);
            var style = health.definition.style;
            if (style == AttackStyle.Shoot)
                Turn(to);
            else if (style == AttackStyle.Leap)
                Turn(Flat(aim - transform.position));
            else if (style == AttackStyle.Charge)
                Turn(aim);
            // Bombs swell and shiver, heavy slimes rise, everyone else crouches.
            if (style == AttackStyle.Bomb)
                Shape(-0.45f * t + Mathf.Sin(t * 60f) * 0.05f * t, 1f + 0.35f * t);
            else if (style == AttackStyle.Slam)
                Shape(-0.35f * t);
            else
                Shape(0.38f * Mathf.Sin(t * Mathf.PI * 0.5f));
            if (timer > 0f)
                return;

            phase = Phase.Strike;
            landed = false;
            switch (style)
            {
                case AttackStyle.Leap:
                    timer = 0.42f;
                    break;
                case AttackStyle.Charge:
                    timer = ChargeReach / ChargeSpeed;
                    VfxPlayer.Instance?.Play("dash", transform.position + Vector3.up * 0.3f, health.definition.signColor);
                    break;
                case AttackStyle.Shoot:
                    Shoot();
                    Recover(0.35f);
                    break;
                case AttackStyle.Slam:
                    Blast(SlamRadius, "slam", "slam", health.definition.signColor);
                    Recover(0.7f);
                    break;
                case AttackStyle.Bomb:
                    Blast(BombRadius, "explosion", "explode", health.definition.signColor);
                    health.Detonate();
                    break;
            }
        }

        void TickStrike(PlayerHealth player, float dt)
        {
            if (health.definition.style == AttackStyle.Leap)
            {
                float t = 1f - Mathf.Clamp01(timer / 0.42f);
                Vector3 position = Vector3.Lerp(from, aim, t);
                position.y = Mathf.Sin(t * Mathf.PI) * 1.2f;
                transform.position = position;
                Shape(-0.25f * Mathf.Sin(t * Mathf.PI));
                if (t < 1f)
                    return;
                transform.position = aim;
                VfxPlayer.Instance?.Play("splat", aim + Vector3.up * 0.1f, health.definition.signColor);
                if (Flat(player.transform.position - aim).magnitude <= LeapRadius + 0.15f)
                    player.TakeDamage(health.ContactDamage);
                Recover(0.45f);
                return;
            }

            // Charge: straight on until the time is up or something solid is in the way; it hits once.
            Vector3 step = aim * ChargeSpeed * dt;
            bool wall = Obstacles.Cast(transform.position + Vector3.up * 0.4f, step, 0.3f, out _);
            if (!wall)
                transform.position += step;
            Turn(aim);
            Shape(-0.18f);
            if (!landed && Flat(player.transform.position - transform.position).magnitude <= health.HitRadius + 0.55f)
            {
                landed = true;
                player.TakeDamage(health.ContactDamage);
            }
            if (wall || timer <= 0f)
                Recover(wall ? 0.9f : 0.5f);
        }

        void Recover(float seconds)
        {
            phase = Phase.Recover;
            timer = seconds;
            cooldown = health.definition.contactCooldown;
        }

        void Shoot()
        {
            var player = PlayerHealth.Instance;
            Vector3 target = player.transform.position + Vector3.up * 0.7f;
            Vector3 muzzle = Eye + Flat(target - transform.position).normalized * health.HitRadius;
            HostileProjectile.Launch(boltPrefab, muzzle, target, health.ContactDamage);
            AudioService.Instance?.Play("enemycast");
        }

        void Blast(float radius, string vfx, string sound, Color color)
        {
            VfxPlayer.Instance?.Play(vfx, transform.position + Vector3.up * 0.2f, color);
            AudioService.Instance?.Play(sound, 0.6f);
            var player = PlayerHealth.Instance;
            if (Flat(player.transform.position - transform.position).magnitude <= radius + 0.2f)
                player.TakeDamage(health.ContactDamage);
        }

        // ---------------------------------------------------------------- helpers

        Vector3 Eye => transform.position + Vector3.up * health.HitHeight;

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        /// <summary>Jelly squash: positive flattens the body, negative stretches it.</summary>
        void Shape(float squash, float size = 1f)
        {
            if (visual != null)
                visual.localScale = Vector3.Scale(visualScale, new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f)) * size;
        }

        void Turn(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction.normalized, Vector3.up), 12f * Time.deltaTime);
        }

        void MoveToward(Vector3 direction, float speed)
        {
            Vector3 steer = Obstacles.Steer(transform.position, direction, 0.38f, 1.5f);
            transform.position += steer * speed * Time.deltaTime;
            transform.position = Obstacles.Resolve(transform.position, 0.38f);
            Turn(steer);
            if (animator != null)
            {
                animator.SetFloat("Speed", 1f);
                animator.speed = Mathf.Lerp(0.55f, 1f, health.SpeedMultiplier);
            }
        }

        void Idle()
        {
            if (animator == null)
                return;
            animator.SetFloat("Speed", 0f);
            animator.speed = 1f;
        }

        Vector3 Inside(Vector3 position)
        {
            return Vector3.ClampMagnitude(Flat(position), arenaRadius);
        }

        void ClampArena()
        {
            float height = phase == Phase.Strike && health.definition.style == AttackStyle.Leap ? transform.position.y : 0f;
            transform.position = Inside(transform.position) + Vector3.up * height;
        }
    }
}
