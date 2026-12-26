using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// Light around the hero while Legend (purple) or Ultra (orange) gear is worn: a curtain of rays, a turning sigil on the
    /// ground and glints, all in the colour of the best rarity. Every further Legend or Ultra piece makes it taller.
    /// </summary>
    public class RarityAura : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Renderer rays;
        public Renderer sigil;
        public ParticleSystem glints;
        public Light glow;
        public float height = 1.5f;

        Inventory inventory;
        MaterialPropertyBlock block;

        /// <summary>Rarity the aura shows; Normal means no aura.</summary>
        public UpgradeRarity Shown { get; private set; }
        /// <summary>Worn Legend and Ultra items.</summary>
        public int Pieces { get; private set; }

        void Start()
        {
            block = new MaterialPropertyBlock();
            inventory = Inventory.Instance;
            if (inventory != null)
                inventory.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (inventory != null)
                inventory.Changed -= Refresh;
        }

        void Refresh()
        {
            Shown = UpgradeRarity.Normal;
            Pieces = 0;
            for (int slot = 0; inventory != null && slot < ItemCatalog.SlotCount; slot++)
            {
                var item = inventory.Equipped((ItemSlot)slot);
                if (item == null || item.Rarity < UpgradeRarity.Legend)
                    continue;
                Pieces++;
                if (item.Rarity > Shown)
                    Shown = item.Rarity;
            }
            var color = UpgradeRarities.Color(Shown);
            rays.enabled = sigil.enabled = glow.enabled = Pieces > 0;
            block.SetColor(BaseColor, color);
            rays.SetPropertyBlock(block);
            sigil.SetPropertyBlock(block);
            rays.transform.localScale = new Vector3(0.78f, height * (0.8f + 0.2f * Pieces), 0.78f);
            glow.color = color;
            var main = glints.main;
            main.startColor = Color.Lerp(color, Color.white, 0.35f);
            if (Pieces > 0)
                glints.Play();
            else
                glints.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void Update()
        {
            if (Pieces == 0)
                return;
            glow.intensity = (2f + 0.4f * Pieces) * (1f + 0.2f * Mathf.Sin(Time.time * 2.6f));
            // The sigil turns on its own, whichever way the hero faces.
            sigil.transform.rotation = Quaternion.Euler(90f, Time.time * 40f, 0f);
        }
    }
}
