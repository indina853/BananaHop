using System;
using Godot;

namespace BabyMonkey;

public sealed class CameraController
{
    private readonly RandomNumberGenerator _rng = new RandomNumberGenerator();

    public float BaseLookaheadFactor { get; set; } = 0.08f;
    public float MaxLookaheadX { get; set; } = 35.0f;
    public float SpringStiffness { get; set; } = 12.0f;
    public float TraumaDecay { get; set; } = 1.8f;
    public float MaxShakeOffset { get; set; } = 12.0f;
    public float MaxShakeAngle { get; set; } = 0.035f;

    public float Trauma { get; private set; }
    public Vector2 CurrentOffset { get; private set; }
    public float CurrentAngle { get; private set; }
    public float HitStopTimer { get; private set; }

    private float _targetLookaheadX;
    private float _lookaheadX;
    private float _lookaheadVelocity;
    private float _noiseSeed;

    public CameraController()
    {
        _rng.Randomize();
    }

    public void Reset()
    {
        Trauma = 0.0f;
        CurrentOffset = Vector2.Zero;
        CurrentAngle = 0.0f;
        HitStopTimer = 0.0f;
        _targetLookaheadX = 0.0f;
        _lookaheadX = 0.0f;
        _lookaheadVelocity = 0.0f;
    }

    public void AddTrauma(float amount)
    {
        Trauma = Mathf.Clamp(Trauma + amount, 0.0f, 1.0f);
    }

    public void TriggerHitStop(float duration)
    {
        HitStopTimer = Mathf.Max(HitStopTimer, duration);
    }

    public bool ConsumeHitStop(float dt)
    {
        if (HitStopTimer <= 0.0f)
        {
            return false;
        }

        HitStopTimer -= dt;
        return true;
    }

    public void Update(float dt, float currentSpeed, float baseSpeed)
    {
        float speedDelta = Mathf.Max(0.0f, currentSpeed - baseSpeed);
        _targetLookaheadX = Mathf.Min(MaxLookaheadX, speedDelta * BaseLookaheadFactor);

        float springForce = (_targetLookaheadX - _lookaheadX) * SpringStiffness;
        _lookaheadVelocity += springForce * dt;
        _lookaheadVelocity *= Mathf.Exp(-8.0f * dt);
        _lookaheadX += _lookaheadVelocity * dt;

        Vector2 shakeOffset = Vector2.Zero;
        float shakeAngle = 0.0f;

        if (Trauma > 0.0001f)
        {
            float shakeIntensity = Trauma * Trauma;
            _noiseSeed += dt * 32.0f;

            float shakeX = (Mathf.Sin(_noiseSeed * 17.1f) + Mathf.Cos(_noiseSeed * 29.3f)) * 0.5f;
            float shakeY = (Mathf.Cos(_noiseSeed * 21.7f) + Mathf.Sin(_noiseSeed * 37.5f)) * 0.5f;
            float shakeRot = Mathf.Sin(_noiseSeed * 43.9f);

            shakeOffset = new Vector2(shakeX * MaxShakeOffset * shakeIntensity, shakeY * MaxShakeOffset * shakeIntensity);
            shakeAngle = shakeRot * MaxShakeAngle * shakeIntensity;

            Trauma = Mathf.Max(0.0f, Trauma - (TraumaDecay * dt));
        }

        CurrentOffset = new Vector2(-_lookaheadX + shakeOffset.X, shakeOffset.Y);
        CurrentAngle = shakeAngle;
    }

    public void ApplyToNode(Node2D node)
    {
        if (node == null)
        {
            return;
        }

        node.Position = CurrentOffset;
        node.Rotation = CurrentAngle;
    }
}
