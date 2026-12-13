using UnityEngine;

namespace Sheru
{
    /// <summary>
    /// Two cameras:
    ///   SkyCam  (depth -1): skybox + far skyline layer, fog OFF -> crisp Kuwait Towers silhouette.
    ///   MainCam (depth  0): everything else, fog ON, clears depth only.
    /// Smooth follow, cinematic home-screen framing, FOV adapted to tall phones, and trauma-based screen shake.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera Main { get; private set; }
        public Camera Sky { get; private set; }
        public Transform Target;
        public bool Gameplay;

        float _trauma;
        Vector3 _vel;
        float _blend; // 0 = home framing, 1 = gameplay framing

        public void Build()
        {
            var skyGo = new GameObject("SkyCam");
            skyGo.transform.SetParent(transform, false);
            Sky = skyGo.AddComponent<Camera>();
            Sky.depth = -1;
            Sky.clearFlags = CameraClearFlags.Skybox;
            Sky.cullingMask = 1 << World.SkylineLayer;
            Sky.nearClipPlane = 5f;
            Sky.farClipPlane = 3000f;

            var mainGo = new GameObject("MainCamera") { tag = "MainCamera" };
            mainGo.transform.SetParent(transform, false);
            Main = mainGo.AddComponent<Camera>();
            Main.depth = 0;
            Main.clearFlags = CameraClearFlags.Depth;
            Main.cullingMask = ~(1 << World.SkylineLayer) & ~(1 << 5); // not skyline, not UI
            Main.nearClipPlane = 0.3f;
            Main.farClipPlane = 600f;
            mainGo.AddComponent<AudioListener>();

            Camera.onPreRender += OnAnyPreRender;
        }

        void OnDestroy() => Camera.onPreRender -= OnAnyPreRender;

        // Built-in render pipeline: toggle fog per camera.
        void OnAnyPreRender(Camera cam)
        {
            if (cam == Sky) RenderSettings.fog = false;
            else if (cam == Main) RenderSettings.fog = true;
        }

        public void AddTrauma(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        void LateUpdate()
        {
            if (Target == null || Main == null) return;
            float dt = Time.unscaledDeltaTime;
            _blend = Mathf.MoveTowards(_blend, Gameplay ? 1f : 0f, dt * 1.6f);
            float b = Mathf.SmoothStep(0, 1, _blend);

            Vector3 p = Target.position;
            // gameplay: behind & above, slight lane follow; home: in front of Sheru, low hero angle
            Vector3 gamePos = new Vector3(p.x * 0.55f, 4.1f + p.y * 0.35f, -6.8f);
            Vector3 gameLook = new Vector3(p.x * 0.75f, 1.2f + p.y * 0.4f, 7f);
            float orbit = Mathf.Sin(Time.unscaledTime * 0.25f) * 0.6f;
            Vector3 homePos = new Vector3(1.6f + orbit, 1.7f, 4.6f);
            Vector3 homeLook = new Vector3(0f, 1.45f, 0f);

            Vector3 pos = Vector3.Lerp(homePos, gamePos, b);
            Vector3 look = Vector3.Lerp(homeLook, gameLook, b);
            transform.position = Vector3.SmoothDamp(transform.position, pos, ref _vel, Gameplay ? 0.08f : 0.25f, Mathf.Infinity, dt);
            var rot = Quaternion.LookRotation(look - transform.position);

            // screen shake (trauma^2)
            float shake = _trauma * _trauma;
            if (shake > 0.0001f)
            {
                float t = Time.unscaledTime * 25f;
                rot *= Quaternion.Euler(
                    (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 8f * shake,
                    (Mathf.PerlinNoise(0.3f, t) - 0.5f) * 8f * shake,
                    (Mathf.PerlinNoise(t, t) - 0.5f) * 10f * shake);
                Main.transform.localPosition = new Vector3((Mathf.PerlinNoise(t, 5f) - 0.5f), (Mathf.PerlinNoise(7f, t) - 0.5f), 0) * 0.5f * shake;
            }
            else Main.transform.localPosition = Vector3.zero;
            _trauma = Mathf.Max(0f, _trauma - dt * 1.4f);

            transform.rotation = rot;

            // Keep at least ~46 deg of horizontal view on tall phones so all 3 lanes are visible.
            float aspect = Mathf.Max(0.3f, Main.aspect);
            float hFov = Mathf.Lerp(50f, 46f, b) * Mathf.Deg2Rad;
            float vFov = 2f * Mathf.Atan(Mathf.Tan(hFov / 2f) / aspect) * Mathf.Rad2Deg;
            Main.fieldOfView = Mathf.Clamp(vFov, 55f, 88f);
            Sky.fieldOfView = Main.fieldOfView;
        }
    }
}
