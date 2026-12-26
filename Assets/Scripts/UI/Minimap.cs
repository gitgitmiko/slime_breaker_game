using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeBreaker
{
    /// <summary>
    /// Round map of the arena: a picture of it from above taken once per floor, the hero arrow, a coloured dot per enemy, a pulse
    /// where one is about to appear, glowing icons for power-up crystals and Ultra items, and the exit door.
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

        static readonly Color ErrandColor = new Color(0.3f, 0.8f, 1f);

        static Minimap instance;

        public RectTransform field;
        public RectTransform hero;
        public Image dotTemplate;
        public Image pingTemplate;
        public Image door;
        public RawImage terrain;
        /// <summary>Turning glow, in it a coloured disc, in it the icon.</summary>
        public Image lootTemplate;
        public Image bossMark;
        public Sprite breakerIcon;
        public FollowCamera cameraRig;
        /// <summary>World radius shown at the edge of the map.</summary>
        public float worldRadius = RunRules.ArenaRadius + 2f;

        readonly List<Image> dots = new List<Image>();
        readonly List<PingMark> pings = new List<PingMark>();
        readonly List<Image> loot = new List<Image>();
        RenderTexture picture;
        int pictured;

        /// <summary>Crystals and Ultra items shown right now.</summary>
        public int VisibleLoot { get; private set; }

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
            lootTemplate.gameObject.SetActive(false);
            bossMark.enabled = false;
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
            if (picture != null)
                picture.Release();
        }

        /// <summary>
        /// Photographs the arena from straight above, in even daylight and without anyone in it. One extra frame's work when a
        /// floor is built, behind the black screen.
        /// </summary>
        void Photograph(ArenaGenerator generator)
        {
            if (picture == null)
                picture = new RenderTexture(320, 320, 16) { name = "MinimapPicture" };
            terrain.texture = picture;
            var hidden = new List<Renderer>();
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                bool scenery = renderer.transform.IsChildOf(generator.Root) || renderer == generator.groundRenderer;
                if (renderer.forceRenderingOff || scenery && renderer.name != "Pool" && !(renderer is ParticleSystemRenderer) && renderer.GetComponentInParent<Npc>() == null)
                    continue;
                renderer.forceRenderingOff = true;
                hidden.Add(renderer);
            }
            // Snow, sand and marble throw back far more light than moss and lava rock.
            float light = generator.Current.biome switch
            {
                Biome.Snow => 0.42f,
                Biome.Desert => 0.5f,
                Biome.Royal => 0.48f,
                Biome.Forest => 0.85f,
                _ => 1f
            };
            var sun = generator.sun;
            var (sunColor, sunPower, sunTurn, sunShadows) = (sun.color, sun.intensity, sun.transform.rotation, sun.shadows);
            var (fog, mode, sky, equator, ground) = (RenderSettings.fog, RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
            sun.color = Color.white;
            sun.intensity = 2.4f * light;
            sun.transform.rotation = Quaternion.Euler(55f, 40f, 0f);
            sun.shadows = LightShadows.None;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor = new Color(1.5f, 1.5f, 1.6f) * light;
            Shader.SetGlobalFloat("_SB_SeeThroughRadius", 0f);

            var eye = new GameObject("MinimapCamera").AddComponent<Camera>();
            eye.enabled = false;
            eye.transform.SetPositionAndRotation(new Vector3(0f, 60f, 0f), Quaternion.Euler(90f, 0f, 0f));
            eye.orthographic = true;
            // The picture fills the whole disc, a little more than the field the marks move in.
            eye.orthographicSize = worldRadius * terrain.rectTransform.rect.width / field.rect.width;
            eye.farClipPlane = 80f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.13f, 0.09f, 0.2f);
            eye.targetTexture = picture;
            eye.Render();
            eye.targetTexture = null;
            Destroy(eye.gameObject);

            (sun.color, sun.intensity, sun.shadows) = (sunColor, sunPower, sunShadows);
            sun.transform.rotation = sunTurn;
            (RenderSettings.fog, RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (fog, mode, sky, equator, ground);
            foreach (var renderer in hidden)
                renderer.forceRenderingOff = false;
        }

        /// <summary>Under every other mark: hero, skull, loot and door stay readable in a crowd.</summary>
        Image NewDot()
        {
            var dot = Instantiate(dotTemplate, field);
            dot.transform.SetAsFirstSibling();
            return dot;
        }

        void MarkLoot(Vector3 world, Color color, Sprite icon)
        {
            if (VisibleLoot == loot.Count)
                loot.Add(Instantiate(lootTemplate, field));
            var mark = loot[VisibleLoot++];
            mark.gameObject.SetActive(true);
            mark.color = color;
            mark.rectTransform.anchoredPosition = OnMap(world);
            mark.rectTransform.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(Time.unscaledTime * 5f));
            mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 40f);
            var disc = mark.transform.GetChild(0);
            disc.GetComponent<Image>().color = Color.Lerp(color, Color.white, 0.35f);
            disc.rotation = field.parent.rotation;
            disc.GetChild(0).GetComponent<Image>().sprite = icon;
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

            var generator = StageManager.Instance != null ? StageManager.Instance.generator : null;
            if (generator != null && generator.Root != null && (pictured != generator.Generations || !picture.IsCreated()))
            {
                pictured = generator.Generations;
                Photograph(generator);
            }
            terrain.rectTransform.localRotation = field.localRotation;

            var player = PlayerHealth.Instance;
            if (player != null)
            {
                hero.anchoredPosition = OnMap(player.transform.position);
                hero.localRotation = Quaternion.Euler(0f, 0f, -player.transform.eulerAngles.y);
            }

            int used = 0;
            bossMark.enabled = false;
            foreach (var enemy in EnemyHealth.Active)
            {
                if (enemy == null || enemy.IsDead || enemy.definition == null)
                    continue;
                if (used == dots.Count)
                    dots.Add(NewDot());
                var dot = dots[used++];
                dot.enabled = true;
                dot.color = enemy.definition.signColor;
                dot.rectTransform.anchoredPosition = OnMap(enemy.transform.position);
                dot.rectTransform.localScale = Vector3.one * (enemy.IsBoss ? 2.4f : 0.8f);
                if (!enemy.IsBoss)
                    continue;
                bossMark.enabled = true;
                bossMark.rectTransform.anchoredPosition = dot.rectTransform.anchoredPosition;
                bossMark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            }
            VisibleDots = used;
            foreach (var npc in Npc.Active)
            {
                if (used == dots.Count)
                    dots.Add(NewDot());
                var dot = dots[used++];
                dot.enabled = true;
                bool asks = QuestDirector.Instance != null && QuestDirector.Instance.Offers(npc);
                dot.color = npc.IsLeader ? LeaderColor : asks ? ErrandColor : Color.white;
                dot.rectTransform.anchoredPosition = OnMap(npc.transform.position);
                dot.rectTransform.localScale = Vector3.one * (npc.IsLeader ? 1.05f : asks ? 0.95f : 0.6f);
            }
            for (int i = used; i < dots.Count; i++)
                dots[i].enabled = false;

            VisibleLoot = 0;
            foreach (var crystal in PowerUpPickup.Active)
                MarkLoot(crystal.transform.position, crystal.TintColor, crystal.bossBreaker || crystal.skill == null ? breakerIcon : crystal.skill.icon);
            foreach (var item in ItemPickup.Active)
            {
                if (item.Item != null && item.Glows)
                    MarkLoot(item.transform.position, UpgradeRarities.Color(item.Item.Rarity), item.icon.sprite);
            }
            foreach (var thing in QuestThing.Active)
                MarkLoot(thing.transform.position, thing.Tint, thing.Sprite);
            for (int i = VisibleLoot; i < loot.Count; i++)
                loot[i].gameObject.SetActive(false);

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
