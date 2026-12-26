using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeBreaker
{
    /// <summary>
    /// Round map of the arena: hero arrow, a coloured dot per enemy, a pulse where one is about to appear and the exit door.
    /// It turns with the camera, so up on the map is always up on the screen.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        const float PingSeconds = 1.6f;

        class PingMark
        {
            public Image image;
            public float age;
            public Vector3 world;
            public Color color;
        }

        static readonly Color LeaderColor = new Color(1f, 0.8f, 0.2f);

        static Minimap instance;

        public RectTransform field;
        public RectTransform hero;
        public Image dotTemplate;
        public Image pingTemplate;
        public Image door;
        public FollowCamera cameraRig;
        /// <summary>World radius shown at the edge of the map.</summary>
        public float worldRadius = RunRules.ArenaRadius + 2f;

        readonly List<Image> dots = new List<Image>();
        readonly List<PingMark> pings = new List<PingMark>();

        public int VisibleDots { get; private set; }
        public int ActivePings
        {
            get
            {
                int count = 0;
                foreach (var ping in pings)
                    count += ping.image.enabled ? 1 : 0;
                return count;
            }
        }

        void Awake()
        {
            instance = this;
            dotTemplate.enabled = false;
            pingTemplate.enabled = false;
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        /// <summary>Pulse on the map at a world position (an enemy is about to spawn there).</summary>
        public static void Ping(Vector3 world, Color color)
        {
            if (instance == null)
                return;
            var ping = instance.pings.Find(p => !p.image.enabled);
            if (ping == null)
            {
                ping = new PingMark { image = Instantiate(instance.pingTemplate, instance.field) };
                instance.pings.Add(ping);
            }
            ping.age = 0f;
            ping.world = world;
            ping.color = color;
            ping.image.enabled = true;
        }

        void LateUpdate()
        {
            float yaw = cameraRig != null ? cameraRig.Yaw : 0f;
            field.localRotation = Quaternion.Euler(0f, 0f, yaw);

            var player = PlayerHealth.Instance;
            if (player != null)
            {
                hero.anchoredPosition = OnMap(player.transform.position);
                hero.localRotation = Quaternion.Euler(0f, 0f, -player.transform.eulerAngles.y);
            }

            int used = 0;
            foreach (var enemy in EnemyHealth.Active)
            {
                if (enemy == null || enemy.IsDead || enemy.definition == null)
                    continue;
                if (used == dots.Count)
                    dots.Add(Instantiate(dotTemplate, field));
                var dot = dots[used++];
                dot.enabled = true;
                dot.color = enemy.definition.signColor;
                dot.rectTransform.anchoredPosition = OnMap(enemy.transform.position);
                dot.rectTransform.localScale = Vector3.one * (enemy.IsBoss ? 2.2f : 1f);
            }
            VisibleDots = used;
            foreach (var npc in Npc.Active)
            {
                if (used == dots.Count)
                    dots.Add(Instantiate(dotTemplate, field));
                var dot = dots[used++];
                dot.enabled = true;
                dot.color = npc.IsLeader ? LeaderColor : Color.white;
                dot.rectTransform.anchoredPosition = OnMap(npc.transform.position);
                dot.rectTransform.localScale = Vector3.one * (npc.IsLeader ? 1.6f : 1f);
            }
            for (int i = used; i < dots.Count; i++)
                dots[i].enabled = false;

            foreach (var ping in pings)
            {
                if (!ping.image.enabled)
                    continue;
                ping.age += Time.deltaTime;
                float t = ping.age / PingSeconds;
                // Two quick pulses, then gone.
                float pulse = Mathf.Repeat(t * 2f, 1f);
                ping.image.rectTransform.anchoredPosition = OnMap(ping.world);
                ping.image.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.2f, pulse);
                ping.image.color = new Color(ping.color.r, ping.color.g, ping.color.b, 1f - pulse);
                ping.image.enabled = t < 1f;
            }

            var portal = ExitPortal.Active;
            door.enabled = portal != null;
            if (portal != null)
            {
                door.rectTransform.anchoredPosition = OnMap(portal.transform.position);
                door.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -yaw);
                door.rectTransform.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f));
            }
        }

        Vector2 OnMap(Vector3 world)
        {
            var flat = Vector2.ClampMagnitude(new Vector2(world.x, world.z) / worldRadius, 1f);
            return flat * (field.rect.width * 0.5f);
        }
    }
}
