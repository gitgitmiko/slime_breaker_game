using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Something a quest is about, floating over the ground: walk into it. Also the singing crystals, which stay.</summary>
    public class QuestThing : MonoBehaviour
    {
        public static readonly List<QuestThing> Active = new List<QuestThing>();

        public SpriteRenderer icon;

        public Color Tint { get; private set; }
        public Sprite Sprite => icon.sprite;

        const float Reach = 1.35f;
        Action<QuestThing> touched;
        bool inside;
        float age;
        float glow;

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        public void Setup(Sprite sprite, Color tint, float size, Action<QuestThing> onTouch)
        {
            icon.sprite = sprite;
            Tint = tint;
            touched = onTouch;
            transform.localScale = Vector3.one * size;
            var block = new MaterialPropertyBlock();
            foreach (var part in GetComponentsInChildren<MeshRenderer>())
            {
                Color color = tint;
                color.a = part.sharedMaterial.GetColor("_BaseColor").a;
                block.SetColor("_BaseColor", color);
                part.SetPropertyBlock(block);
            }
        }

        /// <summary>Lights up for a moment.</summary>
        public void Flash() => glow = 1f;

        public void Touch() => touched?.Invoke(this);

        void Update()
        {
            age += Time.deltaTime;
            glow = Mathf.MoveTowards(glow, 0f, Time.deltaTime * 1.6f);
            icon.transform.localPosition = new Vector3(0f, 0.85f + 0.1f * Mathf.Sin(age * 2.6f), 0f);
            icon.transform.localScale = Vector3.one * (0.42f * (1f + 0.6f * glow));
            if (Camera.main != null)
                icon.transform.rotation = Camera.main.transform.rotation;
            var hero = PlayerHealth.Instance;
            if (!GameFlowController.IsPlaying || hero == null || hero.IsDead)
                return;
            Vector3 to = hero.transform.position - transform.position;
            to.y = 0f;
            bool near = to.magnitude < Reach;
            // One touch per visit: she has to step away before the same crystal rings again.
            if (near && !inside)
                Touch();
            inside = near;
        }

        /// <summary>A free spot in the arena, some way from the hero.</summary>
        public static Vector3 FreeSpot(float minRadius, float maxRadius, float fromHero)
        {
            Vector3 spot = Vector3.zero;
            Vector3 hero = PlayerHealth.Instance.transform.position;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                spot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * UnityEngine.Random.Range(minRadius, maxRadius);
                if ((spot - hero).magnitude >= fromHero && !Obstacles.Overlaps(spot, 0.9f))
                    break;
            }
            return spot;
        }
    }
}
