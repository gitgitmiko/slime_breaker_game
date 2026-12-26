using System.Collections.Generic;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>What the five relics do while they are worn (texts: <see cref="SideQuest.RelicEffect"/>).</summary>
    public class RelicPowers : MonoBehaviour
    {
        public static RelicPowers Instance { get; private set; }

        public const float BlockEvery = 12f;
        const float TrailSeconds = 3f;
        const float TrailRadius = 1.5f;
        const float HeatRadius = 3.4f;
        const float EchoRadius = 3f;
        const float EchoShare = 0.4f;
        static readonly Color Slime = new Color(0.45f, 0.95f, 0.75f);
        static readonly Color Moon = new Color(0.75f, 0.85f, 1f);

        readonly List<(Vector3 at, float until)> trail = new List<(Vector3, float)>();
        DashController dash;
        float nextPatch;
        float nextHeat;
        float blockReady;
        int caughtOn;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start() => dash = PlayerHealth.Instance.GetComponent<DashController>();

        public static bool Worn(Relic relic)
        {
            var item = Inventory.Instance != null ? Inventory.Instance.Equipped(ItemCatalog.SlotOf(relic)) : null;
            return item != null && item.relic == (int)relic;
        }

        void Update()
        {
            if (!GameFlowController.IsPlaying)
                return;
            float now = Time.time;
            Vector3 hero = dash.transform.position;
            if (dash.IsDashing && now >= nextPatch && Worn(Relic.Boots))
            {
                nextPatch = now + 0.05f;
                trail.Add((hero, now + TrailSeconds));
                GroundMark.Patch(hero, TrailRadius, TrailSeconds, Slime);
            }
            trail.RemoveAll(patch => patch.until < now);
            foreach (var (at, _) in trail)
            {
                foreach (var enemy in EnemyHealth.Active)
                {
                    if (Near(enemy, at, TrailRadius))
                        enemy.ApplySlow(0.4f, 1.2f);
                }
            }
            if (now >= nextHeat && Worn(Relic.Robe))
            {
                nextHeat = now + 1f;
                int damage = Mathf.Max(1, GameFlowController.Instance.Stats.TotalDamage / 6);
                foreach (var enemy in EnemyHealth.Active)
                {
                    if (!enemy.ImmuneToSkills && Near(enemy, hero, HeatRadius))
                        enemy.ApplyBurn(damage, 3, 0.5f);
                }
                VfxPlayer.Instance?.Play("ember", hero + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 0.8f + Vector3.up * 0.2f, new Color(1f, 0.5f, 0.2f));
            }
        }

        static bool Near(EnemyHealth enemy, Vector3 at, float radius)
        {
            Vector3 to = enemy.transform.position - at;
            to.y = 0f;
            return !enemy.IsDead && to.sqrMagnitude < radius * radius;
        }

        /// <summary>Topi Senyap swallows this hit.</summary>
        public bool Block()
        {
            if (Time.time < blockReady || !Worn(Relic.Hat))
                return false;
            blockReady = Time.time + BlockEvery;
            Vector3 hero = dash.transform.position;
            VfxPlayer.Instance?.Play("levelup", hero + Vector3.up * 0.5f, Moon);
            AudioService.Instance?.Play("freeze");
            return true;
        }

        /// <summary>Celana Kursi Kosong: this fall costs no life (once per floor).</summary>
        public bool Catch()
        {
            int floor = StageManager.Instance.Floor;
            if (caughtOn == floor || !Worn(Relic.Pants))
                return false;
            caughtOn = floor;
            GameFlowController.Instance.ui?.ShowToast("Celana Kursi Kosong menangkapmu! Nyawa tetap", new Color(1f, 0.8f, 0.4f));
            return true;
        }

        /// <summary>Tongkat Budi: a basic bolt that lands also hurts everyone around its target.</summary>
        public void Echo(EnemyHealth struck, int damage)
        {
            if (!Worn(Relic.Staff))
                return;
            Vector3 at = struck.transform.position;
            VfxPlayer.Instance?.Play("arcane", at + Vector3.up * 0.6f, new Color(0.8f, 0.5f, 1f));
            foreach (var enemy in EnemyHealth.Active.ToArray())
            {
                if (enemy != struck && Near(enemy, at, EchoRadius))
                    enemy.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(damage * EchoShare)), false);
            }
        }
    }
}
