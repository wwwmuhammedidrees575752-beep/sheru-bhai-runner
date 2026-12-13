using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sheru
{
    public enum CharState { Idle, Run, Jump, DoubleJump, Fall, Slide, Crash }

    /// <summary>
    /// Shows Sheru Bhai. Priority:
    ///   1) Resources/sheru/Sheru(_skinId).prefab / .fbx  – your rigged 3D model with an Animator whose states are
    ///      named Idle, Run, Jump, DoubleJump, Slide, Crash (missing states fall back to Run/Jump).
    ///   2) Resources/sheru/sprites/run_*.png, jump_*, slide_*, crash_*, (idle_*) – your 2D frames shown as a
    ///      camera-facing billboard inside the 3D world.
    ///   3) The procedural lion (white kurta, gold chains, black shades).
    /// </summary>
    public class CharacterVisual : MonoBehaviour
    {
        CharState _state = CharState.Idle;
        float _stateTime;
        float _runPhase;
        public float RunSpeed = 1f;

        // mode 1
        Animator _animator;
        GameObject _customModel;
        // mode 2
        SpriteRenderer _sprite;
        Dictionary<string, Sprite[]> _frames;
        float _spriteFps = 14f;
        // mode 3
        LionRig _rig;

        Transform _visualRoot;
        string _builtSkin;

        public void Build(string skinId)
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);
            _animator = null; _sprite = null; _rig = null; _customModel = null;
            _builtSkin = skinId;

            // 1) custom 3D model (per-skin variant first)
            var prefab = Resources.Load<GameObject>("sheru/Sheru_" + skinId) ?? Resources.Load<GameObject>("sheru/Sheru");
            if (prefab != null)
            {
                _customModel = Instantiate(prefab, _visualRoot, false);
                foreach (var c in _customModel.GetComponentsInChildren<Collider>()) Destroy(c);
                _animator = _customModel.GetComponentInChildren<Animator>();
                if (prefab.name == "Sheru") TintCustomModel(_customModel, Skins.Get(skinId));
                SetState(_state, true);
                return;
            }

            // 2) sprite frames
            var sprites = Resources.LoadAll<Sprite>("sheru/sprites");
            if (sprites != null && sprites.Length > 0)
            {
                _frames = sprites
                    .GroupBy(s => s.name.Split('_')[0].ToLowerInvariant())
                    .ToDictionary(g => g.Key, g => g.OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray());
                var go = new GameObject("SheruSprite");
                go.transform.SetParent(_visualRoot, false);
                _sprite = go.AddComponent<SpriteRenderer>();
                _sprite.sprite = FirstFrame("run");
                FitSpriteHeight(1.9f);
                return;
            }

            // 3) procedural
            _rig = ModelFactory.BuildLion(_visualRoot, Skins.Get(skinId));
        }

        /// <summary>A single custom model can still show skins: any material whose name contains "Kurta" is tinted.</summary>
        static void TintCustomModel(GameObject model, SkinDef skin)
        {
            if (skin.id == "classic") return;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i].name.ToLowerInvariant().Contains("kurta")) mats[i].color = skin.kurta;
                r.materials = mats;
            }
        }

        public void RebuildIfSkinChanged(string skinId)
        {
            if (skinId != _builtSkin) Build(skinId);
        }

        Sprite FirstFrame(string key)
        {
            if (_frames == null) return null;
            if (_frames.TryGetValue(key, out var arr) && arr.Length > 0) return arr[0];
            return _frames.Values.First()[0];
        }

        void FitSpriteHeight(float meters)
        {
            if (_sprite == null || _sprite.sprite == null) return;
            float h = _sprite.sprite.bounds.size.y;
            float s = h > 0.001f ? meters / h : 1f;
            _sprite.transform.localScale = Vector3.one * s;
            _sprite.transform.localPosition = new Vector3(0, -_sprite.sprite.bounds.min.y * s, 0);
        }

        public void SetState(CharState s, bool force = false)
        {
            if (s == _state && !force) return;
            _state = s;
            _stateTime = 0f;
            if (_animator != null)
            {
                string st = s.ToString();
                if (!HasState(st))
                {
                    if (s == CharState.DoubleJump || s == CharState.Fall) st = "Jump";
                    else if (s == CharState.Idle) st = "Run";
                }
                if (HasState(st)) _animator.CrossFadeInFixedTime(st, 0.08f);
            }
        }

        bool HasState(string name) =>
            _animator != null && _animator.runtimeAnimatorController != null &&
            _animator.HasState(0, Animator.StringToHash(name));

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            _stateTime += dt;
            if (_animator != null) { _animator.speed = _state == CharState.Run ? Mathf.Clamp(RunSpeed, 0.8f, 1.8f) : 1f; return; }
            if (_sprite != null) { AnimateSprite(); return; }
            if (_rig != null) AnimateRig(dt);
        }

        // ------------------------------------------------------------- sprite mode
        void AnimateSprite()
        {
            string key;
            bool loop = true;
            switch (_state)
            {
                case CharState.Jump: case CharState.DoubleJump: case CharState.Fall: key = "jump"; loop = false; break;
                case CharState.Slide: key = "slide"; break;
                case CharState.Crash: key = "crash"; loop = false; break;
                case CharState.Idle: key = _frames.ContainsKey("idle") ? "idle" : "run"; break;
                default: key = "run"; break;
            }
            if (!_frames.TryGetValue(key, out var arr) || arr.Length == 0) arr = _frames.Values.First();
            float fps = _state == CharState.Run ? _spriteFps * Mathf.Clamp(RunSpeed, 0.8f, 1.8f) : _spriteFps;
            int idx = (int)(_stateTime * fps);
            idx = loop ? idx % arr.Length : Mathf.Min(idx, arr.Length - 1);
            _sprite.sprite = arr[idx];
            // billboard toward the camera (yaw only)
            var cam = Camera.main;
            if (cam != null)
            {
                var fwd = cam.transform.forward; fwd.y = 0;
                if (fwd.sqrMagnitude > 0.001f) _sprite.transform.rotation = Quaternion.LookRotation(fwd);
            }
            if (_state == CharState.DoubleJump)
                _sprite.transform.localRotation *= Quaternion.Euler(0, 0, -Mathf.Clamp01(_stateTime / 0.45f) * 360f);
        }

        // ------------------------------------------------------------- procedural lion animation
        void AnimateRig(float dt)
        {
            var r = _rig;
            float t = _stateTime;
            Vector3 bodyPos = new Vector3(0, 0.85f, 0);
            Vector3 bodyRot = Vector3.zero, rootRot = Vector3.zero, rootPos = Vector3.zero;
            float legL = 0, legR = 0, armL = 0, armR = 0, armSpread = 12f, tailSwing;
            Vector3 headRot = Vector3.zero;

            switch (_state)
            {
                case CharState.Idle:
                {
                    float b = Mathf.Sin(Time.time * 2.2f);
                    bodyPos.y += b * 0.015f;
                    armL = -8; armR = 8 + Mathf.Sin(Time.time * 1.3f) * 4f;
                    armSpread = 18;
                    headRot = new Vector3(-6, Mathf.Sin(Time.time * 0.7f) * 18f, 0); // looking around with attitude
                    bodyRot = new Vector3(-4, 0, 0);
                    break;
                }
                case CharState.Run:
                {
                    _runPhase += dt * 11f * Mathf.Clamp(RunSpeed, 0.8f, 1.8f);
                    float s = Mathf.Sin(_runPhase);
                    legL = s * 50; legR = -s * 50;
                    armL = -s * 45; armR = s * 45;
                    bodyPos.y += Mathf.Abs(Mathf.Cos(_runPhase)) * 0.09f;
                    bodyRot = new Vector3(10, s * 6, 0);
                    headRot = new Vector3(-8, -s * 4, 0);
                    break;
                }
                case CharState.Jump:
                case CharState.Fall:
                    legL = -60; legR = 20;
                    armL = -150; armR = -40; armSpread = 30;
                    bodyRot = new Vector3(5, 0, 0);
                    break;
                case CharState.DoubleJump:
                {
                    float k = Mathf.Clamp01(t / 0.45f);
                    legL = -90; legR = -90; armL = -60; armR = -60;
                    rootRot = new Vector3(Mathf.SmoothStep(0, 360, k), 0, 0);   // forward flip
                    rootPos = new Vector3(0, 0.9f * Mathf.Sin(k * Mathf.PI) * 0.4f, 0);
                    break;
                }
                case CharState.Slide:
                    // lean the whole lion back from the feet (fits under the 0.75 m slide hitbox)
                    rootRot = new Vector3(-62, 0, 0);
                    rootPos = new Vector3(0, 0.08f, 0);
                    legL = -25; legR = -35; armL = 30; armR = -110; armSpread = 20;
                    headRot = new Vector3(45, 0, 0);
                    break;
                case CharState.Crash:
                {
                    float k = Mathf.Clamp01(t / 0.5f);
                    rootRot = new Vector3(-90 * Mathf.SmoothStep(0, 1, k), 0, 15 * k);
                    rootPos = new Vector3(0, 0.25f * k, -0.6f * k);
                    legL = -30; legR = -60; armL = -160; armR = -120; armSpread = 60;
                    headRot = new Vector3(Mathf.Sin(t * 20) * 6 * (1 - k), 0, 0);
                    break;
                }
            }

            tailSwing = Mathf.Sin(Time.time * 6f) * 20f;
            float lerp = 1f - Mathf.Exp(-dt * 18f);
            r.root.localPosition = Vector3.Lerp(r.root.localPosition, rootPos, lerp);
            r.root.localRotation = _state == CharState.DoubleJump ? Quaternion.Euler(rootRot) : Quaternion.Slerp(r.root.localRotation, Quaternion.Euler(rootRot), lerp);
            r.body.localPosition = Vector3.Lerp(r.body.localPosition, bodyPos, lerp);
            r.body.localRotation = Quaternion.Slerp(r.body.localRotation, Quaternion.Euler(bodyRot), lerp);
            r.head.localRotation = Quaternion.Slerp(r.head.localRotation, Quaternion.Euler(headRot), lerp);
            r.legL.localRotation = Quaternion.Slerp(r.legL.localRotation, Quaternion.Euler(legL, 0, 0), lerp);
            r.legR.localRotation = Quaternion.Slerp(r.legR.localRotation, Quaternion.Euler(legR, 0, 0), lerp);
            r.armL.localRotation = Quaternion.Slerp(r.armL.localRotation, Quaternion.Euler(armL, 0, -armSpread), lerp);
            r.armR.localRotation = Quaternion.Slerp(r.armR.localRotation, Quaternion.Euler(armR, 0, armSpread), lerp);
            r.tail.localRotation = Quaternion.Euler(-50, tailSwing, 0);
            r.legL.localPosition = Vector3.Lerp(r.legL.localPosition, new Vector3(-0.15f, bodyPos.y, bodyPos.z), lerp);
            r.legR.localPosition = Vector3.Lerp(r.legR.localPosition, new Vector3(0.15f, bodyPos.y, bodyPos.z), lerp);
        }

        public void SetBlink(bool hidden)
        {
            foreach (var rend in GetComponentsInChildren<Renderer>()) rend.enabled = !hidden;
        }
    }
}
