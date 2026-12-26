using System.Collections.Generic;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// The lanterns glow by themselves; one real light sits in the one nearest to the hero and fades over when another gets nearer.
    /// </summary>
    public class NightLamps : MonoBehaviour
    {
        const float Intensity = 5f;

        public List<Vector3> spots = new List<Vector3>();
        public Light Lamp { get; private set; }

        void Start()
        {
            Lamp = new GameObject("LampLight").AddComponent<Light>();
            Lamp.transform.SetParent(transform, false);
            Lamp.type = LightType.Point;
            Lamp.color = new Color(1f, 0.6f, 0.28f);
            Lamp.range = 9f;
            Lamp.intensity = 0f;
            Lamp.shadows = LightShadows.None;
        }

        void Update()
        {
            var hero = PlayerHealth.Instance;
            if (spots.Count == 0 || hero == null)
                return;
            Vector3 nearest = spots[0];
            foreach (var spot in spots)
            {
                if ((spot - hero.transform.position).sqrMagnitude < (nearest - hero.transform.position).sqrMagnitude)
                    nearest = spot;
            }
            nearest += Vector3.up * 1.9f;
            bool there = Lamp.transform.position == nearest;
            Lamp.intensity = Mathf.MoveTowards(Lamp.intensity, there ? Intensity : 0f, Intensity * 3f * Time.deltaTime);
            if (!there && Lamp.intensity <= 0f)
                Lamp.transform.position = nearest;
        }
    }
}
