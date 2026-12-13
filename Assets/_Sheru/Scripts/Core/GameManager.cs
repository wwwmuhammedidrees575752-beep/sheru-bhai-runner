using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sheru
{
    public enum GameState { Splash, Home, Playing, Paused, Dying, ReviveOffer, GameOver }

    public class RunResult
    {
        public int score, best, distance, coinsRaw, coinsFinal, xpGained, levelsGained, level;
        public bool isRecord, vip, rankUp;
        public string rank;
    }

    /// <summary>
    /// Entry point & conductor. Boots itself automatically in ANY scene (RuntimeInitializeOnLoadMethod),
    /// builds the 3D world, player, cameras, UI and services, then runs the state machine.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I == null) new GameObject("SheruBhaiRunner").AddComponent<GameManager>();
        }

        public GameState State { get; private set; } = GameState.Splash;
        public World World { get; private set; }
        public PlayerController Player { get; private set; }
        public CameraRig Cam { get; private set; }
        public Fx Fx { get; private set; }
        public InputHandler Controls { get; private set; }
        public UIManager UI { get; private set; }

        public float Speed { get; private set; }
        public int RunCoins { get; private set; }
        public int Distance => Mathf.FloorToInt(World.Distance);
        public int Score => Distance + RunCoins * GameConfig.CoinScoreValue;

        bool _revivedThisRun, _doubledThisRun, _recordAnnounced;
        float _speedAtCrash;
        int _jumps, _doubleJumps, _slides, _chappals;
        int _nextMilestone;
        float _speechCooldown;
        int _coinStreak; float _lastCoinTime;
        RunResult _lastResult;
        bool _dailyShownThisSession;

        static readonly string[] MilestoneLines =
        {
            "Bhai ka swag dekho!", "Rasta chhodo, Sheru aa raha hai!", "Kuwait ki sadak, Sheru ka raaj!",
            "Aaj toh record todenge!", "Aur tez, aur tez!", "Sheru ruk nahi sakta!"
        };
        static readonly string[] ChappalLines = { "Chappal? Mujhe?!", "Mummy ki chappal se bach gaya!", "Nishana kaccha hai!" };

        // ================================================================ boot
        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.shadowDistance = 45f;
            SaveSystem.Load();
        }

        void Start()
        {
            RemoveSceneCameras();
            SetupEnvironment();

            Cam = new GameObject("CameraRig").AddComponent<CameraRig>();
            Cam.transform.SetParent(transform, false);
            Cam.Build();

            World = new GameObject("World").AddComponent<World>();
            World.transform.SetParent(transform, false);
            World.Build();
            World.ObstaclePassed += OnObstaclePassed;

            var playerGo = new GameObject("SheruBhai");
            playerGo.transform.SetParent(transform, false);
            Player = playerGo.AddComponent<PlayerController>();
            Player.Visual = playerGo.AddComponent<CharacterVisual>();
            Player.Visual.Build(SaveSystem.Data.equippedSkin);
            Player.SupportHeight = World.SupportHeight;
            Player.Jumped += () => { _jumps++; AudioManager.I.Jump(); };
            Player.DoubleJumped += () =>
            {
                _doubleJumps++;
                AudioManager.I.DoubleJump();
                Fx.DoubleJumpRing(Player.transform.position);
                if (Random.value < 0.12f) Say("Upar dekho, Bhai ud raha hai!");
            };
            Player.Slid += () => { _slides++; AudioManager.I.Slide(); };
            Player.LaneChanged += () => AudioManager.I.Whoosh();
            Player.Landed += impact =>
            {
                Fx.LandPuff(Player.transform.position);
                if (impact < -16f) Cam.AddTrauma(0.15f);
                if (Player.Y > 1f && Random.value < 0.25f) Say("Police? Apun ko kya!");
            };
            Cam.Target = playerGo.transform;

            Fx = new GameObject("Fx").AddComponent<Fx>();
            Fx.transform.SetParent(transform, false);
            Fx.Build();

            var audio = new GameObject("Audio").AddComponent<AudioManager>();
            audio.transform.SetParent(transform, false);
            audio.Build();

            Controls = gameObject.AddComponent<InputHandler>();
            Controls.JumpPressed += () => Player.OnJumpPressed();
            Controls.JumpReleased += () => Player.OnJumpReleased();
            Controls.Swiped += d => Player.OnSwipe(d);
            Controls.Enabled = false;

            EnsureEventSystem();
            UI = new GameObject("UI").AddComponent<UIManager>();
            UI.transform.SetParent(transform, false);
            UI.Build();

            var services = new GameObject("Services");
            services.transform.SetParent(transform, false);
            services.AddComponent<AdsManager>();
            services.AddComponent<IAPManager>();
            services.AddComponent<LeaderboardManager>();

            Player.ResetRun();
            StartCoroutine(SplashThenHome(services));
        }

        IEnumerator SplashThenHome(GameObject services)
        {
            State = GameState.Splash;
            UI.ShowSplash();
            yield return null;
            services.GetComponent<AdsManager>().Init();
            services.GetComponent<IAPManager>().Init();
            services.GetComponent<LeaderboardManager>().Init();
            LeaderboardManager.I.Message += m => UI.Toast(m);
            IAPManager.I.PurchaseSucceeded += id => { UI.Toast("Shukriya! Purchase complete"); UI.RefreshAll(); Player.Visual.RebuildIfSkinChanged(SaveSystem.Data.equippedSkin); };
            IAPManager.I.PurchaseFailedEvent += id => UI.Toast("Purchase not completed");
            Missions.EnsureToday();
            yield return new WaitForSecondsRealtime(2.2f);
            GoHome();
        }

        static void RemoveSceneCameras()
        {
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(cam.gameObject);
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && SHERU_INPUTSYS
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            DontDestroyOnLoad(es);
        }

        /// <summary>Kuwait City at sunset: low orange sun, warm haze, procedural sky.</summary>
        void SetupEnvironment()
        {
            var sun = FindFirstObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.SetParent(transform, false);
            sun.color = new Color(1f, 0.64f, 0.4f);
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(14f, 160f, 0f);
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.55f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.98f, 0.66f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.52f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.33f, 0.24f, 0.28f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.98f, 0.64f, 0.48f);
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 320f;

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetFloat("_SunSize", 0.09f);
                sky.SetFloat("_SunSizeConvergence", 3.5f);
                sky.SetFloat("_AtmosphereThickness", 1.7f);
                sky.SetColor("_SkyTint", new Color(0.78f, 0.48f, 0.55f));
                sky.SetColor("_GroundColor", new Color(0.55f, 0.35f, 0.33f));
                sky.SetFloat("_Exposure", 1.35f);
                RenderSettings.skybox = sky;
            }
            DynamicGI.UpdateEnvironment();
        }

        // ================================================================ state changes
        public void GoHome()
        {
            Time.timeScale = 1f;
            State = GameState.Home;
            World.ClearAll();
            Player.Active = false;
            Player.ResetRun();
            Player.Visual.RebuildIfSkinChanged(SaveSystem.Data.equippedSkin);
            Player.Visual.SetState(CharState.Idle, true);
            Controls.Enabled = false;
            Cam.Gameplay = false;
            AudioManager.I.SetMusicPitch(1f);
            UI.ShowHome();
            AdsManager.I.ShowBanner();
            if (!_dailyShownThisSession && DailyLogin.CanClaim)
            {
                _dailyShownThisSession = true;
                UI.ShowDailyReward();
            }
        }

        public void StartRun()
        {
            AdsManager.I.HideBanner();
            Time.timeScale = 1f;
            Missions.EnsureToday();
            World.ResetRun(Random.Range(0, int.MaxValue));
            Player.Visual.RebuildIfSkinChanged(SaveSystem.Data.equippedSkin);
            Player.Active = true;
            Player.ResetRun();
            Speed = GameConfig.StartSpeed;
            RunCoins = 0;
            _jumps = _doubleJumps = _slides = _chappals = 0;
            _revivedThisRun = _doubledThisRun = _recordAnnounced = false;
            _nextMilestone = 500;
            _speechCooldown = 0;
            _coinStreak = 0;
            Cam.Gameplay = true;
            Controls.Enabled = true;
            State = GameState.Playing;
            UI.ShowHud();
            Say("Sheru ruk nahi sakta!", true);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            Controls.Enabled = false;
            UI.ShowPause(true);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            UI.ShowPause(false);
            StartCoroutine(ResumeCountdown());
        }

        IEnumerator ResumeCountdown()
        {
            for (int i = 3; i > 0; i--)
            {
                UI.BigCenterText(i.ToString());
                yield return new WaitForSecondsRealtime(0.5f);
            }
            UI.BigCenterText("");
            State = GameState.Playing;
            Time.timeScale = 1f;
            Controls.Enabled = true;
        }

        public void QuitRunToHome()
        {
            Time.timeScale = 1f;
            UI.ShowPause(false);
            FinishRun(showResults: false);
            GoHome();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && State == GameState.Playing) Pause();
        }

        // ================================================================ main loop
        void Update()
        {
            if (Player == null) return;
            float dt = Time.deltaTime;
            HandleBackButton();

            switch (State)
            {
                case GameState.Splash:
                case GameState.Home:
                case GameState.GameOver:
                    // results screen: the world stops where Sheru fell; menus: a slow cinematic scroll
                    World.Tick(dt, State == GameState.GameOver ? 0f : GameConfig.HomeScrollSpeed, false, 0f);
                    Player.SpeedFactor = 0.6f;
                    Player.Tick(dt);
                    break;

                case GameState.Playing:
                    TickPlaying(dt);
                    break;

                case GameState.Dying:
                case GameState.ReviveOffer:
                    Speed = Mathf.MoveTowards(Speed, 0f, dt * 40f);
                    World.Tick(dt, Speed, false, 0f);
                    Player.Tick(dt);
                    break;
            }
        }

        void TickPlaying(float dt)
        {
            Speed = Mathf.Min(GameConfig.MaxSpeed, Speed + GameConfig.SpeedRamp * dt);
            float speed01 = Mathf.InverseLerp(GameConfig.StartSpeed, GameConfig.MaxSpeed, Speed);
            float difficulty = Mathf.Clamp01(World.Distance / 4000f);
            World.Tick(dt, Speed, true, difficulty);
            Player.SpeedFactor = Speed / GameConfig.StartSpeed;
            Player.Tick(dt);
            AudioManager.I.SetMusicPitch(1f + speed01 * 0.08f);
            Fx.RunDust(Player.transform.position, Player.Grounded, Speed, dt);
            Fx.SpeedLines(speed01, dt);
            _speechCooldown -= dt;

            CheckCollisions();
            if (State != GameState.Playing) return;
            CollectCoins();

            // milestones & records
            if (Distance >= _nextMilestone)
            {
                Say(MilestoneLines[Random.Range(0, MilestoneLines.Length)]);
                _nextMilestone += 500;
            }
            int best = SaveSystem.Data.bestScore;
            if (!_recordAnnounced && best > 0 && Score > best)
            {
                _recordAnnounced = true;
                AudioManager.I.Record();
                Fx.Confetti(Player.transform.position + Vector3.forward * 3f);
                UI.FlashRecord();
                Say("Naya record! Sheru Bhai zindabad!", true);
            }
            UI.UpdateHud(Score, RunCoins, Distance);
        }

        void CheckCollisions()
        {
            var pb = Player.Hitbox;
            pb.Expand(-0.08f);
            foreach (var o in World.Obstacles)
            {
                var ob = World.BoundsOf(o);
                ob.Expand(-0.1f);
                if (!pb.Intersects(ob)) continue;
                if (o.IsPlatform && Player.Y >= ob.max.y - 0.4f) continue;     // running on the roof
                if (Player.Invincible > 0f) continue;

                // Side bump while changing lanes: bounce back instead of crashing (forgiving).
                if (Player.IsChangingLane && o.Lane == Player.Lane && Mathf.Abs(Player.X - o.transform.position.x) > 0.75f)
                {
                    Player.BounceBack();
                    Cam.AddTrauma(0.35f);
                    Say("Oye! Side do!");
                    continue;
                }
                Crash();
                return;
            }
        }

        void CollectCoins()
        {
            Vector3 c = Player.transform.position + Vector3.up * (Player.Sliding ? 0.5f : 0.9f);
            for (int i = World.Coins.Count - 1; i >= 0; i--)
            {
                var coin = World.Coins[i];
                var p = coin.transform.position;
                if (Mathf.Abs(p.z - c.z) > 0.9f || Mathf.Abs(p.x - c.x) > 0.85f || Mathf.Abs(p.y - c.y) > 1.15f) continue;
                RunCoins++;
                AudioManager.I.Coin();
                Fx.CoinSparkle(p);
                World.Despawn(coin);
                _coinStreak = Time.time - _lastCoinTime < 0.6f ? _coinStreak + 1 : 1;
                _lastCoinTime = Time.time;
                if (_coinStreak == 25) Say("Paisa hi paisa!");
            }
        }

        void OnObstaclePassed(Obstacle o)
        {
            if (State != GameState.Playing) return;
            if (o.Type == ObstacleType.Chappal)
            {
                _chappals++;
                if (Random.value < 0.4f) Say(ChappalLines[Random.Range(0, ChappalLines.Length)]);
            }
        }

        void Say(string line, bool force = false)
        {
            if (!force && _speechCooldown > 0f) return;
            _speechCooldown = 3.5f;
            UI.Speech(line);
        }

        // ================================================================ crash, revive, results
        void Crash()
        {
            State = GameState.Dying;
            _speedAtCrash = Speed;
            Controls.Enabled = false;
            Player.Crash();
            AudioManager.I.Crash();
            Cam.AddTrauma(0.9f);
            Fx.CrashBurst(Player.transform.position);
            Say("Arre baap re!", true);
            StartCoroutine(AfterCrash());
        }

        IEnumerator AfterCrash()
        {
            Time.timeScale = 0.35f;                 // slow-mo impact
            yield return new WaitForSecondsRealtime(0.45f);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.8f);
            if (!_revivedThisRun && AdsManager.I.RewardedReady)
            {
                State = GameState.ReviveOffer;
                UI.ShowRevive();
            }
            else FinishRun(showResults: true);
        }

        public void AcceptRevive()
        {
            if (State != GameState.ReviveOffer) return;
            AdsManager.I.ShowRewarded(ok =>
            {
                if (ok) DoRevive();
                else FinishRun(showResults: true);
            });
        }

        public void DeclineRevive()
        {
            if (State != GameState.ReviveOffer) return;
            FinishRun(showResults: true);
        }

        void DoRevive()
        {
            _revivedThisRun = true;
            World.ClearAhead(45f);
            Player.Revive();
            Speed = Mathf.Max(GameConfig.StartSpeed, _speedAtCrash * 0.85f);
            State = GameState.Playing;
            Controls.Enabled = true;
            UI.ShowHud();
            Say("Sheru wapas aa gaya!", true);
        }

        void FinishRun(bool showResults)
        {
            State = GameState.GameOver;
            Controls.Enabled = false;
            var d = SaveSystem.Data;
            int prevBest = d.bestScore;
            int prevRank = Ranks.IndexFor(prevBest);

            var r = new RunResult
            {
                score = Score,
                distance = Distance,
                coinsRaw = RunCoins,
                vip = d.vip,
            };
            r.coinsFinal = RunCoins * (d.vip ? 2 : 1);
            r.isRecord = Score > prevBest;
            d.coins += r.coinsFinal;
            if (r.isRecord) d.bestScore = Score;
            d.totalRuns++;
            SaveSystem.Save();

            r.best = d.bestScore;
            r.xpGained = Distance / 8 + RunCoins / 2 + 10;
            r.levelsGained = PlayerLevel.AddXp(r.xpGained);
            r.level = PlayerLevel.Level;
            r.rank = Ranks.Current;
            r.rankUp = Ranks.IndexFor(d.bestScore) > prevRank;

            Missions.Report(MissionType.CoinsInRun, RunCoins);
            Missions.Report(MissionType.DistanceInRun, Distance);
            Missions.Report(MissionType.ScoreInRun, Score);
            Missions.Report(MissionType.Jumps, _jumps);
            Missions.Report(MissionType.DoubleJumps, _doubleJumps);
            Missions.Report(MissionType.Slides, _slides);
            Missions.Report(MissionType.ChappalsDodged, _chappals);
            Missions.Report(MissionType.PlayRuns, 1);

            LeaderboardManager.I.SubmitScore(d.bestScore);
            _lastResult = r;
            if (showResults)
            {
                if (r.isRecord) AudioManager.I.Record();
                UI.ShowGameOver(r);
            }
        }

        /// <summary>Rewarded "2x coins" on the results screen (once per run).</summary>
        public void DoubleCoins()
        {
            if (_doubledThisRun || _lastResult == null) return;
            AdsManager.I.ShowRewarded(ok =>
            {
                if (!ok) { UI.Toast("Ad not completed"); return; }
                _doubledThisRun = true;
                SaveSystem.AddCoins(_lastResult.coinsFinal);
                _lastResult.coinsFinal *= 2;
                UI.OnCoinsDoubled(_lastResult);
            });
        }

        public bool CanDoubleCoins => !_doubledThisRun && _lastResult != null && _lastResult.coinsFinal > 0;

        /// <summary>Leaving the results screen: this is the only place an interstitial may appear.</summary>
        public void Retry() => AdsManager.I.OnGameOver(StartRun);
        public void ResultsToHome() => AdsManager.I.OnGameOver(GoHome);

        void HandleBackButton()
        {
            if (!InputHandlerBack.Pressed()) return;
            if (UI.CloseTopPopup()) return;
            switch (State)
            {
                case GameState.Playing: Pause(); break;
                case GameState.Paused: Resume(); break;
                case GameState.GameOver: ResultsToHome(); break;
                case GameState.Home: UI.ShowQuitConfirm(); break;
            }
        }
    }

    /// <summary>Android back button (Escape) for both input systems.</summary>
    public static class InputHandlerBack
    {
        public static bool Pressed()
        {
#if ENABLE_INPUT_SYSTEM && SHERU_INPUTSYS
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
