using System;
using UnityEngine;

[Serializable]
public sealed class DeliveryScoringConfig
{
    [Min(1)] public int lightBasePoints = 100;
    [Min(1)] public int heavyBasePoints = 200;

    [Tooltip("Multiplicador máximo del bono de rapidez sobre los puntos base (1.0 = hasta +100%).")]
    [Range(0.1f, 3.0f)] public float maxBonusMultiplier = 1.0f;

    [Tooltip("Fracción inicial del tiempo objetivo que conserva el 100% del bono por entrega relámpago.")]
    [Range(0f, 0.45f)] public float fullBonusWindowRatio = 0.15f;

    [Header("Ventana de Tiempo Objetivo - Paquete Liviano")]
    [Min(5f)] public float lightBaseGraceSeconds = 25f;
    [Min(0.05f)] public float lightSecondsPerMeter = 0.75f;
    [Min(10f)] public float lightMinTargetSeconds = 35f;
    [Min(15f)] public float lightMaxTargetSeconds = 150f;

    [Header("Ventana de Tiempo Objetivo - Paquete Pesado")]
    [Min(5f)] public float heavyBaseGraceSeconds = 38f;
    [Min(0.05f)] public float heavySecondsPerMeter = 0.95f;
    [Min(15f)] public float heavyMinTargetSeconds = 50f;
    [Min(20f)] public float heavyMaxTargetSeconds = 175f;
}

public readonly struct DeliveryScoreBreakdown
{
    public readonly int basePoints;
    public readonly int timeBonusPoints;
    public readonly int totalPoints;
    public readonly float elapsedSeconds;
    public readonly float targetSeconds;
    public readonly float remainingBonusSeconds;
    public readonly float speedRatio;

    public DeliveryScoreBreakdown(
        int basePts,
        int bonusPts,
        float elapsed,
        float target,
        float ratio)
    {
        basePoints = basePts;
        timeBonusPoints = bonusPts;
        totalPoints = basePts + bonusPts;
        elapsedSeconds = elapsed;
        targetSeconds = target;
        remainingBonusSeconds = Mathf.Max(0f, target - elapsed);
        speedRatio = ratio;
    }
}

public static class DeliveryScoringCalculator
{
    private static readonly DeliveryScoringConfig DefaultConfig = new DeliveryScoringConfig();

    public static int GetBasePoints(DeliveryScoringConfig config, PackageType packageType)
    {
        var cfg = config ?? DefaultConfig;
        return packageType == PackageType.Pesado
            ? Mathf.Max(1, cfg.heavyBasePoints)
            : Mathf.Max(1, cfg.lightBasePoints);
    }

    public static float CalculateTargetDuration(
        DeliveryScoringConfig config,
        PackageType packageType,
        float horizontalDistanceMeters)
    {
        var cfg = config ?? DefaultConfig;
        float distance = Mathf.Max(0f, horizontalDistanceMeters);

        if (packageType == PackageType.Pesado)
        {
            float minHeavy = Mathf.Max(5f, cfg.heavyMinTargetSeconds);
            float maxHeavy = Mathf.Max(minHeavy, cfg.heavyMaxTargetSeconds);
            float rawHeavy = cfg.heavyBaseGraceSeconds + distance * cfg.heavySecondsPerMeter;
            return Mathf.Clamp(rawHeavy, minHeavy, maxHeavy);
        }

        float minLight = Mathf.Max(5f, cfg.lightMinTargetSeconds);
        float maxLight = Mathf.Max(minLight, cfg.lightMaxTargetSeconds);
        float rawLight = cfg.lightBaseGraceSeconds + distance * cfg.lightSecondsPerMeter;
        return Mathf.Clamp(rawLight, minLight, maxLight);
    }

    public static DeliveryScoreBreakdown EvaluateDelivery(
        DeliveryScoringConfig config,
        PackageType packageType,
        float elapsedSeconds,
        float targetSeconds)
    {
        var cfg = config ?? DefaultConfig;
        int basePoints = GetBasePoints(cfg, packageType);
        float clampedElapsed = Mathf.Max(0f, elapsedSeconds);
        float safeTarget = Mathf.Max(1f, targetSeconds);

        if (clampedElapsed >= safeTarget)
        {
            return new DeliveryScoreBreakdown(basePoints, 0, clampedElapsed, safeTarget, 0f);
        }

        float fullWindow = Mathf.Clamp(cfg.fullBonusWindowRatio, 0f, 0.85f);
        float decaySpan = safeTarget * (1f - fullWindow);
        float speedRatio = decaySpan <= 0.0001f
            ? 1f
            : Mathf.Clamp01((safeTarget - clampedElapsed) / decaySpan);

        float maxMultiplier = Mathf.Max(0f, cfg.maxBonusMultiplier);
        int bonusPoints = Mathf.Max(0, Mathf.RoundToInt(basePoints * maxMultiplier * speedRatio));

        return new DeliveryScoreBreakdown(basePoints, bonusPoints, clampedElapsed, safeTarget, speedRatio);
    }

    /// <summary>Suma una entrega al puntaje individual de un jugador.</summary>
    public static PlayerScoreEntry AddDelivery(PlayerScoreEntry entry, DeliveryScoreBreakdown breakdown)
    {
        entry.score += breakdown.totalPoints;
        entry.baseScore += breakdown.basePoints;
        entry.timeBonusScore += breakdown.timeBonusPoints;
        entry.delivered++;
        entry.totalDeliverySeconds += breakdown.elapsedSeconds;
        entry.fastestDeliverySeconds = UpdateBestPositiveTime(entry.fastestDeliverySeconds, breakdown.elapsedSeconds);
        return entry;
    }

    /// <summary>
    /// Actualiza un récord de menor tiempo en segundos (0 significa sin marca previa).
    /// Ignora candidatos menores o iguales a 0 (ej. rondas con 0 entregas).
    /// </summary>
    public static float UpdateBestPositiveTime(float currentBestSeconds, float candidateSeconds)
    {
        if (candidateSeconds <= 0f || float.IsNaN(candidateSeconds) || float.IsInfinity(candidateSeconds))
            return Mathf.Max(0f, currentBestSeconds);

        float roundedCandidate = Mathf.Round(candidateSeconds * 100f) / 100f;
        if (currentBestSeconds <= 0f)
            return roundedCandidate;

        return Mathf.Min(currentBestSeconds, roundedCandidate);
    }
}
