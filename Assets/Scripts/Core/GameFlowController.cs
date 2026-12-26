using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeBreaker
{
    public class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

        public GameState State { get; private set; } = GameState.Playing;
        public BalanceConfig balance;
        public RunStats Stats { get; private set; }
        public UIController ui;
        public UpgradeManager upgrades;
        public RunManager run;
        public AudioService audioService;
        public PowerUpSpawner powerUps;
        public AdService ads;

        /// <summary>Seconds left on the New Game / Continue choice (counts only while no ad is showing).</summary>
        public float ContinueTimeLeft { get; private set; }
        public bool WatchingAd { get; private set; }

        int queuedLevelUps;
        UpgradeOffer[] currentChoices;
        public UpgradeOffer[] CurrentChoices => currentChoices;

        void Awake()
        {
            Instance = this;
            var save = SaveService.Load();
            var resume = RunSaveService.PeekResume();
            if (resume != null && resume.stats != null)
            {
                Stats = resume.stats;
                Stats.level = Mathf.Max(1, resume.level);
            }
            else
            {
                Stats = new RunStats();
                if (balance != null)
                {
                    Stats.damage = balance.baseDamage;
                    Stats.moveSpeed = balance.baseMoveSpeed;
                    Stats.maxHealth = balance.baseHealth;
                    Stats.attackCooldown = balance.baseAttackCooldown;
                    Stats.dashCooldown = balance.baseDashCooldown;
                }
            }
            Stats.ApplyPermanent(save);
            Time.timeScale = 1f;
            State = GameState.Playing;
        }

        IEnumerator Start()
        {
            var resume = RunSaveService.PeekResume();
            if (resume != null)
                ApplyResume(resume);
            else
            {
                // PlayerHealth may have woken before the run stats existed; start at the real max (permanent HP rank).
                int max = Stats != null ? Stats.TotalMaxHealth : 100;
                PlayerHealth.Instance?.SetMaxHealth(max, max);
            }
            yield return null;
            RunSaveService.FinishResume();
            PersistRun();
        }

        void ApplyResume(RunSave data)
        {
            PlayerHealth.Instance?.Restore(data.hp);
            XPManager.Instance?.Restore(data.xp);
            run?.Restore(data.elapsed);
            var catalog = powerUps != null ? powerUps.skills : null;
            SkillController.Instance?.RestoreFrom(data.skillKinds, data.skillLevels, catalog);
            Inventory.Instance?.Restore(data);
            PlayerHealth.Instance?.Restore(data.hp);
            PlayerHealth.Instance?.RestoreLives(data.lives);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            Time.timeScale = 1f;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                PersistRun();
        }

        void OnApplicationQuit()
        {
            PersistRun();
        }

        void Update()
        {
            if (State != GameState.OutOfLives || WatchingAd)
                return;
            ContinueTimeLeft = Mathf.Max(0f, ContinueTimeLeft - Time.unscaledDeltaTime);
            ui?.SetContinueCountdown(ContinueTimeLeft, RunRules.ContinueSeconds);
            if (ContinueTimeLeft <= 0f)
                EndRun(false);
        }

        /// <summary>Every life is gone: freeze and offer New Game or Continue (after a full-screen ad) for a few seconds.</summary>
        public void OutOfLives()
        {
            if (State == GameState.Victory || State == GameState.Defeat || State == GameState.OutOfLives)
                return;
            State = GameState.OutOfLives;
            Time.timeScale = 0f;
            WatchingAd = false;
            ContinueTimeLeft = RunRules.ContinueSeconds;
            ui?.HideLevelUp();
            ui?.ShowContinue(ContinueTimeLeft, RunRules.ContinueSeconds);
            // Polling starts a fresh load if the last one failed, so the ad has the countdown to arrive.
            _ = ads != null && ads.RewardedAvailable;
        }

        /// <summary>"Game Baru": the run ends as a defeat (gold is banked) and a fresh run starts.</summary>
        public void NewGame()
        {
            if (State != GameState.OutOfLives || WatchingAd)
                return;
            EndRun(false);
            Restart();
        }

        public const string AdUnavailableNotice = "Iklan tidak bisa dimuat. Matikan pemblokir iklan (AdGuard dll.) atau periksa koneksi, lalu coba lagi.";

        /// <summary>"Lanjutkan": a full-screen ad plays; when it is closed the hero is back with full HP and every life.</summary>
        public void ContinueWithAd()
        {
            if (State != GameState.OutOfLives || WatchingAd)
                return;
            audioService?.Play("ui");
            if (ads == null)
            {
                FinishContinue(true);
                return;
            }
            WatchingAd = true;
            ui?.HideContinue();
            if (!ads.ShowRewarded(FinishContinue))
            {
                // No AdMob ad (offline or blocked): no house ad, the player stays on the choice with the time left.
                WatchingAd = false;
                ui?.ShowContinue(ContinueTimeLeft, RunRules.ContinueSeconds);
                ui?.ShowContinueNotice(AdUnavailableNotice);
            }
        }

        void FinishContinue(bool rewarded)
        {
            WatchingAd = false;
            if (State != GameState.OutOfLives)
                return;
            if (!rewarded)
            {
                // Closed before the reward: back to the choice with the time that was left.
                ui?.ShowContinue(ContinueTimeLeft, RunRules.ContinueSeconds);
                return;
            }
            PlayerHealth.Instance?.Revive();
            State = GameState.Playing;
            Time.timeScale = 1f;
            PersistRun();
        }

        /// <summary>Freezes a run in progress behind a full-screen ad; the pause button stays dead until <see cref="EndAdBreak"/>.</summary>
        public void BeginAdBreak()
        {
            if (State != GameState.Playing)
                return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            WatchingAd = true;
        }

        public void EndAdBreak()
        {
            if (!WatchingAd || State != GameState.Paused)
                return;
            WatchingAd = false;
            State = GameState.Playing;
            Time.timeScale = 1f;
        }

        public bool BeginDialogue()
        {
            if (State != GameState.Playing && State != GameState.Dialogue)
                return false;
            State = GameState.Dialogue;
            return true;
        }

        public void EndDialogue()
        {
            if (State == GameState.Dialogue)
                State = GameState.Playing;
        }

        public void BeginBossIntro()
        {
            if (State == GameState.Victory || State == GameState.Defeat || State == GameState.OutOfLives)
                return;
            State = GameState.BossIntro;
        }

        public void EndBossIntro()
        {
            if (State != GameState.BossIntro)
                return;
            State = GameState.Playing;
            Time.timeScale = 1f;
        }

        public void BeginLevelUp()
        {
            if (State == GameState.Victory || State == GameState.Defeat || State == GameState.BossIntro || State == GameState.OutOfLives)
                return;
            if (Stats == null || !Stats.TryLevelUp())
                return;
            if (State == GameState.LevelUp)
            {
                queuedLevelUps++;
                return;
            }
            State = GameState.LevelUp;
            Time.timeScale = 0f;
            currentChoices = upgrades != null ? upgrades.RollThree() : null;
            ui?.ShowLevelUp(currentChoices);
            audioService?.Play("levelup");
            if (PlayerHealth.Instance != null)
                VfxPlayer.Instance?.Play("levelup", PlayerHealth.Instance.transform.position + Vector3.up * 0.6f);
        }

        public void ChooseUpgrade(int index)
        {
            if (State != GameState.LevelUp || currentChoices == null)
                return;
            if (index >= 0 && index < currentChoices.Length && currentChoices[index].IsValid)
            {
                upgrades.Apply(currentChoices[index], Stats);
                audioService?.Play("ui");
            }
            if (queuedLevelUps > 0)
            {
                queuedLevelUps--;
                currentChoices = upgrades.RollThree();
                ui?.ShowLevelUp(currentChoices);
                return;
            }
            ui?.HideLevelUp();
            State = GameState.Playing;
            Time.timeScale = 1f;
            PersistRun();
        }

        public bool InventoryOpen { get; private set; }

        /// <summary>Freeze the run while the inventory is open (like pause, without the pause menu).</summary>
        public bool OpenInventory()
        {
            if (State != GameState.Playing)
                return false;
            State = GameState.Paused;
            Time.timeScale = 0f;
            InventoryOpen = true;
            return true;
        }

        public void CloseInventory()
        {
            if (!InventoryOpen)
                return;
            InventoryOpen = false;
            if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
            }
            PersistRun();
        }

        public void TogglePause()
        {
            if (State == GameState.BossIntro || State == GameState.Dialogue || InventoryOpen || WatchingAd)
                return;
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                Time.timeScale = 0f;
                ui?.SetPaused(true);
                PersistRun();
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                ui?.SetPaused(false);
            }
        }

        public void EndRun(bool victory)
        {
            if (State == GameState.Victory || State == GameState.Defeat)
                return;
            State = victory ? GameState.Victory : GameState.Defeat;
            Time.timeScale = 0f;
            WatchingAd = false;
            ui?.HideContinue();
            RunSaveService.Clear();
            var save = SaveService.Load();
            int floor = StageManager.Instance != null ? StageManager.Instance.Floor : 1;
            int gold = balance == null
                ? 10
                : (victory ? balance.victoryGold : balance.defeatGold) + floor * balance.goldPerLevel;
            save.gold += gold;
            save.bossesDefeated = Mathf.Max(save.bossesDefeated, BossesDefeatedAt(floor, victory));
            save.highestFloor = Mathf.Max(save.highestFloor, floor);
            float elapsed = run != null ? run.Elapsed : 0f;
            if (elapsed > save.bestRunTime)
                save.bestRunTime = elapsed;
            SaveService.Save(save);
            ui?.ShowResult(victory, gold, elapsed, save.gold);
            audioService?.Play(victory ? "victory" : "defeat");
        }

        public void Restart()
        {
            RunSaveService.Clear();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void QuitToMenu()
        {
            PersistRun();
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        public void PersistRun()
        {
            if (Stats == null)
                return;
            if (State == GameState.Victory || State == GameState.Defeat)
                return;
            var health = PlayerHealth.Instance;
            // Down with lives left is saved too, so quitting in that moment does not give the life back.
            if (health != null && health.Lives <= 0)
                return;
            RunSaveService.Save(CaptureRun());
            RecordBossProgress();
        }

        /// <summary>Stage bosses already beaten when standing on this floor (a win beats all of them).</summary>
        public static int BossesDefeatedAt(int floor, bool victory)
        {
            int total = RunRules.MaxFloor / RunRules.BossEvery;
            return victory ? total : Mathf.Clamp((Mathf.Max(1, floor) - 1) / RunRules.BossEvery, 0, total);
        }

        void RecordBossProgress()
        {
            int floor = StageManager.Instance != null ? StageManager.Instance.Floor : 1;
            int defeated = BossesDefeatedAt(floor, false);
            var save = SaveService.Load();
            if (defeated <= save.bossesDefeated && floor <= save.highestFloor)
                return;
            save.bossesDefeated = Mathf.Max(save.bossesDefeated, defeated);
            save.highestFloor = Mathf.Max(save.highestFloor, floor);
            SaveService.Save(save);
        }

        public RunSave CaptureRun()
        {
            var data = new RunSave
            {
                level = Stats != null ? Stats.level : 1,
                stats = Stats ?? new RunStats(),
                elapsed = run != null ? run.Elapsed : 0f,
                xp = XPManager.Instance != null ? XPManager.Instance.Xp : 0,
                hp = PlayerHealth.Instance != null ? (PlayerHealth.Instance.IsDead ? PlayerHealth.Instance.Max : PlayerHealth.Instance.Current) : (Stats != null ? Stats.TotalMaxHealth : 100),
                lives = PlayerHealth.Instance != null ? PlayerHealth.Instance.Lives : RunRules.HeroLives
            };
            var stage = StageManager.Instance;
            if (stage != null)
            {
                data.stage = stage.Floor;
                data.floor = stage.Floor;
                data.floorKills = stage.FloorKills;
                data.runSeed = stage.RunSeed;
                data.intermission = stage.Intermission;
                data.floorCleared = stage.FloorCleared;
                data.crystalsOwed = stage.CrystalsOwed;
                data.blessedTowns = StoryDirector.Instance != null ? StoryDirector.Instance.Blessed : 0;
                data.biome = (int)stage.Theme.biome;
                data.weather = (int)stage.Theme.weather;
                data.time = (int)stage.Theme.time;
                data.themeSeed = stage.Theme.seed;
            }
            if (QuestDirector.Instance != null)
                data.quests = QuestDirector.Instance.States;
            Inventory.Instance?.Capture(data);
            var skills = SkillController.Instance;
            if (skills != null && skills.Count > 0)
            {
                data.skillKinds = new int[skills.Count];
                data.skillLevels = new int[skills.Count];
                for (int i = 0; i < skills.Count; i++)
                {
                    var skill = skills.Skills[i];
                    data.skillKinds[i] = skill.definition != null ? (int)skill.definition.kind : 0;
                    data.skillLevels[i] = skill.level;
                }
            }
            return data;
        }
    }
}
