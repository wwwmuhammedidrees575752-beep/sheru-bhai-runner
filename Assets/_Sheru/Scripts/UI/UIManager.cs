using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sheru
{
    /// <summary>
    /// Every screen of the game, built in code: Splash, Home, HUD, Pause, Revive, Game Over,
    /// and popups (7-day reward, missions, skins, store, settings, quit). Portrait 1080x1920 reference.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        RectTransform _canvasRect, _safe;
        GameObject _splash, _home, _hud, _pause, _revive, _gameOver;
        readonly List<GameObject> _popups = new List<GameObject>();
        Transform _popupLayer, _overlayLayer;

        // home
        Text _coinText, _levelText, _rankText, _bestText, _vipText;
        Image _xpFill, _dailyBadge, _missionBadge;
        Button _freeCoinsBtn;
        // hud
        Text _scoreText, _hudCoinText, _distText;
        // speech
        RectTransform _bubble; Text _bubbleText; float _bubbleTimer; CanvasGroup _bubbleGroup;
        // overlays
        Text _bigText, _toastText; CanvasGroup _toastGroup; Coroutine _toastCo;
        // results
        Text _goCoins; Button _goDouble;

        GameManager GM => GameManager.I;

        // ================================================================ build
        public void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRect = (RectTransform)canvasGo.transform;

            _safe = UIKit.Rect(canvasGo.transform, "SafeArea").Stretch();
            _safe.gameObject.AddComponent<SafeArea>();

            BuildHud();
            BuildHome();
            BuildPause();
            BuildBubble();
            _popupLayer = UIKit.Rect(canvasGo.transform, "Popups").Stretch();
            _overlayLayer = UIKit.Rect(canvasGo.transform, "Overlay").Stretch();
            BuildOverlays();
            BuildSplash(canvasGo.transform);

            SaveSystem.Changed += RefreshHome;
        }

        void SetScreen(GameObject screen)
        {
            foreach (var s in new[] { _home, _hud, _pause, _revive, _gameOver })
                if (s != null) s.SetActive(s == screen);
            if (_revive != null && screen != _revive) { Destroy(_revive); _revive = null; }
            if (_gameOver != null && screen != _gameOver) { Destroy(_gameOver); _gameOver = null; }
        }

        // ================================================================ splash
        void BuildSplash(Transform root)
        {
            var bg = UIKit.Box(root, Gfx.Hex("#1A0B24"), false, "Splash");
            bg.rectTransform.Stretch();
            _splash = bg.gameObject;
            var glow = UIKit.Circle(bg.transform, new Color(1f, 0.55f, 0.2f, 0.25f));
            glow.rectTransform.Place(0.5f, 0.5f, 0, 120, 1100, 1100);
            var logo = Logo(bg.transform, 820, 820);
            logo.anchoredPosition = new Vector2(0, 160);
            var load = UIKit.Label(bg.transform, "Loading...", 44, new Color(1, 1, 1, 0.8f));
            load.rectTransform.Place(0.5f, 0f, 0, 260, 800, 80);
            var tag = UIKit.Label(bg.transform, "Kuwait City  -  Sunset Run", 38, UIKit.Gold);
            tag.rectTransform.Place(0.5f, 0f, 0, 180, 900, 70);
        }

        public void ShowSplash()
        {
            _splash.SetActive(true);
            SetScreen(null);
            StartCoroutine(UIKit.Pop(_splash.transform.GetChild(1), 0.6f, 0.4f));
        }

        /// <summary>Your logo from Assets/Resources/logo.png (falls back to a styled title).</summary>
        RectTransform Logo(Transform parent, float maxW, float maxH)
        {
            var holder = UIKit.Rect(parent, "Logo");
            holder.Place(0.5f, 0.5f, 0, 0, maxW, maxH);
            var tex = Resources.Load<Texture2D>("logo");
            if (tex != null)
            {
                var raw = UIKit.Rect(holder, "LogoImage");
                var img = raw.gameObject.AddComponent<RawImage>();
                img.texture = tex;
                img.raycastTarget = false;
                var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            }
            else
            {
                var t1 = UIKit.Label(holder, "SHERU BHAI", 150, UIKit.Gold);
                t1.rectTransform.Place(0.5f, 0.5f, 0, 70, maxW + 200, 190);
                var t2 = UIKit.Label(holder, "RUNNER", 110, Color.white);
                t2.rectTransform.Place(0.5f, 0.5f, 0, -80, maxW, 150);
            }
            return holder;
        }

        // ================================================================ home
        void BuildHome()
        {
            _home = UIKit.Rect(_safe, "Home").Stretch().gameObject;
            var h = _home.transform;

            // top bar
            var levelCircle = UIKit.Circle(h, UIKit.Purple);
            levelCircle.rectTransform.Place(0, 1, 100, -95, 130, 130);
            _levelText = UIKit.Label(levelCircle.transform, "1", 56, Color.white);
            _levelText.rectTransform.Stretch();
            var lvlCap = UIKit.Label(levelCircle.transform, "LEVEL", 22, UIKit.Gold, TextAnchor.UpperCenter, false);
            lvlCap.rectTransform.Place(0.5f, 0, 0, 2, 130, 30);
            _xpFill = UIKit.Bar(h, new Color(0, 0, 0, 0.5f), UIKit.Purple);
            _xpFill.transform.parent.GetComponent<RectTransform>().Place(0, 1, 330, -120, 300, 34);
            _rankText = UIKit.Label(h, "Chooza", 40, UIKit.Gold, TextAnchor.MiddleLeft);
            _rankText.rectTransform.Place(0, 1, 360, -65, 360, 60);

            var coinPill = UIKit.Box(h, new Color(0, 0, 0, 0.55f));
            coinPill.rectTransform.Place(1, 1, -190, -95, 330, 90);
            CoinIcon(coinPill.transform).Place(0, 0.5f, 50, 0, 64, 64);
            _coinText = UIKit.Label(coinPill.transform, "0", 48, Color.white, TextAnchor.MiddleRight);
            _coinText.rectTransform.Place(1, 0.5f, -125, 0, 220, 80);
            _vipText = UIKit.Label(h, "VIP x2", 30, UIKit.Gold);
            _vipText.rectTransform.Place(1, 1, -190, -165, 200, 40);

            var logo = Logo(h, 760, 520);
            logo.anchorMin = logo.anchorMax = new Vector2(0.5f, 1f);
            logo.anchoredPosition = new Vector2(0, -470);

            _bestText = UIKit.Label(h, "BEST 0", 46, Color.white);
            _bestText.rectTransform.Place(0.5f, 1, 0, -770, 900, 70);

            // big play
            var play = UIKit.Button(h, "TAP TO PLAY", UIKit.Gold, () => GM.StartRun(), 72, UIKit.TextDark);
            ((RectTransform)play.transform).Place(0.5f, 0, 0, 600, 720, 190);
            play.GetComponent<PressScale>().Pulse = 0.035f;

            // menu buttons
            float y1 = 400, y2 = 240;
            var daily = MenuButton(h, "DAILY", UIKit.Saffron, () => ShowDailyReward(), -390, y1);
            _dailyBadge = UIKit.Badge(daily.transform);
            var missions = MenuButton(h, "MISSIONS", UIKit.Blue, () => ShowMissions(), -130, y1);
            _missionBadge = UIKit.Badge(missions.transform);
            MenuButton(h, "SKINS", UIKit.Purple, () => ShowSkins(), 130, y1);
            MenuButton(h, "RANKS", UIKit.Green, () => LeaderboardManager.I.ShowLeaderboard(), 390, y1);
            _freeCoinsBtn = MenuButton(h, "+100 FREE", UIKit.Green, OnFreeCoins, -260, y2, 480);
            MenuButton(h, "SHOP", UIKit.Red, () => ShowStore(), 130, y2);
            MenuButton(h, "SETTINGS", new Color(0.35f, 0.35f, 0.42f), () => ShowSettings(), 390, y2);
            // y ~ 0..170 is left free for the AdMob banner
        }

        Button MenuButton(Transform parent, string text, Color c, UnityEngine.Events.UnityAction a, float x, float y, float w = 240)
        {
            var b = UIKit.Button(parent, text, c, a, 34);
            ((RectTransform)b.transform).Place(0.5f, 0, x, y, w, 130);
            return b;
        }

        RectTransform CoinIcon(Transform parent)
        {
            var outer = UIKit.Circle(parent, Gfx.Hex("#E09A0B"));
            var inner = UIKit.Circle(outer.transform, UIKit.Gold);
            inner.rectTransform.Stretch(7, 7, 7, 7);
            return outer.rectTransform;
        }

        public void ShowHome()
        {
            _splash.SetActive(false);
            CloseAllPopups();
            SetScreen(_home);
            RefreshHome();
        }

        public void RefreshAll() => RefreshHome();

        void RefreshHome()
        {
            if (_home == null) return;
            var d = SaveSystem.Data;
            _coinText.text = d.coins.ToString("N0");
            PlayerLevel.FromXp(d.xp, out int lvl, out int into, out int need);
            _levelText.text = lvl.ToString();
            _xpFill.SetFill(into / (float)need);
            _rankText.text = Ranks.Current;
            _bestText.text = "BEST  " + d.bestScore.ToString("N0");
            _vipText.gameObject.SetActive(d.vip);
            _dailyBadge.gameObject.SetActive(DailyLogin.CanClaim);
            _missionBadge.gameObject.SetActive(Missions.AnyClaimable);
            int left = AdsManager.FreeCoinsLeftToday;
            _freeCoinsBtn.SetText(left > 0 ? $"+100 FREE ({left})" : "COME BACK TOMORROW");
            _freeCoinsBtn.interactable = left > 0;
        }

        void OnFreeCoins()
        {
            if (!AdsManager.I.RewardedReady) { Toast("Ad loading, thoda ruko..."); return; }
            AdsManager.I.WatchForFreeCoins(ok =>
            {
                Toast(ok ? "+100 coins! Paisa hi paisa!" : "Ad not completed");
                RefreshHome();
            });
        }

        // ================================================================ HUD
        void BuildHud()
        {
            _hud = UIKit.Rect(_safe, "HUD").Stretch().gameObject;
            var h = _hud.transform;
            _scoreText = UIKit.Label(h, "0", 84, Color.white, TextAnchor.MiddleLeft);
            _scoreText.rectTransform.Place(0, 1, 260, -80, 460, 110);
            _distText = UIKit.Label(h, "0 m", 36, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleLeft);
            _distText.rectTransform.Place(0, 1, 260, -150, 460, 50);
            CoinIcon(h).Place(0, 1, 60, -215, 56, 56);
            _hudCoinText = UIKit.Label(h, "0", 52, UIKit.Gold, TextAnchor.MiddleLeft);
            _hudCoinText.rectTransform.Place(0, 1, 240, -215, 300, 70);
            var pause = UIKit.Button(h, "II", new Color(0, 0, 0, 0.45f), () => GM.Pause(), 52);
            ((RectTransform)pause.transform).Place(1, 1, -90, -85, 120, 120);
            _hud.SetActive(false);
        }

        public void ShowHud()
        {
            _splash.SetActive(false);
            CloseAllPopups();
            SetScreen(_hud);
            UpdateHud(0, 0, 0);
        }

        public void UpdateHud(int score, int coins, int dist)
        {
            _scoreText.text = score.ToString("N0");
            _hudCoinText.text = coins.ToString();
            _distText.text = dist + " m";
        }

        // ================================================================ speech bubble
        void BuildBubble()
        {
            var bg = UIKit.Box(_canvasRect, Color.white, true, "SpeechBubble");
            _bubble = bg.rectTransform;
            _bubble.anchorMin = _bubble.anchorMax = new Vector2(0.5f, 0.5f);
            _bubble.pivot = new Vector2(0.5f, 0f);
            _bubble.sizeDelta = new Vector2(560, 120);
            var tail = UIKit.Box(_bubble, Color.white, false, "Tail");
            tail.rectTransform.Place(0.5f, 0, 0, -10, 34, 34);
            tail.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            _bubbleText = UIKit.Label(_bubble, "", 40, UIKit.TextDark, TextAnchor.MiddleCenter, false);
            _bubbleText.rectTransform.Stretch(20, 10, 20, 10);
            _bubbleGroup = bg.gameObject.AddComponent<CanvasGroup>();
            _bubbleGroup.blocksRaycasts = false;
            _bubbleGroup.alpha = 0;
        }

        public void Speech(string text)
        {
            _bubbleText.text = text;
            float w = Mathf.Clamp(text.Length * 23f + 70f, 300f, 760f);
            _bubble.sizeDelta = new Vector2(w, 120);
            _bubbleTimer = 2.3f;
            _bubbleGroup.alpha = 1;
            StartCoroutine(UIKit.Pop(_bubble, 0.25f, 0.3f));
        }

        void LateUpdate()
        {
            if (_bubbleTimer > 0f && GM != null && GM.Player != null && GM.Cam != null && GM.Cam.Main != null)
            {
                _bubbleTimer -= Time.unscaledDeltaTime;
                var head = GM.Player.transform.position + Vector3.up * 2.35f;
                var sp = GM.Cam.Main.WorldToScreenPoint(head);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, sp, null, out var local))
                    _bubble.anchoredPosition = Vector2.Lerp(_bubble.anchoredPosition, local, 0.5f);
                if (_bubbleTimer < 0.3f) _bubbleGroup.alpha = Mathf.Clamp01(_bubbleTimer / 0.3f);
            }
            else if (_bubbleGroup != null) _bubbleGroup.alpha = 0;
        }

        // ================================================================ overlays
        void BuildOverlays()
        {
            _bigText = UIKit.Label(_overlayLayer, "", 200, UIKit.Gold);
            _bigText.rectTransform.Place(0.5f, 0.5f, 0, 150, 1000, 300);

            var toast = UIKit.Box(_overlayLayer, new Color(0, 0, 0, 0.8f), true, "Toast");
            toast.rectTransform.Place(0.5f, 0, 0, 760, 900, 110);
            _toastText = UIKit.Label(toast.transform, "", 40, Color.white);
            _toastText.rectTransform.Stretch(20, 0, 20, 0);
            _toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0;
            _toastGroup.blocksRaycasts = false;
        }

        public void BigCenterText(string s)
        {
            _bigText.text = s;
            if (!string.IsNullOrEmpty(s)) StartCoroutine(UIKit.Pop(_bigText.transform, 0.25f, 1.6f));
        }

        public void Toast(string msg)
        {
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastCo = StartCoroutine(ToastCo(msg));
        }

        IEnumerator ToastCo(string msg)
        {
            _toastText.text = msg;
            yield return UIKit.Fade(_toastGroup, 1, 0.15f);
            yield return new WaitForSecondsRealtime(1.8f);
            yield return UIKit.Fade(_toastGroup, 0, 0.3f);
        }

        public void FlashRecord() => StartCoroutine(FlashRecordCo());

        IEnumerator FlashRecordCo()
        {
            var t = UIKit.Label(_overlayLayer, "NAYA RECORD!", 110, UIKit.Gold);
            t.rectTransform.Place(0.5f, 0.5f, 0, 420, 1000, 160);
            yield return UIKit.Pop(t.transform, 0.35f, 0.2f);
            yield return new WaitForSecondsRealtime(1.2f);
            var g = t.gameObject.AddComponent<CanvasGroup>();
            yield return UIKit.Fade(g, 0, 0.4f);
            Destroy(t.gameObject);
        }

        // ================================================================ pause
        void BuildPause()
        {
            var dim = UIKit.Box(_safe, new Color(0, 0, 0, 0.6f), false, "Pause");
            dim.rectTransform.Stretch(-200, -200, -200, -200);
            _pause = dim.gameObject;
            var card = UIKit.Box(dim.transform, UIKit.Panel);
            card.rectTransform.Place(0.5f, 0.5f, 0, 0, 760, 640);
            UIKit.Label(card.transform, "PAUSED", 80, UIKit.Gold).rectTransform.Place(0.5f, 1, 0, -100, 700, 110);
            var resume = UIKit.Button(card.transform, "RESUME", UIKit.Green, () => GM.Resume(), 56);
            ((RectTransform)resume.transform).Place(0.5f, 0.5f, 0, 30, 560, 150);
            var home = UIKit.Button(card.transform, "QUIT TO HOME", UIKit.Red, () => GM.QuitRunToHome(), 46);
            ((RectTransform)home.transform).Place(0.5f, 0.5f, 0, -160, 560, 130);
            _pause.SetActive(false);
        }

        public void ShowPause(bool show)
        {
            _pause.SetActive(show);
            if (show) StartCoroutine(UIKit.Pop(_pause.transform.GetChild(0), 0.25f));
        }

        // ================================================================ revive
        public void ShowRevive()
        {
            if (_revive != null) Destroy(_revive);
            var dim = UIKit.Box(_safe, new Color(0, 0, 0, 0.55f), false, "Revive");
            dim.rectTransform.Stretch(-200, -200, -200, -200);
            _revive = dim.gameObject;
            SetScreen(_revive);
            var card = UIKit.Box(dim.transform, UIKit.Panel);
            card.rectTransform.Place(0.5f, 0.5f, 0, 60, 820, 820);
            UIKit.Label(card.transform, "Sheru gir gaya!", 70, UIKit.Gold).rectTransform.Place(0.5f, 1, 0, -90, 780, 100);
            UIKit.Label(card.transform, "Continue the run?", 44, Color.white).rectTransform.Place(0.5f, 1, 0, -175, 780, 70);
            var ring = UIKit.Circle(card.transform, UIKit.Saffron);
            ring.rectTransform.Place(0.5f, 0.5f, 0, 40, 200, 200);
            var count = UIKit.Label(ring.transform, "5", 110, Color.white);
            count.rectTransform.Stretch();
            var watch = UIKit.Button(card.transform, "WATCH AD  -  REVIVE", UIKit.Green, () => GM.AcceptRevive(), 46);
            ((RectTransform)watch.transform).Place(0.5f, 0, 0, 230, 700, 150);
            var no = UIKit.Button(card.transform, "No thanks", new Color(0.3f, 0.3f, 0.36f), () => GM.DeclineRevive(), 40);
            ((RectTransform)no.transform).Place(0.5f, 0, 0, 90, 400, 100);
            StartCoroutine(UIKit.Pop(card.transform));
            StartCoroutine(ReviveCountdown(count));
        }

        IEnumerator ReviveCountdown(Text count)
        {
            for (int i = 5; i > 0; i--)
            {
                if (count == null) yield break;
                count.text = i.ToString();
                StartCoroutine(UIKit.Pop(count.transform, 0.2f, 1.3f));
                yield return new WaitForSecondsRealtime(1f);
            }
            if (count != null && GM.State == GameState.ReviveOffer) GM.DeclineRevive();
        }

        // ================================================================ game over
        public void ShowGameOver(RunResult r)
        {
            if (_gameOver != null) Destroy(_gameOver);
            var dim = UIKit.Box(_safe, new Color(0, 0, 0, 0.5f), false, "GameOver");
            dim.rectTransform.Stretch(-200, -200, -200, -200);
            _gameOver = dim.gameObject;
            SetScreen(_gameOver);
            var card = UIKit.Box(dim.transform, UIKit.Panel);
            card.rectTransform.Place(0.5f, 0.5f, 0, 40, 900, 1380);
            var c = card.transform;

            var title = UIKit.Label(c, r.isRecord ? "NAYA RECORD!" : "GAME OVER", 86, r.isRecord ? UIKit.Gold : Color.white);
            title.rectTransform.Place(0.5f, 1, 0, -95, 880, 120);
            UIKit.Label(c, "SCORE", 36, new Color(1, 1, 1, 0.7f)).rectTransform.Place(0.5f, 1, 0, -185, 600, 50);
            var score = UIKit.Label(c, "0", 120, Color.white);
            score.rectTransform.Place(0.5f, 1, 0, -270, 800, 140);
            StartCoroutine(UIKit.CountUp(score, 0, r.score, 0.9f));
            UIKit.Label(c, $"BEST  {r.best:N0}     {r.distance:N0} m", 40, UIKit.Gold).rectTransform.Place(0.5f, 1, 0, -365, 860, 60);

            // coins
            var coinRow = UIKit.Box(c, UIKit.PanelLight);
            coinRow.rectTransform.Place(0.5f, 1, 0, -470, 800, 110);
            CoinIcon(coinRow.transform).Place(0, 0.5f, 70, 0, 66, 66);
            _goCoins = UIKit.Label(coinRow.transform, "+" + r.coinsFinal.ToString("N0") + (r.vip ? "   (VIP x2)" : ""), 52, UIKit.Gold, TextAnchor.MiddleLeft);
            _goCoins.rectTransform.Place(0, 0.5f, 450, 0, 640, 90);

            // XP / level / rank
            PlayerLevel.FromXp(SaveSystem.Data.xp, out int lvl, out int into, out int need);
            UIKit.Label(c, $"LEVEL {lvl}   (+{r.xpGained} XP)" + (r.levelsGained > 0 ? "   LEVEL UP!" : ""), 40,
                r.levelsGained > 0 ? UIKit.Green : Color.white).rectTransform.Place(0.5f, 1, 0, -580, 860, 60);
            var xp = UIKit.Bar(c, new Color(0, 0, 0, 0.5f), UIKit.Purple);
            xp.transform.parent.GetComponent<RectTransform>().Place(0.5f, 1, 0, -640, 700, 36);
            xp.SetFill(into / (float)need);
            UIKit.Label(c, "RANK:  " + r.rank + (r.rankUp ? "   RANK UP!" : ""), 46, r.rankUp ? UIKit.Green : UIKit.Gold)
                .rectTransform.Place(0.5f, 1, 0, -720, 860, 70);
            int done = 0;
            foreach (var m in Missions.Current) if (m.progress >= m.target) done++;
            UIKit.Label(c, $"Daily missions: {done}/3 complete", 36, new Color(1, 1, 1, 0.8f)).rectTransform.Place(0.5f, 1, 0, -790, 860, 60);

            // buttons
            _goDouble = UIKit.Button(c, "2x COINS  (WATCH AD)", UIKit.Green, () => GM.DoubleCoins(), 44);
            ((RectTransform)_goDouble.transform).Place(0.5f, 0, 0, 430, 760, 140);
            _goDouble.gameObject.SetActive(GM.CanDoubleCoins && AdsManager.I.RewardedReady);
            var again = UIKit.Button(c, "PLAY AGAIN", UIKit.Gold, () => GM.Retry(), 60, UIKit.TextDark);
            ((RectTransform)again.transform).Place(0.5f, 0, 0, 265, 760, 150);
            var home = UIKit.Button(c, "HOME", UIKit.Purple, () => GM.ResultsToHome(), 46);
            ((RectTransform)home.transform).Place(0.5f, 0, 0, 110, 500, 120);

            StartCoroutine(UIKit.Pop(card.transform, 0.35f, 0.5f));
        }

        public void OnCoinsDoubled(RunResult r)
        {
            if (_goCoins != null) _goCoins.text = "+" + r.coinsFinal.ToString("N0") + "   DOUBLED!";
            if (_goDouble != null) _goDouble.gameObject.SetActive(false);
            Toast("Coins doubled!");
        }

        // ================================================================ popups
        Transform Popup(string title, float height)
        {
            var dim = UIKit.Box(_popupLayer, new Color(0, 0, 0, 0.65f), false, "Popup_" + title);
            dim.rectTransform.Stretch();
            var closeBg = dim.gameObject.AddComponent<Button>();
            closeBg.transition = Selectable.Transition.None;
            closeBg.onClick.AddListener(() => CloseTopPopup());
            var card = UIKit.Box(dim.transform, UIKit.Panel);
            card.rectTransform.Place(0.5f, 0.5f, 0, 0, 960, height);
            card.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // eat clicks
            UIKit.Label(card.transform, title, 64, UIKit.Gold).rectTransform.Place(0.5f, 1, 0, -80, 900, 100);
            var x = UIKit.Button(card.transform, "X", UIKit.Red, () => CloseTopPopup(), 48);
            ((RectTransform)x.transform).Place(1, 1, -70, -70, 100, 100);
            _popups.Add(dim.gameObject);
            StartCoroutine(UIKit.Pop(card.transform));
            return card.transform;
        }

        public bool CloseTopPopup()
        {
            if (_popups.Count == 0) return false;
            var top = _popups[_popups.Count - 1];
            _popups.RemoveAt(_popups.Count - 1);
            Destroy(top);
            RefreshHome();
            return true;
        }

        void CloseAllPopups()
        {
            foreach (var p in _popups) Destroy(p);
            _popups.Clear();
        }

        void Reopen(System.Action show)
        {
            CloseTopPopup();
            show();
        }

        // ---------------------------------------------------------------- 7-day reward
        public void ShowDailyReward()
        {
            var c = Popup("DAILY REWARD", 1150);
            int pending = DailyLogin.PendingDay;
            bool can = DailyLogin.CanClaim;
            for (int i = 0; i < 7; i++)
            {
                int day = i + 1;
                int row = i < 4 ? 0 : 1;
                int col = i < 4 ? i : i - 4;
                float x = row == 0 ? -330 + col * 220 : -220 + col * 220;
                float y = row == 0 ? -280 : -560;
                bool claimed = can ? day < pending : day <= pending;
                bool today = can && day == pending;
                var tile = UIKit.Box(c, today ? UIKit.Saffron : claimed ? new Color(0.2f, 0.45f, 0.25f) : UIKit.PanelLight);
                tile.rectTransform.Place(0.5f, 1, x, y, day == 7 ? 200 : 200, 250);
                UIKit.Label(tile.transform, "DAY " + day, 34, Color.white).rectTransform.Place(0.5f, 1, 0, -35, 200, 50);
                CoinIcon(tile.transform).Place(0.5f, 0.5f, 0, 5, 80, 80);
                UIKit.Label(tile.transform, claimed ? "DONE" : GameConfig.LoginRewards[i].ToString("N0"), 38, claimed ? Color.white : UIKit.Gold)
                    .rectTransform.Place(0.5f, 0, 0, 40, 200, 60);
            }
            var claim = UIKit.Button(c, can ? $"CLAIM {GameConfig.LoginRewards[pending - 1]:N0} COINS" : "COME BACK TOMORROW",
                can ? UIKit.Green : new Color(0.35f, 0.35f, 0.4f), () =>
                {
                    int got = DailyLogin.Claim();
                    if (got > 0)
                    {
                        Toast($"+{got} coins! Kal phir aana, Bhai!");
                        AudioManager.I.Record();
                        GM.Fx.Confetti(GM.Player.transform.position);
                    }
                    CloseTopPopup();
                }, 46);
            ((RectTransform)claim.transform).Place(0.5f, 0, 0, 110, 760, 140);
            claim.interactable = can;
            UIKit.Label(c, "Login 7 days in a row for the 1,500 coin jackpot!", 32, new Color(1, 1, 1, 0.75f))
                .rectTransform.Place(0.5f, 0, 0, 230, 880, 60);
        }

        // ---------------------------------------------------------------- missions
        public void ShowMissions()
        {
            var c = Popup("DAILY MISSIONS", 1100);
            var list = Missions.Current;
            for (int i = 0; i < list.Count; i++)
            {
                int idx = i;
                var m = list[i];
                var row = UIKit.Box(c, UIKit.PanelLight);
                row.rectTransform.Place(0.5f, 1, 0, -250 - i * 270, 880, 240);
                UIKit.Label(row.transform, Missions.Describe(m), 40, Color.white, TextAnchor.MiddleLeft)
                    .rectTransform.Place(0, 1, 330, -55, 600, 80);
                var bar = UIKit.Bar(row.transform, new Color(0, 0, 0, 0.5f), UIKit.Green);
                bar.transform.parent.GetComponent<RectTransform>().Place(0, 0, 280, 75, 500, 40);
                bar.SetFill(m.progress / (float)m.target);
                UIKit.Label(row.transform, $"{m.progress}/{m.target}", 30, Color.white).rectTransform.Place(0, 0, 280, 75, 500, 40);
                bool complete = m.progress >= m.target;
                var btn = UIKit.Button(row.transform, m.claimed ? "DONE" : complete ? $"CLAIM {m.rewardCoins}" : $"{m.rewardCoins}",
                    m.claimed ? new Color(0.3f, 0.3f, 0.35f) : complete ? UIKit.Green : new Color(0, 0, 0, 0.35f), () =>
                    {
                        int got = Missions.Claim(idx);
                        if (got > 0) { Toast($"+{got} coins, +60 XP"); AudioManager.I.Record(); }
                        Reopen(ShowMissions);
                    }, 34, complete && !m.claimed ? Color.white : UIKit.Gold);
                ((RectTransform)btn.transform).Place(1, 0.5f, -130, -10, 220, 120);
                btn.interactable = complete && !m.claimed;
            }
            UIKit.Label(c, "New missions every day at midnight", 32, new Color(1, 1, 1, 0.7f)).rectTransform.Place(0.5f, 0, 0, 70, 880, 60);
        }

        // ---------------------------------------------------------------- skins
        public void ShowSkins()
        {
            var c = Popup("SKINS", 1250);
            var d = SaveSystem.Data;
            for (int i = 0; i < Skins.All.Length; i++)
            {
                var s = Skins.All[i];
                var row = UIKit.Box(c, UIKit.PanelLight);
                row.rectTransform.Place(0.5f, 1, 0, -240 - i * 240, 880, 210);
                var sw = UIKit.Circle(row.transform, s.kurta);
                sw.rectTransform.Place(0, 0.5f, 100, 0, 150, 150);
                var trim = UIKit.Circle(sw.transform, s.trim);
                trim.rectTransform.Place(0.5f, 0.5f, 0, 0, 50, 50);
                UIKit.Label(row.transform, s.name, 46, Color.white, TextAnchor.MiddleLeft).rectTransform.Place(0, 0.5f, 400, 20, 420, 70);
                bool owned = Skins.Owned(s.id), equipped = d.equippedSkin == s.id;
                UIKit.Label(row.transform, owned ? (equipped ? "Wearing now" : "Owned") : s.price.ToString("N0") + " coins", 32,
                    owned ? UIKit.Green : UIKit.Gold, TextAnchor.MiddleLeft).rectTransform.Place(0, 0.5f, 400, -40, 420, 50);
                string id = s.id;
                var btn = UIKit.Button(row.transform, equipped ? "EQUIPPED" : owned ? "EQUIP" : "BUY",
                    equipped ? new Color(0.3f, 0.3f, 0.35f) : owned ? UIKit.Blue : UIKit.Gold, () =>
                    {
                        if (Skins.Owned(id)) Skins.Equip(id);
                        else if (Skins.Buy(id)) { Toast("Naya look! Bhai ekdum jhakaas!"); AudioManager.I.Record(); }
                        else { Toast("Coins kam hain, Bhai! Visit the SHOP"); return; }
                        GM.Player.Visual.RebuildIfSkinChanged(SaveSystem.Data.equippedSkin);
                        GM.Player.Visual.SetState(CharState.Idle, true);
                        Reopen(ShowSkins);
                    }, 36, owned ? Color.white : UIKit.TextDark);
                ((RectTransform)btn.transform).Place(1, 0.5f, -130, 0, 220, 120);
                btn.interactable = !equipped;
            }
        }

        // ---------------------------------------------------------------- store (IAP)
        public void ShowStore()
        {
            var c = Popup("SHOP", 1500);
            var items = IAPManager.Items;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                var row = UIKit.Box(c, it.id == GameConfig.IapStarterPack ? new Color(0.45f, 0.25f, 0.05f, 0.95f) : UIKit.PanelLight);
                row.rectTransform.Place(0.5f, 1, 0, -230 - i * 190, 880, 170);
                UIKit.Label(row.transform, it.title, 44, it.id == GameConfig.IapStarterPack ? UIKit.Gold : Color.white, TextAnchor.MiddleLeft)
                    .rectTransform.Place(0, 0.5f, 300, 28, 540, 60);
                UIKit.Label(row.transform, it.desc, 28, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, false, FontStyle.Normal)
                    .rectTransform.Place(0, 0.5f, 300, -34, 540, 70);
                bool owned = IAPManager.Owned(it.id);
                string id = it.id;
                var btn = UIKit.Button(row.transform, owned ? "OWNED" : IAPManager.I.PriceOf(it), owned ? new Color(0.3f, 0.3f, 0.35f) : UIKit.Green,
                    () => IAPManager.I.Buy(id), 38);
                ((RectTransform)btn.transform).Place(1, 0.5f, -130, 0, 230, 110);
                btn.interactable = !owned;
            }
            var restore = UIKit.Button(c, "Restore purchases", new Color(0.3f, 0.3f, 0.38f), () => { IAPManager.I.Restore(); Toast("Restoring..."); }, 34);
            ((RectTransform)restore.transform).Place(0.5f, 0, 0, 80, 480, 90);
        }

        // ---------------------------------------------------------------- settings
        public void ShowSettings()
        {
            var c = Popup("SETTINGS", 950);
            var d = SaveSystem.Data;
            var music = UIKit.Button(c, "MUSIC: " + (d.musicOn ? "ON" : "OFF"), d.musicOn ? UIKit.Green : UIKit.Red, () =>
            {
                d.musicOn = !d.musicOn; SaveSystem.Save(); AudioManager.I.Apply(); Reopen(ShowSettings);
            }, 46);
            ((RectTransform)music.transform).Place(0.5f, 1, 0, -240, 640, 130);
            var sfx = UIKit.Button(c, "SOUND FX: " + (d.sfxOn ? "ON" : "OFF"), d.sfxOn ? UIKit.Green : UIKit.Red, () =>
            {
                d.sfxOn = !d.sfxOn; SaveSystem.Save(); AudioManager.I.Apply(); Reopen(ShowSettings);
            }, 46);
            ((RectTransform)sfx.transform).Place(0.5f, 1, 0, -400, 640, 130);
            float y = -560;
            if (AdsManager.I != null && AdsManager.I.PrivacyOptionsRequired)
            {
                var priv = UIKit.Button(c, "PRIVACY OPTIONS", UIKit.Blue, () => AdsManager.I.ShowPrivacyOptions(), 40);
                ((RectTransform)priv.transform).Place(0.5f, 1, 0, y, 640, 120);
                y -= 150;
            }
            var restore = UIKit.Button(c, "RESTORE PURCHASES", new Color(0.3f, 0.3f, 0.38f), () => { IAPManager.I.Restore(); Toast("Restoring..."); }, 40);
            ((RectTransform)restore.transform).Place(0.5f, 1, 0, y, 640, 120);
            UIKit.Label(c, "Sheru Bhai Runner  v" + Application.version, 30, new Color(1, 1, 1, 0.6f)).rectTransform.Place(0.5f, 0, 0, 60, 880, 50);
        }

        // ---------------------------------------------------------------- quit
        public void ShowQuitConfirm()
        {
            if (_popups.Count > 0) return;
            var c = Popup("JA RAHE HO, BHAI?", 560);
            var yes = UIKit.Button(c, "HAAN", UIKit.Red, () => Application.Quit(), 48);
            ((RectTransform)yes.transform).Place(0.5f, 0, -200, 130, 330, 130);
            var no = UIKit.Button(c, "NAHI", UIKit.Green, () => CloseTopPopup(), 48);
            ((RectTransform)no.transform).Place(0.5f, 0, 200, 130, 330, 130);
        }
    }
}
