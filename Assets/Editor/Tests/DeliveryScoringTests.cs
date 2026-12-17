using NUnit.Framework;
using UnityEngine;

public sealed class DeliveryScoringTests
{
    private DeliveryScoringConfig config;

    [SetUp]
    public void SetUp()
    {
        config = new DeliveryScoringConfig();
    }

    [Test]
    public void TargetDuration_ScalesWithDistance_AndRespectsPackageTypeBounds()
    {
        float nearLight = DeliveryScoringCalculator.CalculateTargetDuration(config, PackageType.Liviano, 18.5f);
        float midLight = DeliveryScoringCalculator.CalculateTargetDuration(config, PackageType.Liviano, 53.4f);
        float farLight = DeliveryScoringCalculator.CalculateTargetDuration(config, PackageType.Liviano, 115.7f);

        Assert.Less(nearLight, midLight);
        Assert.Less(midLight, farLight);

        float midHeavy = DeliveryScoringCalculator.CalculateTargetDuration(config, PackageType.Pesado, 53.4f);
        Assert.Greater(midHeavy, midLight);

        float clampedMin = DeliveryScoringCalculator.CalculateTargetDuration(config, PackageType.Liviano, 0f);
        float clampedMax = DeliveryScoringCalculator.CalculateTargetDuration(config, PackageType.Pesado, 999f);
        Assert.AreEqual(config.lightMinTargetSeconds, clampedMin, 0.001f);
        Assert.AreEqual(config.heavyMaxTargetSeconds, clampedMax, 0.001f);
    }

    [Test]
    public void EvaluateDelivery_FasterDeliveriesEarnStrictlyMorePoints()
    {
        const float target = 80f;

        var t15 = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 15f, target);
        var t30 = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 30f, target);
        var t50 = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 50f, target);
        var t70 = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 70f, target);
        var t85 = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 85f, target);

        Assert.Greater(t15.totalPoints, t30.totalPoints);
        Assert.Greater(t30.totalPoints, t50.totalPoints);
        Assert.Greater(t50.totalPoints, t70.totalPoints);
        Assert.Greater(t70.totalPoints, t85.totalPoints);
    }

    [Test]
    public void EvaluateDelivery_FullBonusInLightningWindow_AndBaseOnlyWhenExpired()
    {
        const float target = 100f;

        // Dentro del 15% inicial -> +100% de bono máximo
        var fastLight = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 10f, target);
        Assert.AreEqual(100, fastLight.basePoints);
        Assert.AreEqual(100, fastLight.timeBonusPoints);
        Assert.AreEqual(200, fastLight.totalPoints);

        var fastHeavy = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Pesado, 12f, target);
        Assert.AreEqual(200, fastHeavy.basePoints);
        Assert.AreEqual(200, fastHeavy.timeBonusPoints);
        Assert.AreEqual(400, fastHeavy.totalPoints);

        // Pasado el tiempo objetivo -> conserva puntos base sin penalización negativa
        var lateLight = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 100f, target);
        Assert.AreEqual(100, lateLight.basePoints);
        Assert.AreEqual(0, lateLight.timeBonusPoints);
        Assert.AreEqual(100, lateLight.totalPoints);

        var veryLateHeavy = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Pesado, 240f, target);
        Assert.AreEqual(200, veryLateHeavy.totalPoints);
        Assert.AreEqual(0, veryLateHeavy.timeBonusPoints);
    }

    [Test]
    public void ApplyRoundToProfile_UpdatesSpeedRecordsAndPreservesZeroDeliverySafety()
    {
        var profile = new PlayerProfile();

        // Primera ronda en Barrio
        FirebasePersistenceService.ApplyRoundToProfile(
            profile,
            sceneId: "Barrio",
            totalScore: 540,
            timeBonusScore: 140,
            deliveries: 3,
            averageDeliverySeconds: 42.5f,
            fastestDeliverySeconds: 28.4f,
            displayName: "Luna");

        Assert.AreEqual("Luna", profile.displayName);
        Assert.AreEqual(1, profile.matchesPlayed);
        Assert.AreEqual(3, profile.deliveriesTotal);
        Assert.AreEqual(140, profile.timeBonusTotal);
        Assert.AreEqual(540, profile.bestScoreBarrio);
        Assert.AreEqual(28.4f, profile.fastestDeliveryBarrioSeconds, 0.01f);
        Assert.AreEqual(42.5f, profile.bestAvgTimeBarrioSeconds, 0.01f);
        Assert.AreEqual(0f, profile.fastestDeliveryZonaIndustrialSeconds, 0.01f);

        // Segunda ronda más rápida en Barrio -> mejora marcas de menor tiempo
        FirebasePersistenceService.ApplyRoundToProfile(
            profile,
            sceneId: "Barrio",
            totalScore: 490,
            timeBonusScore: 190,
            deliveries: 2,
            averageDeliverySeconds: 31.2f,
            fastestDeliverySeconds: 19.8f,
            displayName: "Luna");

        Assert.AreEqual(540, profile.bestScoreBarrio);
        Assert.AreEqual(330, profile.timeBonusTotal);
        Assert.AreEqual(19.8f, profile.fastestDeliveryBarrioSeconds, 0.01f);
        Assert.AreEqual(31.2f, profile.bestAvgTimeBarrioSeconds, 0.01f);

        // Tercera ronda con 0 entregas -> NO debe sobrescribir mejores tiempos con 0
        FirebasePersistenceService.ApplyRoundToProfile(
            profile,
            sceneId: "Barrio",
            totalScore: 0,
            timeBonusScore: 0,
            deliveries: 0,
            averageDeliverySeconds: 0f,
            fastestDeliverySeconds: 0f,
            displayName: "Luna");

        Assert.AreEqual(19.8f, profile.fastestDeliveryBarrioSeconds, 0.01f);
        Assert.AreEqual(31.2f, profile.bestAvgTimeBarrioSeconds, 0.01f);

        // Ronda en ZonaIndustrial -> actualiza su escenario sin tocar Barrio
        FirebasePersistenceService.ApplyRoundToProfile(
            profile,
            sceneId: "ZonaIndustrial",
            totalScore: 680,
            timeBonusScore: 180,
            deliveries: 3,
            averageDeliverySeconds: 51.0f,
            fastestDeliverySeconds: 34.6f,
            displayName: "Luna");

        Assert.AreEqual(680, profile.bestScoreZonaIndustrial);
        Assert.AreEqual(34.6f, profile.fastestDeliveryZonaIndustrialSeconds, 0.01f);
        Assert.AreEqual(19.8f, profile.fastestDeliveryBarrioSeconds, 0.01f);
    }

    [Test]
    public void AddDelivery_IsIndividual_AndHeavyGivesFullPointsToBothPlayers()
    {
        var heavy = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Pesado, 10f, 100f);
        var light = DeliveryScoringCalculator.EvaluateDelivery(config, PackageType.Liviano, 100f, 100f);

        var a = new PlayerScoreEntry { netId = 1 };
        var b = new PlayerScoreEntry { netId = 2 };

        // Pesado: ambos reciben el 100%
        a = DeliveryScoringCalculator.AddDelivery(a, heavy);
        b = DeliveryScoringCalculator.AddDelivery(b, heavy);
        Assert.AreEqual(400, a.score);
        Assert.AreEqual(400, b.score);
        Assert.AreEqual(1, a.delivered);
        Assert.AreEqual(1, b.delivered);

        // Liviano: solo suma al jugador que lo entrega
        a = DeliveryScoringCalculator.AddDelivery(a, light);
        Assert.AreEqual(500, a.score);
        Assert.AreEqual(2, a.delivered);
        Assert.AreEqual(400, b.score);
        Assert.AreEqual(1, b.delivered);
        Assert.AreEqual(10f, a.fastestDeliverySeconds, 0.01f);
    }

    [Test]
    public void RoundSnapshot_JsonSerialization_PreservesExtendedFields()
    {
        var original = new RoundSnapshot(
            "match_test_01",
            "Barrio",
            totalPoints: 525,
            basePoints: 300,
            bonusPoints: 225,
            count: 2,
            avgSeconds: 26.45f,
            fastestSeconds: 18.2f,
            players: 2,
            finished: "2026-12-15T18:50:00Z");

        string json = JsonUtility.ToJson(original);
        var restored = JsonUtility.FromJson<RoundSnapshot>(json);

        Assert.NotNull(restored);
        Assert.AreEqual("match_test_01", restored.matchId);
        Assert.AreEqual(525, restored.score);
        Assert.AreEqual(300, restored.baseScore);
        Assert.AreEqual(225, restored.timeBonusScore);
        Assert.AreEqual(26.45f, restored.averageDeliverySeconds, 0.01f);
        Assert.AreEqual(18.2f, restored.fastestDeliverySeconds, 0.01f);
        Assert.IsTrue(restored.isCompleted);
    }

    [Test]
    public void ApplyRoundDeltaToProfile_IncrementalDeliveriesAndSceneClose_DoNotDoubleCount()
    {
        var profile = new PlayerProfile();

        // Entrega #1 durante la escena (progreso incremental)
        FirebasePersistenceService.ApplyRoundDeltaToProfile(
            profile,
            sceneId: "Barrio",
            totalScore: 180,
            deltaTimeBonusScore: 80,
            deltaDeliveries: 1,
            totalRoundDeliveries: 1,
            averageDeliverySeconds: 18.0f,
            fastestDeliverySeconds: 18.0f,
            displayName: "Mateo",
            incrementMatchesPlayed: true,
            updateBestAverageTime: false);

        Assert.AreEqual(1, profile.matchesPlayed);
        Assert.AreEqual(1, profile.deliveriesTotal);
        Assert.AreEqual(80, profile.timeBonusTotal);
        Assert.AreEqual(180, profile.bestScoreBarrio);
        Assert.AreEqual(18.0f, profile.fastestDeliveryBarrioSeconds, 0.01f);
        // El promedio de ronda solo se consolida como récord al finalizar la escena
        Assert.AreEqual(0f, profile.bestAvgTimeBarrioSeconds, 0.01f);

        // Entrega #2 en la misma escena (solo suma el delta de entregas y bono, sin incrementar matchesPlayed)
        FirebasePersistenceService.ApplyRoundDeltaToProfile(
            profile,
            sceneId: "Barrio",
            totalScore: 490,
            deltaTimeBonusScore: 110,
            deltaDeliveries: 1,
            totalRoundDeliveries: 2,
            averageDeliverySeconds: 24.0f,
            fastestDeliverySeconds: 18.0f,
            displayName: "Mateo",
            incrementMatchesPlayed: false,
            updateBestAverageTime: false);

        Assert.AreEqual(1, profile.matchesPlayed);
        Assert.AreEqual(2, profile.deliveriesTotal);
        Assert.AreEqual(190, profile.timeBonusTotal);
        Assert.AreEqual(490, profile.bestScoreBarrio);
        Assert.AreEqual(0f, profile.bestAvgTimeBarrioSeconds, 0.01f);

        // Cierre de escena sin entregas adicionales (delta 0, consolida mejor promedio de ronda)
        FirebasePersistenceService.ApplyRoundDeltaToProfile(
            profile,
            sceneId: "Barrio",
            totalScore: 490,
            deltaTimeBonusScore: 0,
            deltaDeliveries: 0,
            totalRoundDeliveries: 2,
            averageDeliverySeconds: 24.0f,
            fastestDeliverySeconds: 18.0f,
            displayName: "Mateo",
            incrementMatchesPlayed: false,
            updateBestAverageTime: true);

        Assert.AreEqual(1, profile.matchesPlayed);
        Assert.AreEqual(2, profile.deliveriesTotal);
        Assert.AreEqual(190, profile.timeBonusTotal);
        Assert.AreEqual(490, profile.bestScoreBarrio);
        Assert.AreEqual(18.0f, profile.fastestDeliveryBarrioSeconds, 0.01f);
        Assert.AreEqual(24.0f, profile.bestAvgTimeBarrioSeconds, 0.01f);
    }
}
