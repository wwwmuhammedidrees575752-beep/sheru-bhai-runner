using System;
using UnityEngine;
#if SHERU_GPGS && UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

namespace Sheru
{
    /// <summary>
    /// Online leaderboard via Google Play Games Services v2 (play-games-plugin-for-unity).
    /// PGS v2 signs the player in automatically on launch; if that fails we offer a manual sign-in
    /// when they open the leaderboard. Scores are also cached and re-submitted after sign-in.
    /// iOS later: swap the implementation for Game Center (Social.ReportScore) under UNITY_IOS.
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        public static LeaderboardManager I { get; private set; }
        public bool SignedIn { get; private set; }
        public event Action<string> Message;

        const string PendingKey = "sheru_pending_score";

        public void Init()
        {
            I = this;
#if SHERU_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            PlayGamesPlatform.DebugLogEnabled = Debug.isDebugBuild;
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnAuth);
#endif
        }

#if SHERU_GPGS && UNITY_ANDROID && !UNITY_EDITOR
        void OnAuth(SignInStatus status)
        {
            SignedIn = status == SignInStatus.Success;
            Debug.Log("[PGS] Sign-in: " + status);
            if (SignedIn) FlushPending();
        }
#endif

        bool Configured => !GameConfig.LeaderboardId.StartsWith("REPLACE");

        public void SubmitScore(int score)
        {
            PlayerPrefs.SetInt(PendingKey, Mathf.Max(score, PlayerPrefs.GetInt(PendingKey, 0)));
            PlayerPrefs.Save();
            FlushPending();
        }

        void FlushPending()
        {
#if SHERU_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            int pending = PlayerPrefs.GetInt(PendingKey, 0);
            if (!SignedIn || !Configured || pending <= 0) return;
            PlayGamesPlatform.Instance.ReportScore(pending, GameConfig.LeaderboardId, ok =>
            {
                if (ok) { PlayerPrefs.DeleteKey(PendingKey); PlayerPrefs.Save(); }
            });
#endif
        }

        public void ShowLeaderboard()
        {
#if SHERU_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            if (!Configured) { Message?.Invoke("Leaderboard ID not set yet"); return; }
            if (SignedIn) { PlayGamesPlatform.Instance.ShowLeaderboardUI(GameConfig.LeaderboardId); return; }
            PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
            {
                OnAuth(status);
                if (SignedIn) PlayGamesPlatform.Instance.ShowLeaderboardUI(GameConfig.LeaderboardId);
                else Message?.Invoke("Google Play Games sign-in failed");
            });
#else
            Message?.Invoke(Application.isEditor
                ? "Leaderboard opens on an Android device"
                : "Leaderboard not available on this device");
#endif
        }
    }
}
