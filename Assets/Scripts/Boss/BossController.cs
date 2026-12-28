using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Unique slime bosses. Each kind keeps the slam/charge skeleton and adds a signature attack.</summary>
    public class BossController : MonoBehaviour
    {
        public Transform ring;
        public GameObject boltPrefab;
        public GameObject lightningPrefab;
        public GameObject minionPrefab;
        /// <summary>Crystal prefab reused for the Boss Breaker drop.</summary>
        public GameObject breakerPickupPrefab;
        /// <summary>Chance that a summon wave includes a golden carrier slime that drops Boss Breaker.</summary>
        [Range(0f, 1f)] public float breakerDropChance = 0.35f;
        public EnemyHealth BreakerCarrier { get; private set; }
        /// <summary>Soft additive glow for the light that breaks out of a dying boss.</summary>
        public Material rayMaterial;
        public float slamRadius = 3.6f;
        public float arenaRadius = RunRules.ArenaRadius;
        public BossKind kind = BossKind.Rock;

        public bool Shielded { get; private set; }
        /// <summary>Rages from the first blow (the rival of the secret quest).</summary>
        [System.NonSerialized] public bool furious;
        public bool Enraged => furious || health != null && health.Max > 0 && (float)health.Current / health.Max <= RunRules.BossEnrageHealth;
        /// <summary>True while the enrage close-up cutscene is running.</summary>
        public bool EnrageCutscenePlaying { get; private set; }
        /// <summary>How many flashy enrage casts have gone off (for tests and tuning).</summary>
        public int EnrageFlourishes { get; private set; }

        public const float EnrageCutsceneSeconds = 2.2f;
        static readonly Color EnrageRed = new Color(1f, 0.15f, 0.1f);

        enum Pattern
        {
            Idle,
            Telegraph,
            Slam,
            Charge,
            Cast
        }

        Pattern pattern = Pattern.Idle;
        float timer;
        float patternTimer = 1.3f;
        float specialTimer = 2.2f;
        Vector3 chargeDirection;
        bool chargeHit;
        Animator animator;
        EnemyHealth health;
        BossSkills skills;
        public BossSkills Skills => skills;
        Color tint = Color.white;
        float shieldUntil;
        float auraTick;
        int nextEnrage;
        bool announcedEnrage;
        float minionTimer = 8f;
        int fightFloor = 10;
        float auraTimer;
        float carrierSparkle;

        public void Configure(BossKind bossKind, GameObject bolt, GameObject lightning, GameObject minion, int floor)
        {
            kind = bossKind;
            boltPrefab = bolt;
            lightningPrefab = lightning;
            minionPrefab = minion;
            fightFloor = Mathf.Max(1, floor);
            tint = BossCatalog.Tint(kind);
            slamRadius = kind == BossKind.Rock ? 4.1f : 3.6f;
            patternTimer = kind == BossKind.Volt || kind == BossKind.Shadow ? 0.95f : 1.3f;
            skills.Configure(kind);
        }

        void OnEnable()
        {
            EnemyHealth.AnyDied += OnAnyDied;
        }

        void OnDisable()
        {
            EnemyHealth.AnyDied -= OnAnyDied;
            // Death and floor changes switch this off; whatever was being cast stops with it.
            skills.enabled = false;
        }

        void OnAnyDied(EnemyHealth dead)
        {
            if (dead == null || dead != BreakerCarrier)
                return;
            BreakerCarrier = null;
            DropBreaker(dead.transform.position);
        }

        /// <summary>Spawns the Boss Breaker crystal where the carrier fell.</summary>
        public PowerUpPickup DropBreaker(Vector3 position)
        {
            if (breakerPickupPrefab == null)
                return null;
            position.y = 0f;
            if (Obstacles.Overlaps(position, 0.9f))
                position = Obstacles.Resolve(position, 0.9f);
            var instance = Instantiate(breakerPickupPrefab, position, Quaternion.identity);
            var pickup = instance.GetComponent<PowerUpPickup>();
            if (pickup == null)
                pickup = instance.AddComponent<PowerUpPickup>();
            pickup.ConfigureBossBreaker();
            VfxPlayer.Instance?.Play("powerup", position + Vector3.up * 0.6f, SkillController.BreakerColor);
            AudioService.Instance?.Play("powerupspawn");
            GameFlowController.Instance?.ui?.ShowToast("Boss Breaker jatuh! Ambil kristal emas", SkillController.BreakerColor);
            return pickup;
        }

        static bool BreakerPending()
        {
            if (SkillController.BossBreakerActive)
                return true;
            for (int i = 0; i < PowerUpPickup.Active.Count; i++)
            {
                if (PowerUpPickup.Active[i] != null && PowerUpPickup.Active[i].bossBreaker)
                    return true;
            }
            return false;
        }

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            health = GetComponent<EnemyHealth>();
            skills = GetComponent<BossSkills>();
            if (ring != null)
                ring.gameObject.SetActive(false);
        }

        void Start()
        {
            if (kind != BossKind.None)
                ApplyLook(tint);
        }

        void ApplyLook(Color body)
        {
            health?.TintBody(body);
        }

        void Update()
        {
            if (!GameFlowController.IsPlaying || health == null || health.IsDead)
                return;
            var player = PlayerHealth.Instance;
            if (player == null || player.IsDead)
                return;

            if (kind == BossKind.Crystal)
                TickShield();
            if (kind == BossKind.Frost)
                TickFrostAura(player);
            TickEnrage();
            TickAdds();

            timer -= Time.deltaTime;
            specialTimer -= Time.deltaTime;
            switch (pattern)
            {
                case Pattern.Idle:
                    Chase(player.transform.position, (health.definition != null ? health.definition.moveSpeed : 2.2f) * health.SpeedMultiplier * (Enraged ? 1.25f : 1f));
                    if (specialTimer <= 0f)
                    {
                        specialTimer = Enraged ? 1.4f : SpecialCooldown();
                        CastSkill(player);
                        break;
                    }
                    if (timer <= 0f)
                        BeginTelegraph(player.transform.position);
                    break;
                case Pattern.Telegraph:
                    if (timer <= 0f)
                        Slam(player);
                    break;
                case Pattern.Slam:
                    if (timer <= 0f)
                        BeginCharge(player.transform.position);
                    break;
                case Pattern.Charge:
                    TickCharge(player);
                    break;
                case Pattern.Cast:
                    if (timer <= 0f)
                    {
                        pattern = Pattern.Idle;
                        timer = patternTimer;
                    }
                    break;
            }
        }

        float SpecialCooldown()
        {
            return kind switch
            {
                BossKind.Volt => 2.4f,
                BossKind.Flame => 3.2f,
                BossKind.Toxic => 2.1f,
                BossKind.Storm => 2.8f,
                BossKind.Magma => 3.4f,
                BossKind.Royal => 2.6f,
                _ => 3.6f
            };
        }

        /// <summary>Signature skill; once enraged every other cast is the ultimate.</summary>
        void CastSkill(PlayerHealth player)
        {
            bool ultimate = Enraged && nextEnrage++ % 2 == 0;
            pattern = Pattern.Cast;
            if (animator != null)
                animator.SetTrigger("Telegraph");
            timer = skills.Cast(ultimate);
            // The timer only starts counting once the boss moves again.
            specialTimer += timer;
            if (Enraged)
                EnrageFlourish(player.transform.position);
        }

        int BasicDamage => BossCatalog.ContactDamageForFloor(fightFloor);

        Color EnrageLook => Color.Lerp(tint, EnrageRed, 0.55f);
        Color ElementTint => Enraged ? Color.Lerp(BossCatalog.Tint(kind), EnrageRed, 0.4f) : BossCatalog.Tint(kind);

        void TickEnrage()
        {
            if (!Enraged)
                return;
            if (announcedEnrage)
            {
                TickEnrageAura();
                return;
            }
            announcedEnrage = true;
            ApplyLook(EnrageLook);
            StartCoroutine(EnrageCutscene());
        }

        /// <summary>Freezes the fight, slows time, and zooms the camera in on the boss while it roars.</summary>
        System.Collections.IEnumerator EnrageCutscene()
        {
            EnrageCutscenePlaying = true;
            var flow = GameFlowController.Instance;
            flow?.BeginBossIntro();
            Time.timeScale = 0.35f;
            string name = BossCatalog.DisplayName(kind);
            flow?.ui?.ShowEnrageWarning(name, EnrageRed);
            flow?.ui?.ShowToast("ENRAGE! " + name, new Color(1f, 0.25f, 0.2f));
            AudioService.Instance?.Play("rage");
            AudioService.Instance?.SetBossRage();
            skills.EnterRage();
            var camera = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null;
            if (camera != null)
                camera.Focus(transform, EnrageCutsceneSeconds, FollowCamera.CloseUpOffset, 1.3f);
            if (animator != null)
                animator.SetTrigger("Telegraph");

            float elapsed = 0f;
            float nextPulse = 0.35f;
            bool roared = false;
            while (elapsed < EnrageCutsceneSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                // Body throbs between the enrage red and a hot white flash.
                float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 18f);
                ApplyLook(Color.Lerp(EnrageLook, new Color(1f, 0.85f, 0.7f), pulse * 0.45f));
                if (!roared && elapsed >= 0.35f)
                {
                    roared = true;
                    if (animator != null)
                        animator.SetTrigger("Slam");
                    AudioService.Instance?.Play("slam");
                    Shockwave(transform.position, 3.2f, 10);
                    camera?.Shake(0.9f);
                }
                if (elapsed >= nextPulse)
                {
                    nextPulse += 0.3f;
                    VfxPlayer.Instance?.Play("slam", transform.position + Vector3.up * 0.2f, EnrageRed);
                }
                yield return null;
            }

            ApplyLook(EnrageLook);
            EnrageCutscenePlaying = false;
            flow?.EndBossIntro();
        }

        /// <summary>The last moments: seconds until it bursts (or, for Bao, has shrunk) and until the scene is over.</summary>
        public const float BurstAt = 3.3f;
        public const float FallSeconds = 4.9f;

        /// <summary>
        /// Death scene: a blow in slow motion, the camera close on its face while light breaks out of it faster and faster, then
        /// it bursts. Bao (<paramref name="spared"/>) does not burst: the anger leaves and a small dumpling stays behind.
        /// </summary>
        public System.Collections.IEnumerator Fall(bool spared, System.Action burst)
        {
            // A blow that lands in the middle of the enrage scene ends that scene.
            StopAllCoroutines();
            EnrageCutscenePlaying = false;
            var flow = GameFlowController.Instance;
            flow?.BeginBossIntro();
            PlayerHealth.Instance?.GiveInvulnerability(FallSeconds + 1f);
            if (ring != null)
                ring.gameObject.SetActive(false);
            var rig = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null;
            float yaw = FaceAngle();
            var hud = flow != null && flow.ui != null ? flow.ui.hud : null;
            Color glow = Color.Lerp(BossCatalog.Tint(kind), Color.white, 0.25f);
            Vector3 size = transform.localScale;
            if (animator != null)
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            AudioService.Instance?.Play("rage", 0.9f, 0.72f);

            bool dying = false;
            bool gone = false;
            float nextLight = 0.5f;
            var rays = new System.Collections.Generic.List<(Transform quad, float angle, float born)>();
            var flash = Ray();
            var chunks = new System.Collections.Generic.List<(Transform body, Vector3 speed)>();
            var dusk = new Dusk();
            for (float t = 0f; t < FallSeconds; t += Time.unscaledDeltaTime)
            {
                // Particles follow the game clock: nearly still on the blow, slow in the agony and while the burst spreads.
                if (flow != null && flow.State == GameState.BossIntro)
                    Time.timeScale = t < 0.35f ? 0.15f : t < BurstAt ? 0.6f : t < BurstAt + 0.12f ? 1f : t < BurstAt + 0.7f ? 0.4f : 1f;
                if (hud != null)
                    hud.alpha = Mathf.MoveTowards(hud.alpha, 0f, Time.unscaledDeltaTime * 4f);
                float agony = Mathf.Clamp01(t / BurstAt);
                dusk.Set(Mathf.Lerp(1f, 0.28f, Mathf.Min(t / 0.7f, (FallSeconds - 0.2f - t) / 1f)));
                rig?.Focus(transform, FallSeconds, gone && !spared ? WideShot : Vector3.Lerp(CloseShot, TightShot, agony), 1.25f, yaw + Mathf.Lerp(-16f, 16f, t / FallSeconds));
                // It reels round toward the player while it dies.
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw + 180f, 0f), 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                if (!dying && t >= 0.3f)
                {
                    dying = true;
                    if (animator != null)
                        animator.SetTrigger(spared ? "Telegraph" : "Death");
                }
                if (!gone)
                {
                    float throb = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * Mathf.Lerp(8f, 34f, agony)), 2f) * agony;
                    ApplyLook(Color.Lerp(tint, Color.white, t < 0.12f ? 1f : throb * 0.85f));
                    if (spared)
                        transform.localScale = size * Mathf.Lerp(1f, 0.42f, Mathf.SmoothStep(0f, 1f, (t - 1.5f) / (BurstAt - 1.5f)));
                    if (t >= nextLight)
                    {
                        nextLight = t + Mathf.Lerp(0.42f, 0.13f, agony);
                        LightBreaksOut(glow, spared);
                        rays.Add((Ray(), Mathf.Repeat(rays.Count * 0.618f, 1f) * 190f - 95f, t));
                        rig?.Shake(0.1f + 0.2f * agony);
                    }
                }
                if (!gone && t >= BurstAt)
                {
                    gone = true;
                    if (spared)
                    {
                        ApplyLook(tint);
                        VfxPlayer.Instance?.Play("levelup", transform.position + Vector3.up * 0.3f, glow);
                        AudioService.Instance?.Play("revive", 0.8f);
                    }
                    else
                        BurstApart(glow, rig, chunks);
                    PlayerHealth.Instance?.Emote("Victory");
                }
                Shine(rays, flash, glow, t);
                Tumble(chunks, t - BurstAt);
                // The loot shows once the blast has cleared.
                if (burst != null && t >= BurstAt + 0.6f)
                {
                    burst();
                    burst = null;
                }
                yield return null;
            }
            burst?.Invoke();
            dusk.Set(1f);
            if (flash != null)
                Destroy(flash.gameObject);
            foreach (var ray in rays)
                if (ray.quad != null)
                    Destroy(ray.quad.gameObject);
            foreach (var chunk in chunks)
                if (chunk.body != null)
                    Destroy(chunk.body.gameObject);
            if (hud != null)
                hud.alpha = 1f;
            rig?.EndFocus();
            flow?.EndBossIntro();
            // Bao stays where he is until the picture covers him.
            Destroy(gameObject, spared ? 3f : 0f);
        }

        static readonly Vector3 CloseShot = new Vector3(0f, 3.6f, -5.6f);
        static readonly Vector3 WideShot = new Vector3(0f, 4.8f, -7f);
        static readonly Vector3 TightShot = new Vector3(0f, 2.5f, -4f);

        Transform Ray()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = "Ray";
            quad.transform.SetParent(transform.parent, false);
            quad.transform.localScale = Vector3.zero;
            quad.GetComponent<Renderer>().sharedMaterial = rayMaterial;
            Destroy(quad, FallSeconds + 2f);
            return quad.transform;
        }

        /// <summary>Rays turn slowly round the body and grow until it bursts; the flash swallows everything and is gone in half a second.</summary>
        void Shine(System.Collections.Generic.List<(Transform quad, float angle, float born)> rays, Transform flash, Color glow, float t)
        {
            if (Camera.main == null)
                return;
            var view = Camera.main.transform.rotation;
            Vector3 centre = transform.position + Vector3.up * 0.95f * transform.localScale.y;
            float after = Mathf.Max(0f, t - BurstAt);
            foreach (var (quad, angle, born) in rays)
            {
                float age = Mathf.Clamp01((t - born) / 0.5f);
                float length = (3.4f + 1.2f * Mathf.Sin(angle * 7f + t * 3f)) * age * (1f + after * 3f);
                var turn = view * Quaternion.Euler(0f, 0f, angle + t * 14f);
                quad.SetPositionAndRotation(centre + turn * Vector3.up * length * 0.42f, turn);
                quad.localScale = new Vector3(0.75f, length, 1f);
                Paint(quad, glow, 0.95f * age * Mathf.Clamp01(1f - after / 0.35f));
            }
            // Right before the lens, scaled to look as if it were at the boss: there it cannot cut into the ground.
            Vector3 lens = Camera.main.transform.position;
            float distance = Vector3.Distance(lens, centre);
            flash.SetPositionAndRotation(Vector3.Lerp(lens, centre, 1f / distance), view);
            bool blast = t >= BurstAt;
            flash.localScale = Vector3.one / distance * (blast ? 5f + after * 16f : 2.5f + 2.5f * t / BurstAt);
            Paint(flash, blast ? Color.Lerp(Color.white, glow, after * 3f) : glow, blast ? Mathf.Clamp01(1f - after / 0.55f) : 0.35f * t / BurstAt);
        }

        static MaterialPropertyBlock rayBlock;

        static void Paint(Transform quad, Color color, float alpha)
        {
            rayBlock ??= new MaterialPropertyBlock();
            color.a = alpha;
            rayBlock.SetColor("_BaseColor", color);
            quad.GetComponent<Renderer>().SetPropertyBlock(rayBlock);
        }

        /// <summary>Camera angle that looks it in the face, or as near to that as the hero, rocks and houses allow.</summary>
        float FaceAngle()
        {
            float front = transform.eulerAngles.y + 180f;
            foreach (float side in new[] { 0f, 35f, -35f, 55f, -55f, 75f, -75f, 110f, -110f, 180f })
            {
                Vector3 eye = transform.position + Quaternion.Euler(0f, front + side, 0f) * CloseShot;
                // It faces the hero, so up close she stands right in the way.
                if (HeroBetween(eye))
                    continue;
                if (!Physics.CheckSphere(eye, 0.4f, Obstacles.Mask) && !Obstacles.Blocked(transform.position + Vector3.up * 1.3f, eye))
                    return front + side;
            }
            return front;
        }

        bool HeroBetween(Vector3 eye)
        {
            if (PlayerHealth.Instance == null)
                return false;
            Vector3 view = Vector3.ProjectOnPlane(eye - transform.position, Vector3.up);
            Vector3 hero = Vector3.ProjectOnPlane(PlayerHealth.Instance.transform.position - transform.position, Vector3.up);
            float along = Mathf.Clamp01(Vector3.Dot(hero, view) / view.sqrMagnitude);
            return along > 0f && (hero - view * along).magnitude < 2.2f;
        }

        void LightBreaksOut(Color glow, bool spared)
        {
            var way = Random.onUnitSphere;
            way.y = Mathf.Abs(way.y);
            Vector3 spot = transform.position + Vector3.up * 0.9f * transform.localScale.y + way * 0.95f * transform.localScale.x;
            VfxPlayer.Instance?.Play(spared ? "pickup" : "hit", spot, glow);
            VfxPlayer.Instance?.Play("cast", spot, Color.Lerp(glow, Color.white, 0.4f));
            AudioService.Instance?.Play("bolthit", 0.8f, Random.Range(0.6f, 0.8f));
        }

        /// <summary>Dims sun, sky and haze together, so the dying boss is the brightest thing even at noon in the desert.</summary>
        class Dusk
        {
            readonly Light sun = RenderSettings.sun;
            readonly Camera eye = Camera.main;
            readonly float power = RenderSettings.sun != null ? RenderSettings.sun.intensity : 0f;
            readonly Color sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor, fog = RenderSettings.fogColor;
            readonly Color back = Camera.main != null ? Camera.main.backgroundColor : Color.black;

            public void Set(float light)
            {
                if (sun != null)
                    sun.intensity = power * light;
                RenderSettings.ambientSkyColor = sky * light;
                RenderSettings.ambientEquatorColor = equator * light;
                RenderSettings.ambientGroundColor = ground * light;
                RenderSettings.fogColor = fog * light;
                if (eye != null)
                    eye.backgroundColor = back * light;
            }
        }

        /// <summary>Lumps of jelly fly out, bounce once or twice and melt away before the scene ends.</summary>
        static void Tumble(System.Collections.Generic.List<(Transform body, Vector3 speed)> chunks, float age)
        {
            float dt = Time.unscaledDeltaTime * (age < 0.7f ? 0.6f : 1f);
            for (int i = 0; i < chunks.Count; i++)
            {
                var (body, speed) = chunks[i];
                if (body == null)
                    continue;
                speed.y -= 15f * dt;
                Vector3 at = body.position + speed * dt;
                if (at.y < 0.12f)
                {
                    at.y = 0.12f;
                    speed = new Vector3(speed.x * 0.55f, Mathf.Abs(speed.y) * 0.4f, speed.z * 0.55f);
                }
                body.position = at;
                body.localScale *= Mathf.Exp(-Mathf.Max(0f, age - 0.6f) * 5f * dt);
                chunks[i] = (body, speed);
            }
        }

        void BurstApart(Color glow, FollowCamera rig, System.Collections.Generic.List<(Transform body, Vector3 speed)> chunks)
        {
            var jelly = System.Array.Find(GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials, m => m.name.Contains("king"));
            rayBlock ??= new MaterialPropertyBlock();
            rayBlock.SetColor("_BaseColor", tint);
            for (int i = 0; i < 16; i++)
            {
                var lump = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(lump.GetComponent<Collider>());
                var way = Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward;
                lump.transform.position = transform.position + Vector3.up * Random.Range(0.4f, 1.5f) + way * 0.5f;
                lump.transform.localScale = Vector3.one * Random.Range(0.22f, 0.62f);
                var skin = lump.GetComponent<Renderer>();
                skin.sharedMaterial = jelly;
                skin.SetPropertyBlock(rayBlock);
                Destroy(lump, 5f);
                chunks.Add((lump.transform, way * Random.Range(2f, 5.5f) + Vector3.up * Random.Range(3f, 7.5f)));
            }
            foreach (var part in GetComponentsInChildren<Renderer>())
                part.enabled = false;
            var vfx = VfxPlayer.Instance;
            Vector3 centre = transform.position + Vector3.up * 0.8f;
            var bang = vfx != null ? vfx.Play("death", centre, glow) : null;
            if (bang != null)
                bang.transform.localScale = Vector3.one * 2.4f;
            vfx?.Play("powerup", centre, glow);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                vfx?.Play(i % 2 == 0 ? "splat" : "cast", centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.7f, glow);
            }
            AudioService.Instance?.Play("explode", 1.2f, 0.8f);
            AudioService.Instance?.Play(BossSkills.SoundOf(kind), 0.8f, 0.8f);
            rig?.Shake(0.9f);
        }

        /// <summary>Ring of fire/impact bursts around a point; the "heboh" look of enraged casts.</summary>
        void Shockwave(Vector3 center, float radius, int bursts)
        {
            var vfx = VfxPlayer.Instance;
            if (vfx == null)
                return;
            center.y = 0f;
            vfx.Play("slam", center + Vector3.up * 0.2f, EnrageRed);
            for (int i = 0; i < bursts; i++)
            {
                float angle = i * Mathf.PI * 2f / bursts;
                Vector3 point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                var burst = vfx.Play(i % 2 == 0 ? "fire" : "slam", point + Vector3.up * 0.3f, i % 2 == 0 ? new Color(1f, 0.45f, 0.1f) : EnrageRed);
                if (burst != null)
                    burst.transform.localScale = Vector3.one * 1.5f;
            }
        }

        /// <summary>Flashy extras on every enraged cast: shockwave at the boss, burst at the target, camera kick.</summary>
        void EnrageFlourish(Vector3 target)
        {
            EnrageFlourishes++;
            Shockwave(transform.position, 2.6f, 8);
            var vfx = VfxPlayer.Instance;
            if (vfx != null)
            {
                vfx.Play("zap", target + Vector3.up * 1.2f, ElementTint);
                vfx.Play("cast", transform.position + Vector3.up * 1.6f, EnrageRed);
                vfx.Play("powerup", transform.position + Vector3.up * 0.8f, EnrageRed);
            }
            AudioService.Instance?.Play("slam", 0.6f);
            var camera = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null;
            camera?.Shake(0.3f);
        }

        /// <summary>While enraged the body keeps throbbing red and sheds embers.</summary>
        void TickEnrageAura()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
            ApplyLook(Color.Lerp(EnrageLook, new Color(1f, 0.5f, 0.3f), pulse * 0.35f));
            auraTimer -= Time.deltaTime;
            if (auraTimer > 0f)
                return;
            auraTimer = 0.4f;
            Vector3 spot = transform.position + new Vector3(Random.Range(-1.2f, 1.2f), 0.4f, Random.Range(-1.2f, 1.2f));
            VfxPlayer.Instance?.Play("burn", spot, EnrageRed);
        }

        static Vector3 Around(Vector3 center, float spread)
        {
            Vector3 p = center + new Vector3(Random.Range(-spread, spread), 0f, Random.Range(-spread, spread));
            p.y = 0f;
            if (p.magnitude > RunRules.ArenaRadius - 1.4f)
                p = p.normalized * (RunRules.ArenaRadius - 1.4f);
            return p;
        }

        void TickAdds()
        {
            if (BreakerCarrier != null && !BreakerCarrier.IsDead)
            {
                carrierSparkle -= Time.deltaTime;
                if (carrierSparkle <= 0f)
                {
                    carrierSparkle = 0.35f;
                    VfxPlayer.Instance?.Play("pickup", BreakerCarrier.transform.position + Vector3.up * (BreakerCarrier.HitHeight + 0.3f), SkillController.BreakerColor);
                }
            }
            minionTimer -= Time.deltaTime;
            if (minionTimer > 0f)
                return;
            minionTimer = 20f;
            SpawnAdds(10);
        }

        public void SpawnAdds(int count)
        {
            if (minionPrefab == null || health == null || health.IsDead)
                return;
            int floor = StageManager.Instance != null ? StageManager.Instance.Floor : fightFloor;
            int live = 0;
            for (int i = 0; i < EnemyHealth.Active.Count; i++)
            {
                if (EnemyHealth.Active[i] != null && !EnemyHealth.Active[i].IsBoss)
                    live++;
            }
            int want = Mathf.Min(count, Mathf.Max(0, 14 - live));
            bool carrierAlive = BreakerCarrier != null && !BreakerCarrier.IsDead;
            bool wantCarrier = want > 0 && !carrierAlive && breakerPickupPrefab != null
                && SkillController.Instance != null && SkillController.Instance.Count > 0
                && !BreakerPending() && Random.value < breakerDropChance;
            for (int i = 0; i < want; i++)
            {
                Vector3 pos = Around(transform.position, 6f);
                if ((pos - transform.position).sqrMagnitude < 4f)
                    pos = Around(Vector3.zero, 8f);
                var instance = Instantiate(minionPrefab, pos, Quaternion.identity);
                var minion = instance.GetComponent<EnemyHealth>();
                GroundMark.Rune(pos, 0.75f, 0.7f, minion.definition.signColor);
                Minimap.Ping(pos, minion.definition.signColor);
                minion?.Scale(floor);
                if (wantCarrier && i == 0 && minion != null)
                {
                    // Golden carrier: kill it to drop Boss Breaker.
                    BreakerCarrier = minion;
                    minion.TintBody(SkillController.BreakerColor);
                    VfxPlayer.Instance?.Play("powerup", pos + Vector3.up * 0.6f, SkillController.BreakerColor);
                }
                var ai = instance.GetComponent<EnemyChaseAI>();
                if (ai != null)
                    ai.arenaRadius = arenaRadius;
            }
        }

        void TickCharge(PlayerHealth player)
        {
            Vector3 step = chargeDirection * 9.5f * health.SpeedMultiplier * Time.deltaTime;
            if (Obstacles.Cast(transform.position + Vector3.up * 0.6f, step, 0.7f, out _))
            {
                transform.position = Obstacles.Resolve(transform.position, 0.7f);
                pattern = Pattern.Idle;
                timer = patternTimer;
                if (animator != null)
                    animator.SetFloat("Speed", 0f);
                return;
            }
            transform.position += step;
            transform.position = Obstacles.Resolve(transform.position, 0.7f);
            ClampArena();
            if (kind == BossKind.Magma && Time.frameCount % 4 == 0)
                HazardZone.Drop(transform.position, new Color(1f, 0.3f, 0.05f), 3, 0.9f, 1.6f);
            if (!chargeHit && (player.transform.position - transform.position).sqrMagnitude < 1.6f * 1.6f)
            {
                chargeHit = true;
                player.TakeDamage(BasicDamage);
                VfxPlayer.Instance?.Play("hit", player.transform.position + Vector3.up * 0.7f);
            }
            if (timer <= 0f)
            {
                pattern = Pattern.Idle;
                timer = patternTimer;
                if (animator != null)
                    animator.SetFloat("Speed", 0f);
            }
        }

        void Chase(Vector3 target, float speed)
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 4f)
            {
                Vector3 steer = Obstacles.Steer(transform.position, to.normalized, 0.7f, 1.8f);
                transform.position += steer * speed * Time.deltaTime;
                transform.position = Obstacles.Resolve(transform.position, 0.7f);
                if (steer.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(steer.normalized, Vector3.up);
                if (animator != null)
                    animator.SetFloat("Speed", 1f);
            }
            else if (animator != null)
            {
                animator.SetFloat("Speed", 0f);
            }
            ClampArena();
        }

        void BeginTelegraph(Vector3 playerPosition)
        {
            pattern = Pattern.Telegraph;
            timer = 0.95f;
            if (ring != null)
            {
                ring.gameObject.SetActive(true);
                ring.localScale = new Vector3(0.2f, 1f, 0.2f);
            }
            if (animator != null)
                animator.SetTrigger("Telegraph");
            AudioService.Instance?.Play("bosswarn");
            Vector3 to = playerPosition - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
        }

        void Slam(PlayerHealth player)
        {
            pattern = Pattern.Slam;
            timer = 0.45f;
            if (ring != null)
                ring.localScale = new Vector3(slamRadius, 1f, slamRadius);
            if (animator != null)
                animator.SetTrigger("Slam");
            AudioService.Instance?.Play("slam");
            VfxPlayer.Instance?.Play("slam", transform.position);
            Vector3 flat = player.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude <= slamRadius)
            {
                player.TakeDamage(BasicDamage);
                if (kind == BossKind.Frost)
                    player.Chill(0.45f, 2f);
                if (kind == BossKind.Flame)
                    HazardZone.Drop(player.transform.position, new Color(1f, 0.4f, 0.1f), 3, 1.2f, 2.4f);
            }
        }

        void BeginCharge(Vector3 playerPosition)
        {
            pattern = Pattern.Charge;
            timer = 0.55f;
            chargeHit = false;
            if (ring != null)
                ring.gameObject.SetActive(false);
            chargeDirection = playerPosition - transform.position;
            chargeDirection.y = 0f;
            if (chargeDirection.sqrMagnitude < 0.01f)
                chargeDirection = transform.forward;
            chargeDirection.Normalize();
            transform.rotation = Quaternion.LookRotation(chargeDirection, Vector3.up);
            if (animator != null)
                animator.SetFloat("Speed", 1f);
            VfxPlayer.Instance?.Play("dash", transform.position + Vector3.up * 0.5f);
        }

        void TickFrostAura(PlayerHealth player)
        {
            auraTick -= Time.deltaTime;
            if (auraTick > 0f)
                return;
            auraTick = 0.6f;
            if ((player.transform.position - transform.position).sqrMagnitude < 4.5f * 4.5f)
                player.Chill(0.7f, 0.8f);
        }

        void TickShield()
        {
            if (Time.time < shieldUntil)
            {
                Shielded = true;
                return;
            }
            Shielded = false;
            if (specialTimer < -1.5f)
            {
                Shielded = true;
                shieldUntil = Time.time + 2.4f;
                specialTimer = 4f;
                VfxPlayer.Instance?.Play("powerup", transform.position + Vector3.up, BossCatalog.Tint(BossKind.Crystal));
            }
        }

        void ClampArena()
        {
            Vector3 flat = new Vector3(transform.position.x, 0f, transform.position.z);
            if (flat.magnitude > arenaRadius)
                flat = flat.normalized * arenaRadius;
            transform.position = new Vector3(flat.x, 0f, flat.z);
        }
    }
}
