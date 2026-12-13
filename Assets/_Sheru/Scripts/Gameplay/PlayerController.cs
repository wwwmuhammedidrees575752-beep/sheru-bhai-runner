using System;
using UnityEngine;

namespace Sheru
{
    /// <summary>
    /// Sheru Bhai's movement. Kinematic (no physics engine) so the feel is exact and frame-rate independent.
    ///  - Jump buffering: a jump pressed up to 0.15 s before landing fires on touchdown.
    ///  - Coyote time: running off a police-car roof still allows a normal jump for 0.1 s.
    ///  - Variable jump height: holding the finger lowers gravity while rising (max 0.22 s) => higher jump.
    ///  - Double jump: one extra jump in the air (with a flip).
    ///  - Swipe down: slide on the ground, fast-fall in the air (then slide on landing).
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public CharacterVisual Visual;
        public Func<float, float, float> SupportHeight;   // (x, feetY) -> ground height

        public int Lane { get; private set; } = 1;
        int _prevLane = 1;
        public float X => transform.position.x;
        public float Y { get; private set; }
        public float VelocityY { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Sliding => _slideTimer > 0f;
        public bool Crashed { get; private set; }
        public bool Active;                 // false on the home screen
        public float Invincible;            // seconds left
        public float SpeedFactor = 1f;      // for animation speed

        float _lastGroundedTime;
        float _jumpBufferUntil = -1f;
        bool _jumpHeld;
        float _jumpHoldTime;
        bool _jumpedSinceGround;
        bool _usedDoubleJump;
        float _slideTimer;
        bool _slideQueued;
        float _x;

        public event Action Jumped, DoubleJumped, Slid, LaneChanged;
        public event Action<float> Landed;   // impact velocity

        public void ResetRun()
        {
            Lane = _prevLane = 1;
            _x = 0;
            Y = 0; VelocityY = 0;
            Grounded = true;
            Crashed = false;
            _slideTimer = 0; _slideQueued = false;
            _jumpBufferUntil = -1; _jumpHeld = false;
            _usedDoubleJump = false; _jumpedSinceGround = false;
            Invincible = 0;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            Visual.SetState(Active ? CharState.Run : CharState.Idle, true);
        }

        // ================================================================ input
        public void OnJumpPressed()
        {
            if (!Active || Crashed) return;
            _jumpBufferUntil = Time.time + GameConfig.JumpBufferTime;
            _jumpHeld = true;
            TryConsumeJump();
        }

        public void OnJumpReleased() => _jumpHeld = false;

        public void OnSwipe(SwipeDir dir)
        {
            if (!Active || Crashed) return;
            switch (dir)
            {
                case SwipeDir.Left: ChangeLane(-1); break;
                case SwipeDir.Right: ChangeLane(1); break;
                case SwipeDir.Down:
                    if (Grounded) StartSlide();
                    else
                    {
                        VelocityY = Mathf.Min(VelocityY, GameConfig.FastFallVelocity);
                        _jumpHeld = false;
                        _slideQueued = true;
                    }
                    break;
                case SwipeDir.Up: OnJumpPressed(); OnJumpReleased(); break;
            }
        }

        void ChangeLane(int dir)
        {
            int target = Mathf.Clamp(Lane + dir, 0, 2);
            if (target == Lane) return;
            _prevLane = Lane;
            Lane = target;
            LaneChanged?.Invoke();
        }

        /// <summary>Side-bump: push back to the lane we came from instead of crashing.</summary>
        public void BounceBack()
        {
            int back = _prevLane;
            _prevLane = Lane;
            Lane = back;
        }

        public bool IsChangingLane => Mathf.Abs(_x - GameConfig.LaneX(Lane)) > 0.35f;

        void StartSlide()
        {
            _slideTimer = GameConfig.SlideDuration;
            _slideQueued = false;
            Visual.SetState(CharState.Slide);
            Slid?.Invoke();
        }

        void TryConsumeJump()
        {
            if (Time.time > _jumpBufferUntil) return;
            bool coyote = !_jumpedSinceGround && Time.time - _lastGroundedTime <= GameConfig.CoyoteTime;
            if (Grounded || coyote)
            {
                DoJump(GameConfig.JumpVelocity);
                Visual.SetState(CharState.Jump, true);
                Jumped?.Invoke();
            }
            else if (!_usedDoubleJump)
            {
                _usedDoubleJump = true;
                DoJump(GameConfig.DoubleJumpVelocity);
                Visual.SetState(CharState.DoubleJump, true);
                DoubleJumped?.Invoke();
            }
            // otherwise: stays buffered and fires on landing
        }

        void DoJump(float velocity)
        {
            _jumpBufferUntil = -1f;
            VelocityY = velocity;
            Grounded = false;
            _jumpedSinceGround = true;
            _jumpHoldTime = 0f;
            _slideTimer = 0f;
            _slideQueued = false;
        }

        // ================================================================ simulation
        public void Tick(float dt)
        {
            if (Invincible > 0f)
            {
                Invincible -= dt;
                Visual.SetBlink(Invincible > 0f && Mathf.Repeat(Invincible * 10f, 1f) < 0.35f);
                if (Invincible <= 0f) Visual.SetBlink(false);
            }
            Visual.RunSpeed = SpeedFactor;
            if (!Active) { transform.position = Vector3.zero; return; }
            if (Crashed) { TickCrashed(dt); return; }

            // lanes
            float targetX = GameConfig.LaneX(Lane);
            _x = Mathf.MoveTowards(_x, targetX, GameConfig.LaneChangeSpeed * dt);
            float lean = Mathf.Clamp((targetX - _x) * -12f, -18f, 18f);

            // slide
            if (_slideTimer > 0f)
            {
                _slideTimer -= dt;
                if (_slideTimer <= 0f && Grounded) Visual.SetState(CharState.Run);
            }

            // vertical
            if (!Grounded)
            {
                float g = GameConfig.Gravity;
                if (_jumpHeld && VelocityY > 0f && _jumpHoldTime < GameConfig.MaxJumpHoldTime)
                {
                    g *= GameConfig.JumpHoldGravityScale;
                    _jumpHoldTime += dt;
                }
                VelocityY += g * dt;
                Y += VelocityY * dt;
            }

            float support = SupportHeight != null ? SupportHeight(_x, Y) : 0f;
            if (!Grounded)
            {
                if (Y <= support && VelocityY <= 0f)
                {
                    float impact = VelocityY;
                    Y = support;
                    VelocityY = 0f;
                    Grounded = true;
                    _usedDoubleJump = false;
                    _jumpedSinceGround = false;
                    _lastGroundedTime = Time.time;
                    Landed?.Invoke(impact);
                    if (_slideQueued) StartSlide();
                    else Visual.SetState(CharState.Run);
                }
                else if (VelocityY < 0f && !Sliding) Visual.SetState(_usedDoubleJump ? CharState.DoubleJump : CharState.Fall);
            }
            else
            {
                if (support < Y - 0.05f)
                {
                    // ran off a ledge (car roof) -> start falling, coyote window opens now
                    Grounded = false;
                    VelocityY = 0f;
                    _lastGroundedTime = Time.time;
                }
                else
                {
                    Y = support;
                    _lastGroundedTime = Time.time;
                }
            }

            TryConsumeJump();

            transform.position = new Vector3(_x, Y, 0f);
            transform.rotation = Quaternion.Euler(0, lean * 0.6f, lean);
        }

        void TickCrashed(float dt)
        {
            if (Y > 0f)
            {
                VelocityY += GameConfig.Gravity * dt;
                Y = Mathf.Max(0f, Y + VelocityY * dt);
            }
            transform.position = new Vector3(_x, Y, 0f);
        }

        public void Crash()
        {
            if (Crashed) return;
            Crashed = true;
            _slideTimer = 0;
            VelocityY = Mathf.Max(VelocityY, 4f);
            Visual.SetState(CharState.Crash, true);
        }

        public void Revive()
        {
            Crashed = false;
            Y = 0; VelocityY = 0; Grounded = true;
            _x = GameConfig.LaneX(Lane);
            Invincible = GameConfig.InvincibleAfterRevive;
            Visual.SetState(CharState.Run, true);
        }

        /// <summary>Current hitbox (world space). Shrinks while sliding.</summary>
        public Bounds Hitbox
        {
            get
            {
                float h = Sliding ? GameConfig.PlayerSlideHeight : GameConfig.PlayerHeight;
                return new Bounds(new Vector3(_x, Y + h / 2f, 0f), new Vector3(GameConfig.PlayerWidth, h, GameConfig.PlayerDepth));
            }
        }
    }
}
