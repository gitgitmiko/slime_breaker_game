using System;

namespace SlimeBreaker
{
    /// <summary>Snapshot of an in-progress run so the player can continue after closing the game.</summary>
    [Serializable]
    public class RunSave
    {
        public int schemaVersion = 1;
        public int level = 1;
        public int stage = 1;
        public int floor = 1;
        public int floorKills;
        public int runSeed;
        public float elapsed;
        public int xp;
        public int hp = 100;
        public RunStats stats = new RunStats();
        public int[] skillKinds = Array.Empty<int>();
        public int[] skillLevels = Array.Empty<int>();
        public bool intermission;
        /// <summary>The door of this floor is open (on a boss floor: the boss is beaten).</summary>
        public bool floorCleared;
        /// <summary>Crystals earned whose ad had not been closed yet; the ad and the crystals come after resuming.</summary>
        public int crystalsOwed;
        /// <summary>Bit per town whose leader has given this run's blessing.</summary>
        public int blessedTowns;
        /// <summary>By place in <see cref="SideQuest.All"/>.</summary>
        public QuestState[] quests = Array.Empty<QuestState>();
        public int biome;
        public int weather;
        public int time;
        public int themeSeed;
        public ItemData[] items = Array.Empty<ItemData>();
        /// <summary>Equipped item id per <see cref="ItemSlot"/> (-1 = empty).</summary>
        public int[] equippedItems = { -1, -1, -1, -1, -1 };
        public int nextItemId = 1;
        /// <summary>Lives left (runs saved before lives existed start with the full count).</summary>
        public int lives = RunRules.HeroLives;

        public ArenaTheme ToTheme()
        {
            int floorValue = UnityEngine.Mathf.Max(1, floor > 0 ? floor : stage);
            int seed = themeSeed != 0 ? themeSeed : (runSeed != 0 ? runSeed : 1);
            return ArenaTheme.ForFloor(floorValue, seed);
        }
    }
}
