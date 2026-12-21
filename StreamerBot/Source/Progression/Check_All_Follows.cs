// Extracted from Streamer.bot 1.1.5 action: CatchGame - Check All Follows
// Action ID: ac6ce162-1d0d-49bf-855f-841fa48fce0f
// Sub-action index: 0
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
                CPH.LogInfo("Follow Backfill: players.json not found.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;

            if (players == null)
            {
                CPH.LogInfo("Follow Backfill: No players found.");
                return false;
            }

            int checkedCount = 0;
            int failedCount = 0;
            int skippedCount = 0;

            CPH.LogInfo("=== FOLLOWTIME BACKFILL STARTED ===");

            foreach (JProperty entry in players.Properties())
            {
                string userId = entry.Name;
                JObject player = entry.Value as JObject;

                if (player == null)
                {
                    skippedCount++;
                    continue;
                }

                string username = (string)player["username"];

                bool isFollowing = (bool?)player["isFollowing"] ?? false;
                bool historyInitialized = (bool?)player["followHistoryInitialized"] ?? false;
                string lastFollowCheckText = (string)player["lastFollowCheckUtc"];
                DateTime lastFollowCheckUtc = DateTime.MinValue;
                bool hasLastFollowCheck = !string.IsNullOrWhiteSpace(lastFollowCheckText) &&
                    DateTime.TryParse(lastFollowCheckText, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                        out lastFollowCheckUtc);
                bool dailyAuditDue = !hasLastFollowCheck ||
                    (DateTime.UtcNow - lastFollowCheckUtc).TotalHours >= 24.0;

                // Unknown historical follow ages retry on every hourly pass. Once a
                // profile is resolved (follower or non-follower), recheck it at least
                // once every 24 hours so missed follow/unfollow events self-correct.
                if (historyInitialized && !dailyAuditDue)
                {
                    skippedCount++;
                    continue;
                }

                CPH.LogInfo("Follow audit due | " + username + " | Previously following: " + isFollowing +
                    " | Historical age pending: " + !historyInitialized + " | Daily audit due: " + dailyAuditDue);

                if (string.IsNullOrWhiteSpace(username))
                {
                    CPH.LogInfo(
                        "Skipping player with missing username. ID: " +
                        userId
                    );

                    skippedCount++;
                    continue;
                }

                CPH.LogInfo(
                    "Processing " + username + " | ID: " + userId
                );

                // Pass the username for the Twitch follow lookup.
                CPH.SetArgument("user", username);

                // Pass the permanent player ID separately.
                CPH.SetArgument("followLookupUserId", userId);

                // Run the same action used by live follow events.
                bool ran = CPH.RunAction(
                    "CatchGame - Track Followtime",
                    true
                );

                if (ran)
                {
                    checkedCount++;
                }
                else
                {
                    failedCount++;

                    CPH.LogInfo(
                        "Follow Backfill: Action failed for " + username
                    );
                }
            }

            CPH.LogInfo(
                "=== FOLLOWTIME BACKFILL FINISHED ==="
            );

            int awaitingHistoricalAge = 0;
            try
            {
                JObject latestRoot = JObject.Parse(File.ReadAllText(path));
                JObject latestPlayers = latestRoot["players"] as JObject;
                if (latestPlayers != null)
                {
                    foreach (JProperty latestEntry in latestPlayers.Properties())
                    {
                        JObject latestPlayer = latestEntry.Value as JObject;
                        if (latestPlayer != null &&
                            (bool?)latestPlayer["isFollowing"] == true &&
                            (bool?)latestPlayer["followHistoryInitialized"] != true)
                            awaitingHistoricalAge++;
                    }
                }
            }
            catch (Exception summaryException)
            {
                CPH.LogInfo("Follow Backfill: Could not count pending historical ages: " + summaryException.Message);
            }

            CPH.LogInfo(
                "Processed: " + checkedCount +
                " | Failed: " + failedCount +
                " | Skipped: " + skippedCount +
                " | Active followers awaiting historical age: " + awaitingHistoricalAge
            );

            return failedCount == 0;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "Follow Backfill Error: " + ex.Message
            );

            return false;
        }
    }
}
