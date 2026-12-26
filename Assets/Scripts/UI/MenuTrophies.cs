using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// Main-menu history: every stage boss the player has beaten (floor 10, 20, ...) stands in an arc behind the hero.
    /// The models are pre-placed (inactive) by the setup tool; this only switches on the earned ones and tints them.
    /// </summary>
    public class MenuTrophies : MonoBehaviour
    {
        /// <summary>Index 0 = the floor-10 boss, 9 = the floor-100 boss.</summary>
        public GameObject[] trophies;

        void Start()
        {
            Apply(SaveService.Load().bossesDefeated);
        }

        public int Shown { get; private set; }

        public void Apply(int defeated)
        {
            Shown = 0;
            for (int i = 0; trophies != null && i < trophies.Length; i++)
            {
                bool earned = i < defeated;
                if (trophies[i] == null)
                    continue;
                trophies[i].SetActive(earned);
                if (earned)
                {
                    BossCatalog.Paint(trophies[i], (BossKind)(i + 1));
                    Shown++;
                }
            }
        }
    }
}
