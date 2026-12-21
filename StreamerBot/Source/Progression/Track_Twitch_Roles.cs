// Extracted from Streamer.bot 1.1.5 action: CatchGame - Track Twitch Roles
// Action ID: 1b81e0af-79ea-4b4d-aa11-cdb52cc29612
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string HeadModeratorGroup = "CatchGame - Head Moderators";
    public bool Execute()
    {
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TwitchCatchGame", "Data", "players.json");
        try
        {
            if (!File.Exists(path))
            {
                CPH.LogInfo("Role tracking failed: players.json not found.");
                return false;
            }

            string eventName = CPH.GetEventType().ToString();
            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("Role tracking failed: Player data missing.");
                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            int updates = 0;
            // Twitch moderator changes
            if (eventName == "TwitchModeratorAdded" || eventName == "TwitchModeratorRemoved")
            {
                string userId, username, displayName;
                ReadTwitchUser(out userId, out username, out displayName);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    CPH.LogInfo("Role tracking failed: Missing Twitch user ID.");
                    return false;
                }

                JObject player = GetOrCreatePlayer(players, userId, username, displayName, now);
                bool active = eventName == "TwitchModeratorAdded";
                UpdateTenure(player["moderator"] as JObject, "isModerator", "moderatorSeconds", "moderatorStartedUtc", "moderatorLastUpdatedUtc", active, now);
                updates++;
                CPH.LogInfo("Moderator status updated | " + username + " | Active: " + active);
            }
            // Twitch VIP changes
            else if (eventName == "TwitchVipAdded" || eventName == "TwitchVipRemoved")
            {
                string userId, username, displayName;
                ReadTwitchUser(out userId, out username, out displayName);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    CPH.LogInfo("VIP tracking failed: Missing Twitch user ID.");
                    return false;
                }

                JObject player = GetOrCreatePlayer(players, userId, username, displayName, now);
                bool active = eventName == "TwitchVipAdded";
                player["isVip"] = active;
                updates++;
                CPH.LogInfo("VIP status updated | " + username + " | Active: " + active);
            }
            // Head moderator group changes
            else if (eventName == "GroupUsersAdded" || eventName == "GroupUsersRemoved")
            {
                string groupName = "";
                string countText = "";
                CPH.TryGetArg("group.name", out groupName);
                CPH.TryGetArg("group.user.count", out countText);
                if (groupName != HeadModeratorGroup)
                {
                    CPH.LogInfo("Role tracking ignored an unrelated group.");
                    return true;
                }

                int count = 0;
                int.TryParse(countText, out count);
                bool active = eventName == "GroupUsersAdded";
                for (int i = 0; i < count; i++)
                {
                    string prefix = "group.user" + i + ".";
                    string userId = "";
                    string username = "";
                    string displayName = "";
                    string userType = "";
                    CPH.TryGetArg(prefix + "userId", out userId);
                    CPH.TryGetArg(prefix + "userName", out username);
                    CPH.TryGetArg(prefix + "user", out displayName);
                    CPH.TryGetArg(prefix + "userType", out userType);
                    userId = (userId ?? "").Trim();
                    // Only track Twitch group members.
                    if (string.IsNullOrWhiteSpace(userId) || !string.Equals((userType ?? "").Trim(), "twitch", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    JObject player = GetOrCreatePlayer(players, userId, username, displayName, now);
                    UpdateTenure(player["moderator"] as JObject, "isHeadModerator", "headModeratorSeconds", "headModeratorStartedUtc", "headModeratorLastUpdatedUtc", active, now);
                    updates++;
                    CPH.LogInfo("Head moderator status updated | " + username + " | Active: " + active);
                }
            }
            // Twitch Modiversary historical tenure
            else if (eventName == "TwitchModiversary")
            {
                string userId, username, displayName;
                string monthsText = "";
                ReadTwitchUser(out userId, out username, out displayName);
                CPH.TryGetArg("months", out monthsText);
                int months = 0;
                int.TryParse(monthsText, out months);
                if (string.IsNullOrWhiteSpace(userId) || months <= 0)
                {
                    CPH.LogInfo("Modiversary ignored: Missing user ID or months.");
                    return false;
                }

                JObject player = GetOrCreatePlayer(players, userId, username, displayName, now);
                JObject mod = player["moderator"] as JObject;
                // A Modiversary means this person is currently a moderator.
                UpdateTenure(mod, "isModerator", "moderatorSeconds", "moderatorStartedUtc", "moderatorLastUpdatedUtc", true, now);
                long reportedSeconds = (long)(months * 30.436875 * 24 * 60 * 60);
                string startText = (string)mod["moderatorStartedUtc"];
                long currentSessionSeconds = GetElapsedSeconds(startText, now);
                long historicalSeconds = reportedSeconds - currentSessionSeconds;
                if (historicalSeconds < 0)
                    historicalSeconds = 0;
                long recordedSeconds = (long? )mod["moderatorSeconds"] ?? 0;
                if (historicalSeconds > recordedSeconds)
                {
                    mod["moderatorSeconds"] = historicalSeconds;
                }

                mod["moderatorLastUpdatedUtc"] = now.ToString("o");
                updates++;
                CPH.LogInfo("Modiversary processed | " + username + " | Reported months: " + months);
            }
            else
            {
                CPH.LogInfo("Role tracking ignored event: " + eventName);
                return false;
            }

            if (updates == 0)
                return true;
            File.Copy(path, path + ".bak", true);
            File.WriteAllText(path, root.ToString());
            CPH.LogInfo("Role tracking saved | Updated records: " + updates);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Role tracking error: " + ex.Message);
            return false;
        }
    }

    private void ReadTwitchUser(out string userId, out string username, out string displayName)
    {
        userId = "";
        username = "";
        displayName = "";
        CPH.TryGetArg("userId", out userId);
        CPH.TryGetArg("userLogin", out username);
        CPH.TryGetArg("userName", out displayName);
        userId = (userId ?? "").Trim();
        username = (username ?? "").Trim();
        displayName = (displayName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(username))
            username = displayName;
    }

    private JObject GetOrCreatePlayer(JObject players, string userId, string username, string displayName, DateTimeOffset now)
    {
        userId = (userId ?? "").Trim();
        JObject player = players[userId] as JObject;
        if (player == null)
        {
            player = new JObject();
            players[userId] = player;
        }

        if (player["twitchUserId"] == null)
            player["twitchUserId"] = userId;
        if (!string.IsNullOrWhiteSpace(username))
            player["username"] = username;
        if (!string.IsNullOrWhiteSpace(displayName))
            player["displayName"] = displayName;
        if (player["firstSeenUtc"] == null)
            player["firstSeenUtc"] = now.ToString("o");
        if (player["watchtimeSeconds"] == null)
            player["watchtimeSeconds"] = 0;
        if (player["followSeconds"] == null)
            player["followSeconds"] = 0;
        if (player["isFollowing"] == null)
            player["isFollowing"] = false;
        if (player["followStartedUtc"] == null)
            player["followStartedUtc"] = JValue.CreateNull();
        if (player["followHistoryInitialized"] == null)
            player["followHistoryInitialized"] = false;
        if (player["subscription"] == null)
            player["subscription"] = new JObject();
        JObject sub = player["subscription"] as JObject;
        if (sub["currentTier"] == null)
            sub["currentTier"] = 0;
        if (sub["lifetimeSeconds"] == null)
            sub["lifetimeSeconds"] = 0;
        if (sub["isSubscribed"] == null)
            sub["isSubscribed"] = false;
        if (sub["moderatorPlaceholder"] != null)
            sub.Remove("moderatorPlaceholder");
        if (player["moderator"] == null)
            player["moderator"] = new JObject();
        JObject mod = player["moderator"] as JObject;
        if (mod["isModerator"] == null)
            mod["isModerator"] = false;
        if (mod["moderatorSeconds"] == null)
            mod["moderatorSeconds"] = 0;
        if (mod["moderatorStartedUtc"] == null)
            mod["moderatorStartedUtc"] = JValue.CreateNull();
        if (mod["moderatorLastUpdatedUtc"] == null)
            mod["moderatorLastUpdatedUtc"] = JValue.CreateNull();
        if (mod["isHeadModerator"] == null)
            mod["isHeadModerator"] = false;
        if (mod["headModeratorSeconds"] == null)
            mod["headModeratorSeconds"] = 0;
        if (mod["headModeratorStartedUtc"] == null)
            mod["headModeratorStartedUtc"] = JValue.CreateNull();
        if (mod["headModeratorLastUpdatedUtc"] == null)
            mod["headModeratorLastUpdatedUtc"] = JValue.CreateNull();
        if (player["isVip"] == null)
            player["isVip"] = false;
        if (player["isBroadcaster"] == null)
            player["isBroadcaster"] = false;
        if (player["badges"] == null)
            player["badges"] = new JArray();
        if (player["activeTrait"] == null)
            player["activeTrait"] = JValue.CreateNull();
        if (player["successfulCatches"] == null)
            player["successfulCatches"] = 0;
        if (player["collection"] == null)
            player["collection"] = new JArray();
        return player;
    }

    private void UpdateTenure(JObject data, string activeField, string secondsField, string startedField, string updatedField, bool active, DateTimeOffset now)
    {
        bool wasActive = (bool? )data[activeField] ?? false;
        string startedText = (string)data[startedField];
        if (wasActive == active)
        {
            // Repair a missing start time without resetting existing tenure.
            if (active && string.IsNullOrWhiteSpace(startedText))
                data[startedField] = now.ToString("o");
            return;
        }

        if (active)
        {
            data[activeField] = true;
            data[startedField] = now.ToString("o");
        }
        else
        {
            long previousSeconds = (long? )data[secondsField] ?? 0;
            long elapsedSeconds = GetElapsedSeconds(startedText, now);
            data[secondsField] = previousSeconds + elapsedSeconds;
            data[activeField] = false;
            data[startedField] = JValue.CreateNull();
        }

        data[updatedField] = now.ToString("o");
    }

    private long GetElapsedSeconds(string startedText, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(startedText))
            return 0;
        DateTimeOffset started;
        bool valid = DateTimeOffset.TryParse(startedText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out started);
        if (!valid)
            return 0;
        long elapsed = (long)(now - started.ToUniversalTime()).TotalSeconds;
        return elapsed > 0 ? elapsed : 0;
    }
}