using UnityEngine;

namespace Sheru
{
    /// <summary>
    /// Every tunable number and every external ID lives here, so you never have to hunt through gameplay code.
    /// </summary>
    public static class GameConfig
    {
        // ------------------------------------------------------------------ AdMob
        // Google's official TEST ad unit IDs. Replace with your real IDs before release
        // (and replace the App IDs in Assets > Google Mobile Ads > Settings).
#if UNITY_IOS
        public const string BannerAdUnit       = "ca-app-pub-3940256099942544/2934735716";
        public const string InterstitialAdUnit = "ca-app-pub-3940256099942544/4411468910";
        public const string RewardedAdUnit     = "ca-app-pub-3940256099942544/1712485313";
#else
        public const string BannerAdUnit       = "ca-app-pub-3940256099942544/6300978111";
        public const string InterstitialAdUnit = "ca-app-pub-3940256099942544/1033173712";
        public const string RewardedAdUnit     = "ca-app-pub-3940256099942544/5224354917";
#endif
        public const int   InterstitialEveryRuns   = 3;     // at most once every 3 runs
        public const float InterstitialMinGapSecs  = 120f;  // and at least 2 minutes apart
        public const int   FreeCoinsAdsPerDay      = 5;
        public const int   FreeCoinsAdReward       = 100;

        // ------------------------------------------------------------------ In-app purchases
        // Create products with EXACTLY these IDs in Play Console > Monetize > Products > In-app products.
        public const string IapStarterPack = "starter_pack";   // non-consumable
        public const string IapCoinsSmall  = "coins_small";    // consumable
        public const string IapCoinsMedium = "coins_medium";   // consumable
        public const string IapCoinsLarge  = "coins_large";    // consumable
        public const string IapRemoveAds   = "remove_ads";     // non-consumable
        public const string IapVipPass     = "vip_pass";       // non-consumable (2x coins forever)

        public const int StarterPackCoins = 5000;   // + Gold kurta skin
        public const int CoinsSmall  = 1000;
        public const int CoinsMedium = 6000;
        public const int CoinsLarge  = 15000;

        // ------------------------------------------------------------------ Google Play Games
        // Paste the leaderboard ID from Play Console > Play Games Services > Leaderboards.
        public const string LeaderboardId = "REPLACE_WITH_LEADERBOARD_ID";

        // ------------------------------------------------------------------ Track & movement
        public const float LaneWidth       = 2.4f;
        public const float LaneChangeSpeed = 14f;     // m/s sideways
        public const float StartSpeed      = 11f;
        public const float MaxSpeed        = 30f;
        public const float SpeedRamp       = 0.12f;   // m/s gained per second of running
        public const float HomeScrollSpeed = 4f;

        // ------------------------------------------------------------------ Jump feel
        public const float Gravity               = -38f;
        public const float JumpVelocity          = 12.5f;
        public const float DoubleJumpVelocity    = 11.5f;
        public const float JumpHoldGravityScale  = 0.5f;   // gravity while the finger is held & rising
        public const float MaxJumpHoldTime       = 0.22f;
        public const float CoyoteTime            = 0.10f;  // jump still allowed this long after leaving a ledge
        public const float JumpBufferTime        = 0.15f;  // jump pressed this long before landing still fires
        public const float FastFallVelocity      = -28f;   // swipe down in the air
        public const float SlideDuration         = 0.75f;
        public const float InvincibleAfterRevive = 2.5f;

        // ------------------------------------------------------------------ Player hitbox
        public const float PlayerWidth       = 0.7f;
        public const float PlayerHeight      = 1.7f;
        public const float PlayerSlideHeight = 0.75f;
        public const float PlayerDepth       = 0.6f;

        // ------------------------------------------------------------------ Gestures
        public const float SwipeMinDistanceInches = 0.25f;
        public const float TapIntentWindow        = 0.07f;  // finger must stay still this long before a hold-jump starts

        // ------------------------------------------------------------------ Score & progression
        public const int CoinScoreValue = 5;

        public static readonly string[] RankTitles     = { "Chooza", "Gully Boy", "Gunda", "Don", "Bhai", "Sheru Bhai" };
        public static readonly int[]    RankThresholds = { 0, 1500, 4000, 9000, 18000, 35000 }; // best score

        public static readonly int[] LoginRewards = { 100, 200, 300, 400, 600, 800, 1500 };

        public static float LaneX(int lane) => (lane - 1) * LaneWidth;

        public static float SwipeMinPixels =>
            SwipeMinDistanceInches * (Screen.dpi > 0 ? Screen.dpi : 320f);
    }
}
