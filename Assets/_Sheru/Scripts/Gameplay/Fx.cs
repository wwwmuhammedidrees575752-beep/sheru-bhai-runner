using UnityEngine;

namespace Sheru
{
    /// <summary>All particle effects, created in code (no assets needed): coin sparkle, dust, landing puff, crash burst, confetti.</summary>
    public class Fx : MonoBehaviour
    {
        ParticleSystem _sparkle, _dust, _puff, _crash, _confetti, _speedLines;
        Material _mat;

        public void Build()
        {
            _mat = new Material(Gfx.UnlitShader) { mainTexture = Gfx.SoftDot };
            _sparkle = Make("CoinSparkle", new Color(1f, 0.85f, 0.25f), 0.35f, 4f, 0.25f, 0.5f);
            _dust = Make("RunDust", new Color(0.85f, 0.72f, 0.55f, 0.6f), 0.5f, 1.2f, 0.4f, 0.8f);
            _puff = Make("LandPuff", new Color(0.9f, 0.8f, 0.65f, 0.8f), 0.6f, 3f, 0.3f, 0.7f);
            _crash = Make("CrashBurst", new Color(1f, 0.55f, 0.2f), 0.6f, 9f, 0.5f, 1.0f);
            _confetti = Make("Confetti", Color.white, 1.8f, 7f, 0.15f, 0.25f);
            var main = _confetti.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.1f), new Color(0.2f, 0.8f, 1f));
            main.gravityModifier = 0.6f;

            // Speed lines: stretched streaks flying past at high speed
            _speedLines = Make("SpeedLines", new Color(1f, 1f, 1f, 0.35f), 0.4f, 0f, 0.05f, 0.08f);
            var r = _speedLines.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 2f;
            var sh = _speedLines.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(10f, 5f, 1f);
            _speedLines.transform.position = new Vector3(0, 2.5f, 25f);
            var sm = _speedLines.main;
            sm.startSpeed = 0f;
            var vel = _speedLines.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.z = new ParticleSystem.MinMaxCurve(-60f);
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
        }

        ParticleSystem Make(string name, Color c, float life, float speed, float sizeMin, float sizeMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = c;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var em = ps.emission;
            em.rateOverTime = 0;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.3f));
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = _mat;
            return ps;
        }

        static void Burst(ParticleSystem ps, Vector3 pos, int count)
        {
            ps.transform.position = pos;
            ps.Emit(count);
        }

        public void CoinSparkle(Vector3 p) => Burst(_sparkle, p, 8);
        public void LandPuff(Vector3 p) => Burst(_puff, p + Vector3.up * 0.1f, 14);
        public void CrashBurst(Vector3 p) { Burst(_crash, p + Vector3.up * 1f, 40); Burst(_puff, p, 25); }
        public void Confetti(Vector3 p) => Burst(_confetti, p + Vector3.up * 2.5f, 80);
        public void DoubleJumpRing(Vector3 p) => Burst(_sparkle, p + Vector3.up * 0.3f, 16);

        float _dustTimer;
        public void RunDust(Vector3 feet, bool grounded, float speed, float dt)
        {
            if (!grounded) return;
            _dustTimer -= dt;
            if (_dustTimer <= 0f)
            {
                _dustTimer = 0.07f;
                Burst(_dust, feet + new Vector3(0, 0.05f, -0.3f), 1);
            }
        }

        public void SpeedLines(float speed01, float dt)
        {
            if (speed01 < 0.35f) return;
            if (Random.value < (speed01 - 0.35f) * 60f * dt)
            {
                _speedLines.transform.position = new Vector3(0, 2.5f, 25f);
                _speedLines.Emit(1);
            }
        }
    }
}
