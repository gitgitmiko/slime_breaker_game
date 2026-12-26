#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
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

        public void RetryInterstitial()
        {
            interstitialRetryAt = consentRetryAt = 0f;
            interstitialGate.Abandon();
            consentGate.Abandon();
            Refresh();
            if (initialized)
                LoadInterstitial();
        }

        public string InterstitialStatus
        {
            get
            {
                if (network == NetworkReachability.NotReachable)
                    return "Tidak ada koneksi internet.";
                float now = Time.realtimeSinceStartup;
                if (interstitialGate.Busy(now) || consentGate.Busy(now) || interstitialError == 0 && !initialized)
                    return "Memuat iklan...";
                return "Iklan belum bisa dimuat (kode " + interstitialError + "). Mencoba lagi otomatis.";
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
