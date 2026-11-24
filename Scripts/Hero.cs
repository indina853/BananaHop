using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public sealed class Particle : IPoolable
{
    public float X;
    public float Y;
    public float PrevX;
    public float PrevY;
    public float Vx;
    public float Vy;
    public float Radius;
    public float Life;
    public float MaxLife;
    public Color Color;

    public void Reset()
    {
        X = 0.0f;
        Y = 0.0f;
        PrevX = 0.0f;
        PrevY = 0.0f;
        Vx = 0.0f;
        Vy = 0.0f;
        Radius = 0.0f;
        Life = 0.0f;
        MaxLife = 0.0f;
        Color = Colors.White;
    }
}

public sealed class Hero
{
    private readonly AssetManager _assetMgr;
    private readonly RandomNumberGenerator _rng = new RandomNumberGenerator();
    private readonly ObjectPool<Particle> _particlePool = new ObjectPool<Particle>(128);

    public SeasonType Season { get; set; } = SeasonType.Default;

    public float BaseX { get; set; } = 150.0f;
    public float GroundY { get; set; } = 240.0f;

    public float PigAltitude { get; private set; }
    public float PigVy { get; private set; }
    public bool PigIsJumping { get; private set; }
    public bool PigGrounded { get; private set; } = true;
    public bool PigJumpPressed { get; private set; }
    public float PigCoyoteTimer { get; private set; }
    private float _pigJumpBufferTimer;

    public float MonkeyAltitude { get; private set; }
    public float MonkeyVy { get; private set; }
    public bool MonkeyIsJumping { get; private set; }
    public bool MonkeyGrounded { get; private set; } = true;
    public bool MonkeyJumpPressed { get; private set; }
    private float _monkeyJumpBufferTimer;

    public bool MonkeyBouncing { get; private set; }
    public int BounceFrameIdx { get; private set; }
    public float BounceTimer { get; private set; }

    public float AnimTimer { get; private set; }
    public int AnimFrame { get; private set; }

    public float WarbleTimer { get; private set; } = 5.0f;
    public float ScreechTimer { get; private set; } = 7.0f;

    public float DustTimer { get; private set; }
    public List<Particle> DustParticles { get; } = new List<Particle>(64);

    public bool IsCrashing { get; private set; }
    public float CrashTimer { get; private set; }
    public float CrashRot { get; private set; }
    public float MonkeyCrashX { get; private set; } = -23.0f;
    public float MonkeyCrashY { get; private set; }
    public float MonkeyCrashVx { get; private set; } = 140.0f;
    public float MonkeyCrashVy { get; private set; } = 420.0f;
    public float MonkeyCrashRot { get; private set; }

    public float PrevPigAltitude { get; private set; }
    public float PrevMonkeyAltitude { get; private set; }
    public float PrevCrashRot { get; private set; }
    public float PrevMonkeyCrashX { get; private set; } = -23.0f;
    public float PrevMonkeyCrashY { get; private set; }
    public float PrevMonkeyCrashRot { get; private set; }

    public bool IsInvincible { get; private set; }
    public float InvincibleTimer { get; private set; }
    public List<Particle> FlameParticles { get; } = new List<Particle>(64);

    public static readonly string[] PigRunFrames =
    {
        "pig_run_1.png", "pig_run_2.png", "pig_run_3.png", "pig_run_4.png", "pig_run_5.png", "pig_run_6.png", "pig_run_7.png"
    };

    public static readonly string[] MonkeyRideFrames =
    {
        "monkey_ride_1.png", "monkey_ride_2.png", "monkey_ride_3.png", "monkey_ride_4.png", "monkey_ride_5.png", "monkey_ride_6.png", "monkey_ride_7.png"
    };

    public static readonly string[] MonkeyJumpFrames =
    {
        "monkey_jump_1.png", "monkey_jump_2.png", "monkey_jump_3.png", "monkey_jump_4.png", "monkey_jump_5.png"
    };

    public static readonly string[] MonkeyBounceFrames =
    {
        "monkey_bounce_1.png", "monkey_bounce_2.png", "monkey_bounce_3.png", "monkey_bounce_4.png", "monkey_bounce_5.png"
    };

    public Hero(AssetManager assetMgr)
    {
        _assetMgr = assetMgr;
        _rng.Randomize();
    }

    public void Reset()
    {
        PigAltitude = 0.0f;
        PigVy = 0.0f;
        PigIsJumping = false;
        PigGrounded = true;
        PigJumpPressed = false;
        _pigJumpBufferTimer = 0.0f;

        MonkeyAltitude = 0.0f;
        MonkeyVy = 0.0f;
        MonkeyIsJumping = false;
        MonkeyGrounded = true;
        MonkeyJumpPressed = false;
        _monkeyJumpBufferTimer = 0.0f;

        MonkeyBouncing = false;
        BounceFrameIdx = 0;
        BounceTimer = 0.0f;

        AnimTimer = 0.0f;
        AnimFrame = 0;

        WarbleTimer = _rng.RandfRange(3.0f, 7.0f);
        ScreechTimer = _rng.RandfRange(4.0f, 8.0f);

        DustTimer = 0.0f;
        for (int i = 0; i < DustParticles.Count; i++)
        {
            _particlePool.Return(DustParticles[i]);
        }
        DustParticles.Clear();

        IsCrashing = false;
        CrashTimer = 0.0f;
        CrashRot = 0.0f;
        MonkeyCrashX = -23.0f;
        MonkeyCrashY = 42.0f;
        MonkeyCrashVx = 140.0f;
        MonkeyCrashVy = 420.0f;
        MonkeyCrashRot = 0.0f;

        PrevPigAltitude = 0.0f;
        PrevMonkeyAltitude = 0.0f;
        PrevCrashRot = 0.0f;
        PrevMonkeyCrashX = -23.0f;
        PrevMonkeyCrashY = 42.0f;
        PrevMonkeyCrashRot = 0.0f;

        IsInvincible = false;
        InvincibleTimer = 0.0f;
        for (int i = 0; i < FlameParticles.Count; i++)
        {
            _particlePool.Return(FlameParticles[i]);
        }
        FlameParticles.Clear();
    }

    public void PressPigJump()
    {
        if (IsCrashing)
        {
            return;
        }

        PigJumpPressed = true;
        if (PigGrounded)
        {
            ExecutePigJump();
        }
        else
        {
            _pigJumpBufferTimer = 0.12f;
        }
    }

    private void ExecutePigJump()
    {
        PigGrounded = false;
        PigIsJumping = true;
        PigVy = 620.0f;
        _pigJumpBufferTimer = 0.0f;
        _assetMgr.PlaySound("pig_boing.wav");
    }

    public void ReleasePigJump()
    {
        PigJumpPressed = false;
        if (PigIsJumping && PigVy > 260.0f)
        {
            PigVy = 260.0f;
        }
    }

    public void PressMonkeyJump()
    {
        if (IsCrashing)
        {
            return;
        }

        MonkeyJumpPressed = true;
        if (MonkeyGrounded)
        {
            ExecuteMonkeyJump();
        }
        else
        {
            _monkeyJumpBufferTimer = 0.12f;
        }
    }

    private void ExecuteMonkeyJump()
    {
        MonkeyGrounded = false;
        MonkeyIsJumping = true;
        MonkeyBouncing = false;
        MonkeyVy = 560.0f;
        _monkeyJumpBufferTimer = 0.0f;
        _assetMgr.PlaySound("monkey_boing.wav");
    }

    public void ReleaseMonkeyJump()
    {
        MonkeyJumpPressed = false;
        if (MonkeyIsJumping && MonkeyVy > 240.0f)
        {
            MonkeyVy = 240.0f;
        }
    }

    public void MakeInvincible(float duration = 8.0f)
    {
        IsInvincible = true;
        InvincibleTimer = duration;
    }

    public void Crash()
    {
        if (IsCrashing)
        {
            return;
        }

        IsCrashing = true;
        CrashTimer = 0.0f;
        MonkeyCrashX = -23.0f;
        MonkeyCrashY = 42.0f + MonkeyAltitude;
        MonkeyCrashVx = 180.0f;
        MonkeyCrashVy = 450.0f;
        PrevCrashRot = CrashRot;
        PrevMonkeyCrashX = MonkeyCrashX;
        PrevMonkeyCrashY = MonkeyCrashY;
        PrevMonkeyCrashRot = MonkeyCrashRot;
        _assetMgr.PlaySound("Baby Monkey Wahhh (v1).wav");
        _assetMgr.PlaySound("splat8.wav");
    }

    public void CapturePreviousState()
    {
        PrevPigAltitude = PigAltitude;
        PrevMonkeyAltitude = MonkeyAltitude;
        PrevCrashRot = CrashRot;
        PrevMonkeyCrashX = MonkeyCrashX;
        PrevMonkeyCrashY = MonkeyCrashY;
        PrevMonkeyCrashRot = MonkeyCrashRot;
    }

    public void Update(float dt)
    {
        if (IsCrashing)
        {
            CrashTimer += dt;
            CrashRot = Mathf.Min(Mathf.Pi * 0.5f, CrashRot + Mathf.Pi * 2.0f * dt);
            MonkeyCrashX += MonkeyCrashVx * dt;
            MonkeyCrashY += MonkeyCrashVy * dt;
            MonkeyCrashVy -= 1000.0f * dt;
            MonkeyCrashRot += Mathf.Pi * 2.5f * dt;
            if (MonkeyCrashY < 0.0f)
            {
                MonkeyCrashY = 0.0f;
                MonkeyCrashVx = Mathf.Max(0.0f, MonkeyCrashVx - 300.0f * dt);
            }
            return;
        }

        if (_pigJumpBufferTimer > 0.0f)
        {
            _pigJumpBufferTimer -= dt;
            if (PigGrounded && _pigJumpBufferTimer > 0.0f)
            {
                ExecutePigJump();
            }
        }

        if (_monkeyJumpBufferTimer > 0.0f)
        {
            _monkeyJumpBufferTimer -= dt;
            if (MonkeyGrounded && _monkeyJumpBufferTimer > 0.0f)
            {
                ExecuteMonkeyJump();
            }
        }

        if (IsInvincible)
        {
            InvincibleTimer -= dt;
            if (InvincibleTimer <= 0.0f)
            {
                IsInvincible = false;
            }

            if (_rng.Randf() < 0.4f && FlameParticles.Count < 50)
            {
                Particle fp = _particlePool.Rent();
                fp.X = BaseX + _rng.RandfRange(-30.0f, 20.0f);
                fp.Y = (GroundY - PigAltitude) - _rng.RandfRange(10.0f, 40.0f);
                fp.PrevX = fp.X;
                fp.PrevY = fp.Y;
                fp.Vx = _rng.RandfRange(-100.0f, -30.0f);
                fp.Vy = _rng.RandfRange(-20.0f, 30.0f);
                fp.Radius = _rng.RandfRange(3.0f, 7.0f);
                fp.Life = 0.35f;
                fp.MaxLife = 0.35f;
                fp.Color = new Color(1.0f, _rng.RandfRange(0.2f, 0.8f), 0.0f, 0.8f);
                FlameParticles.Add(fp);
            }
        }

        for (int i = FlameParticles.Count - 1; i >= 0; i--)
        {
            Particle fp = FlameParticles[i];
            fp.PrevX = fp.X;
            fp.PrevY = fp.Y;
            fp.X += fp.Vx * dt;
            fp.Y += fp.Vy * dt;
            fp.Life -= dt;
            if (fp.Life <= 0.0f)
            {
                FlameParticles.RemoveAt(i);
                _particlePool.Return(fp);
            }
        }

        AnimTimer += dt;
        if (AnimTimer >= 0.08f)
        {
            AnimTimer = 0.0f;
            AnimFrame = (AnimFrame + 1) % 7;
        }

        if (PigGrounded)
        {
            PigCoyoteTimer = 0.08f;
        }
        else
        {
            PigCoyoteTimer = Mathf.Max(0.0f, PigCoyoteTimer - dt);
        }

        if (!PigGrounded)
        {
            PigAltitude += PigVy * dt;
            PigVy -= 1100.0f * dt;
            if (PigAltitude <= 0.0f)
            {
                PigAltitude = 0.0f;
                PigVy = 0.0f;
                PigGrounded = true;
                PigIsJumping = false;
            }
        }
        else
        {
            PigAltitude = 0.0f;
        }

        if (!MonkeyGrounded)
        {
            MonkeyAltitude += MonkeyVy * dt;
            MonkeyVy -= 1050.0f * dt;
            if (MonkeyAltitude <= 0.0f)
            {
                MonkeyAltitude = 0.0f;
                MonkeyVy = 0.0f;
                MonkeyGrounded = true;
                MonkeyIsJumping = false;
                MonkeyBouncing = true;
                BounceFrameIdx = 0;
                BounceTimer = 0.0f;
            }
        }
        else
        {
            MonkeyAltitude = 0.0f;
        }

        if (MonkeyBouncing)
        {
            BounceTimer += dt;
            if (BounceTimer >= 0.06f)
            {
                BounceTimer = 0.0f;
                BounceFrameIdx++;
                if (BounceFrameIdx >= 5)
                {
                    MonkeyBouncing = false;
                }
            }
        }

        if (PigGrounded)
        {
            DustTimer += dt;
            if (DustTimer >= 0.12f && DustParticles.Count < 40)
            {
                DustTimer = 0.0f;
                Particle dp = _particlePool.Rent();
                dp.X = BaseX - 25.0f;
                dp.Y = GroundY - 2.0f;
                dp.PrevX = dp.X;
                dp.PrevY = dp.Y;
                dp.Vx = _rng.RandfRange(-60.0f, -20.0f);
                dp.Vy = _rng.RandfRange(-20.0f, -5.0f);
                dp.Radius = _rng.RandfRange(2.0f, 5.0f);
                dp.Life = 0.4f;
                dp.MaxLife = 0.4f;
                dp.Color = new Color(0.82f, 0.76f, 0.63f, 0.8f);
                DustParticles.Add(dp);
            }
        }

        for (int i = DustParticles.Count - 1; i >= 0; i--)
        {
            Particle dp = DustParticles[i];
            dp.PrevX = dp.X;
            dp.PrevY = dp.Y;
            dp.X += dp.Vx * dt;
            dp.Y += dp.Vy * dt;
            dp.Life -= dt;
            if (dp.Life <= 0.0f)
            {
                DustParticles.RemoveAt(i);
                _particlePool.Return(dp);
            }
        }

        WarbleTimer -= dt;
        if (WarbleTimer <= 0.0f)
        {
            _assetMgr.PlaySound("piggie_warble.wav");
            WarbleTimer = _rng.RandfRange(6.0f, 14.0f);
        }

        ScreechTimer -= dt;
        if (ScreechTimer <= 0.0f)
        {
            _assetMgr.PlaySound("Monkey screech single_BLASTWAVEFX_10247.wav");
            ScreechTimer = _rng.RandfRange(8.0f, 18.0f);
        }
    }

    public Rect2 GetPigRect()
    {
        float feetY = GroundY - PigAltitude;
        return new Rect2(BaseX - 20.0f, feetY - 35.0f, 40.0f, 33.0f);
    }

    public Rect2 GetMonkeyRect()
    {
        float feetY = GroundY - PigAltitude;
        float monkeyBaseY = feetY - 42.0f - MonkeyAltitude;
        return new Rect2(BaseX - 32.0f, monkeyBaseY - 24.0f, 20.0f, 22.0f);
    }

    public void Draw(CanvasItem canvas, float interpAlpha = 1.0f)
    {
        float t = Mathf.Clamp(interpAlpha, 0.0f, 1.0f);
        for (int i = 0; i < DustParticles.Count; i++)
        {
            Particle dp = DustParticles[i];
            float alpha = Mathf.Clamp(dp.Life / dp.MaxLife, 0.0f, 1.0f);
            Color c = new Color(dp.Color.R, dp.Color.G, dp.Color.B, alpha * dp.Color.A);
            float px = Mathf.Lerp(dp.PrevX, dp.X, t);
            float py = Mathf.Lerp(dp.PrevY, dp.Y, t);
            canvas.DrawCircle(new Vector2(px, py), dp.Radius, c);
        }

        float pigAlt = Mathf.Lerp(PrevPigAltitude, PigAltitude, t);
        float monkeyAlt = Mathf.Lerp(PrevMonkeyAltitude, MonkeyAltitude, t);
        float feetY = GroundY - pigAlt;
        float monkeyBaseY = feetY - 42.0f - monkeyAlt;
        float monkeyBaseX = BaseX - 23.0f;

        if (!IsCrashing)
        {
            Texture2D pigSh = _assetMgr.GetTexture("shadow_pig.png", "pig_frames.kss");
            if (pigSh != null)
            {
                float scale = Mathf.Max(0.4f, 1.0f - (pigAlt / 200.0f));
                Vector2 sz = pigSh.GetSize() * scale;
                Vector2 pos = new Vector2(BaseX - sz.X * 0.5f, GroundY - sz.Y * 0.5f);
                canvas.DrawTextureRect(pigSh, new Rect2(pos, sz), false);
            }

            if (!MonkeyGrounded)
            {
                Texture2D mSh = _assetMgr.GetTexture("shadow_monkey.png", "intro_anim_sprite_sheet.kss");
                if (mSh != null)
                {
                    float mScale = Mathf.Max(0.4f, 1.0f - (monkeyAlt / 200.0f));
                    Vector2 msz = mSh.GetSize() * mScale;
                    Vector2 mpos = new Vector2(monkeyBaseX - msz.X * 0.5f, (feetY - 42.0f) - msz.Y * 0.5f);
                    canvas.DrawTextureRect(mSh, new Rect2(mpos, msz), false);
                }
            }

            string pFrame;
            if (!PigGrounded)
            {
                pFrame = !MonkeyGrounded ? "pig_jump.png" : "pig_jump_tail_pull.png";
            }
            else
            {
                pFrame = PigRunFrames[Mathf.Clamp(AnimFrame, 0, 6)];
            }

            Texture2D pSpr = _assetMgr.GetTexture(pFrame, "pig_frames.kss");
            if (pSpr != null)
            {
                Vector2 pPos = new Vector2(BaseX - pSpr.GetWidth() * 0.5f, feetY - pSpr.GetHeight());
                canvas.DrawTexture(pSpr, pPos);
            }

            string mFrame;
            if (!MonkeyGrounded)
            {
                int mNum = Mathf.Clamp((int)(5.0f - (MonkeyVy + 400.0f) / 200.0f), 1, 5);
                mFrame = MonkeyJumpFrames[mNum - 1];
            }
            else if (!PigGrounded)
            {
                mFrame = "monkey_tail_pull.png";
            }
            else if (MonkeyBouncing)
            {
                mFrame = MonkeyBounceFrames[Mathf.Clamp(BounceFrameIdx, 0, 4)];
            }
            else
            {
                mFrame = MonkeyRideFrames[Mathf.Clamp(AnimFrame, 0, 6)];
            }

            string preferredHeroSheet = SeasonalResolver.GetSeasonalHeroSheet(Season);
            Texture2D mSpr = _assetMgr.GetTexture(mFrame, preferredHeroSheet) ?? _assetMgr.GetTexture(mFrame, "monkey_frames_iphone.kss");
            if (mSpr != null)
            {
                Vector2 mPos = new Vector2(monkeyBaseX - mSpr.GetWidth() * 0.5f, monkeyBaseY - mSpr.GetHeight());
                canvas.DrawTexture(mSpr, mPos);
            }
        }
        else
        {
            float crashRot = Mathf.Lerp(PrevCrashRot, CrashRot, t);
            float mCrashX = Mathf.Lerp(PrevMonkeyCrashX, MonkeyCrashX, t);
            float mCrashY = Mathf.Lerp(PrevMonkeyCrashY, MonkeyCrashY, t);
            float mCrashRot = Mathf.Lerp(PrevMonkeyCrashRot, MonkeyCrashRot, t);

            Texture2D pSpr = _assetMgr.GetTexture("pig_crash.png", "pig_frames.kss");
            if (pSpr != null)
            {
                Transform2D xform = new Transform2D(crashRot, new Vector2(BaseX, GroundY - pSpr.GetHeight() * 0.5f));
                canvas.DrawSetTransformMatrix(xform);
                canvas.DrawTexture(pSpr, new Vector2(-pSpr.GetWidth() * 0.5f, -pSpr.GetHeight() * 0.5f));
                canvas.DrawSetTransformMatrix(Transform2D.Identity);
            }

            Texture2D mSpr = _assetMgr.GetTexture("monkey_fall_1.png", "monkey_frames_iphone.kss");
            if (mSpr != null)
            {
                Transform2D mxform = new Transform2D(mCrashRot, new Vector2(BaseX + mCrashX, GroundY - mCrashY - mSpr.GetHeight() * 0.5f));
                canvas.DrawSetTransformMatrix(mxform);
                canvas.DrawTexture(mSpr, new Vector2(-mSpr.GetWidth() * 0.5f, -mSpr.GetHeight() * 0.5f));
                canvas.DrawSetTransformMatrix(Transform2D.Identity);
            }
        }

        for (int i = 0; i < FlameParticles.Count; i++)
        {
            Particle fp = FlameParticles[i];
            float alpha = Mathf.Clamp(fp.Life / fp.MaxLife, 0.0f, 1.0f);
            Color c = new Color(fp.Color.R, fp.Color.G, fp.Color.B, alpha * fp.Color.A);
            float px = Mathf.Lerp(fp.PrevX, fp.X, t);
            float py = Mathf.Lerp(fp.PrevY, fp.Y, t);
            canvas.DrawCircle(new Vector2(px, py), fp.Radius, c);
        }
    }
}
