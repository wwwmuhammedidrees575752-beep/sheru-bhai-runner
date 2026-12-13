#pragma warning disable CS0414, CS0067, CS1998 // some members are only used when the plugin is installed
using System;
using UnityEngine;
#if SHERU_ADMOB
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

namespace Sheru
{
    /// <summary>
    /// AdMob (google_mobile_ads Unity plugin) with the exact rules of Sheru Bhai Runner:
    ///  - Banner: HOME screen only. Never during gameplay. Never after "Remove Ads".
    ///  - Interstitial: only after game over, at most once every 3 runs AND at least 2 minutes apart. Never after "Remove Ads".
    ///  - Rewarded (always optional, still available after "Remove Ads"): revive, 2x coins, +100 coins (5 per day).
    ///  - GDPR/UMP consent is requested first; ads only load when consent allows it.
    /// If the plugin is not installed, everything compiles and rewarded ads are simulated in the Editor.
    /// </summary>
    public class AdsManager : MonoBehaviour
    {
        public static AdsManager I { get; private set; }
        public bool Initialized { get; private set; }

        float _lastFullscreenTime = -9999f;
        bool _bannerWanted;
        public event Action AvailabilityChanged;

#if SHERU_ADMOB
        BannerView _banner;
        InterstitialAd _interstitial;
        RewardedAd _rewarded;
        int _retry;
#endif

        static bool NoAds => SaveSystem.Data.removeAds;

        public void Init()
        {
            I = this;
#if SHERU_ADMOB
            var request = new ConsentRequestParameters();
            ConsentInformation.Update(request, updateError => OnMain(() =>
            {
                if (updateError != null) Debug.LogWarning("[Ads] Consent update error: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
                {
                    if (formError != null) Debug.LogWarning("[Ads] Consent form error: " + formError.Message);
                    if (ConsentInformation.CanRequestAds()) StartAds();
                }));
            }));
            // returning users who already consented can start immediately
            if (ConsentInformation.CanRequestAds()) StartAds();
#else
            Initialized = true;
            Debug.Log("[Ads] Google Mobile Ads plugin not installed – using editor simulation.");
#endif
        }

#if SHERU_ADMOB
        void StartAds()
        {
            if (Initialized) return;
            Initialized = true;
            MobileAds.Initialize(status => OnMain(() =>
            {
                LoadRewarded();
                if (!NoAds) LoadInterstitial();
                if (_bannerWanted) ShowBanner();
            }));
        }

        /// <summary>AdMob 11 may call back on a background thread: hop to Unity's main thread first.</summary>
        static void OnMain(Action a) => MobileAdsEventExecutor.ExecuteInUpdate(a);
#endif

        // ================================================================ GDPR privacy options (settings screen)
        public bool PrivacyOptionsRequired
        {
            get
            {
#if SHERU_ADMOB
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

        public void ShowPrivacyOptions()
        {
#if SHERU_ADMOB
            ConsentForm.ShowPrivacyOptionsForm(err => OnMain(() => { if (err != null) Debug.LogWarning(err.Message); }));
#endif
        }

        // ================================================================ Banner (home only)
        public void ShowBanner()
        {
            _bannerWanted = true;
            if (NoAds) { DestroyBanner(); return; }
#if SHERU_ADMOB
            if (!Initialized) return;
            if (_banner == null)
            {
                _banner = new BannerView(GameConfig.BannerAdUnit, AdSize.Banner, AdPosition.Bottom);
                _banner.LoadAd(new AdRequest());
            }
            _banner.Show();
#endif
        }

        public void HideBanner()
        {
            _bannerWanted = false;
#if SHERU_ADMOB
            _banner?.Hide();
#endif
        }

        public void DestroyBanner()
        {
#if SHERU_ADMOB
            _banner?.Destroy();
            _banner = null;
#endif
        }

        /// <summary>Called when "Remove Ads" is bought.</summary>
        public void OnRemoveAdsPurchased()
        {
            DestroyBanner();
#if SHERU_ADMOB
            _interstitial?.Destroy();
            _interstitial = null;
#endif
        }

        // ================================================================ Interstitial (after game over only)
        /// <summary>
        /// Call once per finished run, from the game-over flow. Shows a full-screen ad only if
        /// 3+ runs have passed since the last one AND 2+ minutes have passed since any full-screen ad.
        /// </summary>
        public void OnGameOver(Action onFinished)
        {
            var d = SaveSystem.Data;
            d.runsSinceInterstitial++;
            SaveSystem.Save();

            bool allowed = !NoAds
                           && d.runsSinceInterstitial >= GameConfig.InterstitialEveryRuns
                           && Time.realtimeSinceStartup - _lastFullscreenTime >= GameConfig.InterstitialMinGapSecs;
#if SHERU_ADMOB
            if (allowed && _interstitial != null && _interstitial.CanShowAd())
            {
                var ad = _interstitial;
                _interstitial = null;
                ad.OnAdFullScreenContentClosed += () => OnMain(() =>
                {
                    ad.Destroy();
                    LoadInterstitial();
                    onFinished?.Invoke();
                });
                ad.OnAdFullScreenContentFailed += err => OnMain(() =>
                {
                    ad.Destroy();
                    LoadInterstitial();
                    onFinished?.Invoke();
                });
                d.runsSinceInterstitial = 0;
                SaveSystem.Save();
                _lastFullscreenTime = Time.realtimeSinceStartup;
                ad.Show();
                return;
            }
#else
            if (allowed)
            {
                Debug.Log("[Ads] (simulated) interstitial would show now.");
                d.runsSinceInterstitial = 0;
                SaveSystem.Save();
                _lastFullscreenTime = Time.realtimeSinceStartup;
            }
#endif
            onFinished?.Invoke();
        }

#if SHERU_ADMOB
        void LoadInterstitial()
        {
            if (NoAds || !Initialized) return;
            InterstitialAd.Load(GameConfig.InterstitialAdUnit, new AdRequest(), (ad, error) => OnMain(() =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[Ads] Interstitial failed: " + error);
                    Invoke(nameof(LoadInterstitial), Mathf.Min(60f, 5f * ++_retry));
                    return;
                }
                _retry = 0;
                _interstitial = ad;
            }));
        }
#endif

        // ================================================================ Rewarded (optional, always allowed)
        public bool RewardedReady
        {
            get
            {
#if SHERU_ADMOB
                return _rewarded != null && _rewarded.CanShowAd();
#else
                return Application.isEditor;
#endif
            }
        }

        /// <summary>Shows a rewarded ad. Callback gets true only if the user earned the reward.</summary>
        public void ShowRewarded(Action<bool> onResult)
        {
#if SHERU_ADMOB
            if (!RewardedReady) { onResult?.Invoke(false); return; }
            var ad = _rewarded;
            _rewarded = null;
            bool earned = false;
            ad.OnAdFullScreenContentClosed += () => OnMain(() =>
            {
                ad.Destroy();
                LoadRewarded();
                // the reward callback can arrive just after the close on some devices: wait a moment
                StartCoroutine(DeliverReward(() => earned, onResult));
            });
            ad.OnAdFullScreenContentFailed += err => OnMain(() =>
            {
                ad.Destroy();
                LoadRewarded();
                onResult?.Invoke(false);
            });
            _lastFullscreenTime = Time.realtimeSinceStartup;
            ad.Show(reward => earned = true);
#else
            Debug.Log("[Ads] (simulated) rewarded ad watched.");
            onResult?.Invoke(Application.isEditor);
#endif
        }

        static System.Collections.IEnumerator DeliverReward(Func<bool> earned, Action<bool> onResult)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            onResult?.Invoke(earned());
        }

#if SHERU_ADMOB
        int _rewardRetry;
        void LoadRewarded()
        {
            if (!Initialized) return;
            RewardedAd.Load(GameConfig.RewardedAdUnit, new AdRequest(), (ad, error) => OnMain(() =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[Ads] Rewarded failed: " + error);
                    Invoke(nameof(LoadRewarded), Mathf.Min(60f, 5f * ++_rewardRetry));
                    return;
                }
                _rewardRetry = 0;
                _rewarded = ad;
                AvailabilityChanged?.Invoke();
            }));
        }
#endif

        // ================================================================ "100 free coins" daily limit
        public static int FreeCoinsLeftToday
        {
            get
            {
                var d = SaveSystem.Data;
                if (d.freeCoinsDay != SaveSystem.Today) return GameConfig.FreeCoinsAdsPerDay;
                return Mathf.Max(0, GameConfig.FreeCoinsAdsPerDay - d.freeCoinsUsed);
            }
        }

        public void WatchForFreeCoins(Action<bool> done)
        {
            if (FreeCoinsLeftToday <= 0) { done?.Invoke(false); return; }
            ShowRewarded(ok =>
            {
                if (ok)
                {
                    var d = SaveSystem.Data;
                    if (d.freeCoinsDay != SaveSystem.Today) { d.freeCoinsDay = SaveSystem.Today; d.freeCoinsUsed = 0; }
                    d.freeCoinsUsed++;
                    d.coins += GameConfig.FreeCoinsAdReward;
                    SaveSystem.Save();
                }
                done?.Invoke(ok);
            });
        }
    }
}
