using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SlimeBreaker
{
    /// <summary>
    /// Runs the main story over a run: the opening, the talk with each town's leader (which opens the way on the first time), a
    /// memory after each boss, the meeting on floor 100 and the feast. Scenes seen once are kept in the meta save and do not
    /// interrupt later runs; a leader's blessing can be had once per run.
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        public static StoryDirector Instance { get; private set; }

        /// <summary>Levels a town's leader gives, in place of the fights its floor does not have.</summary>
        public const int BlessingLevels = 2;

        public DialogueBox box;
        public ScreenFader fader;
        public FollowCamera cameraRig;
        public ArenaGenerator generator;
        public GameObject baoPrefab;
        public GameObject feastTable;
        public GameObject tracker;
        public Text trackerText;

        /// <summary>Bit per town whose leader has blessed this run (saved with it).</summary>
        public int Blessed { get; private set; }
        public bool Ending { get; private set; }

        SaveData save;
        int pendingMemory;
        float calm;
        float nextTracker;
        Transform stageSubject;
        Transform bao;

        /// <summary>She learns her name from the first memory.</summary>
        public static string WitchName => (SaveService.Load().storyMemories & 1) != 0 ? "Nila" : "Penyihir";

        void Awake()
        {
            Instance = this;
            save = SaveService.Load();
        }

        void Start()
        {
            var resume = RunSaveService.PeekResume();
            Blessed = resume != null ? resume.blessedTowns : 0;
            box.LineStarted += OnLine;
        }

        void OnDestroy()
        {
            box.LineStarted -= OnLine;
            if (Instance == this)
                Instance = null;
        }

        static void Change(Action<SaveData> change)
        {
            var data = SaveService.Load();
            change(data);
            SaveService.Save(data);
            if (Instance != null)
                Instance.save = data;
        }

        static bool Has(int bits, int index) => (bits & 1 << index) != 0;

        /// <summary>The leader of this town has a story to tell that the player does not know yet.</summary>
        public bool TownUnheard(int floor) => RunRules.IsTownFloor(floor) && !Has(save.storyTowns, Story.TownIndex(floor));

        /// <summary>The leader wants to see the witch: news of the story, or this run's blessing.</summary>
        public bool LeaderWaits(int floor) => RunRules.IsTownFloor(floor) && (TownUnheard(floor) || !Has(Blessed, Story.TownIndex(floor)));

        public StoryScene SceneFor(Npc npc, out Action after)
        {
            after = null;
            if (!npc.IsLeader)
                return QuestDirector.Instance != null ? QuestDirector.Instance.SceneFor(npc, out after) : npc.Person.Chat();
            int floor = StageManager.Instance.Floor;
            int town = Story.TownIndex(floor);
            bool unheard = TownUnheard(floor);
            if (LeaderWaits(floor))
                after = () => LeaderDone(floor, town);
            return unheard ? npc.Person.WithHint(Story.Town(town)) : npc.Person.Hint();
        }

        void LeaderDone(int floor, int town)
        {
            Change(data => data.storyTowns |= 1 << town);
            var stage = StageManager.Instance;
            stage.OpenTownGate();
            if (Has(Blessed, town))
                return;
            Blessed |= 1 << town;
            var flow = GameFlowController.Instance;
            var hero = PlayerHealth.Instance;
            hero.Heal(hero.Max);
            flow.ui?.ShowToast("Berkah kota: HP penuh dan +" + BlessingLevels + " level", new Color(1f, 0.85f, 0.4f));
            flow.PersistRun();
            for (int i = 0; i < BlessingLevels; i++)
                flow.BeginLevelUp();
        }

        void Update()
        {
            var stage = StageManager.Instance;
            if (stage == null || Ending)
                return;
            if (Time.unscaledTime >= nextTracker)
            {
                nextTracker = Time.unscaledTime + 0.4f;
                RefreshTracker(stage);
            }
            if (stage.FloorCleared && MemoryUnseen(stage.Floor))
                pendingMemory = stage.Floor / RunRules.BossEvery;
            // Wait for a quiet moment: no level-up cards, no doors, no EXP still flying in.
            calm = GameFlowController.IsPlaying && !stage.Busy && !box.Open && !PlayerHealth.Instance.IsDead ? calm + Time.deltaTime : 0f;
            if (calm < 1.2f)
                return;
            if (!save.storyOpening && stage.Floor == 1)
                box.Play(Story.Opening, null, () => Change(data => data.storyOpening = true));
            else if (pendingMemory > 0 && FindAnyObjectByType<XPOrb>() == null)
                PlayMemory(pendingMemory);
        }

        bool MemoryUnseen(int floor) => RunRules.IsBossFloor(floor) && floor < RunRules.MaxFloor && !Has(save.storyMemories, floor / RunRules.BossEvery - 1);

        /// <summary>The boss of this floor has just fallen: its memory comes back at once (Update catches it later if the run was closed).</summary>
        public void Remember(int floor)
        {
            if (MemoryUnseen(floor))
                PlayMemory(floor / RunRules.BossEvery);
        }

        void PlayMemory(int number)
        {
            AudioService.Instance?.Play("revive");
            box.Play(Story.Memory(number), null, () =>
            {
                pendingMemory = 0;
                Change(data => data.storyMemories |= 1 << (number - 1));
                GameFlowController.Instance?.ui?.ShowToast("Kenangan " + number + " / " + Story.Memories + " kembali", new Color(0.8f, 0.6f, 1f));
            });
        }

        void RefreshTracker(StageManager stage)
        {
            bool fight = stage.ActiveBoss != BossKind.None;
            tracker.SetActive(!fight && !box.Open);
            trackerText.text = Objective(stage.Floor, stage.FloorCleared, LeaderWaits(stage.Floor));
        }

        /// <summary>The next step of the main quest.</summary>
        public static string Objective(int floor, bool cleared, bool leaderWaits)
        {
            if (RunRules.IsTownFloor(floor) && leaderWaits)
                return "Temui " + TownPerson.Of(ArenaTheme.BiomeAtFloor(floor))[0].name;
            // Towns and bosses alternate every five floors.
            int done = cleared || RunRules.IsTownFloor(floor) ? floor : floor - 1;
            int next = (done / 5 + 1) * 5;
            if (RunRules.IsTownFloor(next))
                return "Naik ke " + TownLayout.For(ArenaTheme.BiomeAtFloor(next)).name + " (lantai " + next + ")";
            return next >= RunRules.MaxFloor
                ? "Temui Bao di lantai " + RunRules.MaxFloor
                : "Kalahkan " + BossCatalog.DisplayName((BossKind)(next / RunRules.BossEvery)) + " (lantai " + next + ")";
        }

        // ---------------------------------------------------------------- floor 100

        /// <summary>Bao speaks before the last fight.</summary>
        public void BeginDuel(Transform boss)
        {
            bao = boss;
            box.Play(Story.Duel);
        }

        /// <summary>The last boss has fallen: forgiveness, the feast, and only then the victory screen.</summary>
        public void BeginEnding()
        {
            if (!Ending)
                StartCoroutine(PlayEnding());
        }

        IEnumerator PlayEnding()
        {
            Ending = true;
            tracker.SetActive(false);
            var flow = GameFlowController.Instance;
            PlayerHealth.Instance.GiveInvulnerability(600f);
            yield return Watch(Story.Sorry);
            flow.BeginDialogue();
            yield return fader.FadeOut(0.8f);
            SetTheTable();
            yield return fader.FadeIn(1f);
            var sparks = StartCoroutine(Fireworks());
            yield return Watch(Story.Feast);
            yield return Watch(Story.Finale);
            StopCoroutine(sparks);
            Change(data => data.storyEnding = true);
            flow.EndRun(true);
        }

        IEnumerator Watch(StoryScene scene)
        {
            bool over = false;
            while (!box.Play(scene, null, () => over = true))
                yield return null;
            while (!over)
                yield return null;
        }

        /// <summary>The square of the capital at night, one long table, and everyone who helped on the way up.</summary>
        void SetTheTable()
        {
            generator.Generate(new ArenaTheme(Biome.Royal, Weather.Clear, TimeOfDay.Night, 9595), true);
            foreach (var npc in Npc.Active.ToArray())
                DestroyImmediate(npc.gameObject);
            // The run is over; the last boss's loot must not lie on the table.
            foreach (var drop in ItemPickup.Active.ToArray())
                Destroy(drop.gameObject);
            var middle = new Vector3(0f, 0f, 8.4f);
            foreach (var prop in generator.Root.GetComponentsInChildren<Obstacle>())
            {
                Vector3 off = prop.transform.position - middle;
                if (Mathf.Abs(off.x) < 3.4f && Mathf.Abs(off.z) < 7.5f && !prop.name.Contains("House"))
                    prop.gameObject.SetActive(false);
            }
            // The model's head end lies to the south.
            Instantiate(feastTable, middle, Quaternion.Euler(0f, 180f, 0f), generator.Root);

            // Leaders along both sides, Bao at the head between Nila and the king.
            int seat = 0;
            foreach (Biome biome in Enum.GetValues(typeof(Biome)))
            {
                var person = TownPerson.Of(biome)[0];
                bool king = biome == Biome.Royal;
                float side = seat % 2 == 0 ? -1f : 1f;
                var place = king ? middle + new Vector3(1.35f, 0f, 5.1f) : middle + new Vector3(side * 1.75f, 0f, 3.2f - seat / 2 * 1.65f);
                // Turned to the table and a little to the camera in the south.
                var facing = king ? new Vector3(-0.25f, 0f, -1f) : new Vector3(-side, 0f, -0.75f);
                if (!king)
                    seat++;
                var npc = Instantiate(generator.leaders[(int)biome], place, Quaternion.LookRotation(facing, Vector3.up), generator.Root).GetComponent<Npc>();
                npc.Setup(person, Color.white);
                npc.Seated = true;
                box.cast.Add(npc);
            }
            bao = Instantiate(baoPrefab, middle + new Vector3(0f, 0.55f, 5.2f), Quaternion.LookRotation(Vector3.back, Vector3.up), generator.Root).transform;
            BossCatalog.Paint(bao.gameObject, BossKind.Royal);

            var hero = PlayerHealth.Instance;
            var body = hero.GetComponent<CharacterController>();
            body.enabled = false;
            hero.transform.SetPositionAndRotation(middle + new Vector3(-1.35f, 0f, 5.1f), Quaternion.LookRotation(new Vector3(0.25f, 0f, -1f), Vector3.up));
            body.enabled = true;
            for (int i = -1; i <= 1; i += 2)
            {
                var lamp = new GameObject("FeastLight").AddComponent<Light>();
                lamp.transform.SetParent(generator.Root, false);
                lamp.transform.position = middle + new Vector3(0f, 3.4f, i * 2.8f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.66f, 0.34f);
                lamp.range = 9f;
                lamp.intensity = 7f;
                lamp.shadows = LightShadows.None;
            }
            cameraRig.seeThrough = false;
            Look(middle + new Vector3(0f, 0f, 1.2f), new Vector3(0f, 5f, -9.5f));
            cameraRig.Recenter();
        }

        IEnumerator Fireworks()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(0.35f, 0.9f));
                var at = new Vector3(Random.Range(-6f, 6f), Random.Range(5f, 8f), Random.Range(14f, 19f));
                var spark = VfxPlayer.Instance?.Play(Random.value < 0.5f ? "levelup" : "pickup", at, Color.HSVToRGB(Random.value, 0.6f, 1f));
                if (spark != null)
                    spark.transform.localScale = Vector3.one * Random.Range(1.5f, 3f);
            }
        }

        void Look(Vector3 at, Vector3 offset, float yaw = 0f)
        {
            if (stageSubject == null)
                stageSubject = new GameObject("StorySubject").transform;
            stageSubject.position = at;
            cameraRig.Focus(stageSubject, float.MaxValue, offset, 0.6f, yaw);
        }

        /// <summary>Camera for scenes that play in the world without a townsperson: on Bao, on Nila, on whoever speaks at the table.</summary>
        void OnLine(string who)
        {
            if (box.Speaker != null || box.Scene.picture != null)
                return;
            var hero = PlayerHealth.Instance.transform;
            if (box.Scene == Story.Duel)
            {
                bool witch = who == Story.Witch;
                var target = witch ? hero : bao;
                if (target != null)
                    Look(target.position, witch ? new Vector3(0f, 2.4f, 4.6f) : new Vector3(0f, 3.4f, -7.5f));
                return;
            }
            if (box.Scene != Story.Feast)
                return;
            var speaker = box.cast.Find(npc => npc.Person.name == who);
            Vector3 table = generator.Root.position + new Vector3(0f, 0f, 9.6f);
            if (who == Story.Narrator)
                Look(table, new Vector3(0f, 5f, -9.5f));
            else if (speaker != null)
            {
                // From across the table, over the heads of the other side; the king sits at the end and is seen from below it.
                float side = speaker.transform.position.x;
                bool head = speaker.transform.position.z > table.z + 3f;
                Look(speaker.transform.position + new Vector3(head ? -0.5f : 0f, 0f, 0f), new Vector3(0f, 2.3f, -4.2f), head ? 0f : Mathf.Sign(side) * 62f);
            }
            else
                Look(new Vector3(who == Story.Witch ? -0.7f : 0f, 0f, 13.4f), new Vector3(0f, 2.3f, -5f));
        }
    }
}
