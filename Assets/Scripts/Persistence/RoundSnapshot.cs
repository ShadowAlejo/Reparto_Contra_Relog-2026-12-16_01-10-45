using System;

[Serializable]
public sealed class RoundSnapshot
{
    public string matchId;
    public string sceneId;
    public int score;
    public int baseScore;
    public int timeBonusScore;
    public int deliveries;
    public float averageDeliverySeconds;
    public float fastestDeliverySeconds;
    public int teamSize;
    public string finishedAt;
    public bool isCompleted;

    public RoundSnapshot()
    {
    }

    public RoundSnapshot(string id, string scene, int points, int count, int players, string finished, bool completed = true)
        : this(id, scene, points, points, 0, count, 0f, 0f, players, finished, completed)
    {
    }

    public RoundSnapshot(
        string id,
        string scene,
        int totalPoints,
        int basePoints,
        int bonusPoints,
        int count,
        float avgSeconds,
        float fastestSeconds,
        int players,
        string finished,
        bool completed = true)
    {
        matchId = id;
        sceneId = scene;
        score = totalPoints;
        baseScore = basePoints;
        timeBonusScore = bonusPoints;
        deliveries = count;
        averageDeliverySeconds = avgSeconds;
        fastestDeliverySeconds = fastestSeconds;
        teamSize = players;
        finishedAt = finished;
        isCompleted = completed;
    }
}
