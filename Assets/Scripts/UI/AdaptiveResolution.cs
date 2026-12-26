using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SlimeBreaker
{
    /// <summary>
    /// Holds the frame rate of the current graphics level by trading render resolution: when frames run long the URP render
    /// scale drops in small steps; when there is headroom it climbs back. A strong phone never misses a frame and simply gets
    /// hot, so its temperature lowers the ceiling as well (<see cref="HeatStep"/>). Inactive in the editor so
    /// playtests and the shared URP assets stay deterministic.
    /// </summary>
    public class AdaptiveResolution : MonoBehaviour
    {
        public static AdaptiveResolution Instance { get; private set; }

        /// <summary>Never below this many pixels on the short side.</summary>
        const float MinShortSide = 480f;
        const float MinHeatLimit = 0.65f;
        const float HeatCheckSeconds = 10f;
        public bool runInEditor;

        public float Scale { get; private set; } = 1f;
        /// <summary>Highest scale the phone's temperature allows (1 = cool).</summary>
        public float HeatLimit { get; private set; } = 1f;

        UniversalRenderPipelineAsset bound;
        float originalScale = 1f;
        float average = 1f / 60f;
        float timer;
        float upBlockedUntil;
        float nextHeatCheck;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            Unbind();
            if (Instance == this)
                Instance = null;
        }

        void OnApplicationQuit()
        {
            Unbind();
        }

        bool Active => runInEditor || !Application.isEditor;

        static float Floor => Mathf.Clamp(MinShortSide / Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height)), 0.5f, 1f);
        float Ceiling => Mathf.Max(Floor, HeatLimit);

        /// <summary>
        /// Next ceiling for a temperature reading. <paramref name="headroom"/> is Android's thermal headroom (1 = the system is about
        /// to throttle hard, NaN = unknown), <paramref name="status"/> its thermal status (2 = moderate).
        /// </summary>
        public static float HeatStep(float limit, float headroom, int status)
        {
            if (status >= 2 || headroom >= 0.85f)
                limit -= 0.1f;
            else if (status == 0 && !(headroom >= 0.75f))
                limit += 0.05f;
            return Mathf.Clamp(limit, MinHeatLimit, 1f);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject power;
        int sdk;

        void CheckHeat()
        {
            if (Time.unscaledTime < nextHeatCheck)
                return;
            nextHeatCheck = Time.unscaledTime + HeatCheckSeconds;
            if (sdk == 0)
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                sdk = version.GetStatic<int>("SDK_INT");
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                power = activity.Call<AndroidJavaObject>("getSystemService", "power");
            }
            if (sdk < 29)
                return;
            int status = power.Call<int>("getCurrentThermalStatus");
            float headroom = sdk >= 30 ? power.Call<float>("getThermalHeadroom", 10) : float.NaN;
            float next = HeatStep(HeatLimit, headroom, status);
            if (next != HeatLimit)
                Debug.Log("Heat status " + status + " headroom " + headroom + " -> scale limit " + next);
            HeatLimit = next;
        }
#else
        void CheckHeat()
        {
        }
#endif

        /// <summary>Called when the graphics preset changes: forget the old asset and start from the ceiling.</summary>
        public void ResetScale()
        {
            Unbind();
            timer = 0f;
            upBlockedUntil = Time.unscaledTime + 2f;
        }

        void Bind(UniversalRenderPipelineAsset asset)
        {
            Unbind();
            bound = asset;
            if (bound == null)
                return;
            originalScale = bound.renderScale;
            Scale = Mathf.Min(originalScale, Ceiling);
            bound.renderScale = Scale;
        }

        void Unbind()
        {
            if (bound != null)
                bound.renderScale = originalScale;
            bound = null;
        }

        void Update()
        {
            if (!Active)
                return;
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset != bound)
                Bind(asset);
            if (bound == null)
                return;
            CheckHeat();

            float dt = Time.unscaledDeltaTime;
            // Loading hitches and paused/backgrounded frames say nothing about steady-state cost.
            if (dt <= 0f || dt > 0.25f || Time.timeScale == 0f)
                return;
            average = Mathf.Lerp(average, dt, 0.08f);
            timer += dt;
            if (timer < 0.75f)
                return;
            timer = 0f;

            float budget = 1f / GraphicsService.CurrentFps;
            float next = Scale;
            if (average > budget * 1.1f)
            {
                // Over budget: step down harder the further behind we are, and don't try going up again for a while.
                next -= average > budget * 1.35f ? 0.1f : 0.05f;
                upBlockedUntil = Time.unscaledTime + 6f;
            }
            else if (average < budget * 1.02f && Time.unscaledTime > upBlockedUntil)
            {
                next += 0.025f;
            }
            next = Mathf.Clamp(next, Floor, Ceiling);
            if (Mathf.Abs(next - Scale) < 0.001f)
                return;
            Scale = next;
            bound.renderScale = Scale;
        }
    }
}
