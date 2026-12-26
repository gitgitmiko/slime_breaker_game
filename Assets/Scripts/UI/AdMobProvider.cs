#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using System.Net;
using System.Threading.Tasks;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// Google AdMob: a rewarded ad behind "Lanjutkan" and an interstitial on entering a boss floor. Asks for consent (UMP) on start,
    /// keeps one ad of each kind loaded, and reports whether the reward was earned. Without a loaded rewarded ad the continue is refused; without an interstitial the game waits behind a "turn off the ad blocker" screen (only AdMob having no fill skips it).
    /// Sideload APKs are built with SB_ADMOB_TEST and only request Google's test ads.
    /// </summary>
    public class AdMobProvider : AdService.IProvider
    {
#if SB_ADMOB_TEST
        const string RewardedUnitId = "ca-app-pub-3940256099942544/5224354917";
        const string InterstitialUnitId = "ca-app-pub-3940256099942544/1033173712";
#else
        const string RewardedUnitId = "ca-app-pub-6808667639334235/8407574176";
        const string InterstitialUnitId = "ca-app-pub-6808667639334235/9848849010";
#endif

        // Short so that a player who just switched off an ad blocker gets an ad on the next try.
        const float RetrySeconds = 3f;
        // No fill is AdMob having nothing to show, not a blocker: ask again less often.
        const float NoFillRetrySeconds = 30f;

        RewardedAd rewarded;
        InterstitialAd interstitial;
        readonly AdRequestGate rewardedGate = new AdRequestGate();
        readonly AdRequestGate interstitialGate = new AdRequestGate();
        readonly AdRequestGate consentGate = new AdRequestGate();
        bool consentFormOpen;
        float consentRetryAt;
        NetworkReachability network;
        /// <summary>A page every AdMob request needs; a blocker that stops ads stops this too.</summary>
        const string ProbeUrl = "https://googleads.g.doubleclick.net/mads/static/sdk/native/sdk-core-v40.html";
        /// <summary>A request failed in this process. The SDK then often keeps answering "internal error", also on a clean network.</summary>
        bool failed;
        bool probing;
        string probeResult;
        int interstitialError;
        bool initialized;
        bool consentRefused;
        bool interstitialNoFill;
        float retryAt;
        float interstitialRetryAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (AdService.Provider != null)
                return;
            var provider = new AdMobProvider();
            AdService.Provider = provider;
            provider.Start();
        }

        void Start()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            network = Application.internetReachability;
            RequestConsent();
            // Consent from an earlier session lets ads load while the update is still running.
            if (ConsentInformation.CanRequestAds())
                Initialize();
        }

        void RequestConsent()
        {
            int ticket = consentGate.Begin(Time.realtimeSinceStartup);
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (!consentGate.End(ticket) || initialized)
                    return;
                if (updateError != null)
                {
                    // Offline or blocked is not a refusal: Refresh asks again.
                    Debug.LogWarning("AdMob consent update: " + updateError.Message);
                    ConsentFailed();
                    return;
                }
                consentFormOpen = true;
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    consentFormOpen = false;
                    if (ConsentInformation.CanRequestAds())
                        Initialize();
                    else if (formError != null)
                    {
                        Debug.LogWarning("AdMob consent form: " + formError.Message);
                        ConsentFailed();
                    }
                    else
                        consentRefused = true;
                });
            });
        }

        void ConsentFailed()
        {
            consentRetryAt = Time.realtimeSinceStartup + RetrySeconds;
            if (ConsentInformation.CanRequestAds())
                Initialize();
        }

        void Initialize()
        {
            if (initialized)
                return;
            initialized = true;
            // Not waiting for the answer: it may never come behind an ad blocker, and a load starts the SDK by itself.
            MobileAds.Initialize(_ => { });
            Load();
            LoadInterstitial();
        }

        /// <summary>Runs on every poll: a new network (Wi-Fi with a blocker to cellular) drops hanging requests and tries again at once.</summary>
        void Refresh()
        {
            float now = Time.realtimeSinceStartup;
            if (Application.internetReachability != network)
            {
                network = Application.internetReachability;
                probeResult = null;
                rewardedGate.Abandon();
                interstitialGate.Abandon();
                consentGate.Abandon();
                retryAt = interstitialRetryAt = consentRetryAt = 0f;
            }
            if (!initialized && !consentRefused && !consentFormOpen && !consentGate.Busy(now) && now >= consentRetryAt)
                RequestConsent();
        }

        void Load()
        {
            if (rewardedGate.Busy(Time.realtimeSinceStartup) || (rewarded != null && rewarded.CanShowAd()))
                return;
            int ticket = rewardedGate.Begin(Time.realtimeSinceStartup);
            RewardedAd.Load(RewardedUnitId, new AdRequest(), (ad, error) =>
            {
                bool current = rewardedGate.End(ticket);
                if (error != null || ad == null)
                {
                    if (!current)
                        return;
                    failed = true;
                    Debug.LogWarning("AdMob rewarded load failed: " + (error != null ? error.GetMessage() : "no ad"));
                    retryAt = Time.realtimeSinceStartup + RetrySeconds;
                    return;
                }
                rewarded?.Destroy();
                rewarded = ad;
            });
        }

        public bool IsReady
        {
            get
            {
                if (rewarded != null && rewarded.CanShowAd())
                    return true;
                Refresh();
                if (initialized && Time.realtimeSinceStartup >= retryAt)
                    Load();
                return false;
            }
        }

        void LoadInterstitial()
        {
            if (string.IsNullOrEmpty(InterstitialUnitId) || interstitialGate.Busy(Time.realtimeSinceStartup) || (interstitial != null && interstitial.CanShowAd()))
                return;
            int ticket = interstitialGate.Begin(Time.realtimeSinceStartup);
            InterstitialAd.Load(InterstitialUnitId, new AdRequest(), (ad, error) =>
            {
                bool current = interstitialGate.End(ticket);
                if (error != null || ad == null)
                {
                    if (!current)
                        return;
                    int code = error != null ? error.GetCode() : -1;
                    Debug.LogWarning("AdMob interstitial load failed (" + code + "): " + (error != null ? error.GetMessage() : "no ad"));
                    interstitialError = code;
                    failed = true;
                    // 3 = no fill, 9 = mediation no fill. Anything else (network, internal) is what an ad blocker or no connection looks like.
                    interstitialNoFill = code == 3 || code == 9;
                    interstitialRetryAt = Time.realtimeSinceStartup + (interstitialNoFill ? NoFillRetrySeconds : RetrySeconds);
                    return;
                }
                interstitialNoFill = false;
                interstitial?.Destroy();
                interstitial = ad;
            });
        }

        public bool IsInterstitialReady
        {
            get
            {
                if (interstitial != null && interstitial.CanShowAd())
                    return true;
                Refresh();
                if (initialized && Time.realtimeSinceStartup >= interstitialRetryAt)
                    LoadInterstitial();
                return false;
            }
        }

        public bool InterstitialSkippable => consentRefused || interstitialNoFill;

        /// <summary>
        /// Looks whether the network still blocks ads. If it does not but this process has already failed, only a new process gets
        /// ads again (seen on SDK 25.4: every load kept failing after the blocker was gone), so the game restarts into the saved run.
        /// </summary>
        public async void RetryInterstitial()
        {
            if (probing)
                return;
            probing = true;
            // Continues on the main thread (Unity's synchronisation context).
            string problem = await Task.Run(Probe);
            Debug.Log("AdMob probe: " + (problem ?? "open"));
            probing = false;
            probeResult = problem == null ? null : "Server iklan masih tidak terjangkau. Ganti jaringan, lalu Coba Lagi.";
            if (problem != null || (interstitial != null && interstitial.CanShowAd()))
                return;
            if (failed)
            {
                RestartGame();
                return;
            }
            interstitialRetryAt = consentRetryAt = 0f;
            Refresh();
            if (initialized)
                LoadInterstitial();
        }

        /// <summary>
        /// Null when the ad page loads, otherwise the reason. Not UnityWebRequest: that remembers DNS answers for a minute, so
        /// right after leaving a blocking Wi-Fi it would still report the old network.
        /// </summary>
        static string Probe()
        {
            try
            {
                ServicePointManager.DnsRefreshTimeout = 0;
                var request = WebRequest.CreateHttp(ProbeUrl);
                request.Timeout = 12000;
                request.KeepAlive = false;
                using var response = (HttpWebResponse)request.GetResponse();
                return response.StatusCode == HttpStatusCode.OK ? null : response.StatusCode.ToString();
            }
            catch (Exception error)
            {
                return error.Message;
            }
        }

        static void RestartGame()
        {
            RunSaveService.ResumeAfterRestart();
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var packages = activity.Call<AndroidJavaObject>("getPackageManager");
            using var launch = packages.Call<AndroidJavaObject>("getLaunchIntentForPackage", Application.identifier);
            using var component = launch.Call<AndroidJavaObject>("getComponent");
            using var intents = new AndroidJavaClass("android.content.Intent");
            using var restart = intents.CallStatic<AndroidJavaObject>("makeRestartActivityTask", component);
            activity.Call("startActivity", restart);
            using var runtimes = new AndroidJavaClass("java.lang.Runtime");
            using var runtime = runtimes.CallStatic<AndroidJavaObject>("getRuntime");
            runtime.Call("exit", 0);
        }

        public string InterstitialStatus
        {
            get
            {
                if (network == NetworkReachability.NotReachable)
                    return "Tidak ada koneksi internet.";
                if (probing)
                    return "Memeriksa jaringan...";
                if (probeResult != null)
                    return probeResult;
                if (!failed)
                    return "Memuat iklan...";
                return "Iklan belum bisa dimuat (kode " + interstitialError + "). Ganti jaringan, lalu Coba Lagi.";
            }
        }

        public void ShowInterstitial(Action closed)
        {
            var ad = interstitial;
            interstitial = null;
            if (ad == null || !ad.CanShowAd())
            {
                closed?.Invoke();
                return;
            }
            bool done = false;
            void Finish()
            {
                if (done)
                    return;
                done = true;
                AudioListener.pause = false;
                ad.Destroy();
                LoadInterstitial();
                closed?.Invoke();
            }
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.LogWarning("AdMob interstitial show failed: " + error.GetMessage());
                Finish();
            };
            AudioListener.pause = true;
            ad.Show();
        }

        public void Show(Action<bool> closed)
        {
            var ad = rewarded;
            rewarded = null;
            if (ad == null || !ad.CanShowAd())
            {
                closed?.Invoke(false);
                return;
            }
            bool earned = false;
            bool done = false;
            void Finish()
            {
                if (done)
                    return;
                done = true;
                AudioListener.pause = false;
                ad.Destroy();
                Load();
                closed?.Invoke(earned);
            }
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.LogWarning("AdMob rewarded show failed: " + error.GetMessage());
                Finish();
            };
            AudioListener.pause = true;
            ad.Show(_ => earned = true);
        }
    }
}
#endif
