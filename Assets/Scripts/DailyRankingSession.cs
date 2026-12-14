using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[NoAutoStaticsCleanup]
public static class DailyRankingSession
{
    public static bool IsRankedRun { get; private set; }
    public static string ChallengeDate { get; private set; }
    public static int Seed { get; private set; }
    public static int GeneratorVersion { get; private set; }

    private static double attemptStartedAt;
    private static bool hasAttemptStarted;

    public static void BeginChallenge(DailyRankingChallenge challenge)
    {
        if (challenge == null)
        {
            return;
        }

        IsRankedRun = true;
        ChallengeDate = challenge.date;
        Seed = challenge.seed;
        GeneratorVersion = challenge.generatorVersion;
        hasAttemptStarted = false;
    }

    public static void StartAttempt()
    {
        if (!IsRankedRun)
        {
            return;
        }

        attemptStartedAt = Time.realtimeSinceStartupAsDouble;
        hasAttemptStarted = true;
    }

    public static bool TryGetElapsedMilliseconds(out long elapsedMilliseconds)
    {
        elapsedMilliseconds = 0;
        if (!IsRankedRun || !hasAttemptStarted)
        {
            return false;
        }

        elapsedMilliseconds = (long)((Time.realtimeSinceStartupAsDouble - attemptStartedAt) * 1000d);
        return elapsedMilliseconds > 0;
    }

    public static void Clear()
    {
        IsRankedRun = false;
        ChallengeDate = null;
        Seed = 0;
        GeneratorVersion = 0;
        attemptStartedAt = 0d;
        hasAttemptStarted = false;
    }
}