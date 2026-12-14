using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class DailyRankingChallenge
{
    public string date;
    public int seed;
    public int generatorVersion;
}

[Serializable]
public class DailyPlayerProfile
{
    public string username;
}

[Serializable]
public class DailyRankingEntry
{
    public int rank;
    public string playerName;
    public long timeMs;
}

[Serializable]
public class DailyRankingLeaderboard
{
    public string date;
    public DailyRankingEntry[] entries;
    public bool hasPlayerResult;
    public int playerRank;
    public long bestTimeMs;
}

[Serializable]
public class DailyRankingSubmission
{
    public bool improved;
    public long bestTimeMs;
}

[Serializable]
public class DailyRankingError
{
    public string message;
}

[Serializable]
internal class DailyRankingApiConfiguration
{
    public string apiBaseUrl;
}

public static class DailyRankingApi
{
    private const string ConfigurationResourceName = "DailyRankingConfig";
    private const string DefaultApiBaseUrl = "https://eozqcu2z86.execute-api.us-east-2.amazonaws.com";

    public static bool IsConfigured
    {
        get
        {
            string ignored;
            return TryGetBaseUrl(out ignored);
        }
    }

    public static IEnumerator GetChallenge(string idToken, Action<DailyRankingChallenge, string> completed)
    {
        string body = null;
        string error = null;
        yield return SendGet("/challenge/today", idToken, (response, requestError) =>
        {
            body = response;
            error = requestError;
        });

        if (error != null)
        {
            completed?.Invoke(null, error);
            yield break;
        }

        DailyRankingChallenge challenge = null;
        try
        {
            challenge = JsonUtility.FromJson<DailyRankingChallenge>(body);
        }
        catch (Exception)
        {
            challenge = null;
        }

        if (challenge == null || string.IsNullOrEmpty(challenge.date) || challenge.seed <= 0 ||
            challenge.generatorVersion <= 0)
        {
            completed?.Invoke(null, "The ranking service returned an invalid challenge.");
            yield break;
        }

        completed?.Invoke(challenge, null);
    }

    public static IEnumerator GetPlayerProfile(string idToken, Action<DailyPlayerProfile, string> completed)
    {
        string body = null;
        string error = null;
        yield return SendGet("/profile", idToken, (response, requestError) =>
        {
            body = response;
            error = requestError;
        });

        if (error != null)
        {
            completed?.Invoke(null, error);
            yield break;
        }

        DailyPlayerProfile profile = null;
        try
        {
            profile = JsonUtility.FromJson<DailyPlayerProfile>(body);
        }
        catch (Exception)
        {
            profile = null;
        }

        if (profile == null)
        {
            completed?.Invoke(null, "The ranking service returned an invalid player profile.");
            yield break;
        }

        completed?.Invoke(profile, null);
    }

    public static IEnumerator ClaimPlayerName(string idToken, string username,
        Action<DailyPlayerProfile, string> completed)
    {
        string baseUrl;
        if (!TryGetBaseUrl(out baseUrl))
        {
            completed?.Invoke(null, "The ranking service is not configured.");
            yield break;
        }

        if (string.IsNullOrEmpty(idToken))
        {
            completed?.Invoke(null, "Your sign-in session has expired. Sign in again to choose a name.");
            yield break;
        }

        var payload = new PlayerNameRequest { username = username };
        var request = new UnityWebRequest(baseUrl + "/profile/username", UnityWebRequest.kHttpVerbPUT)
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload))),
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = 20
        };
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + idToken);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            completed?.Invoke(null, GetRequestError(request));
            request.Dispose();
            yield break;
        }

        DailyPlayerProfile profile = null;
        try
        {
            profile = JsonUtility.FromJson<DailyPlayerProfile>(request.downloadHandler.text);
        }
        catch (Exception)
        {
            profile = null;
        }

        completed?.Invoke(profile, profile == null || string.IsNullOrEmpty(profile.username)
            ? "The ranking service returned an invalid player profile."
            : null);
        request.Dispose();
    }

    public static IEnumerator GetLeaderboard(string challengeDate, string idToken,
        Action<DailyRankingLeaderboard, string> completed)
    {
        string body = null;
        string error = null;
        yield return SendGet("/leaderboard/" + UnityWebRequest.EscapeURL(challengeDate), idToken,
            (response, requestError) =>
            {
                body = response;
                error = requestError;
            });

        if (error != null)
        {
            completed?.Invoke(null, error);
            yield break;
        }

        DailyRankingLeaderboard leaderboard = null;
        try
        {
            leaderboard = JsonUtility.FromJson<DailyRankingLeaderboard>(body);
        }
        catch (Exception)
        {
            leaderboard = null;
        }

        if (leaderboard == null)
        {
            completed?.Invoke(null, "The ranking service returned an invalid leaderboard.");
            yield break;
        }

        leaderboard.entries ??= Array.Empty<DailyRankingEntry>();
        completed?.Invoke(leaderboard, null);
    }

    public static IEnumerator SubmitRun(string idToken, string challengeDate, int seed, int generatorVersion,
        long completionTimeMs, Action<DailyRankingSubmission, string> completed)
    {
        string baseUrl;
        if (!TryGetBaseUrl(out baseUrl))
        {
            completed?.Invoke(null, "The ranking service is not configured.");
            yield break;
        }

        if (string.IsNullOrEmpty(idToken))
        {
            completed?.Invoke(null, "Your sign-in session has expired. Sign in again to submit a time.");
            yield break;
        }

        var payload = new RankedRunRequest
        {
            date = challengeDate,
            seed = seed,
            generatorVersion = generatorVersion,
            completionTimeMs = completionTimeMs
        };
        var request = new UnityWebRequest(baseUrl + "/runs", UnityWebRequest.kHttpVerbPOST)
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload))),
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = 20
        };
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + idToken);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            completed?.Invoke(null, GetRequestError(request));
            request.Dispose();
            yield break;
        }

        try
        {
            var submission = JsonUtility.FromJson<DailyRankingSubmission>(request.downloadHandler.text);
            completed?.Invoke(submission, submission == null ? "The ranking service returned an invalid result." : null);
        }
        catch (Exception)
        {
            completed?.Invoke(null, "The ranking service returned an invalid result.");
        }

        request.Dispose();
    }

    private static IEnumerator SendGet(string path, string idToken, Action<string, string> completed)
    {
        string baseUrl;
        if (!TryGetBaseUrl(out baseUrl))
        {
            completed?.Invoke(null, "The ranking service is not configured.");
            yield break;
        }

        if (string.IsNullOrEmpty(idToken))
        {
            completed?.Invoke(null, "Sign in to access the daily ranking.");
            yield break;
        }

        var request = UnityWebRequest.Get(baseUrl + path);
        request.timeout = 20;
        request.SetRequestHeader("Authorization", "Bearer " + idToken);
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            completed?.Invoke(request.downloadHandler.text, null);
        }
        else
        {
            completed?.Invoke(null, GetRequestError(request));
        }

        request.Dispose();
    }

    private static string GetRequestError(UnityWebRequest request)
    {
        if (request.responseCode == 401 || request.responseCode == 403)
        {
            return "Your sign-in session has expired. Sign in again and retry.";
        }

        try
        {
            var error = JsonUtility.FromJson<DailyRankingError>(request.downloadHandler.text);
            if (error != null && !string.IsNullOrEmpty(error.message))
            {
                return error.message;
            }
        }
        catch (Exception)
        {
            // Fall back to the transport message below.
        }

        return string.IsNullOrEmpty(request.error)
            ? $"Ranking request failed ({request.responseCode})."
            : request.error;
    }

    private static bool TryGetBaseUrl(out string baseUrl)
    {
        baseUrl = null;
        var configuredUrl = DefaultApiBaseUrl;
        var configurationAsset = Resources.Load<TextAsset>(ConfigurationResourceName);
        if (configurationAsset != null)
        {
            try
            {
                var configuration = JsonUtility.FromJson<DailyRankingApiConfiguration>(configurationAsset.text);
                if (configuration != null && !string.IsNullOrWhiteSpace(configuration.apiBaseUrl))
                {
                    configuredUrl = configuration.apiBaseUrl;
                }
            }
            catch (Exception)
            {
                // Use the built-in endpoint when the optional resource cannot be parsed.
            }
        }

        if (string.IsNullOrWhiteSpace(configuredUrl) || !Uri.TryCreate(configuredUrl.Trim(), UriKind.Absolute,
                out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Host != "localhost" && uri.Host != "127.0.0.1"))
        {
            return false;
        }

        baseUrl = configuredUrl.Trim().TrimEnd('/');
        return true;
    }

    [Serializable]
    private class RankedRunRequest
    {
        public string date;
        public int seed;
        public int generatorVersion;
        public long completionTimeMs;
    }

    [Serializable]
    private class PlayerNameRequest
    {
        public string username;
    }
}