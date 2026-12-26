using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SlimeBreaker
{
    /// <summary>
    /// Two skills per boss: a signature it uses all fight long and an ultimate that joins in once it rages. Every hit is
    /// announced on the ground, and each skill has its own sound ("boss_rock", ...), body language and effects.
    /// </summary>
    public class BossSkills : MonoBehaviour
    {
        /// <summary>Rolling stone, ice spike and crystal shown by the skills (arena props).</summary>
        public GameObject boulderPrefab;
        public GameObject spikePrefab;
        public GameObject crystalPrefab;
        /// <summary>Unit cylinder (U round it, V up) used for waves, tornadoes and the rage aura.</summary>
        public Mesh wallMesh;
        public Material lightMaterial;
        public Material fireMaterial;

        /// <summary>Part of the full skill damage that one hit of a many-hit skill deals.</summary>
        const float Share = 0.6f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        EnemyHealth health;
        BossController boss;
        Transform body;
        Vector3 bodyScale;
        Quaternion bodyRotation;
        Color color;
        BossKind kind;
        GameObject rageAura;
        Coroutine gesture;
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly HashSet<string> announced = new HashSet<string>();

        /// <summary>Name of the last skill cast (tests, UI).</summary>
        public string LastSkill { get; private set; }
        public int Casts { get; private set; }

        void Awake()
        {
            health = GetComponent<EnemyHealth>();
            boss = GetComponent<BossController>();
            var animator = GetComponentInChildren<Animator>();
            body = animator.transform;
            bodyScale = body.localScale;
            bodyRotation = body.localRotation;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            foreach (var item in spawned)
            {
                if (item != null)
                    Destroy(item);
            }
            spawned.Clear();
            body.localScale = bodyScale;
        }

        public void Configure(BossKind bossKind)
        {
            kind = bossKind;
            // The night-violet of the shadow boss is too dark for marks and effects.
            color = kind == BossKind.Shadow ? new Color(0.62f, 0.32f, 1f) : kind == BossKind.Rock ? new Color(0.95f, 0.7f, 0.4f) : BossCatalog.Tint(kind);
        }

        public static string NameOf(BossKind kind, bool ultimate) => kind switch
        {
            BossKind.Rock => ultimate ? "Gempa Bumi" : "Guling Batu",
            BossKind.Flame => ultimate ? "Cincin Neraka" : "Napas Naga",
            BossKind.Frost => ultimate ? "Badai Beku" : "Paku Es",
            BossKind.Volt => ultimate ? "Pagar Listrik" : "Petir Pemburu",
            BossKind.Toxic => ultimate ? "Gelembung Racun" : "Lumpur Racun",
            BossKind.Shadow => ultimate ? "Tebasan Gelap" : "Sergapan Bayangan",
            BossKind.Magma => ultimate ? "Lautan Lava" : "Geyser Magma",
            BossKind.Storm => ultimate ? "Mata Badai" : "Tornado",
            BossKind.Crystal => ultimate ? "Hujan Prisma" : "Prisma",
            BossKind.Royal => ultimate ? "Pesta Kerajaan" : "Titah Raja",
            _ => string.Empty
        };

        public static string SoundOf(BossKind kind) => "boss_" + kind.ToString().ToLowerInvariant();

        /// <summary>Starts a skill and returns how long the boss stands still for it.</summary>
        public float Cast(bool ultimate)
        {
            Casts++;
            LastSkill = NameOf(kind, ultimate);
            if (announced.Add(LastSkill))
                GameFlowController.Instance?.ui?.ShowToast(LastSkill + "!", Color.Lerp(color, Color.white, 0.25f));
            AudioService.Instance?.Play(SoundOf(kind));
            VfxPlayer.Instance?.Play("cast", transform.position + Vector3.up * 1.8f, color);
            return Run(kind, ultimate);
        }

        float Run(BossKind skill, bool ultimate)
        {
            switch (skill)
            {
                case BossKind.Rock:
                    return ultimate ? Do(Quakes(), Hops(3, 0.75f), 2.4f) : Do(Boulders(), Swell(0.8f), 1.1f);
                case BossKind.Flame:
                    return ultimate ? Do(FireRings(), Swell(0.7f), 1.9f) : Do(FireBreath(), Swell(0.6f), 2.0f);
                case BossKind.Frost:
                    return ultimate ? Do(Hailstorm(), Spin(1.6f), 1.8f) : Do(IceSpikes(), Hops(1, 0.5f), 1.2f);
                case BossKind.Volt:
                    return ultimate ? Do(ElectricFence(), Shake(1.4f), 2.0f) : Do(HuntingBolts(), Shake(0.9f), 1.0f);
                case BossKind.Toxic:
                    return ultimate ? Do(ToxicBubbles(), Spin(2.0f), 2.2f) : Do(ToxicMud(), Swell(0.6f), 1.0f);
                case BossKind.Shadow:
                    return ultimate ? Do(DarkSlashes(), Shake(0.8f), 1.8f) : Do(Ambush(), null, 2.2f);
                case BossKind.Magma:
                    return ultimate ? Do(LavaSea(), Hops(3, 0.6f), 2.2f) : Do(Geysers(), Shake(0.9f), 1.2f);
                case BossKind.Storm:
                    return ultimate ? Do(EyeOfTheStorm(), Spin(2.6f), 2.8f) : Do(Tornadoes(2), Spin(0.9f), 1.0f);
                case BossKind.Crystal:
                    return ultimate ? Do(PrismRain(), Spin(1.8f), 2.0f) : Do(Prisms(), Swell(0.8f), 1.9f);
                case BossKind.Royal:
                    return ultimate ? Do(RoyalFeast(), Hops(2, 0.7f), 3.2f) : Do(StarSpiral(), Spin(2.0f), 2.2f);
                default:
                    return 0f;
            }
        }

        float Do(IEnumerator skill, IEnumerator motion, float seconds)
        {
            StartCoroutine(skill);
            if (gesture != null)
                StopCoroutine(gesture);
            body.localScale = bodyScale;
            body.localPosition = Vector3.zero;
            body.localRotation = bodyRotation;
            gesture = motion != null ? StartCoroutine(motion) : null;
            return seconds;
        }

        // ---------------------------------------------------------------- signature skills

        IEnumerator Boulders()
        {
            Vector3 aim = ToHero();
            for (int i = -1; i <= 1; i++)
                StartCoroutine(Boulder(Quaternion.Euler(0f, i * 24f, 0f) * aim));
            yield break;
        }

        IEnumerator Boulder(Vector3 direction)
        {
            GroundMark.Line(transform.position, direction, 16f, 1.9f, 0.85f, color);
            yield return new WaitForSeconds(0.85f);
            var stone = Prop(boulderPrefab, transform.position + direction * 1.5f, 1.5f);
            Mover(stone, direction * 12f, 1.0f, 2.2f, "slam").roll = true;
        }

        IEnumerator FireBreath()
        {
            Vector3 aim = ToHero();
            for (int i = 0; i < 6; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, -45f + i * 18f, 0f) * aim;
                StartCoroutine(FireTongue(direction, 0.55f + i * 0.17f));
            }
            yield break;
        }

        IEnumerator FireTongue(Vector3 direction, float delay)
        {
            GroundMark.Line(transform.position, direction, 8f, 1.7f, delay, color);
            yield return new WaitForSeconds(delay);
            Play("boss_flame", 0.45f);
            for (float d = 1.8f; d <= 7.5f; d += 1.8f)
                Vfx("fire", transform.position + direction * d + Vector3.up * 0.4f, 1.3f);
            HitLane(transform.position, direction, 8f, 1.7f);
            HazardZone.Drop(transform.position + direction * 5f, new Color(1f, 0.4f, 0.1f), Small, 1.2f, 1.6f);
        }

        IEnumerator IceSpikes()
        {
            Vector3 aim = ToHero();
            for (int row = -1; row <= 1; row++)
            {
                Vector3 direction = Quaternion.Euler(0f, row * 26f, 0f) * aim;
                for (int i = 0; i < 6; i++)
                    StartCoroutine(Blast(transform.position + direction * (2.2f + i * 1.9f), 1.05f, 0.55f + i * 0.14f, "ice", null, 1.6f, spikePrefab));
            }
            yield return new WaitForSeconds(0.55f);
            Play("ice", 1f);
        }

        IEnumerator HuntingBolts()
        {
            for (int i = 0; i < 6; i++)
            {
                StartCoroutine(SkyBolt(Hero, 1.25f, 0.6f));
                yield return new WaitForSeconds(0.34f);
            }
        }

        IEnumerator SkyBolt(Vector3 at, float radius, float delay)
        {
            at = Inside(at);
            yield return Blast(at, radius, delay, "zap", "lightning");
            LightningBolt.Flash(boss.lightningPrefab, at + Vector3.up * 9f, at);
        }

        IEnumerator ToxicMud()
        {
            for (int i = 0; i < 5; i++)
                StartCoroutine(Lob(i == 0 ? Hero : Hero + Scatter(4.2f), 0.85f + i * 0.13f));
            yield break;
        }

        /// <summary>A glob flies in an arc and leaves a toxic puddle.</summary>
        IEnumerator Lob(Vector3 target, float seconds)
        {
            target = Inside(target);
            GroundMark.Circle(target, 1.5f, seconds, color);
            var glob = Bolt(transform.position + Vector3.up * 1.6f, target, 0f, color);
            glob.enabled = false;       // the arc below moves it, it only looks like a projectile
            glob.transform.localScale *= 1.7f;
            Vector3 from = glob.transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                if (glob == null)
                    yield break;
                glob.transform.position = Vector3.Lerp(from, target, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 4.5f;
                yield return null;
            }
            Destroy(glob.gameObject);
            Vfx("splat", target + Vector3.up * 0.1f, 2f);
            Play("splash", 0.8f);
            Hit(target, 1.5f);
            HazardZone.Drop(target, new Color(0.45f, 0.95f, 0.2f), Small, 1.5f, 4f);
        }

        IEnumerator Ambush()
        {
            // Melts into the ground, then strikes from it three times; the last time the boss itself comes up.
            Vfx("death", transform.position + Vector3.up, 1.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                body.localScale = Vector3.Scale(bodyScale, new Vector3(1f + t * 0.6f, 1f - t * 0.98f, 1f + t * 0.6f));
                yield return null;
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = Inside(Hero);
                if (i == 2)
                    transform.position = Obstacles.Resolve(at, 0.8f);
                yield return Blast(at, 1.9f, 0.5f, "arcane", "boss_shadow");
            }
            yield return Restore(0.18f);
        }

        IEnumerator Geysers()
        {
            for (int i = 0; i < 4; i++)
            {
                StartCoroutine(Geyser(Hero + Scatter(i == 0 ? 0f : 1.6f), 0.8f));
                yield return new WaitForSeconds(0.38f);
            }
        }

        IEnumerator Geyser(Vector3 at, float delay)
        {
            at = Inside(at);
            yield return Blast(at, 1.5f, delay, "explosion", "explode");
            HazardZone.Drop(at, new Color(1f, 0.3f, 0.05f), Small, 1.4f, 3f);
        }

        IEnumerator Tornadoes(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 side = Quaternion.Euler(0f, i * 360f / count + 90f, 0f) * ToHero();
                var tornado = Tornado(transform.position + side * 2.2f);
                var mover = Mover(tornado, side * 3f, 1.15f, 5.5f, null);
                mover.homing = 3.4f;
                mover.spin = 420f;
            }
            yield break;
        }

        IEnumerator Prisms()
        {
            var shards = new List<GameObject>();
            for (int i = 0; i < 8; i++)
            {
                Vector3 around = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 2.6f;
                shards.Add(Prop(crystalPrefab, transform.position + around, 0.55f));
                Vfx("ice", transform.position + around + Vector3.up * 0.8f, 1f);
            }
            yield return new WaitForSeconds(0.7f);
            foreach (var shard in shards)
            {
                if (shard == null)
                    continue;
                Bolt(shard.transform.position + Vector3.up * 0.9f, Hero + Vector3.up * 0.7f, 12f, color);
                Play("ice", 0.7f);
                Destroy(shard);
                yield return new WaitForSeconds(0.14f);
            }
        }

        IEnumerator StarSpiral()
        {
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < 26; i++)
            {
                Shot(i * 27f, 7.5f, Color.HSVToRGB(i / 26f, 0.65f, 1f));
                if (i % 4 == 0)
                    Play("arcane", 0.6f);
                yield return new WaitForSeconds(0.07f);
            }
        }

        // ---------------------------------------------------------------- ultimates

        IEnumerator Quakes()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.72f);
                Vfx("slam", transform.position + Vector3.up * 0.2f, 1.5f);
                Play("slam", 1f);
                Kick(0.5f);
                Wave(color, 8f, 13f, false);
            }
        }

        IEnumerator FireRings()
        {
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(0.7f);
                Play("fire", 1f);
                Kick(0.4f);
                Wave(color, 7f, 13f, true);
                for (int k = 0; k < 8; k++)
                    Shot(k * 45f + i * 22f, 9f, color);
            }
        }

        IEnumerator Hailstorm()
        {
            Wave(color, 7f, 12f, false);
            for (int i = 0; i < 12; i++)
            {
                SkyfallHazard.Drop(Inside(i % 3 == 0 ? Hero : Hero + Scatter(6f)), Part, 0.95f, color, 1.15f);
                if (i % 3 == 0)
                    Play("ice", 0.8f);
                yield return new WaitForSeconds(0.13f);
            }
            PlayerHealth.Instance?.Chill(0.6f, 2f);
        }

        IEnumerator ElectricFence()
        {
            float start = Random.Range(0f, 60f);
            for (int turn = 0; turn < 2; turn++)
            {
                for (int i = 0; i < 6; i++)
                    StartCoroutine(FencePost(Quaternion.Euler(0f, start + i * 60f + turn * 30f, 0f) * Vector3.forward));
                yield return new WaitForSeconds(0.95f);
            }
        }

        IEnumerator FencePost(Vector3 direction)
        {
            GroundMark.Line(transform.position, direction, 15f, 1.5f, 0.8f, color);
            yield return new WaitForSeconds(0.8f);
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            LightningBolt.Flash(boss.lightningPrefab, origin, origin + direction * 15f);
            for (float d = 3f; d < 15f; d += 4f)
                Vfx("zap", origin + direction * d, 0.9f);
            Play("lightning", 0.8f);
            HitLane(transform.position, direction, 15f, 1.5f);
        }

        IEnumerator ToxicBubbles()
        {
            for (int i = 0; i < 28; i++)
            {
                Shot(i * 49f, Random.Range(3.2f, 5.5f), color, 1.6f);
                if (i % 5 == 0)
                    Play("splash", 0.6f);
                yield return new WaitForSeconds(0.07f);
            }
        }

        IEnumerator DarkSlashes()
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f) * Vector3.forward;
                StartCoroutine(Slash(Inside(Hero) - direction * 6f, direction));
                yield return new WaitForSeconds(0.3f);
            }
        }

        IEnumerator Slash(Vector3 from, Vector3 direction)
        {
            GroundMark.Line(from, direction, 12f, 1.3f, 0.65f, color);
            yield return new WaitForSeconds(0.65f);
            for (float d = 1f; d < 12f; d += 2.4f)
                Vfx("playerhit", from + direction * d + Vector3.up * 0.7f, 1.6f);
            Play("dash", 1f);
            HitLane(from, direction, 12f, 1.3f);
        }

        IEnumerator LavaSea()
        {
            Vector3 centre = transform.position;
            for (int ring = 0; ring < 3; ring++)
            {
                float radius = 3f + ring * 3f;
                int count = 6 + ring * 4;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + ring * 0.5f) * Mathf.PI * 2f / count;
                    StartCoroutine(Blast(centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius, 1.25f, 0.75f, "fire", i == 0 ? "explode" : null));
                }
                yield return new WaitForSeconds(0.6f);
                Kick(0.35f);
            }
            for (int i = 0; i < 5; i++)
                HazardZone.Drop(Inside(centre + Scatter(8f)), new Color(1f, 0.3f, 0.05f), Small, 1.5f, 3.5f);
        }

        IEnumerator EyeOfTheStorm()
        {
            StartCoroutine(Tornadoes(4));
            // The hero is dragged towards the boss until the storm bursts.
            GroundMark.Circle(transform.position, 5f, 2.2f, color);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                var player = PlayerHealth.Instance;
                if (player != null && !player.IsDead && GameFlowController.IsPlaying)
                {
                    Vector3 pull = Flat(transform.position - player.transform.position);
                    if (pull.magnitude > 1.5f)
                        player.GetComponent<CharacterController>().Move(pull.normalized * 2.4f * Time.deltaTime);
                }
                yield return null;
            }
            Vfx("explosion", transform.position + Vector3.up * 0.5f, 1.4f);
            Play("lightning", 1f);
            Kick(0.6f);
            Hit(transform.position, 5f);
        }

        IEnumerator PrismRain()
        {
            for (int ring = 0; ring < 4; ring++)
            {
                yield return new WaitForSeconds(0.42f);
                Play("ice", 1f);
                for (int i = 0; i < 14; i++)
                    Shot(i * 360f / 14f + ring * 9f, 8f, Color.Lerp(color, Color.white, ring * 0.2f));
            }
        }

        IEnumerator RoyalFeast()
        {
            // The last boss knows everybody's best trick.
            var guests = new List<BossKind> { BossKind.Rock, BossKind.Flame, BossKind.Volt, BossKind.Magma, BossKind.Crystal, BossKind.Toxic };
            for (int i = 0; i < 2; i++)
            {
                var guest = guests[Random.Range(0, guests.Count)];
                guests.Remove(guest);
                var own = color;
                color = BossCatalog.Tint(guest);
                Play(SoundOf(guest), 1f);
                Run(guest, true);
                yield return new WaitForSeconds(1.5f);
                color = own;
            }
        }

        // ---------------------------------------------------------------- building blocks

        int Full => BossCatalog.SkillDamage(StageManager.Instance != null ? StageManager.Instance.Floor : 10, boss.Enraged);
        int Part => Mathf.Max(1, Mathf.RoundToInt(Full * Share));
        int Small => Mathf.Max(3, Full / 12);

        static Vector3 Hero => PlayerHealth.Instance != null ? Flat(PlayerHealth.Instance.transform.position) : Vector3.zero;

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        Vector3 ToHero()
        {
            Vector3 to = Hero - Flat(transform.position);
            to = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            return to;
        }

        static Vector3 Scatter(float spread)
        {
            var p = Random.insideUnitCircle * spread;
            return new Vector3(p.x, 0f, p.y);
        }

        static Vector3 Inside(Vector3 p) => Vector3.ClampMagnitude(Flat(p), RunRules.ArenaRadius - 1f);

        void Play(string sound, float volume) => AudioService.Instance?.Play(sound, volume);

        void Vfx(string id, Vector3 at, float size)
        {
            var effect = VfxPlayer.Instance != null ? VfxPlayer.Instance.Play(id, at, color) : null;
            if (effect != null)
                effect.transform.localScale = Vector3.one * size;
        }

        static void Kick(float seconds)
        {
            var camera = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null;
            camera?.Shake(seconds);
        }

        bool Harmful => GameFlowController.IsPlaying && !health.IsDead && PlayerHealth.Instance != null;

        bool Hit(Vector3 centre, float radius)
        {
            if (!Harmful || (Hero - Flat(centre)).magnitude > radius + 0.25f)
                return false;
            PlayerHealth.Instance.TakeDamage(Part);
            return true;
        }

        void HitLane(Vector3 from, Vector3 direction, float length, float width)
        {
            Vector3 to = Hero - Flat(from);
            float along = Vector3.Dot(to, direction);
            float aside = (to - direction * along).magnitude;
            if (Harmful && along > 0f && along < length && aside < width * 0.5f + 0.25f)
                PlayerHealth.Instance.TakeDamage(Part);
        }

        IEnumerator Blast(Vector3 at, float radius, float delay, string vfx, string sound, float chill = 0f, GameObject prop = null)
        {
            at = Inside(at);
            GroundMark.Circle(at, radius, delay, color);
            yield return new WaitForSeconds(delay);
            Vfx(vfx, at + Vector3.up * 0.4f, 1.2f);
            if (sound != null)
                Play(sound, 0.8f);
            if (prop != null)
                Destroy(Prop(prop, at, 0.9f), 0.7f);
            if (Hit(at, radius) && chill > 0f)
                PlayerHealth.Instance.Chill(0.55f, chill);
        }

        HostileProjectile Bolt(Vector3 from, Vector3 target, float speed, Color tint)
        {
            var bolt = HostileProjectile.Launch(boss.boltPrefab, from, target, Part, speed);
            bolt.Tint(tint);
            spawned.Add(bolt.gameObject);
            return bolt;
        }

        /// <summary>Bolt leaving the boss at an angle, flying flat at the hero's chest height.</summary>
        void Shot(float degrees, float speed, Color tint, float size = 1.2f)
        {
            Vector3 origin = Flat(transform.position) + Vector3.up * 0.7f;
            Vector3 direction = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
            Bolt(origin + direction * 1.4f, origin + direction * 10f, speed, tint).transform.localScale *= size;
        }

        GameObject Prop(GameObject prefab, Vector3 at, float scale)
        {
            var prop = Instantiate(prefab, Flat(at), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * prefab.transform.rotation);
            prop.transform.localScale *= scale;
            spawned.Add(prop);
            return prop;
        }

        BossMover Mover(GameObject subject, Vector3 velocity, float radius, float seconds, string endVfx)
        {
            var mover = subject.AddComponent<BossMover>();
            mover.velocity = velocity;
            mover.radius = radius;
            mover.seconds = seconds;
            mover.damage = Part;
            mover.endVfx = endVfx;
            mover.color = color;
            return mover;
        }

        /// <summary>Ring that rolls out from the boss; dash through it or get hit.</summary>
        void Wave(Color tint, float speed, float reach, bool fire)
        {
            var wave = new GameObject("BossWave").AddComponent<BossWave>();
            wave.transform.position = Flat(transform.position) + Vector3.up * 0.05f;
            Wall(wave.transform, fire ? fireMaterial : lightMaterial, tint);
            wave.speed = speed;
            wave.reach = reach;
            wave.damage = Part;
            spawned.Add(wave.gameObject);
        }

        GameObject Tornado(Vector3 at)
        {
            var root = new GameObject("Tornado");
            root.transform.position = Inside(at);
            for (int i = 0; i < 9; i++)
            {
                // Thin swirling bands, each wider and tilted a little against the one below.
                float light = 0.85f - i * 0.04f;
                var band = Wall(root.transform, lightMaterial, new Color(color.r * light, color.g * light, color.b * light));
                float width = 0.22f + i * 0.02f * (i + 3f);
                band.localPosition = new Vector3(Mathf.Sin(i * 1.1f) * 0.08f, i * 0.3f, Mathf.Cos(i * 1.1f) * 0.08f);
                band.localScale = new Vector3(width, 0.55f, width);
                band.localRotation = Quaternion.Euler(i % 2 == 0 ? 9f : -9f, i * 50f, 0f);
            }
            spawned.Add(root);
            return root;
        }

        Transform Wall(Transform parent, Material material, Color tint)
        {
            var wall = new GameObject("Wall", typeof(MeshFilter), typeof(MeshRenderer));
            wall.transform.SetParent(parent, false);
            wall.GetComponent<MeshFilter>().sharedMesh = wallMesh;
            var renderer = wall.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, tint);
            renderer.SetPropertyBlock(block);
            return wall.transform;
        }

        // ---------------------------------------------------------------- body language

        IEnumerator Swell(float seconds)
        {
            // Breathes in, holds, lets go.
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                Size(1f + 0.28f * Mathf.Sin(t * Mathf.PI * 0.5f));
                yield return null;
            }
            yield return Restore(0.15f);
        }

        IEnumerator Shake(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                body.localPosition = new Vector3(Mathf.Sin(t * 71f), 0f, Mathf.Cos(t * 57f)) * 0.09f;
                Size(1f + 0.05f * Mathf.Sin(t * 40f));
                yield return null;
            }
            yield return Restore(0.1f);
        }

        IEnumerator Spin(float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float turn = t * t * (3f - 2f * t);
                body.localRotation = Quaternion.Euler(0f, turn * 1080f, 0f) * bodyRotation;
                body.localPosition = Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.7f;
                yield return null;
            }
            yield return Restore(0.1f);
        }

        IEnumerator Hops(int count, float seconds)
        {
            for (int i = 0; i < count; i++)
            {
                for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
                {
                    float air = Mathf.Sin(t * Mathf.PI);
                    body.localPosition = Vector3.up * air * 1.7f;
                    body.localScale = Vector3.Scale(bodyScale, new Vector3(1f - air * 0.15f, 1f + air * 0.25f, 1f - air * 0.15f));
                    yield return null;
                }
                body.localScale = Vector3.Scale(bodyScale, new Vector3(1.3f, 0.65f, 1.3f));
            }
            yield return Restore(0.2f);
        }

        IEnumerator Restore(float seconds)
        {
            Vector3 scale = body.localScale;
            Vector3 position = body.localPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                body.localScale = Vector3.Lerp(scale, bodyScale, t);
                body.localPosition = Vector3.Lerp(position, Vector3.zero, t);
                yield return null;
            }
            body.localScale = bodyScale;
            body.localPosition = Vector3.zero;
            body.localRotation = bodyRotation;
        }

        void Size(float size) => body.localScale = bodyScale * size;

        // ---------------------------------------------------------------- rage

        /// <summary>The boss grows and stands in a pillar of its own burning light for the rest of the fight.</summary>
        public void EnterRage()
        {
            if (rageAura != null)
                return;
            bodyScale *= 1.15f;
            body.localScale = bodyScale;
            rageAura = new GameObject("RageAura");
            rageAura.transform.SetParent(transform, false);
            var outer = Wall(rageAura.transform, lightMaterial, new Color(1f, 0.18f, 0.12f));
            outer.localScale = new Vector3(1.9f, 3.4f, 1.9f);
            var inner = Wall(rageAura.transform, lightMaterial, color);
            inner.localScale = new Vector3(1.5f, 2.4f, 1.5f);
            var glow = rageAura.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.35f, 0.25f);
            glow.range = 8f;
            glow.intensity = 3.5f;
            glow.shadows = LightShadows.None;
        }

        public bool Raging => rageAura != null;
    }

    /// <summary>Boulder or tornado crossing the arena; hurts the hero on contact.</summary>
    public class BossMover : MonoBehaviour
    {
        public Vector3 velocity;
        public float radius = 1f;
        public float seconds = 3f;
        public int damage;
        /// <summary>Speed at which it turns after the hero (0 = straight on).</summary>
        public float homing;
        public float spin;
        public bool roll;
        public string endVfx;
        public Color color = Color.white;

        float age;
        float next;

        void Update()
        {
            if (!GameFlowController.IsPlaying)
                return;
            age += Time.deltaTime;
            var hero = PlayerHealth.Instance;
            Vector3 to = hero != null ? hero.transform.position - transform.position : Vector3.zero;
            to.y = 0f;
            if (homing > 0f)
                velocity = Vector3.MoveTowards(velocity, to.normalized * homing, homing * 1.6f * Time.deltaTime);
            transform.position += velocity * Time.deltaTime;
            if (roll)
                transform.Rotate(Vector3.Cross(Vector3.up, velocity.normalized), velocity.magnitude * 55f * Time.deltaTime, Space.World);
            if (spin != 0f)
                transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
            if (hero != null && Time.time >= next && to.magnitude < radius + 0.35f)
            {
                next = Time.time + 0.7f;
                hero.TakeDamage(damage);
            }
            if (age < seconds && transform.position.magnitude < RunRules.ArenaRadius + 0.5f)
                return;
            if (!string.IsNullOrEmpty(endVfx))
                VfxPlayer.Instance?.Play(endVfx, transform.position + Vector3.up * 0.4f, color);
            Destroy(gameObject);
        }
    }

    /// <summary>Expanding ring; it only hurts where its front is, so a dash through it is safe.</summary>
    public class BossWave : MonoBehaviour
    {
        public float speed = 8f;
        public float reach = 12f;
        public int damage;

        float front = 0.8f;
        bool hit;

        void Update()
        {
            if (!GameFlowController.IsPlaying)
                return;
            front += speed * Time.deltaTime;
            float fade = Mathf.Clamp01((reach - front) / 3f);
            transform.localScale = new Vector3(front, 0.4f + 1.3f * fade, front);
            var hero = PlayerHealth.Instance;
            if (!hit && hero != null)
            {
                Vector3 to = hero.transform.position - transform.position;
                to.y = 0f;
                if (Mathf.Abs(to.magnitude - front) < 0.45f)
                {
                    // Passing through while untouchable (dash, respawn) uses the wave up as well.
                    hit = true;
                    hero.TakeDamage(damage);
                }
            }
            if (front >= reach)
                Destroy(gameObject);
        }
    }
}
