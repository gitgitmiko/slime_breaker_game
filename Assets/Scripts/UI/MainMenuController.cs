using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimeBreaker
{
    public class MainMenuController : MonoBehaviour
    {
        public Text goldText;
        public Text bestText;
        public Button damageButton;
        public Button healthButton;
        public Button speedButton;
        public Text damageLabel;
        public Text healthLabel;
        public Text speedLabel;
        /// <summary>Price tags on the upgrade cards (the labels above carry name + rank).</summary>
        public Text damageCost;
        public Text healthCost;
        public Text speedCost;
        public int baseCost = 30;
        public Transform showcase;
        public float showcaseSpin = 16f;
        /// <summary>The showcase sways ±this many degrees around its start facing instead of spinning, so the wave stays toward the camera.</summary>
        public float showcaseSway = 22f;
        /// <summary>Starts at once; shown only when there is no run to lose. Otherwise Continue takes its place.</summary>
        public Button playButton;
        public Button continueButton;
        public Button newGameButton;
        public GameObject newGameConfirm;
        public Text newGameWarning;
        public Text continueLabel;
        public SettingsPanel settings;

        SaveData save;
        Quaternion showcaseRest;
        bool hasRest;

        void Update()
        {
            if (showcase == null)
                return;
            if (!hasRest)
            {
                showcaseRest = showcase.rotation;
                hasRest = true;
            }
            float yaw = Mathf.Sin(Time.time * showcaseSpin * Mathf.Deg2Rad * 4f) * showcaseSway;
            showcase.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * showcaseRest;
        }

        void Start()
        {
            save = SaveService.Load();
            if (damageButton != null)
                damageButton.onClick.AddListener(() => Buy(data => ref data.damageRank));
            if (healthButton != null)
                healthButton.onClick.AddListener(() => Buy(data => ref data.healthRank));
            if (speedButton != null)
                speedButton.onClick.AddListener(() => Buy(data => ref data.speedRank));
            Refresh();
        }

        public void Play()
        {
            AudioService.Instance?.Play("ui");
            RunSaveService.Clear();
            SceneManager.LoadScene("GameArena");
        }

        public void AskNewGame()
        {
            AudioService.Instance?.Play("ui");
            newGameConfirm.SetActive(true);
        }

        public void CancelNewGame()
        {
            AudioService.Instance?.Play("ui");
            newGameConfirm.SetActive(false);
        }

        public void Continue()
        {
            if (!RunSaveService.Exists())
                return;
            AudioService.Instance?.Play("ui");
            RunSaveService.ResumeRequested = true;
            SceneManager.LoadScene("GameArena");
        }

        public void OpenSettings()
        {
            settings?.Show();
        }

        delegate ref int Rank(SaveData data);

        void Buy(Rank rankOf)
        {
            // Re-read the save (the sound sliders write to it too) and raise the rank in that same copy.
            save = SaveService.Load();
            ref int rank = ref rankOf(save);
            int cost = baseCost * (rank + 1);
            if (save.gold < cost)
                return;
            AudioService.Instance?.Play("ui");
            save.gold -= cost;
            rank++;
            SaveService.Save(save);
            Refresh();
        }

        void Refresh()
        {
            if (goldText != null)
                goldText.text = UIController.Thousands(save.gold);
            if (bestText != null)
            {
                int seconds = Mathf.FloorToInt(save.bestRunTime);
                bestText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            }
            SetButton(damageLabel, damageCost, damageButton, "Damage +" + save.damageRank * RunRules.PermanentDamage, save.damageRank);
            SetButton(healthLabel, healthCost, healthButton, "HP +" + save.healthRank * RunRules.PermanentHealth, save.healthRank);
            SetButton(speedLabel, speedCost, speedButton, "Laju +" + Mathf.RoundToInt(save.speedRank * RunRules.PermanentSpeed * 100f) + "%", save.speedRank);
            var run = RunSaveService.Exists() ? RunSaveService.Load() : null;
            bool canContinue = run != null && run.level > 0;
            if (playButton != null)
                playButton.gameObject.SetActive(!canContinue);
            if (continueButton != null)
                continueButton.gameObject.SetActive(canContinue);
            if (newGameButton != null)
                newGameButton.gameObject.SetActive(canContinue);
            if (!canContinue)
                return;
            string progress = "Lv " + run.level + " · Lantai " + run.floor;
            if (continueLabel != null)
                continueLabel.text = "LANJUTKAN\n<size=34>" + progress + "</size>";
            if (newGameWarning != null)
                newGameWarning.text = "Run " + progress + " akan dihapus.\nEmas dan peningkatan permanen tetap aman.";
        }

        void SetButton(Text label, Text price, Button button, string title, int rank)
        {
            int cost = baseCost * (rank + 1);
            if (label != null)
                label.text = title;
            if (price != null)
                price.text = cost.ToString();
            if (button != null)
                button.interactable = save.gold >= cost;
        }
    }
}
