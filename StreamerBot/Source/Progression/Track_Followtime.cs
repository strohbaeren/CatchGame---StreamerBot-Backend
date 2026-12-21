// Extracted from Streamer.bot 1.1.5 action: CatchGame - Track Followtime
// Action ID: c56364e9-15c3-4152-907f-8165f5aec62f
// Sub-action index: 1
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            // Read the permanent Twitch ID passed by Register Follow.
            if (!CPH.TryGetArg("followLookupUserId", out string userId) ||
                string.IsNullOrWhiteSpace(userId))
            {
                CPH.LogInfo("Followtime: Permanent Twitch user ID missing.");
                return false;
            }

            // Read the historical follow lookup results.
            if (!CPH.TryGetArg("user", out string username) ||
                string.IsNullOrWhiteSpace(username))
            {
                CPH.LogInfo("Followtime: Username missing.");
                return false;
            }

            if (!CPH.TryGetArg("isFollowing", out bool following))
            {
                CPH.LogInfo("Followtime: Follow status missing.");
                return false;
            }

            object ageRaw = null;
            object dateRaw = null;
            CPH.TryGetArg("followAgeSeconds", out ageRaw);
            CPH.TryGetArg("followDate", out dateRaw);
            string ageText = ageRaw == null ? "" : Convert.ToString(ageRaw, CultureInfo.InvariantCulture);
            string dateText = dateRaw == null ? "" : Convert.ToString(dateRaw, CultureInfo.InvariantCulture);

            // Parse historical follow age.
            long followAgeSeconds = 0;

            if (!string.IsNullOrWhiteSpace(ageText))
            {
                long.TryParse(
                    ageText,
                    NumberStyles.Integer | NumberStyles.AllowThousands,
                    CultureInfo.InvariantCulture,
                    out followAgeSeconds
                );
            }

            string documents = Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments
            );

            string path = Path.Combine(
                documents,
                "TwitchCatchGame",
                "Data",
                "players.json"
            );

            if (!File.Exists(path))
            {
                CPH.LogInfo("Followtime: players.json not found.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));

            JObject players = root["players"] as JObject;

            if (players == null)
            {
                CPH.LogInfo("Followtime: Player data missing.");
                return false;
            }

            // Find the existing player by permanent Twitch ID.
            JObject player = players[userId] as JObject;

            if (player == null)
            {
                CPH.LogInfo(
                    "Followtime: Player record not found for ID " + userId
                );
                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            string nowText = now.ToString("o", CultureInfo.InvariantCulture);
            // Record when this authoritative follow lookup succeeded. The hourly
            // backfill uses this timestamp to re-audit resolved accounts once daily.
            player["lastFollowCheckUtc"] = nowText;
            player["username"] = username;

            if (player["followSeconds"] == null) player["followSeconds"] = 0;
            if (player["followHistoryInitialized"] == null) player["followHistoryInitialized"] = false;

            bool wasFollowing = (bool?)player["isFollowing"] ?? false;
            bool historyInitialized = (bool?)player["followHistoryInitialized"] ?? false;
            string startText = (string)player["followStartedUtc"];

            DateTimeOffset historicalStart = DateTimeOffset.MinValue;
            bool hasHistoricalStart = false;
            if (followAgeSeconds > 0)
            {
                historicalStart = now.AddSeconds(-followAgeSeconds);
                hasHistoricalStart = true;
            }
            else if (!string.IsNullOrWhiteSpace(dateText))
            {
                DateTimeOffset parsedDate;
                if (DateTimeOffset.TryParse(dateText, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out parsedDate) &&
                    parsedDate <= now)
                {
                    historicalStart = parsedDate.ToUniversalTime();
                    hasHistoricalStart = true;
                }
            }

            if (following)
            {
                // Every successful API lookup may improve historical accuracy, even
                // for profiles initialized by an older build with a provisional start.
                if (hasHistoricalStart)
                {
                    string historicalText = historicalStart.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
                    if (!string.Equals(startText, historicalText, StringComparison.Ordinal))
                        player["followStartedUtc"] = historicalText;
                    player["followHistoryInitialized"] = true;
                    if (!historyInitialized || string.IsNullOrWhiteSpace(startText) ||
                        !string.Equals(startText, historicalText, StringComparison.Ordinal))
                        CPH.LogInfo("Follow historical age resolved | " + username + " | Source: " +
                            (followAgeSeconds > 0 ? "age seconds" : "follow date") + " | Start: " + historicalText);
                }
                else
                {
                    // No historical date was returned. Keep a provisional start only
                    // if needed, but do not mark the history complete; hourly backfill
                    // will retry and can replace this provisional value later.
                    if (string.IsNullOrWhiteSpace(startText))
                        player["followStartedUtc"] = nowText;
                    if (!historyInitialized)
                        player["followHistoryInitialized"] = false;
                    CPH.LogInfo("Follow historical age still unavailable | " + username +
                        " | Keeping provisional/current start and leaving history pending.");
                }
                player["isFollowing"] = true;
            }
            else
            {
                // Close the current session when an unfollow is detected.
                if (wasFollowing && !string.IsNullOrWhiteSpace(startText))
                {
                    DateTimeOffset startTime;
                    if (DateTimeOffset.TryParse(startText, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out startTime))
                    {
                        long sessionSeconds = (long)(now - startTime.ToUniversalTime()).TotalSeconds;
                        if (sessionSeconds > 0)
                        {
                            long accumulated = (long?)player["followSeconds"] ?? 0;
                            player["followSeconds"] = accumulated + sessionSeconds;
                        }
                    }
                }
                player["isFollowing"] = false;
                player["followStartedUtc"] = JValue.CreateNull();
                player["followHistoryInitialized"] = true;
            }

            File.Copy(path, path + ".bak", true);
            File.WriteAllText(path, root.ToString());

            CPH.LogInfo(
                "Followtime saved for " + username +
                " | ID: " + userId +
                " | Following: " + following +
                " | Historical age: " + followAgeSeconds +
                " seconds | History initialized: " + ((bool?)player["followHistoryInitialized"] ?? false) +
                " | Follow start UTC: " + ((string)player["followStartedUtc"] ?? "missing")
            );

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "Followtime error: " + ex.Message
            );

            return false;
        }
    }
}
