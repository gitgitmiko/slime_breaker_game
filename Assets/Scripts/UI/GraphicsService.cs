using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeBreaker
{
    /// <summary>What one graphics level costs: internal resolution and how much the arena holds.</summary>
    public struct GraphicsProfile
    {
        /// <summary>Cap on the short side of the whole picture, HUD included. The display chip stretches it to the panel for free,
        /// where upscaling in the renderer costs extra passes at full panel resolution (4.6 million pixels on a 1440p phone).</summary>
        public int maxShortSide;
        public float treeDensity;
        public float propDensity;
        public float scatterDensity;
        public float weatherDensity;
        public bool mist;
        /// <summary>Half-resolution textures (saves memory and GPU bandwidth).</summary>
        public int textureMipLimit;

        /// <summary>Picture size for a panel of this size: same shape, never larger than the panel.</summary>
        public Vector2Int PictureSize(int panelWidth, int panelHeight)
        {
            float scale = Mathf.Min(1f, maxShortSide / (float)Mathf.Max(1, Mathf.Min(panelWidth, panelHeight)));
            return new Vector2Int(Mathf.RoundToInt(panelWidth * scale), Mathf.RoundToInt(panelHeight * scale));
        }
    }

    /// <summary>Applies Low / Medium / High presets and the separate 30 / 60 FPS choice, and remembers both in the meta save.</summary>
    public class GraphicsService : MonoBehaviour
    {
        public static GraphicsService Instance { get; private set; }

        public const int Low = 0;
        public const int Medium = 1;
        public const int High = 2;

        public RenderPipelineAsset[] presets = new RenderPipelineAsset[3];

        public int Level { get; private set; } = High;
        /// <summary>Frame cap, independent of the graphics level.</summary>
        public int Fps { get; private set; } = 60;

        /// <summary>The frame cap in use; without a service (tools, tests) the arena runs at 60.</summary>
        public static int CurrentFps => Instance != null ? Instance.Fps : 60;

        public static int FpsFor(SaveData save) => save.fps60 ? 60 : 30;

        /// <summary>Size of the whole picture at the current level (Screen follows a frame after a change).</summary>
        public static Vector2Int PictureSize => Current.PictureSize(Display.main.systemWidth, Display.main.systemHeight);

        /// <summary>The profile in use; without a service (tools, tests) the High numbers apply.</summary>
        public static GraphicsProfile Current => For(Instance != null ? Instance.Level : High);

        public static GraphicsProfile For(int level)
        {
            switch (level)
            {
                case Low:
                    return new GraphicsProfile
                    {
                        maxShortSide = 720, treeDensity = 0.35f, propDensity = 0.5f, scatterDensity = 0.25f,
                        weatherDensity = 0.4f, mist = false, textureMipLimit = 1
                    };
                case Medium:
                    return new GraphicsProfile
                    {
                        maxShortSide = 900, treeDensity = 0.6f, propDensity = 0.75f, scatterDensity = 0.6f,
                        weatherDensity = 0.7f, mist = true, textureMipLimit = 0
                    };
                default:
                    return new GraphicsProfile
                    {
                        maxShortSide = 1080, treeDensity = 0.8f, propDensity = 1f, scatterDensity = 1f,
                        weatherDensity = 1f, mist = true, textureMipLimit = 0
                    };
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            var save = SaveService.Load();
            Level = Mathf.Clamp(save.graphicsLevel, Low, High);
            Fps = FpsFor(save);
            Apply(Level, persist: false);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>Menus over a frozen game look the same at half the frame rate, and the phone cools down meanwhile.</summary>
        void Update()
        {
            OnDemandRendering.renderFrameInterval = Fps == 60 && Time.timeScale == 0f ? 2 : 1;
        }

        public void Apply(int level, bool persist = true)
        {
            int previous = Level;
            Level = Mathf.Clamp(level, Low, High);
            // The quality levels list the URP presets, which is also what keeps their shader variants in the build.
            if (QualitySettings.names.Length > Level)
                QualitySettings.SetQualityLevel(Level, true);
            var pipeline = presets != null && Level < presets.Length ? presets[Level] : null;
            if (pipeline != null)
                QualitySettings.renderPipeline = pipeline;
            var profile = For(Level);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Fps;
            QualitySettings.globalTextureMipmapLimit = profile.textureMipLimit;
            // Cheap surface paths (no normal maps or biome cover) and no post-processing on Low.
            if (Level == Low)
                Shader.EnableKeyword("SB_QUALITY_LOW");
            else
                Shader.DisableKeyword("SB_QUALITY_LOW");
            // Many slimes are skinned on the CPU of a weak phone.
            QualitySettings.skinWeights = Level == Low ? SkinWeights.TwoBones : SkinWeights.FourBones;
            if (!Application.isEditor)
            {
                var size = PictureSize;
                Screen.SetResolution(size.x, size.y, FullScreenMode.FullScreenWindow);
            }
            PostFx.Instance?.SetQuality(Level);
            AdaptiveResolution.Instance?.ResetScale();
            if (Level != previous)
                RebuildArenas();
            if (!persist)
                return;
            var save = SaveService.Load();
            save.graphicsLevel = Level;
            SaveService.Save(save);
        }

        public void SetFps(int fps)
        {
            Fps = fps >= 60 ? 60 : 30;
            Application.targetFrameRate = Fps;
            AdaptiveResolution.Instance?.ResetScale();
            var save = SaveService.Load();
            save.fps60 = Fps == 60;
            SaveService.Save(save);
        }

        /// <summary>Trees, ground cover and weather come from the generator, so a new level needs the arena placed again.</summary>
        static void RebuildArenas()
        {
            foreach (var generator in FindObjectsByType<ArenaGenerator>(FindObjectsSortMode.None))
            {
                if (generator.Generations > 0)
                    generator.Generate(generator.Current, generator.Town != null);
            }
        }

        public static string Label(int level)
        {
            return level switch
            {
                Low => "Low",
                Medium => "Medium",
                _ => "High"
            };
        }
    }
}
