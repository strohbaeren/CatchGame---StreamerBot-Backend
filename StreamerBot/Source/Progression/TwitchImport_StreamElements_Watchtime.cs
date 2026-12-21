// Extracted from Streamer.bot 1.1.5 action: TwitchCatchGame - Import StreamElements Watchtime
// Action ID: 1264e943-15c9-46e5-b896-2d0112ed0af6
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Net.Http;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame",
                "Data"
            );

            string configPath = Path.Combine(dataFolder, "config.json");
            string playersPath = Path.Combine(dataFolder, "players.json");
            string tokenPath = Path.Combine(dataFolder, "streamelements_jwt.txt");

            if (!File.Exists(configPath) ||
                !File.Exists(playersPath) ||
                !File.Exists(tokenPath))
            {
                CPH.LogError("Import stopped: config.json, players.json, or JWT file is missing.");
                return false;
            }

            JObject configRoot = JObject.Parse(File.ReadAllText(configPath));
            JObject watchtimeConfig = configRoot["watchtime"] as JObject;
            JObject importConfig = watchtimeConfig == null
                ? null
                : watchtimeConfig["historicalImport"] as JObject;

            if (importConfig == null)
            {
                CPH.LogError("Import stopped: watchtime.historicalImport is missing.");
                return false;
            }

            bool enabled = (bool?)importConfig["enabled"] ?? false;
            bool forceHistoricalImport = false;
            CPH.TryGetArg("forceHistoricalImport", out forceHistoricalImport);
            bool dryRun = forceHistoricalImport ? false : ((bool?)importConfig["dryRun"] ?? true);
            // Explicit !cgrecalculate imports always use the approved 400-hour cap.
            // Ordinary config-triggered imports continue to respect their saved setting.
            double maxHours = forceHistoricalImport ? 400.0 : ((double?)importConfig["maxHoursPerViewer"] ?? 400.0);

            if (!enabled && !forceHistoricalImport)
            {
                CPH.LogInfo("Historical import is disabled.");
                return false;
            }

            if (double.IsNaN(maxHours) || double.IsInfinity(maxHours) || maxHours <= 0)
            {
                CPH.LogError("Import stopped: maxHoursPerViewer must be greater than zero.");
                return false;
            }

            if (maxHours > 400.0)
            {
                maxHours = 400.0;
            }

            JObject playersRoot = JObject.Parse(File.ReadAllText(playersPath));
            JObject players = playersRoot["players"] as JObject;

            if (players == null)
            {
                CPH.LogError("Import stopped: players object is missing.");
                return false;
            }

            if (!dryRun && playersRoot["historicalWatchtimeImport"] != null)
            {
                CPH.LogError("Import stopped: historical watchtime was already imported.");
                return false;
            }

            string token = File.ReadAllText(tokenPath).Trim();

            if (string.IsNullOrWhiteSpace(token))
            {
                CPH.LogError("Import stopped: JWT file is empty.");
                return false;
            }

            CPH.LogInfo("Starting StreamElements historical watchtime import." +
                (forceHistoricalImport ? " (explicitly requested by !cgrecalculate; config enabled/dry-run switches are bypassed once)" : ""));
            CPH.LogInfo("Mode: " + (dryRun ? "DRY RUN - NO FILE CHANGES" : "LIVE IMPORT"));
            CPH.LogInfo("Maximum import per viewer: " + maxHours + " hours.");

            List<JObject> leaderboard = new List<JObject>();
            int apiTotal = -1;
            int limit = 100;
            int offset = 0;

            using (HttpClient client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(60);
                client.DefaultRequestHeaders.Add(
                    "Authorization",
                    "Bearer " + token
                );
                client.DefaultRequestHeaders.Add("Accept", "application/json");

                string channelJson = GetApiJson(
                    client,
                    "https://api.streamelements.com/kappa/v2/channels/me"
                );

                JObject channelData = JObject.Parse(channelJson);
                string channelId = (string)channelData["_id"];

                if (string.IsNullOrWhiteSpace(channelId))
                {
                    CPH.LogError("Could not find the StreamElements channel ID.");
                    return false;
                }

                CPH.LogInfo("Connected to the StreamElements channel.");

                while (true)
                {
                    string url =
                        "https://api.streamelements.com/kappa/v2/points/" +
                        Uri.EscapeDataString(channelId) +
                        "/watchtime?limit=" + limit +
                        "&offset=" + offset;

                    string pageJson = GetApiJson(client, url);
                    JObject page = JObject.Parse(pageJson);
                    JArray pageUsers = page["users"] as JArray;

                    if (pageUsers == null)
                    {
                        CPH.LogError("API response did not contain a users array.");
                        return false;
                    }

                    if (apiTotal < 0)
                    {
                        apiTotal = (int?)page["_total"] ?? pageUsers.Count;
                    }

                    foreach (JToken userToken in pageUsers)
                    {
                        JObject user = userToken as JObject;

                        if (user != null)
                        {
                            leaderboard.Add(user);
                        }
                    }

                    int received = pageUsers.Count;

                    if (received == 0)
                    {
                        break;
                    }

                    offset += received;

                    if (offset >= apiTotal || received < limit)
                    {
                        break;
                    }

                    if (offset >= 100000)
                    {
                        CPH.LogError("Pagination safety limit reached. Import stopped.");
                        return false;
                    }
                }
            }

            if (leaderboard.Count == 0)
            {
                CPH.LogError("StreamElements returned no leaderboard entries.");
                return false;
            }

            CPH.LogInfo(
                "Downloaded " + leaderboard.Count +
                " leaderboard entries. Total reported: " + apiTotal
            );

            Dictionary<string, List<JObject>> playersByUsername =
                new Dictionary<string, List<JObject>>(StringComparer.OrdinalIgnoreCase);

            foreach (JProperty property in players.Properties())
            {
                JObject player = property.Value as JObject;

                if (player == null || player["username"] == null)
                {
                    continue;
                }

                string username = ((string)player["username"]).Trim().TrimStart('@');

                if (string.IsNullOrWhiteSpace(username))
                {
                    continue;
                }

                List<JObject> matches;

                if (!playersByUsername.TryGetValue(username, out matches))
                {
                    matches = new List<JObject>();
                    playersByUsername.Add(username, matches);
                }

                matches.Add(player);
            }

            HashSet<string> processedUsernames =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int matchedUsers = 0;
            int unmatchedUsers = 0;
            int ambiguousUsers = 0;
            int invalidRows = 0;
            int duplicateRows = 0;
            int zeroWatchtimeRows = 0;

            long totalAddedSeconds = 0;
            double maxImportSeconds = maxHours * 3600.0;

            foreach (JObject leaderboardUser in leaderboard)
            {
                string username = (string)leaderboardUser["username"];
                JToken minutesToken = leaderboardUser["minutes"];

                if (string.IsNullOrWhiteSpace(username) || minutesToken == null)
                {
                    invalidRows++;
                    continue;
                }

                username = username.Trim().TrimStart('@');

                if (!processedUsernames.Add(username))
                {
                    duplicateRows++;
                    continue;
                }

                double minutes;

                if (!double.TryParse(
                    minutesToken.ToString(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out minutes
                ) || double.IsNaN(minutes) ||
                    double.IsInfinity(minutes) || minutes < 0)
                {
                    invalidRows++;
                    continue;
                }

                if (minutes == 0)
                {
                    zeroWatchtimeRows++;
                    continue;
                }

                List<JObject> matches;

                if (!playersByUsername.TryGetValue(username, out matches))
                {
                    unmatchedUsers++;
                    continue;
                }

                if (matches.Count != 1)
                {
                    ambiguousUsers++;
                    CPH.LogError("Skipped ambiguous username: " + username);
                    continue;
                }

                JObject player = matches[0];

                long existingSeconds = 0;
                JToken existingToken = player["watchtimeSeconds"];

                if (existingToken != null &&
                    !long.TryParse(
                        existingToken.ToString(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out existingSeconds
                    ))
                {
                    invalidRows++;
                    CPH.LogError("Invalid existing watchtimeSeconds for " + username);
                    continue;
                }

                long importedSeconds = (long)Math.Floor(
                    Math.Min(minutes * 60.0, maxImportSeconds)
                );

                if (importedSeconds <= 0 ||
                    existingSeconds > long.MaxValue - importedSeconds)
                {
                    invalidRows++;
                    continue;
                }

                long newTotalSeconds = existingSeconds + importedSeconds;

                matchedUsers++;
                totalAddedSeconds += importedSeconds;

                CPH.LogInfo(
                    (dryRun ? "DRY RUN MATCH: " : "IMPORT MATCH: ") +
                    username +
                    " | StreamElements: " + minutes + " minutes" +
                    " | Existing: " + existingSeconds + " seconds" +
                    " | Adding: " + importedSeconds + " seconds" +
                    " | New total: " + newTotalSeconds + " seconds"
                );

                if (!dryRun)
                {
                    player["watchtimeSeconds"] = newTotalSeconds;
                }
            }

            CPH.LogInfo("========== STREAM ELEMENTS IMPORT SUMMARY ==========");
            CPH.LogInfo("Mode: " + (dryRun ? "DRY RUN - NO CHANGES MADE" : "LIVE IMPORT"));
            CPH.LogInfo("Leaderboard entries: " + leaderboard.Count);
            CPH.LogInfo("Matched existing players: " + matchedUsers);
            CPH.LogInfo("Unmatched usernames: " + unmatchedUsers);
            CPH.LogInfo("Ambiguous usernames: " + ambiguousUsers);
            CPH.LogInfo("Invalid entries: " + invalidRows);
            CPH.LogInfo("Duplicate entries: " + duplicateRows);
            CPH.LogInfo("Zero-watchtime entries: " + zeroWatchtimeRows);

            CPH.LogInfo(
                "Total watchtime to add: " +
                totalAddedSeconds + " seconds (" +
                (totalAddedSeconds / 3600.0).ToString(
                    "0.00",
                    CultureInfo.InvariantCulture
                ) + " hours)"
            );

            CPH.LogInfo("====================================================");

            if (matchedUsers == 0)
            {
                CPH.LogError("No existing players matched. Import was not saved.");
                return false;
            }

            if (dryRun)
            {
                CPH.LogInfo("Dry run complete. players.json was NOT modified.");
                return true;
            }

            JObject marker = new JObject();
            marker["source"] = "StreamElements";
            marker["completedUtc"] = DateTime.UtcNow.ToString("o");
            marker["leaderboardUsers"] = apiTotal;
            marker["matchedUsers"] = matchedUsers;
            marker["totalAddedSeconds"] = totalAddedSeconds;
            marker["maxHoursPerViewer"] = maxHours;

            playersRoot["historicalWatchtimeImport"] = marker;

            string temporaryPath =
                playersPath + ".tmp-" + Guid.NewGuid().ToString("N");

            string backupPath =
                playersPath + ".pre-StreamElements-" +
                DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) +
                ".bak";

            File.WriteAllText(
                temporaryPath,
                playersRoot.ToString(Formatting.Indented),
                new UTF8Encoding(false)
            );

            JObject.Parse(File.ReadAllText(temporaryPath));

            File.Copy(playersPath, backupPath, false);

            try
            {
                File.Copy(temporaryPath, playersPath, true);
                JObject.Parse(File.ReadAllText(playersPath));
            }
            catch (Exception saveError)
            {
                try
                {
                    File.Copy(backupPath, playersPath, true);
                    CPH.LogInfo("Original players.json restored from backup.");
                }
                catch (Exception restoreError)
                {
                    CPH.LogError(
                        "CRITICAL: Restore failed. Original backup remains at: " +
                        backupPath + ". Error: " + restoreError.Message
                    );
                }

                throw new Exception("Could not safely save imported data: " + saveError.Message);
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch
                {
                    CPH.LogInfo("Temporary file cleanup was unsuccessful.");
                }
            }

            CPH.LogInfo("HISTORICAL WATCHTIME IMPORT COMPLETED SUCCESSFULLY.");
            CPH.LogInfo("Original backup: " + backupPath);

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError("StreamElements import error: " + ex.ToString());
            return false;
        }
    }

    private string GetApiJson(HttpClient client, string url)
    {
        using (HttpResponseMessage response =
            client.GetAsync(url).GetAwaiter().GetResult())
        {
            string body = response.Content.ReadAsStringAsync()
                .GetAwaiter().GetResult();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    "StreamElements API returned HTTP " +
                    (int)response.StatusCode + " " +
                    response.ReasonPhrase
                );
            }

            return body;
        }
    }
}
