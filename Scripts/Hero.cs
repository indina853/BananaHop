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

    public float PigScaleX { get; private set; } = 1.0f;
    public float PigScaleY { get; private set; } = 1.0f;
    public float PrevPigScaleX { get; private set; } = 1.0f;
    public float PrevPigScaleY { get; private set; } = 1.0f;
    public float MonkeyScaleX { get; private set; } = 1.0f;
    public float MonkeyScaleY { get; private set; } = 1.0f;
    public float PrevMonkeyScaleX { get; private set; } = 1.0f;
    public float PrevMonkeyScaleY { get; private set; } = 1.0f;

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

    private static readonly string[] HalloweenPigRunFrames =
    {
        "franken_pig_run_1.png", "franken_pig_run_2.png", "franken_pig_run_3.png", "franken_pig_run_4.png", "franken_pig_run_5.png", "franken_pig_run_6.png", "franken_pig_run_7.png"
    };

    private static readonly string[] ChristmasPigRunFrames =
    {
        "x_mas_pig_run_1.png", "x_mas_pig_run_2.png", "x_mas_pig_run_3.png", "x_mas_pig_run_4.png", "x_mas_pig_run_5.png", "x_mas_pig_run_6.png", "x_mas_pig_run_7.png"
    };

    private static readonly string[] SuperPigRunFrames =
    {
        "super_pig_run_1.png", "super_pig_run_2.png", "super_pig_run_3.png", "super_pig_run_4.png", "super_pig_run_5.png", "super_pig_run_6.png", "super_pig_run_7.png"
    };

    private static readonly string[] DojoPigRunFrames =
    {
        "dd_pig_run_1.png", "dd_pig_run_2.png", "dd_pig_run_3.png", "dd_pig_run_4.png", "dd_pig_run_5.png", "dd_pig_run_6.png", "dd_pig_run_7.png"
    };

    private static readonly string[] HalloweenMonkeyRideFrames =
    {
        "pumpkin_monkey_ride_1.png", "pumpkin_monkey_ride_2.png", "pumpkin_monkey_ride_3.png", "pumpkin_monkey_ride_4.png", "pumpkin_monkey_ride_5.png", "pumpkin_monkey_ride_6.png", "pumpkin_monkey_ride_7.png"
    };

    private static readonly string[] ChristmasMonkeyRideFrames =
    {
        "x_mas_monkey_ride_1.png", "x_mas_monkey_ride_2.png", "x_mas_monkey_ride_3.png", "x_mas_monkey_ride_4.png", "x_mas_monkey_ride_5.png", "x_mas_monkey_ride_6.png", "x_mas_monkey_ride_7.png"
    };

    private static readonly string[] SuperMonkeyRideFrames =
    {
        "super_monkey_ride_1.png", "super_monkey_ride_2.png", "super_monkey_ride_3.png", "super_monkey_ride_4.png", "super_monkey_ride_5.png", "super_monkey_ride_6.png", "super_monkey_ride_7.png"
    };

    private static readonly string[] DojoMonkeyRideFrames =
    {
        "dd_monkey_ride_1.png", "dd_monkey_ride_2.png", "dd_monkey_ride_3.png", "dd_monkey_ride_4.png", "dd_monkey_ride_5.png", "dd_monkey_ride_6.png", "dd_monkey_ride_7.png"
    };

    private static readonly string[] HalloweenMonkeyJumpFrames =
    {
        "pumpkin_monkey_jump_1.png", "pumpkin_monkey_jump_2.png", "pumpkin_monkey_jump_3.png", "pumpkin_monkey_jump_4.png", "pumpkin_monkey_jump_5.png"
    };

    private static readonly string[] ChristmasMonkeyJumpFrames =
    {
        "x_mas_monkey_jump_1.png", "x_mas_monkey_jump_2.png", "x_mas_monkey_jump_3.png", "x_mas_monkey_jump_4.png", "x_mas_monkey_jump_5.png"
    };

    private static readonly string[] SuperMonkeyJumpFrames =
    {
        "super_monkey_jump_1.png", "super_monkey_jump_2.png", "super_monkey_jump_3.png", "super_monkey_jump_4.png", "super_monkey_jump_5.png"
    };

    private static readonly string[] DojoMonkeyJumpFrames =
    {
        "dd_monkey_jump_1.png", "dd_monkey_jump_2.png", "dd_monkey_jump_3.png", "dd_monkey_jump_4.png", "dd_monkey_jump_5.png"
    };

    private static readonly string[] HalloweenMonkeyBounceFrames =
    {
        "pumpkin_monkey_bounce_1.png", "pumpkin_monkey_bounce_2.png", "pumpkin_monkey_bounce_3.png", "pumpkin_monkey_bounce_4.png", "pumpkin_monkey_bounce_5.png"
    };

    private static readonly string[] ChristmasMonkeyBounceFrames =
    {
        "x_mas_monkey_bounce_1.png", "x_mas_monkey_bounce_2.png", "x_mas_monkey_bounce_3.png", "x_mas_monkey_bounce_4.png", "x_mas_monkey_bounce_5.png"
    };

    private static readonly string[] SuperMonkeyBounceFrames =
    {
        "super_monkey_bounce_1.png", "super_monkey_bounce_2.png", "super_monkey_bounce_3.png", "super_monkey_bounce_4.png", "super_monkey_bounce_5.png"
    };

    private static readonly string[] DojoMonkeyBounceFrames =
    {
        "dd_monkey_bounce_1.png", "dd_monkey_bounce_2.png", "dd_monkey_bounce_3.png", "dd_monkey_bounce_4.png", "dd_monkey_bounce_5.png"
    };

    public static string GetPigRunCostumeFrame(SeasonType season, int frameIndex)
    {
        int idx = Mathf.Clamp(frameIndex, 0, 6);
        return season switch
        {
            SeasonType.Halloween => HalloweenPigRunFrames[idx],
            SeasonType.Christmas => ChristmasPigRunFrames[idx],
            SeasonType.SuperHero => SuperPigRunFrames[idx],
            SeasonType.DojoDanger => DojoPigRunFrames[idx],
            _ => null
        };
    }

    public static string GetPigJumpCostumeFrame(SeasonType season, bool monkeyGrounded)
    {
        if (!monkeyGrounded)
        {
            return season switch
            {
                SeasonType.Halloween => "franken_pig_jump.png",
                SeasonType.Christmas => "x_mas_pig_jump.png",
                SeasonType.SuperHero => "super_pig_jump.png",
                SeasonType.DojoDanger => "dd_pig_jump.png",
                _ => null
            };
        }

        return season switch
        {
            SeasonType.Halloween => "franken_pig_jump_tail_pull.png",
            SeasonType.Christmas => "x_mas_pig_jump_tail_pull.png",
            SeasonType.SuperHero => "super_pig_jump_tail_pull.png",
            SeasonType.DojoDanger => "dd_pig_jump_tail_pull.png",
            _ => null
        };
    }

    public static string GetPigCrashCostumeFrame(SeasonType season)
    {
        return season switch
        {
            SeasonType.Halloween => "franken_pig_crash.png",
            SeasonType.Christmas => "x_mas_pig_crash.png",
            SeasonType.SuperHero => "super_pig_crash.png",
            SeasonType.DojoDanger => "dd_pig_crash.png",
            _ => null
        };
    }

    public static string GetMonkeyRideCostumeFrame(SeasonType season, int frameIndex)
    {
        int idx = Mathf.Clamp(frameIndex, 0, 6);
        return season switch
        {
            SeasonType.Halloween => HalloweenMonkeyRideFrames[idx],
            SeasonType.Christmas => ChristmasMonkeyRideFrames[idx],
            SeasonType.SuperHero => SuperMonkeyRideFrames[idx],
            SeasonType.DojoDanger => DojoMonkeyRideFrames[idx],
            _ => null
        };
    }

    public static string GetMonkeyJumpCostumeFrame(SeasonType season, int frameIndex)
    {
        int idx = Mathf.Clamp(frameIndex, 0, 4);
        return season switch
        {
            SeasonType.Halloween => HalloweenMonkeyJumpFrames[idx],
            SeasonType.Christmas => ChristmasMonkeyJumpFrames[idx],
            SeasonType.SuperHero => SuperMonkeyJumpFrames[idx],
            SeasonType.DojoDanger => DojoMonkeyJumpFrames[idx],
            _ => null
        };
    }

    public static string GetMonkeyBounceCostumeFrame(SeasonType season, int frameIndex)
    {
        int idx = Mathf.Clamp(frameIndex, 0, 4);
        return season switch
        {
            SeasonType.Halloween => HalloweenMonkeyBounceFrames[idx],
            SeasonType.Christmas => ChristmasMonkeyBounceFrames[idx],
            SeasonType.SuperHero => SuperMonkeyBounceFrames[idx],
            SeasonType.DojoDanger => DojoMonkeyBounceFrames[idx],
            _ => null
        };
    }

    public static string GetMonkeyTailPullCostumeFrame(SeasonType season)
    {
        return season switch
        {
            SeasonType.Halloween => "pumpkin_monkey_tail_pull.png",
            SeasonType.Christmas => "x_mas_monkey_tail_pull.png",
            SeasonType.SuperHero => "super_monkey_tail_pull.png",
            SeasonType.DojoDanger => "dd_monkey_tail_pull.png",
            _ => null
        };
    }

    public static string GetMonkeyFallCostumeFrame(SeasonType season)
    {
        return season switch
        {
            SeasonType.Halloween => "pumpkin_monkey_fall_1.png",
            SeasonType.Christmas => "x_mas_monkey_fall_1.png",
            SeasonType.SuperHero => "super_monkey_fall_1.png",
            SeasonType.DojoDanger => "dd_monkey_fall_1.png",
            _ => null
        };
    }

    public static void DrawCostumeOverlay(CanvasItem canvas, Vector2 baseTopLeft, Vector2 baseSize, SpriteFrameData overlayFrame)
    {
        if (overlayFrame?.Texture == null)
        {
            return;
        }

        Vector2 canvasTopLeft = baseTopLeft + new Vector2(
            (baseSize.X - overlayFrame.SourceSize.X) * 0.5f,
            (baseSize.Y - overlayFrame.SourceSize.Y) * 0.5f
        );
        Vector2 drawPos = overlayFrame.Trimmed
            ? canvasTopLeft
            : canvasTopLeft + new Vector2(overlayFrame.ColorRect.Position.X, overlayFrame.ColorRect.Position.Y);
        canvas.DrawTextureRect(overlayFrame.Texture, new Rect2(drawPos, overlayFrame.DrawSize), false);
    }

    private static void DrawCostumeOverlayCentered(CanvasItem canvas, SpriteFrameData overlayFrame)
    {
        if (overlayFrame?.Texture == null)
        {
            return;
        }

        Vector2 localPos = new Vector2(-overlayFrame.SourceSize.X * 0.5f, -overlayFrame.SourceSize.Y * 0.5f);
        if (!overlayFrame.Trimmed)
        {
            localPos += new Vector2(overlayFrame.ColorRect.Position.X, overlayFrame.ColorRect.Position.Y);
        }
        canvas.DrawTextureRect(overlayFrame.Texture, new Rect2(localPos, overlayFrame.DrawSize), false);
    }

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

        PigScaleX = 1.0f;
        PigScaleY = 1.0f;
        PrevPigScaleX = 1.0f;
        PrevPigScaleY = 1.0f;
        MonkeyScaleX = 1.0f;
        MonkeyScaleY = 1.0f;
        PrevMonkeyScaleX = 1.0f;
        PrevMonkeyScaleY = 1.0f;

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
        PigScaleX = 0.85f;
        PigScaleY = 1.18f;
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
        MonkeyScaleX = 0.86f;
        MonkeyScaleY = 1.16f;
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

    public void ReviveWithWings()
    {
        IsCrashing = false;
        CrashTimer = 0.0f;
        CrashRot = 0.0f;
        PrevCrashRot = 0.0f;

        MonkeyCrashX = -23.0f;
        MonkeyCrashY = 42.0f;
        MonkeyCrashVx = 140.0f;
        MonkeyCrashVy = 420.0f;
        MonkeyCrashRot = 0.0f;
        PrevMonkeyCrashX = -23.0f;
        PrevMonkeyCrashY = 42.0f;
        PrevMonkeyCrashRot = 0.0f;

        PigGrounded = false;
        PigIsJumping = true;
        PigJumpPressed = false;
        _pigJumpBufferTimer = 0.0f;
        PigAltitude = Mathf.Max(PigAltitude, 48.0f);
        PrevPigAltitude = PigAltitude;
        PigVy = 520.0f;

        MonkeyGrounded = false;
        MonkeyIsJumping = true;
        MonkeyBouncing = false;
        MonkeyJumpPressed = false;
        _monkeyJumpBufferTimer = 0.0f;
        MonkeyAltitude = Mathf.Max(MonkeyAltitude, 36.0f);
        PrevMonkeyAltitude = MonkeyAltitude;
        MonkeyVy = 420.0f;

        MakeInvincible(4.0f);

        for (int i = 0; i < 18 && FlameParticles.Count < 60; i++)
        {
            Particle fp = _particlePool.Rent();
            fp.X = BaseX + _rng.RandfRange(-28.0f, 28.0f);
            fp.Y = (GroundY - PigAltitude) - _rng.RandfRange(12.0f, 56.0f);
            fp.PrevX = fp.X;
            fp.PrevY = fp.Y;
            fp.Vx = _rng.RandfRange(-140.0f, 140.0f);
            fp.Vy = _rng.RandfRange(-160.0f, 40.0f);
            fp.Radius = _rng.RandfRange(3.0f, 6.5f);
            fp.Life = 0.55f;
            fp.MaxLife = 0.55f;
            fp.Color = i % 2 == 0 ? new Color(1.0f, 0.96f, 0.75f, 0.95f) : new Color(1.0f, 1.0f, 1.0f, 0.95f);
            FlameParticles.Add(fp);
        }

        _assetMgr.PlaySound("angelwings.wav");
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
        PrevPigScaleX = PigScaleX;
        PrevPigScaleY = PigScaleY;
        PrevMonkeyScaleX = MonkeyScaleX;
        PrevMonkeyScaleY = MonkeyScaleY;
    }

    public void Update(float dt, QualityProfile quality = null)
    {
        bool particlesEnabled = quality == null || quality.EnableParticles;
        int maxParticles = quality != null ? quality.MaxActiveParticles : 80;
        float dustInterval = quality != null ? quality.DustSpawnInterval : 0.12f;

        if (!particlesEnabled)
        {
            for (int i = 0; i < DustParticles.Count; i++)
            {
                _particlePool.Return(DustParticles[i]);
            }
            DustParticles.Clear();
            for (int i = 0; i < FlameParticles.Count; i++)
            {
                _particlePool.Return(FlameParticles[i]);
            }
            FlameParticles.Clear();
        }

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

            if (particlesEnabled && _rng.Randf() < 0.4f && FlameParticles.Count < maxParticles)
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

        PigScaleX = Mathf.MoveToward(PigScaleX, 1.0f, 2.5f * dt);
        PigScaleY = Mathf.MoveToward(PigScaleY, 1.0f, 2.5f * dt);
        MonkeyScaleX = Mathf.MoveToward(MonkeyScaleX, 1.0f, 2.5f * dt);
        MonkeyScaleY = Mathf.MoveToward(MonkeyScaleY, 1.0f, 2.5f * dt);

        if (!PigGrounded)
        {
            PigAltitude += PigVy * dt;
            float pigGravity = Mathf.Abs(PigVy) < 80.0f ? 680.0f : (PigVy < 0.0f ? 1320.0f : 1100.0f);
            PigVy -= pigGravity * dt;
            if (PigAltitude <= 0.0f)
            {
                PigAltitude = 0.0f;
                PigVy = 0.0f;
                PigGrounded = true;
                PigIsJumping = false;
                PigScaleX = 1.25f;
                PigScaleY = 0.78f;
            }
        }
        else
        {
            PigAltitude = 0.0f;
        }

        if (!MonkeyGrounded)
        {
            MonkeyAltitude += MonkeyVy * dt;
            float monkeyGravity = Mathf.Abs(MonkeyVy) < 70.0f ? 640.0f : (MonkeyVy < 0.0f ? 1260.0f : 1050.0f);
            MonkeyVy -= monkeyGravity * dt;
            if (MonkeyAltitude <= 0.0f)
            {
                MonkeyAltitude = 0.0f;
                MonkeyVy = 0.0f;
                MonkeyGrounded = true;
                MonkeyIsJumping = false;
                MonkeyBouncing = true;
                BounceFrameIdx = 0;
                BounceTimer = 0.0f;
                MonkeyScaleX = 1.24f;
                MonkeyScaleY = 0.80f;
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

        if (PigGrounded && particlesEnabled)
        {
            DustTimer += dt;
            if (DustTimer >= dustInterval && DustParticles.Count < maxParticles)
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

    public Rect2 GetPigCollider()
    {
        float feetY = GroundY - PigAltitude;
        return new Rect2(BaseX - 18.0f, feetY - 30.0f, 36.0f, 28.0f);
    }

    public Rect2 GetPrevPigCollider()
    {
        float feetY = GroundY - PrevPigAltitude;
        return new Rect2(BaseX - 18.0f, feetY - 30.0f, 36.0f, 28.0f);
    }

    public Rect2 GetSweptPigCollider()
    {
        return GetPrevPigCollider().Merge(GetPigCollider());
    }

    public Rect2 GetMonkeyCollider()
    {
        float feetY = GroundY - PigAltitude;
        float monkeyBaseY = feetY - 42.0f - MonkeyAltitude;
        return new Rect2(BaseX - 31.0f, monkeyBaseY - 22.0f, 18.0f, 20.0f);
    }

    public Rect2 GetPrevMonkeyCollider()
    {
        float feetY = GroundY - PrevPigAltitude;
        float monkeyBaseY = feetY - 42.0f - PrevMonkeyAltitude;
        return new Rect2(BaseX - 31.0f, monkeyBaseY - 22.0f, 18.0f, 20.0f);
    }

    public Rect2 GetSweptMonkeyCollider()
    {
        return GetPrevMonkeyCollider().Merge(GetMonkeyCollider());
    }

    public Rect2 GetPigRect()
    {
        return GetPigCollider();
    }

    public Rect2 GetMonkeyRect()
    {
        return GetMonkeyCollider();
    }

    public Rect2 GetPickupCollectorCollider()
    {
        float feetY = GroundY - PigAltitude;
        float topY = feetY - 42.0f - MonkeyAltitude - 26.0f;
        float bottomY = feetY + 4.0f;
        float h = Mathf.Max(36.0f, bottomY - topY);
        return new Rect2(BaseX - 38.0f, topY, 68.0f, h);
    }

    public Rect2 GetPrevPickupCollectorCollider()
    {
        float feetY = GroundY - PrevPigAltitude;
        float topY = feetY - 42.0f - PrevMonkeyAltitude - 26.0f;
        float bottomY = feetY + 4.0f;
        float h = Mathf.Max(36.0f, bottomY - topY);
        return new Rect2(BaseX - 38.0f, topY, 68.0f, h);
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
            SpriteFrameData pigSh = _assetMgr.GetFrame("shadow_pig.png", "pig_frames.kss");
            if (pigSh?.Texture != null)
            {
                float scale = Mathf.Max(0.4f, 1.0f - (pigAlt / 200.0f));
                Vector2 sz = pigSh.DrawSize * scale;
                Vector2 pos = new Vector2(BaseX - sz.X * 0.5f, GroundY - sz.Y * 0.5f);
                canvas.DrawTextureRect(pigSh.Texture, new Rect2(pos, sz), false);
            }

            if (!MonkeyGrounded)
            {
                SpriteFrameData mSh = _assetMgr.GetFrame("shadow_monkey.png", "intro_anim_sprite_sheet.kss");
                if (mSh?.Texture != null)
                {
                    float mScale = Mathf.Max(0.4f, 1.0f - (monkeyAlt / 200.0f));
                    Vector2 msz = mSh.DrawSize * mScale;
                    Vector2 mpos = new Vector2(monkeyBaseX - msz.X * 0.5f, (feetY - 42.0f) - msz.Y * 0.5f);
                    canvas.DrawTextureRect(mSh.Texture, new Rect2(mpos, msz), false);
                }
            }

            string pFrame;
            string pCostumeFrame;
            if (!PigGrounded)
            {
                pFrame = !MonkeyGrounded ? "pig_jump.png" : "pig_jump_tail_pull.png";
                pCostumeFrame = GetPigJumpCostumeFrame(Season, MonkeyGrounded);
            }
            else
            {
                pFrame = PigRunFrames[Mathf.Clamp(AnimFrame, 0, 6)];
                pCostumeFrame = GetPigRunCostumeFrame(Season, AnimFrame);
            }

            float pScaleX = Mathf.Lerp(PrevPigScaleX, PigScaleX, t);
            float pScaleY = Mathf.Lerp(PrevPigScaleY, PigScaleY, t);
            SpriteFrameData pSpr = _assetMgr.GetFrame(pFrame, "pig_frames.kss");
            if (pSpr?.Texture != null)
            {
                Transform2D pXform = new Transform2D(0.0f, new Vector2(pScaleX, pScaleY), 0.0f, new Vector2(BaseX, feetY));
                canvas.DrawSetTransformMatrix(pXform);
                Vector2 localPos = new Vector2(-pSpr.DrawSize.X * 0.5f, -pSpr.DrawSize.Y);
                canvas.DrawTextureRect(pSpr.Texture, new Rect2(localPos, pSpr.DrawSize), false);
                if (pCostumeFrame != null)
                {
                    SpriteFrameData pCostume = _assetMgr.GetFrame(pCostumeFrame, SeasonalResolver.GetSeasonalPigSheet(Season));
                    DrawCostumeOverlay(canvas, localPos, pSpr.DrawSize, pCostume);
                }
                canvas.DrawSetTransformMatrix(Transform2D.Identity);
            }

            string mFrame;
            string mCostumeFrame;
            if (!MonkeyGrounded)
            {
                int mNum = Mathf.Clamp((int)(5.0f - (MonkeyVy + 400.0f) / 200.0f), 1, 5);
                mFrame = MonkeyJumpFrames[mNum - 1];
                mCostumeFrame = GetMonkeyJumpCostumeFrame(Season, mNum - 1);
            }
            else if (!PigGrounded)
            {
                mFrame = "monkey_tail_pull.png";
                mCostumeFrame = GetMonkeyTailPullCostumeFrame(Season);
            }
            else if (MonkeyBouncing)
            {
                mFrame = MonkeyBounceFrames[Mathf.Clamp(BounceFrameIdx, 0, 4)];
                mCostumeFrame = GetMonkeyBounceCostumeFrame(Season, BounceFrameIdx);
            }
            else
            {
                mFrame = MonkeyRideFrames[Mathf.Clamp(AnimFrame, 0, 6)];
                mCostumeFrame = GetMonkeyRideCostumeFrame(Season, AnimFrame);
            }

            float mScaleX = Mathf.Lerp(PrevMonkeyScaleX, MonkeyScaleX, t);
            float mScaleY = Mathf.Lerp(PrevMonkeyScaleY, MonkeyScaleY, t);
            SpriteFrameData mSpr = _assetMgr.GetFrame(mFrame, "monkey_frames_iphone.kss");
            if (mSpr?.Texture != null)
            {
                Transform2D mXform = new Transform2D(0.0f, new Vector2(mScaleX, mScaleY), 0.0f, new Vector2(monkeyBaseX, monkeyBaseY));
                canvas.DrawSetTransformMatrix(mXform);
                Vector2 localPos = new Vector2(-mSpr.DrawSize.X * 0.5f, -mSpr.DrawSize.Y);
                canvas.DrawTextureRect(mSpr.Texture, new Rect2(localPos, mSpr.DrawSize), false);
                if (mCostumeFrame != null)
                {
                    SpriteFrameData mCostume = _assetMgr.GetFrame(mCostumeFrame, SeasonalResolver.GetSeasonalHeroSheet(Season));
                    DrawCostumeOverlay(canvas, localPos, mSpr.DrawSize, mCostume);
                }
                canvas.DrawSetTransformMatrix(Transform2D.Identity);
            }
        }
        else
        {
            float crashRot = Mathf.Lerp(PrevCrashRot, CrashRot, t);
            float mCrashX = Mathf.Lerp(PrevMonkeyCrashX, MonkeyCrashX, t);
            float mCrashY = Mathf.Lerp(PrevMonkeyCrashY, MonkeyCrashY, t);
            float mCrashRot = Mathf.Lerp(PrevMonkeyCrashRot, MonkeyCrashRot, t);

            SpriteFrameData pSpr = _assetMgr.GetFrame("pig_crash.png", "pig_frames.kss");
            if (pSpr?.Texture != null)
            {
                Transform2D xform = new Transform2D(crashRot, new Vector2(BaseX, GroundY - pSpr.DrawSize.Y * 0.5f));
                canvas.DrawSetTransformMatrix(xform);
                canvas.DrawTextureRect(pSpr.Texture, new Rect2(-pSpr.DrawSize * 0.5f, pSpr.DrawSize), false);
                string pCrashCostumeFrame = GetPigCrashCostumeFrame(Season);
                if (pCrashCostumeFrame != null)
                {
                    SpriteFrameData pCrashCostume = _assetMgr.GetFrame(pCrashCostumeFrame, SeasonalResolver.GetSeasonalPigSheet(Season));
                    DrawCostumeOverlayCentered(canvas, pCrashCostume);
                }
                canvas.DrawSetTransformMatrix(Transform2D.Identity);
            }

            SpriteFrameData mSpr = _assetMgr.GetFrame("monkey_fall_1.png", "monkey_frames_iphone.kss");
            if (mSpr?.Texture != null)
            {
                Transform2D mxform = new Transform2D(mCrashRot, new Vector2(BaseX + mCrashX, GroundY - mCrashY - mSpr.DrawSize.Y * 0.5f));
                canvas.DrawSetTransformMatrix(mxform);
                canvas.DrawTextureRect(mSpr.Texture, new Rect2(-mSpr.DrawSize * 0.5f, mSpr.DrawSize), false);
                string mFallCostumeFrame = GetMonkeyFallCostumeFrame(Season);
                if (mFallCostumeFrame != null)
                {
                    SpriteFrameData mFallCostume = _assetMgr.GetFrame(mFallCostumeFrame, SeasonalResolver.GetSeasonalHeroSheet(Season));
                    DrawCostumeOverlayCentered(canvas, mFallCostume);
                }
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
