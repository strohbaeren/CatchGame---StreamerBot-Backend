// Extracted from Streamer.bot 1.1.5 action: CatchGame - Register Follow
// Action ID: 30ce0179-c1d8-4d25-9a8b-575838d4d0eb
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            if (!CPH.TryGetArg("userId", out string userId) ||
                string.IsNullOrWhiteSpace(userId))
            {
                CPH.LogInfo("TwitchCatchGame: Follow user ID missing.");
                return false;
            }

            CPH.TryGetArg("userName", out string username);
            CPH.TryGetArg("user", out string displayName);

            if (string.IsNullOrWhiteSpace(username))
                username = displayName ?? userId;

            if (string.IsNullOrWhiteSpace(displayName))
                displayName = username;

            string documents = Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments
            );

            string path = Path.Combine(
                documents,
                "TwitchCatchGame",
                "Data",
                "players.json"
            );

            JObject root = JObject.Parse(File.ReadAllText(path));

            if (root["players"] == null)
                root["players"] = new JObject();

            JObject players = (JObject)root["players"];
            JObject player = (JObject)players[userId];

            DateTime now = DateTime.UtcNow;
            string nowText = now.ToString("o");

            if (player == null)
            {
                player = new JObject
                {
                    ["twitchUserId"] = userId,
                    ["username"] = username,
                    ["displayName"] = displayName,
                    ["firstSeenUtc"] = nowText,
                    ["watchtimeSeconds"] = 0,
                    ["followSeconds"] = 0,
                    ["isFollowing"] = true,
                    ["followStartedUtc"] = nowText,
                    ["followHistoryInitialized"] = true
                };

                players[userId] = player;
            }
            else
            {
                player["username"] = username;
                player["displayName"] = displayName;

                if (player["followSeconds"] == null)
                    player["followSeconds"] = 0;

                bool wasFollowing =
                    (bool?)player["isFollowing"] ?? false;

                bool historyInitialized = (bool?)player["followHistoryInitialized"] ?? false;
                if (!wasFollowing)
                {
                    // A real follow event gives us an exact new-session start.
                    player["followStartedUtc"] = nowText;
                    player["followHistoryInitialized"] = true;
                }
                else if (player["followStartedUtc"] == null)
                {
                    // Preserve pending historical backfill if this was already an
                    // active follower whose original start has not been resolved.
                    player["followStartedUtc"] = nowText;
                    player["followHistoryInitialized"] = historyInitialized;
                }

                player["isFollowing"] = true;
            }

            NormalizePlayer(player, userId, username, displayName);

            File.Copy(path, path + ".bak", true);
            File.WriteAllText(path, root.ToString());

            CPH.LogInfo(
                "TwitchCatchGame: Follow registered for " +
                username + " (" + userId + ")."
            );

            CPH.SetArgument("user", username);
            CPH.SetArgument("followLookupUserId", userId);

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "TwitchCatchGame: Follow registration error: " +
                ex.Message
            );

            return false;
        }
    }

    private void NormalizePlayer(JObject player, string userId, string username, string displayName)
    {
        if (player["twitchUserId"] == null) player["twitchUserId"] = userId;
        if (!string.IsNullOrWhiteSpace(username)) player["username"] = username;
        if (!string.IsNullOrWhiteSpace(displayName)) player["displayName"] = displayName;
        else if (player["displayName"] == null) player["displayName"] = username ?? userId;
        if (player["firstSeenUtc"] == null) player["firstSeenUtc"] = DateTime.UtcNow.ToString("o");
        if (player["watchtimeSeconds"] == null) player["watchtimeSeconds"] = 0;
        if (player["followSeconds"] == null) player["followSeconds"] = 0;
        if (player["isFollowing"] == null) player["isFollowing"] = false;
        if (player["followStartedUtc"] == null) player["followStartedUtc"] = JValue.CreateNull();
        if (player["followHistoryInitialized"] == null) player["followHistoryInitialized"] = false;
        if (player["isVip"] == null) player["isVip"] = false;
        if (player["isBroadcaster"] == null) player["isBroadcaster"] = false;
        if (player["badges"] == null) player["badges"] = new JArray();
        if (player["activeTrait"] == null) player["activeTrait"] = JValue.CreateNull();
        if (player["successfulCatches"] == null) player["successfulCatches"] = 0;
        if (player["collection"] == null) player["collection"] = new JArray();

        JObject sub = player["subscription"] as JObject;
        if (sub == null) { sub = new JObject(); player["subscription"] = sub; }
        if (sub["currentTier"] == null) sub["currentTier"] = 0;
        if (sub["lifetimeSeconds"] == null) sub["lifetimeSeconds"] = 0;
        if (sub["isSubscribed"] == null) sub["isSubscribed"] = false;

        JObject mod = player["moderator"] as JObject;
        if (mod == null) { mod = new JObject(); player["moderator"] = mod; }
        if (mod["isModerator"] == null) mod["isModerator"] = false;
        if (mod["moderatorSeconds"] == null) mod["moderatorSeconds"] = 0;
        if (mod["moderatorStartedUtc"] == null) mod["moderatorStartedUtc"] = JValue.CreateNull();
        if (mod["moderatorLastUpdatedUtc"] == null) mod["moderatorLastUpdatedUtc"] = JValue.CreateNull();
        if (mod["isHeadModerator"] == null) mod["isHeadModerator"] = false;
        if (mod["headModeratorSeconds"] == null) mod["headModeratorSeconds"] = 0;
        if (mod["headModeratorStartedUtc"] == null) mod["headModeratorStartedUtc"] = JValue.CreateNull();
        if (mod["headModeratorLastUpdatedUtc"] == null) mod["headModeratorLastUpdatedUtc"] = JValue.CreateNull();
    }
}
