using System.Collections;
using UnityEngine;

namespace SlimeBreaker
{
    public class EnemySpawner : MonoBehaviour
    {
        public BalanceConfig balance;
        public GameObject normalPrefab;
        public GameObject fastPrefab;
        public GameObject tankPrefab;
        /// <summary>Shooters: blue slimes throw water, red ones throw fire.</summary>
        public GameObject waterPrefab;
        public GameObject firePrefab;
        public GameObject bombPrefab;
        public GameObject bossPrefab;
        public RunManager run;
        public float arenaRadius = RunRules.ArenaRadius;

        /// <summary>Seconds the sign shows on the ground (and the minimap) before the slime stands there.</summary>
        public const float SignSeconds = 0.9f;

        float timer = 1.2f;
        int arriving;
        public bool Paused { get; set; }
        public int Stage { get; set; } = 1;

        void Update()
        {
            if (Paused || !GameFlowController.IsPlaying || balance == null || balance.phases == null)
                return;
            timer -= Time.deltaTime;
            if (timer > 0f)
                return;
            if (EnemyHealth.Active.Count + arriving >= balance.maxAliveEnemies)
            {
                timer = 0.4f;
                return;
            }

            float elapsed = run != null ? run.Elapsed : 0f;
            SpawnPhase phase = balance.phases[balance.phases.Length - 1];
            for (int i = 0; i < balance.phases.Length; i++)
            {
                if (elapsed <= balance.phases[i].untilSeconds)
                {
                    phase = balance.phases[i];
                    break;
                }
            }
            int floor = StageManager.Instance != null ? StageManager.Instance.Floor : Mathf.Max(1, Stage);
            Stage = floor;
            int band = Mathf.Max(1, (floor - 1) / RunRules.BossEvery + 1);
            float interval = phase.interval * Mathf.Pow(0.93f, Mathf.Max(0, band - 1)) * RunRules.SpawnIntervalScale;
            timer = Mathf.Max(0.28f, interval);
            Spawn(Pick(phase));
        }

        GameObject Pick(SpawnPhase phase)
        {
            int total = Mathf.Max(0, phase.normal) + Mathf.Max(0, phase.fast) + Mathf.Max(0, phase.tank) + Mathf.Max(0, phase.ranged) + Mathf.Max(0, phase.bomb);
            if (total <= 0)
                return normalPrefab;
            int roll = Random.Range(0, total);
            if (roll < phase.normal)
                return normalPrefab;
            roll -= phase.normal;
            if (roll < phase.fast)
                return fastPrefab;
            roll -= phase.fast;
            if (roll < phase.tank)
                return tankPrefab;
            roll -= phase.tank;
            if (roll < phase.bomb)
                return bombPrefab;
            return Random.value < 0.5f ? waterPrefab : firePrefab;
        }

        const float MinHeroDistance = 7f;

        void Spawn(GameObject prefab)
        {
            if (prefab == null)
                return;
            Vector3 position = Vector3.zero;
            for (int attempt = 0; attempt < 14; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(arenaRadius * 0.58f, arenaRadius * 0.86f);
                position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                // The hero starts each floor near the south door, inside the spawn ring: never spawn on top of them.
                var hero = PlayerHealth.Instance;
                if (hero != null && (hero.transform.position - position).sqrMagnitude < MinHeroDistance * MinHeroDistance)
                    continue;
                if (!Obstacles.Overlaps(position, 0.7f))
                    break;
            }
            StartCoroutine(Arrive(prefab, position));
        }

        IEnumerator Arrive(GameObject prefab, Vector3 position)
        {
            arriving++;
            int floor = Stage;
            var definition = prefab.GetComponent<EnemyHealth>().definition;
            GroundMark.Rune(position, 0.75f, SignSeconds, definition.signColor);
            Minimap.Ping(position, definition.signColor);
            for (float t = 0f; t < SignSeconds; t += GameFlowController.IsPlaying ? Time.deltaTime : 0f)
                yield return null;
            arriving--;
            // The floor ended (door, boss) while the sign was showing.
            if (Paused || Stage != floor)
                yield break;
            var instance = Instantiate(prefab, position, Quaternion.identity);
            instance.GetComponent<EnemyHealth>().Scale(floor);
            instance.GetComponent<EnemyChaseAI>().arenaRadius = arenaRadius;
            VfxPlayer.Instance?.Play("spawn", position + Vector3.up * 0.2f, definition.signColor);
        }
    }
}
