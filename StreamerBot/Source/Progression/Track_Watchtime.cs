// Extracted from Streamer.bot 1.1.5 action: CatchGame - Track Watchtime
// Action ID: 6ab0a948-29bd-418a-b78d-d5a39b88d466
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            if (!CPH.TryGetArg(
                "users",
                out List<Dictionary<string, object>> users
            ))
            {
                CPH.LogInfo("TwitchCatchGame: Viewer list missing.");
                return false;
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

            JObject root = JObject.Parse(File.ReadAllText(path));

            if (root["players"] == null)
                root["players"] = new JObject();

            JObject players = (JObject)root["players"];

            int tracked = 0;
            int created = 0;
            DateTimeOffset now = DateTimeOffset.UtcNow;
            DateTimeOffset previousSample;
            string previousSampleText = (string)root["watchtimeLastSampleUtc"];
            double elapsedSeconds = 60.0; // safe first-sample fallback for legacy data
            if (DateTimeOffset.TryParse(previousSampleText, out previousSample))
            {
                elapsedSeconds = (now - previousSample.ToUniversalTime()).TotalSeconds;
                if (elapsedSeconds < 0.0) elapsedSeconds = 0.0;
                // Never award a long offline gap as live watchtime. Ten minutes also
                // comfortably covers the configured 180-second Present Viewers interval.
                if (elapsedSeconds > 600.0) elapsedSeconds = 600.0;
            }
            long elapsedWholeSeconds = (long)Math.Floor(elapsedSeconds);
            root["watchtimeLastSampleUtc"] = now.ToString("o");

            foreach (var user in users)
            {
                string id = user.ContainsKey("id")
                    ? user["id"]?.ToString() : null;

                string username = user.ContainsKey("userName")
                    ? user["userName"]?.ToString() : null;

                string display = user.ContainsKey("display")
                    ? user["display"]?.ToString() : username;

                if (string.IsNullOrWhiteSpace(id))
                    continue;

                if (string.IsNullOrWhiteSpace(username))
                    username = display;

                if (string.IsNullOrWhiteSpace(username))
                    username = id;

                JObject player = (JObject)players[id];

                if (player == null)
                {
                    player = new JObject
                    {
                        ["twitchUserId"] = id,
                        ["username"] = username,
                        ["displayName"] = display ?? username,
                        ["firstSeenUtc"] = DateTime.UtcNow.ToString("o"),
                        ["watchtimeSeconds"] = 0,
                        ["followSeconds"] = 0,
                        ["isFollowing"] = false,
                        ["subscription"] = new JObject
                        {
                            ["currentTier"] = 0,
                            ["lifetimeSeconds"] = 0
                        },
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

                    players[id] = player;
                    created++;
                }
                else
                {
                    player["username"] = username;
                    player["displayName"] = display ?? username;
                }

                NormalizePlayer(player, id, username, display);

                long currentSeconds =
                    (long?)player["watchtimeSeconds"] ?? 0;

                if (elapsedWholeSeconds > 0 && currentSeconds <= long.MaxValue - elapsedWholeSeconds)
                    player["watchtimeSeconds"] = currentSeconds + elapsedWholeSeconds;

                tracked++;
            }

            File.Copy(path, path + ".bak", true);
            File.WriteAllText(path, root.ToString());

            CPH.LogInfo(
                "TwitchCatchGame: Watchtime updated. " +
                "Viewers tracked: " + tracked +
                " | New players: " + created +
                " | Elapsed seconds awarded: " + elapsedWholeSeconds
            );

            // Periodic snapshots let viewers who join later receive the latest
            // state; PubSub itself does not replay messages to new subscribers.
            CPH.RunAction("CatchGame - Publish Snapshot", true);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "TwitchCatchGame: Watchtime tracking error: " +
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
