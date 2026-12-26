using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// Run inventory: up to <see cref="Capacity"/> items and one equipped item per slot. Equipped gear feeds the
    /// RunStats gear fields (ATK, HP, DEF, move speed). Also drops loot: 5% per slime kill, four items from a boss
    /// (one guaranteed Ultra).
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        public static Inventory Instance { get; private set; }

        public const int Capacity = 40;

        public ItemPickup pickupPrefab;
        /// <summary>By <see cref="Relic"/>, without None.</summary>
        public Sprite[] relicIcons;
        /// <summary>Indexed by <see cref="ItemSlot"/>.</summary>
        public Sprite[] slotIcons = new Sprite[ItemCatalog.SlotCount];

        public readonly List<ItemData> Items = new List<ItemData>();
        readonly int[] equipped = { -1, -1, -1, -1, -1 };
        int nextId = 1;

        public event Action Changed;

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            EnemyHealth.AnyDied += OnEnemyDied;
        }

        void OnDisable()
        {
            EnemyHealth.AnyDied -= OnEnemyDied;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool IsFull => Items.Count >= Capacity;

        public Sprite IconFor(ItemSlot slot)
        {
            int index = (int)slot;
            return slotIcons != null && index < slotIcons.Length ? slotIcons[index] : null;
        }

        public Sprite IconFor(ItemData item) => item.relic > 0 ? relicIcons[item.relic - 1] : IconFor(item.Slot);

        public ItemData Find(int id) => Items.Find(item => item.id == id);

        public ItemData Equipped(ItemSlot slot) => equipped[(int)slot] >= 0 ? Find(equipped[(int)slot]) : null;

        public bool IsEquipped(ItemData item) => item != null && equipped[item.slot] == item.id;

        /// <summary>Adds an item (auto-equips it when that slot is empty). False when the bag is full.</summary>
        public bool Add(ItemData item)
        {
            if (item == null || IsFull)
                return false;
            item.id = nextId++;
            Items.Add(item);
            if (equipped[item.slot] < 0)
                Equip(item.id);
            else
                Changed?.Invoke();
            return true;
        }

        public void Equip(int id)
        {
            var item = Find(id);
            if (item == null)
                return;
            equipped[item.slot] = item.id;
            Recompute();
        }

        /// <summary>
        /// The strongest item for a slot (<see cref="ItemData.Power"/>); what is worn stays when nothing beats it, null when there
        /// is none. A worn relic always stays: its effect does not show in the numbers.
        /// </summary>
        public ItemData Best(ItemSlot slot)
        {
            var best = Equipped(slot);
            if (best != null && best.relic > 0)
                return best;
            foreach (var item in Items)
            {
                if (item.Slot == slot && (best == null || item.Power > best.Power))
                    best = item;
            }
            return best;
        }

        /// <summary>Wears the strongest item in every slot. Returns how many slots changed.</summary>
        public int EquipBest()
        {
            int changed = 0;
            for (int slot = 0; slot < equipped.Length; slot++)
            {
                var best = Best((ItemSlot)slot);
                if (best == null || IsEquipped(best))
                    continue;
                equipped[slot] = best.id;
                changed++;
            }
            if (changed > 0)
                Recompute();
            return changed;
        }

        public void Unequip(ItemSlot slot)
        {
            equipped[(int)slot] = -1;
            Recompute();
        }

        public void Discard(int id)
        {
            var item = Find(id);
            if (item == null)
                return;
            if (IsEquipped(item))
                equipped[item.slot] = -1;
            Items.Remove(item);
            Recompute();
        }

        /// <summary>Push equipped gear into RunStats and resize the hero's HP bar.</summary>
        public void Recompute()
        {
            var stats = GameFlowController.Instance != null ? GameFlowController.Instance.Stats : null;
            if (stats != null)
            {
                int beforeMax = stats.TotalMaxHealth;
                stats.gearDamage = 0;
                stats.gearHealth = 0;
                stats.gearDefense = 0f;
                stats.gearSpeed = 0f;
                for (int slot = 0; slot < equipped.Length; slot++)
                {
                    var item = equipped[slot] >= 0 ? Find(equipped[slot]) : null;
                    if (item == null)
                    {
                        equipped[slot] = -1;
                        continue;
                    }
                    stats.gearDamage += item.damage;
                    stats.gearHealth += item.health;
                    stats.gearDefense += item.defense;
                    stats.gearSpeed += item.speed;
                }
                int gained = stats.TotalMaxHealth - beforeMax;
                PlayerHealth.Instance?.SetMaxHealth(stats.TotalMaxHealth, Mathf.Max(0, gained));
            }
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ selling

        /// <summary>
        /// Sells the listed items (worn items are skipped) and adds their gold to the saved total. Returns the gold earned.
        /// </summary>
        public int Sell(IEnumerable<int> ids, out int sold)
        {
            int gold = 0;
            sold = 0;
            if (ids == null)
                return 0;
            foreach (int id in new List<int>(ids))
            {
                var item = Find(id);
                if (item == null || IsEquipped(item))
                    continue;
                gold += item.SellValue;
                Items.Remove(item);
                sold++;
            }
            if (sold == 0)
                return 0;
            var save = SaveService.Load();
            save.gold += gold;
            SaveService.Save(save);
            Recompute();
            AudioService.Instance?.Play("sell");
            GameFlowController.Instance?.PersistRun();
            return gold;
        }

        /// <summary>Ids of unworn items of one rarity (and one level, or every level when level is 0): the "auto select" set.</summary>
        public List<int> Matching(UpgradeRarity rarity, int level)
        {
            var ids = new List<int>();
            foreach (var item in Items)
            {
                if (item.relic == 0 && item.Rarity == rarity && (level <= 0 || item.band == level) && !IsEquipped(item))
                    ids.Add(item.id);
            }
            return ids;
        }

        // ------------------------------------------------------------------ save / resume

        public void Capture(RunSave data)
        {
            data.items = Items.ToArray();
            data.equippedItems = (int[])equipped.Clone();
            data.nextItemId = nextId;
        }

        public void Restore(RunSave data)
        {
            Items.Clear();
            if (data != null && data.items != null)
            {
                foreach (var item in data.items)
                {
                    if (item != null && item.slot >= 0 && item.slot < ItemCatalog.SlotCount)
                        Items.Add(item);
                }
            }
            for (int i = 0; i < equipped.Length; i++)
                equipped[i] = data != null && data.equippedItems != null && i < data.equippedItems.Length ? data.equippedItems[i] : -1;
            nextId = 1;
            foreach (var item in Items)
                nextId = Mathf.Max(nextId, item.id + 1);
            if (data != null)
                nextId = Mathf.Max(nextId, data.nextItemId);
            Recompute();
        }

        // ------------------------------------------------------------------ loot

        void OnEnemyDied(EnemyHealth enemy)
        {
            // A boss lets go of its loot when it bursts (StageManager.BossFalls).
            if (!enemy.IsBoss)
                DropLoot(enemy, -1f);
        }

        /// <summary>Roll loot for a dead enemy (slime chance ItemCatalog.DropChance unless overridden; bosses always drop 4).</summary>
        public void DropLoot(EnemyHealth enemy, float chanceOverride)
        {
            if (enemy == null || pickupPrefab == null)
                return;
            int floor = StageManager.Instance != null ? StageManager.Instance.Floor : 1;
            Vector3 origin = enemy.transform.position;
            if (enemy.IsBoss)
            {
                var drops = ItemCatalog.RollBossDrops(() => UnityEngine.Random.value, floor);
                for (int i = 0; i < drops.Count; i++)
                {
                    float angle = (i + 0.5f) / drops.Count * Mathf.PI * 2f;
                    Spawn(drops[i], origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.6f);
                }
                return;
            }
            if (UnityEngine.Random.value < (chanceOverride >= 0f ? chanceOverride : ItemCatalog.DropChance))
                Spawn(ItemCatalog.Roll(() => UnityEngine.Random.value, floor), origin);
        }

        /// <summary><paramref name="gift"/>: the parcel of a quest, which glows whatever its rarity.</summary>
        public ItemPickup Spawn(ItemData item, Vector3 position, bool gift = false)
        {
            if (pickupPrefab == null || item == null)
                return null;
            position.y = 0f;
            float limit = RunRules.ArenaRadius * 0.5f - 1f;
            if (position.magnitude > limit)
                position = position.normalized * limit;
            var pickup = Instantiate(pickupPrefab, position, Quaternion.identity);
            pickup.Configure(item, IconFor(item), gift);
            return pickup;
        }
    }
}
