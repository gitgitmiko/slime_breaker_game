namespace SlimeBreaker
{
    /// <summary>
    /// Shared run limits and balance: 100 floors, hero levels to 999, a power-up every ten hero levels, a biome every ten
    /// floors, and a boss every ten floors.
    /// </summary>
    public static class RunRules
    {
        public const int MaxHeroLevel = 999;
        public const int MaxFloor = 100;
        public const int BossEvery = 10;
        public const int PowerUpEvery = 10;
        public const int BossHealthPerTier = 22500;
        public const float BossEnrageHealth = 0.3f;
        public const int BossBasicDamage = 50;
        public const int BossSkillDamage = 100;
        public const int BossEnrageDamage = 200;
        public const int KillsPerFloorStep = 10;
        public const int HeroDamagePerLevel = 10;
        public const int SlimeDamagePerFloor = 1;
        public const float SlimeHealthPerFloor = 0.1f;
        public const int BossDamagePerFloor = 3;
        public const float SlimeHealthScale = 0.85f;
        public const float MonsterDamageScale = 0.75f;
        public const float SpawnIntervalScale = 1.15f;
        public const float XpScale = 1.25f;
        /// <summary>What one lobby (permanent) rank adds to every run.</summary>
        public const int PermanentDamage = 2;
        public const int PermanentHealth = 20;
        public const float PermanentSpeed = 0.05f;
        public const float ArenaRadius = 22f;
        /// <summary>Lives per run; HP reaching zero spends one and the hero gets back up with full HP.</summary>
        public const int HeroLives = 3;
        /// <summary>Seconds the "New Game / Continue" choice waits once every life is gone.</summary>
        public const float ContinueSeconds = 5f;
        /// <summary>Invulnerability after losing a life or continuing.</summary>
        public const float ReviveInvulnerability = 3f;
        /// <summary>Time the hero lies on the ground after losing a life, before getting back up.</summary>
        public const float DownSeconds = 1.8f;

        public static bool IsBossFloor(int floor)
        {
            return floor > 0 && floor <= MaxFloor && floor % BossEvery == 0;
        }

        /// <summary>Safe floor with a town, halfway between two bosses (5, 15, ... 95): one in every biome.</summary>
        public static bool IsTownFloor(int floor)
        {
            return floor > 0 && floor <= MaxFloor && floor % BossEvery == BossEvery / 2;
        }

        public static int BossTier(int floor)
        {
            if (!IsBossFloor(floor))
                return 0;
            return floor / BossEvery;
        }

        /// <summary>Regular slimes to clear before the floor advances. Floor N needs N×10 kills. Boss floors skip this quota.</summary>
        public static int KillQuota(int floor)
        {
            if (IsBossFloor(floor) || IsTownFloor(floor))
                return 0;
            return UnityEngine.Mathf.Max(1, floor) * KillsPerFloorStep;
        }

        public static int SlimeContactDamage(int baseDamage, int floor)
        {
            return Scale(baseDamage + UnityEngine.Mathf.Max(0, floor - 1) * SlimeDamagePerFloor, MonsterDamageScale);
        }

        public static int SlimeMaxHealth(int baseHealth, int floor)
        {
            int extra = UnityEngine.Mathf.Max(0, floor - 1);
            return Scale(baseHealth, (1f + extra * SlimeHealthPerFloor) * SlimeHealthScale);
        }

        public static int BossContactDamage(int floor)
        {
            return Scale(BossBasicDamage + UnityEngine.Mathf.Max(0, floor - 1) * BossDamagePerFloor, MonsterDamageScale);
        }

        public static int BossSkillDamageAt(int floor, bool enraged)
        {
            int baseline = enraged ? BossEnrageDamage : BossSkillDamage;
            return Scale(baseline + UnityEngine.Mathf.Max(0, floor - 1) * BossDamagePerFloor, MonsterDamageScale);
        }

        static int Scale(int value, float multiplier) => UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(value * multiplier));
    }
}
