using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>What the daily challenge is doing right now (drives the menu card).</summary>
public enum DailyStatus { NotStarted, Loading, Ready, Offline }

/// <summary>
/// The online feature: a daily challenge fetched with a REST call (UnityWebRequest GET).
/// The game downloads a small JSON file (Online/daily_challenge.json in the GitHub repo):
///   { "seed": 3, "bonusCoins": 60, "minStars": 2, "message": "..." }
/// Today's level comes from the SERVER's date (the response's "Date" header) and the seed,
/// so everyone gets the same level on the same day and changing the phone's clock does not
/// help. Changing the file online changes the bonus or the level for every player at once,
/// without a new build.
/// With no internet the status becomes Offline with a friendly message, and the rest of the
/// game works as normal. It lives on the GameManager object, next to AudioManager.
/// </summary>
public class DailyChallenge : MonoBehaviour
{
    /// <summary>The JSON file's shape. JsonUtility fills these fields by name.</summary>
    [Serializable]
    private class DailyData
    {
        public int seed;
        public int bonusCoins;
        public int minStars;
        public string message;
    }

    private static readonly DateTime DayZero = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public DailyStatus Status { get; private set; } = DailyStatus.NotStarted;
    /// <summary>Day number from the server (1 = 1 Jan 2026). Used to claim once per day.</summary>
    public int Day { get; private set; }
    public int BonusCoins { get; private set; }
    public int MinStars { get; private set; } = 1;
    public string Message { get; private set; } = "";
    /// <summary>Why the last request failed (for the Console; the player sees a friendly text).</summary>
    public string Error { get; private set; } = "";

    /// <summary>
    /// True once the pop-up has been shown this session, so it opens by itself only once
    /// (not every time the player comes back to the menu). Not saved: a new session asks again.
    /// </summary>
    public bool PopupSeen { get; set; }

    /// <summary>Raised whenever Status changes, so the menu card can redraw.</summary>
    public event Action Changed;

    private string url;
    private int timeout;
    private int attempts;
    private float retryDelay;
    private int seed;

    public void Init(GameConfig config)
    {
        url = config.DailyChallengeUrl;
        timeout = config.RequestTimeout;
        attempts = config.RequestAttempts;
        retryDelay = config.RetryDelay;
    }

    /// <summary>Starts a download unless one is running or today's challenge is already here.</summary>
    public void Fetch()
    {
        if (Status == DailyStatus.Loading || Status == DailyStatus.Ready) return;
        StartCoroutine(FetchRoutine());
    }

    /// <summary>Today's level for a player who has 'unlockedCount' levels open (index from 0).</summary>
    public int LevelFor(int unlockedCount)
    {
        if (Status != DailyStatus.Ready || unlockedCount <= 0) return -1;
        // Each new day moves 7 levels on (mod the open levels), so the pick jumps around.
        // The seed from the file shifts the whole sequence when the file is changed.
        int pick = (Day * 7 + seed) % unlockedCount;
        return pick < 0 ? pick + unlockedCount : pick;
    }

    private IEnumerator FetchRoutine()
    {
        SetStatus(DailyStatus.Loading);

        // No network at all: don't even try, say so at once.
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Fail("no network");
            yield break;
        }

        // Try a few times: the first request after start-up can be slow (in testing, in the
        // Editor the very first one timed out while Unity was still busy loading).
        string error = "";
        for (int attempt = 1; attempt <= attempts; attempt++)
        {
            // 'using' frees the request's native memory when we are done with it.
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.timeout = timeout; // seconds; a slow network ends as an error, not a hang
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    Accept(request);
                    yield break;
                }
                error = request.error; // no connection, timeout, 404...
            }
            if (attempt < attempts) yield return new WaitForSecondsRealtime(retryDelay * attempt); // wait longer each time
        }
        Fail(error);
    }

    /// <summary>Reads the JSON and the server date from a successful answer.</summary>
    private void Accept(UnityWebRequest request)
    {
        DailyData data = null;
        try { data = JsonUtility.FromJson<DailyData>(request.downloadHandler.text); }
        catch (ArgumentException e) { Fail("bad JSON: " + e.Message); return; }
        if (data == null || data.bonusCoins < 0) { Fail("empty or invalid data"); return; }

        seed = data.seed;
        BonusCoins = data.bonusCoins;
        MinStars = Mathf.Clamp(data.minStars, 1, 3);
        Message = data.message ?? "";
        Day = ServerDay(request.GetResponseHeader("Date"));
        SetStatus(DailyStatus.Ready);
    }

    /// <summary>
    /// Days since 1 Jan 2026 (+1) from the server's "Date" header (RFC 1123, e.g.
    /// "Sat, 12 Dec 2026 10:00:00 GMT"). Falls back to this device's UTC clock.
    /// </summary>
    private static int ServerDay(string dateHeader)
    {
        DateTime now = DateTime.UtcNow;
        if (!string.IsNullOrEmpty(dateHeader) &&
            DateTime.TryParseExact(dateHeader, "r", CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime server))
            now = server;
        return (int)(now.Date - DayZero.Date).TotalDays + 1;
    }

    private void Fail(string reason)
    {
        Error = reason;
        Debug.Log($"Daily challenge offline: {reason}"); // a Log, not an error: offline is normal
        SetStatus(DailyStatus.Offline);
    }

    private void SetStatus(DailyStatus status)
    {
        Status = status;
        Changed?.Invoke();
    }
}
