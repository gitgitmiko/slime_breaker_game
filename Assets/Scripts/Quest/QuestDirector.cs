using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SlimeBreaker
{
    /// <summary>
    /// Side quests over a run: who offers one, what counts towards it, and the parcel that lands before the hero when it is done
    /// (she cannot walk back down). An errand has to be finished before the next town. Everything belongs to the run and is saved with it.
    /// </summary>
    public class QuestDirector : MonoBehaviour
    {
        [Serializable]
        public class Card
        {
            public GameObject root;
            public Image icon;
            public Text text;
        }

        public static QuestDirector Instance { get; private set; }

        public DialogueBox box;
        public GameObject thingPrefab;
        /// <summary>By <see cref="QuestThingKind"/>.</summary>
        public Sprite[] things;
        public Card errandCard;
        public Card secretCard;

        public const int Flames = 3;
        public const int KillsPerFlame = 60;
        public const float SongSeconds = 60f;
        const float ShowSongFor = 6f;
        const float FireVigil = 10f;
        static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
        static readonly Color Violet = new Color(0.8f, 0.6f, 1f);
        static readonly (string name, Color color, float pitch)[] Notes =
        {
            ("MERAH", new Color(1f, 0.3f, 0.32f), 0.8f), ("KUNING", new Color(1f, 0.85f, 0.25f), 1f),
            ("HIJAU", new Color(0.35f, 0.95f, 0.45f), 1.2f), ("BIRU", new Color(0.35f, 0.65f, 1f), 1.42f)
        };

        public QuestState[] States { get; private set; }
        public Moci Runaway { get; private set; }
        /// <summary>Order of the crystals of Budi's song, as indices into the four colours.</summary>
        public int[] Melody { get; private set; }
        public float SongLeft { get; private set; }

        readonly Dictionary<string, int> chats = new Dictionary<string, int>();
        readonly List<QuestThing> crystals = new List<QuestThing>();
        int floor;
        int songSteps;
        float showSong;
        float vigil;
        float calm;
        float nextCard;
        int kindling;
        int sinceDrop;
        bool rivalCalled;
        SpriteRenderer ember;

        void Awake()
        {
            Instance = this;
            var saved = RunSaveService.PeekResume()?.quests;
            States = new QuestState[SideQuest.All.Length];
            for (int i = 0; i < States.Length; i++)
                States[i] = saved != null && i < saved.Length && saved[i] != null ? saved[i] : new QuestState();
        }

        void Start()
        {
            EnemyHealth.AnyDied += OnDied;
            PlayerHealth.Instance.LifeLost += OnLifeLost;
            PlayerHealth.Instance.Hurt += OnHurt;
        }

        void OnDestroy()
        {
            EnemyHealth.AnyDied -= OnDied;
            if (PlayerHealth.Instance != null)
            {
                PlayerHealth.Instance.LifeLost -= OnLifeLost;
                PlayerHealth.Instance.Hurt -= OnHurt;
            }
            if (Instance == this)
                Instance = null;
        }

        static bool InTown => StageManager.Instance.InTown;
        static int Town => Story.TownIndex(StageManager.Instance.Floor);

        bool Runs(int id) => States[id].stage == 1 && !Ready(id);
        bool Ready(int id) => States[id].stage == 1 && States[id].progress >= SideQuest.All[id].target;
        bool Fresh(int id) => States[id].stage == 0;

        static void Say(string text, Color color) => GameFlowController.Instance.ui?.ShowToast(text, color);

        // ---------------------------------------------------------------- talking

        /// <summary>This person has an errand to give; shown by a blue mark. Secret quests never show one.</summary>
        public bool Offers(Npc npc) => InTown && Fresh(Town) && npc.Person == TownPerson.Of(ArenaTheme.BiomeAtFloor(StageManager.Instance.Floor))[SideQuest.All[Town].giver];

        /// <summary>What a townsperson other than the leader says now.</summary>
        public StoryScene SceneFor(Npc npc, out Action after)
        {
            after = null;
            string name = npc.Person.name;
            if (Offers(npc))
            {
                int errand = Town;
                after = () => Begin(errand);
                return SideQuest.All[errand].offer;
            }
            chats.TryGetValue(name, out int before);
            chats[name] = before + 1;
            switch (name)
            {
                case "Penjaga Jati" when before >= 1 && Fresh(SideQuest.Moci):
                    after = HideMoci;
                    return SideQuest.JatiAdmits;
                case "Penjaga Senyap" when before == 1 && Fresh(SideQuest.Silence):
                    return SideQuest.SenyapWarms;
                case "Penjaga Senyap" when before >= 2 && Fresh(SideQuest.Silence):
                    after = () => Begin(SideQuest.Silence);
                    return SideQuest.All[SideQuest.Silence].offer;
                case "Ceu Permata" when Fresh(SideQuest.Song):
                    songSteps = Mathf.Max(songSteps, 1);
                    return SideQuest.PermataAsks;
                case "Mang Pahat" when songSteps >= 1 && Fresh(SideQuest.Song):
                    songSteps = 2;
                    return SideQuest.PahatAsks;
                case "Kilau" when songSteps >= 2 && Fresh(SideQuest.Song):
                    after = () => Begin(SideQuest.Song);
                    return SideQuest.All[SideQuest.Song].offer;
                case "Nenek Sutra" when Fresh(SideQuest.Rival) && SecretsDone >= 3:
                    after = () => Begin(SideQuest.Rival);
                    return SideQuest.All[SideQuest.Rival].offer;
            }
            return npc.Person.Chat();
        }

        public int SecretsDone => States.Skip(SideQuest.Moci).Count(state => state.stage == 2);

        void Begin(int id)
        {
            var quest = SideQuest.All[id];
            if (!Fresh(id))
                return;
            States[id].stage = 1;
            AudioService.Instance?.Play("equip");
            if (quest.Secret)
                Say("Quest rahasia: " + quest.title, Violet);
            else
                Say(quest.title + "  ·  LEGEND: " + quest.BonusText, Gold);
            nextCard = 0f;
            GameFlowController.Instance.PersistRun();
        }

        // ---------------------------------------------------------------- floors

        void Update()
        {
            var stage = StageManager.Instance;
            if (stage == null || StoryDirector.Instance != null && StoryDirector.Instance.Ending)
            {
                errandCard.root.SetActive(false);
                secretCard.root.SetActive(false);
                return;
            }
            if (floor != stage.Floor)
                Enter(stage.Floor);
            if (Time.unscaledTime >= nextCard)
            {
                nextCard = Time.unscaledTime + 0.25f;
                RefreshCards(stage);
            }
            bool quiet = GameFlowController.IsPlaying && !stage.Busy && !PlayerHealth.Instance.IsDead;
            calm = quiet && !box.Open ? calm + Time.deltaTime : 0f;
            if (!quiet)
                return;
            if (InTown)
                Watch();
            else
                Tick(stage);
            if (calm > 0.8f)
                Deliver();
        }

        /// <summary>A new floor: what still lies on the old one comes along, errands of the last town end, and this floor is laid out.</summary>
        void Enter(int now)
        {
            bool first = floor == 0;
            floor = now;
            foreach (var thing in QuestThing.Active.ToArray())
            {
                if (!crystals.Contains(thing))
                    thing.Touch();
                if (thing != null)
                    Destroy(thing.gameObject);
            }
            crystals.Clear();
            Melody = null;
            chats.Clear();
            vigil = songSteps = kindling = sinceDrop = 0;
            rivalCalled = false;
            if (Runaway != null)
                Destroy(Runaway.gameObject);
            if (InTown && !first)
            {
                for (int i = 0; i < States.Length; i++)
                {
                    if (!Runs(i) || SideQuest.All[i].TownFloor >= now)
                        continue;
                    States[i].stage = 3;
                    Say(SideQuest.All[i].title + ": tidak sempat selesai", new Color(0.75f, 0.72f, 0.85f));
                }
            }
            if (InTown || RunRules.IsBossFloor(now))
                return;
            for (int i = 0; i < SideQuest.Moci; i++)
            {
                if (Runs(i) && SideQuest.All[i].goal == QuestGoal.Search)
                    Scatter(i);
            }
            if (Runs(SideQuest.Moci))
                Runaway = Moci.Create(StageManager.Instance.spawner.normalPrefab, QuestThing.FreeSpot(4f, 13f, 6f), false, TouchMoci, MociHit);
            if (Runs(SideQuest.Song))
                LayOutSong();
        }

        /// <summary>Two or three per floor, so the search lasts a few floors.</summary>
        void Scatter(int id)
        {
            var quest = SideQuest.All[id];
            int count = Mathf.Min(quest.target - States[id].progress, 3);
            for (int i = 0; i < count; i++)
                Drop(id, QuestThing.FreeSpot(6f, RunRules.ArenaRadius - 3.5f, 5f));
        }

        QuestThing Drop(int id, Vector3 at)
        {
            at.y = 0f;
            var thing = Instantiate(thingPrefab, at, Quaternion.identity).GetComponent<QuestThing>();
            thing.Setup(things[(int)SideQuest.All[id].thing], Gold, 1f, found =>
            {
                Destroy(found.gameObject);
                found.enabled = false;
                Add(id);
                AudioService.Instance?.Play("equip", 0.8f, 1.15f);
                VfxPlayer.Instance?.Play("pickup", found.transform.position + Vector3.up * 0.8f, Gold);
            });
            return thing;
        }

        void Add(int id)
        {
            States[id].progress++;
            nextCard = 0f;
        }

        // ---------------------------------------------------------------- in town

        void HideMoci()
        {
            if (Runaway != null)
                return;
            // Behind the first house, seen from the street.
            var plan = StageManager.Instance.generator.Town;
            var house = plan.spots.Find(spot => spot.piece == TownLayout.Piece.HouseA).position;
            Vector3 back = (house - plan.NearestStreet(house)).normalized;
            Vector3 at = Obstacles.Resolve(house + back * 3.4f, 0.5f);
            Runaway = Moci.Create(StageManager.Instance.spawner.normalPrefab, at, true, () =>
            {
                box.Play(SideQuest.All[SideQuest.Moci].offer, null, () =>
                {
                    Runaway.Leave();
                    Begin(SideQuest.Moci);
                });
            }, null);
        }

        /// <summary>Whoever keeps still beside the great fire for a while is given an ember.</summary>
        void Watch()
        {
            if (Town != SideQuest.All[SideQuest.Ember].town || !Fresh(SideQuest.Ember))
                return;
            var hero = PlayerHealth.Instance;
            var fire = StageManager.Instance.generator.Town.spots.Find(spot => spot.piece == TownLayout.Piece.Landmark).position;
            Vector3 to = hero.transform.position - fire;
            to.y = 0f;
            bool still = to.magnitude < 5f && !hero.GetComponent<PlayerController>().IsMoving;
            float before = vigil;
            vigil = still ? vigil + Time.deltaTime : 0f;
            // Sparks drift over more and more: something is about to happen.
            if (still && Mathf.FloorToInt(vigil * 1.5f) > Mathf.FloorToInt(before * 1.5f) && vigil > 2f)
                VfxPlayer.Instance?.Play("ember", Vector3.Lerp(fire, hero.transform.position, vigil / FireVigil) + Vector3.up * 0.7f, new Color(1f, 0.6f, 0.25f));
            if (vigil < FireVigil)
                return;
            vigil = 0f;
            box.Play(SideQuest.All[SideQuest.Ember].offer, null, () => Begin(SideQuest.Ember));
        }

        // ---------------------------------------------------------------- on the way

        void Tick(StageManager stage)
        {
            for (int i = 0; i < SideQuest.Moci; i++)
            {
                var quest = SideQuest.All[i];
                if (!Runs(i) || quest.bonus != QuestBonus.InTime)
                    continue;
                States[i].seconds += Time.deltaTime;
                if (States[i].seconds > quest.limit)
                    Spoil(i);
            }
            bool carries = Runs(SideQuest.Ember);
            if (carries && (stage.Floor > 29 || stage.Floor == 29 && stage.FloorCleared))
            {
                Add(SideQuest.Ember);
                carries = false;
            }
            ShowEmber(carries);
            if (Melody != null)
                Sing();
            if (Runs(SideQuest.Rival) && stage.Floor == 96 && !rivalCalled && calm > 3f)
            {
                rivalCalled = true;
                stage.BeginRival((BossKind)(1 + stage.RunSeed % 9), () => Add(SideQuest.Rival));
            }
        }

        void OnDied(EnemyHealth enemy)
        {
            if (enemy.IsBoss)
                return;
            for (int i = 0; i < SideQuest.Moci; i++)
            {
                var quest = SideQuest.All[i];
                if (!Runs(i))
                    continue;
                if (quest.goal == QuestGoal.Defeat && (quest.slime == null || enemy.definition.name.EndsWith(quest.slime)))
                    Add(i);
                else if (quest.goal == QuestGoal.Gather && ++sinceDrop >= DropEvery(quest) && States[i].progress + QuestThing.Active.Count - crystals.Count < quest.target)
                {
                    sinceDrop = 0;
                    Drop(i, enemy.transform.position);
                }
            }
            if (Runs(SideQuest.Silence))
                Add(SideQuest.Silence);
            if (Runs(SideQuest.Ember) && States[SideQuest.Ember].hits > 0 && ++kindling >= KillsPerFlame)
            {
                kindling = 0;
                States[SideQuest.Ember].hits--;
                nextCard = 0f;
            }
        }

        /// <summary>Spreads the finds over about a floor and a half, whatever the floor's quota.</summary>
        static int DropEvery(SideQuest quest) => Mathf.Max(3, RunRules.KillQuota(quest.TownFloor + 1) * 3 / 2 / quest.target);

        void OnHurt()
        {
            for (int i = 0; i < SideQuest.Moci; i++)
            {
                if (Runs(i) && SideQuest.All[i].bonus == QuestBonus.FewHits && ++States[i].hits > SideQuest.All[i].limit)
                    Spoil(i);
            }
            if (Runs(SideQuest.Silence))
                States[SideQuest.Silence].progress = 0;
            if (Runs(SideQuest.Ember) && !InTown)
            {
                kindling = 0;
                if (++States[SideQuest.Ember].hits >= Flames)
                {
                    States[SideQuest.Ember].stage = 3;
                    ShowEmber(false);
                    Say("Bara terakhir padam...", new Color(0.7f, 0.7f, 0.8f));
                }
            }
            nextCard = 0f;
        }

        void OnLifeLost()
        {
            for (int i = 0; i < SideQuest.Moci; i++)
            {
                if (Runs(i) && SideQuest.All[i].bonus == QuestBonus.KeepLives)
                    Spoil(i);
            }
        }

        void Spoil(int id)
        {
            if (States[id].spoiled)
                return;
            States[id].spoiled = true;
            Say(SideQuest.All[id].title + ": hadiahnya kini RARE", UpgradeRarities.Color(UpgradeRarity.Rare));
        }

        void TouchMoci()
        {
            Add(SideQuest.Moci);
            AudioService.Instance?.Play("splash", 1f, 1.5f);
            if (Ready(SideQuest.Moci))
                Runaway.Leave();
            else
                Say("Kena! " + States[SideQuest.Moci].progress + " / " + SideQuest.All[SideQuest.Moci].target, Violet);
        }

        void MociHit()
        {
            States[SideQuest.Moci].progress = 0;
            nextCard = 0f;
            Say("Moci terkena bolt dan kabur. Coba lagi di lantai berikutnya", Violet);
        }

        void ShowEmber(bool on)
        {
            if (ember == null && on)
            {
                ember = new GameObject("CarriedEmber").AddComponent<SpriteRenderer>();
                ember.sprite = things[(int)QuestThingKind.Ember];
            }
            if (ember == null)
                return;
            ember.enabled = on;
            float size = 0.12f + 0.05f * (Flames - States[SideQuest.Ember].hits);
            ember.transform.localScale = Vector3.one * (size * (1f + 0.06f * Mathf.Sin(Time.time * 9f)));
            ember.transform.position = PlayerHealth.Instance.transform.position + Quaternion.Euler(0f, Time.time * 70f, 0f) * new Vector3(0.9f, 1.25f, 0f);
            if (Camera.main != null)
                ember.transform.rotation = Camera.main.transform.rotation;
        }

        // ---------------------------------------------------------------- Budi's song

        void LayOutSong()
        {
            float turn = Random.Range(0f, 90f);
            for (int i = 0; i < Notes.Length; i++)
            {
                // One in each quarter, in the open.
                Vector3 at = Vector3.zero;
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    at = Quaternion.Euler(0f, turn + i * 90f + Random.Range(-18f, 18f), 0f) * Vector3.forward * Random.Range(6f, 9f);
                    if (!Obstacles.Overlaps(at, 1f))
                        break;
                }
                int note = i;
                var crystal = Instantiate(thingPrefab, at, Quaternion.identity).GetComponent<QuestThing>();
                crystal.Setup(things[(int)QuestThingKind.Crystal], Notes[i].color, 1.5f, _ => Ring(note));
                crystal.icon.color = Color.Lerp(Notes[i].color, Color.white, 0.2f);
                crystals.Add(crystal);
            }
            NewSong();
        }

        void NewSong()
        {
            Melody = new int[SideQuest.All[SideQuest.Song].target];
            for (int i = 0; i < Melody.Length; i++)
            {
                // Never the same crystal twice in a row.
                Melody[i] = Random.Range(0, Notes.Length - (i > 0 ? 1 : 0));
                if (i > 0 && Melody[i] >= Melody[i - 1])
                    Melody[i]++;
            }
            States[SideQuest.Song].progress = 0;
            SongLeft = SongSeconds;
            showSong = ShowSongFor;
        }

        void Sing()
        {
            if (showSong > 0f)
            {
                float before = showSong;
                showSong -= Time.deltaTime;
                int Step(float left) => Mathf.FloorToInt((ShowSongFor - left) / ShowSongFor * Melody.Length);
                int step = Step(showSong);
                if (step < Melody.Length && (step != Step(before) || before >= ShowSongFor))
                    Chime(Melody[step]);
                return;
            }
            SongLeft -= Time.deltaTime;
            if (SongLeft > 0f)
                return;
            Say("Lagunya terputus. Dengarkan sekali lagi", Violet);
            NewSong();
        }

        void Chime(int note)
        {
            crystals[note].Flash();
            AudioService.Instance?.Play("itemselect", 1.6f, Notes[note].pitch);
        }

        void Ring(int note)
        {
            if (!Runs(SideQuest.Song) || showSong > 0f)
                return;
            Chime(note);
            if (Melody[States[SideQuest.Song].progress] == note)
            {
                Add(SideQuest.Song);
                if (!Ready(SideQuest.Song))
                    return;
                Melody = null;
                foreach (var crystal in crystals)
                    Destroy(crystal.gameObject);
                crystals.Clear();
                return;
            }
            States[SideQuest.Song].progress = 0;
            showSong = ShowSongFor;
            AudioService.Instance?.Play("discard");
            Say("Nada salah. Mulai dari awal", Violet);
        }

        // ---------------------------------------------------------------- reward

        /// <summary>A finished quest: the letter is read, then the parcel lies before her.</summary>
        void Deliver()
        {
            for (int i = 0; i < States.Length; i++)
            {
                if (!Ready(i))
                    continue;
                int id = i;
                var quest = SideQuest.All[id];
                box.Play(quest.done, null, () =>
                {
                    States[id].stage = 2;
                    var hero = PlayerHealth.Instance.transform;
                    Vector3 toMiddle = Vector3.ClampMagnitude(-hero.position, 1f) * 2.4f;
                    Vector3 at = hero.position + (toMiddle.magnitude > 1.5f ? toMiddle : Vector3.forward * 2.4f);
                    Inventory.Instance.Spawn(quest.Reward(States[id].spoiled), Obstacles.Resolve(at, 0.8f), true);
                    VfxPlayer.Instance?.Play("levelup", at, Gold);
                    GameFlowController.Instance.PersistRun();
                });
                AudioService.Instance?.Play("powerupspawn");
                return;
            }
        }

        // ---------------------------------------------------------------- cards under the main quest

        void RefreshCards(StageManager stage)
        {
            bool shown = stage.ActiveBoss == BossKind.None && !box.Open;
            int errand = Array.FindIndex(States, 0, SideQuest.Moci, state => state.stage == 1);
            int secret = Array.FindIndex(States, SideQuest.Moci, state => state.stage == 1);
            Show(errandCard, shown ? errand : -1);
            Show(secretCard, shown ? secret : -1);
            // Without an errand the secret quest moves up to its place.
            var place = (RectTransform)secretCard.root.transform;
            var first = (RectTransform)errandCard.root.transform;
            place.anchoredPosition = first.anchoredPosition + (errandCard.root.activeSelf ? new Vector2(0f, -62f) : Vector2.zero);
        }

        void Show(Card card, int id)
        {
            card.root.SetActive(id >= 0);
            if (id < 0)
                return;
            card.text.text = Line(id);
            var quest = SideQuest.All[id];
            card.icon.sprite = quest.Secret ? Inventory.Instance.relicIcons[(int)quest.relic - 1]
                : quest.goal == QuestGoal.Defeat ? Inventory.Instance.IconFor(quest.slot) : things[(int)quest.thing];
        }

        string Line(int id)
        {
            var quest = SideQuest.All[id];
            var state = States[id];
            string count = "  " + Mathf.Min(state.progress, quest.target) + " / " + quest.target;
            switch (quest.goal)
            {
                case QuestGoal.CarryEmber:
                    return quest.title + "  api " + (Flames - state.hits) + " / " + Flames + "  sampai lantai 29";
                case QuestGoal.Rival:
                    return quest.title + "  lantai 96";
                case QuestGoal.Song:
                    if (Melody == null)
                        return quest.title + "  di lantai berikutnya";
                    if (showSong > 0f)
                        return "Ingat: " + string.Join(" ", Melody.Select(note => "<color=#" + ColorUtility.ToHtmlStringRGB(Notes[note].color) + ">" + Notes[note].name + "</color>"));
                    return quest.title + count + "  " + Mathf.CeilToInt(SongLeft) + " dtk";
                case QuestGoal.TouchMoci:
                case QuestGoal.Unhurt:
                    return quest.title + count;
            }
            var rarity = state.spoiled ? UpgradeRarity.Rare : UpgradeRarity.Legend;
            string extra = string.Empty;
            if (!state.spoiled && quest.bonus == QuestBonus.InTime)
            {
                int left = Mathf.Max(0, Mathf.CeilToInt(quest.limit - state.seconds));
                extra = "  " + left / 60 + ":" + (left % 60).ToString("00");
            }
            else if (!state.spoiled && quest.bonus == QuestBonus.FewHits)
                extra = "  luka " + state.hits + "/" + quest.limit;
            return quest.title + count + extra + "  <color=#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(UpgradeRarities.Color(rarity), Color.white, 0.35f)) + ">" + UpgradeRarities.Name(rarity) + "</color>";
        }
    }
}
