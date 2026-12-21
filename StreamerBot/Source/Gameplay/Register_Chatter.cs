// Extracted from Streamer.bot 1.1.5 action: CatchGame - Register Chatter
// Action ID: f455c948-50bc-41de-aedc-523205566aa6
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
            if (!CPH.TryGetArg("userId", out string userId) || string.IsNullOrWhiteSpace(userId))
            {
                CPH.LogInfo("TwitchCatchGame: Missing Twitch user ID.");
                return false;
            }
            if (!CPH.TryGetArg("userName", out string username) || string.IsNullOrWhiteSpace(username))
            {
                CPH.LogInfo("TwitchCatchGame: Missing Twitch username.");
                return false;
            }
            if (!CPH.TryGetArg("user", out string displayName) || string.IsNullOrWhiteSpace(displayName))
                displayName = username;

            string dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TwitchCatchGame", "Data");
            string path = Path.Combine(dataFolder, "players.json");
            if (!File.Exists(path))
            {
                CPH.LogInfo("TwitchCatchGame: players.json was not found. Run CatchGame - Setup Player Data first.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("TwitchCatchGame: players object is missing or invalid.");
                return false;
            }

            JObject player = players[userId] as JObject;
            bool isNewPlayer = player == null;
            string originalPlayerJson = isNewPlayer ? null : player.ToString(Newtonsoft.Json.Formatting.None);

            if (isNewPlayer)
            {
                player = new JObject
                {
                    ["twitchUserId"] = userId,
                    ["username"] = username,
                    ["displayName"] = displayName,
                    ["firstSeenUtc"] = DateTime.UtcNow.ToString("o"),
                    ["watchtimeSeconds"] = 0,
                    ["followSeconds"] = 0,
                    ["isFollowing"] = false,
                    ["subscription"] = new JObject { ["currentTier"] = 0, ["lifetimeSeconds"] = 0 },
                    ["moderator"] = new JObject
                    {
                        ["isModerator"] = false,
                        ["moderatorSeconds"] = 0,
                        ["isHeadModerator"] = false,
                        ["headModeratorSeconds"] = 0
                    },
                    ["badges"] = new JArray(),
                    ["activeTrait"] = null,
                    ["successfulCatches"] = 0,
                    ["collection"] = new JArray()
                };
                players[userId] = player;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(username)) player["username"] = username;
                if (!string.IsNullOrWhiteSpace(displayName)) player["displayName"] = displayName;
            }

            NormalizePlayer(player, userId, username, displayName);
            bool changed = isNewPlayer || !string.Equals(
                originalPlayerJson,
                player.ToString(Newtonsoft.Json.Formatting.None),
                StringComparison.Ordinal
            );

            if (changed)
            {
                File.Copy(path, path + ".bak", true);
                File.WriteAllText(path, root.ToString());
                CPH.LogInfo("TwitchCatchGame: " + (isNewPlayer ? "Registered new player: " : "Updated player profile: ") + displayName + " (ID: " + userId + ")");
            }
            else
            {
                CPH.LogInfo("TwitchCatchGame: Existing player unchanged: " + displayName + ". No players.json write was needed.");
            }
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("TwitchCatchGame: Registration error: " + ex.Message);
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
