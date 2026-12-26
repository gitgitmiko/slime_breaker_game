using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Glow around loot worth walking for: a breathing halo, a turning rune on the ground and a light behind it.</summary>
    public class Radiance : MonoBehaviour
    {
        public Transform halo;
        public Transform rune;
        /// <summary>Always faces the camera.</summary>
        public Transform flare;

        void LateUpdate()
        {
            float breath = 1f + 0.16f * Mathf.Sin(Time.time * 3.6f);
            halo.localScale = Vector3.one * (3.6f * breath);
            rune.Rotate(0f, 0f, 50f * Time.deltaTime, Space.Self);
            flare.localScale = Vector3.one * (2.5f * (2f - breath));
            if (Camera.main != null)
                flare.rotation = Camera.main.transform.rotation;
        }
    }
}
