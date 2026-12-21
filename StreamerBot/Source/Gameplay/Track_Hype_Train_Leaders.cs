// Extracted from Streamer.bot 1.1.5 action: CatchGame - Track Hype Train Leaders
// Action ID: 3ff4e434-afd8-4e73-a2ed-5117984b5394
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
        string path = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments
            ),
            "TwitchCatchGame",
            "Data",
            "players.json"
        );

        try
        {
            // Get both Hype Train winners.
            object bitsIdValue = null;
            object bitsLoginValue = null;
            object bitsDisplayValue = null;

            object subIdValue = null;
            object subLoginValue = null;
            object subDisplayValue = null;

            CPH.TryGetArg("top.bits.userId", out bitsIdValue);
            CPH.TryGetArg("top.bits.userName", out bitsLoginValue);
            CPH.TryGetArg("top.bits.user", out bitsDisplayValue);

            CPH.TryGetArg("top.subscription.userId", out subIdValue);
            CPH.TryGetArg("top.subscription.userName", out subLoginValue);
            CPH.TryGetArg("top.subscription.user", out subDisplayValue);

            string bitsId = Normalize(bitsIdValue);
            string bitsLogin = Normalize(bitsLoginValue);
            string bitsDisplay = Normalize(bitsDisplayValue);

            string subId = Normalize(subIdValue);
            string subLogin = Normalize(subLoginValue);
            string subDisplay = Normalize(subDisplayValue);

            if (string.IsNullOrWhiteSpace(bitsId) &&
                string.IsNullOrWhiteSpace(subId))
            {
                CPH.LogInfo(
                    "Hype Train tracking: No qualifying contributors found."
                );

                return true;
            }

            if (!File.Exists(path))
            {
                CPH.LogInfo(
                    "Hype Train tracking failed: players.json not found."
                );

                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;

            if (players == null)
            {
                CPH.LogInfo(
                    "Hype Train tracking failed: Player data missing."
                );

                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            bool changed = false;

            // Award the Bits contributor.
            if (!string.IsNullOrWhiteSpace(bitsId))
            {
                if (!AwardBadge(
                    players,
                    bitsId,
                    bitsLogin,
                    bitsDisplay,
                    now))
                {
                    return false;
                }

                JObject player = players[bitsId] as JObject;

                changed = changed ||
                    HasBadge(player, "hype_train_leader");

                CPH.LogInfo(
                    "Hype Train Bits contributor processed | " +
                    bitsLogin + " | ID: " + bitsId
                );
            }

            // Award the subscription contributor.
            if (!string.IsNullOrWhiteSpace(subId))
            {
                if (!AwardBadge(
                    players,
                    subId,
                    subLogin,
                    subDisplay,
                    now))
                {
                    return false;
                }

                JObject player = players[subId] as JObject;

                changed = changed ||
                    HasBadge(player, "hype_train_leader");

                CPH.LogInfo(
                    "Hype Train subscription contributor processed | " +
                    subLogin + " | ID: " + subId
                );
            }

            // Only write when a new badge was awarded.
            if (changed)
            {
                File.Copy(path, path + ".bak", true);
                File.WriteAllText(path, root.ToString());

                CPH.LogInfo(
                    "Hype Train Leader badge data saved."
                );
            }

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "Hype Train tracking error: " + ex.Message
            );

            return false;
        }
    }

    private string Normalize(object value)
    {
        return value == null
            ? ""
            : Convert.ToString(
                value,
                CultureInfo.InvariantCulture
              ).Trim();
    }

    private bool AwardBadge(
        JObject players,
        string userId,
        string username,
        string displayName,
        DateTimeOffset now
    )
    {
        userId = (userId ?? "").Trim();

        JObject player = players[userId] as JObject;

        if (player == null)
        {
            if (players[userId] != null)
            {
                CPH.LogInfo(
                    "Hype Train tracking failed: Invalid player record " +
                    userId
                );

                return false;
            }

            player = CreateDefaultPlayer(userId, now);
            players[userId] = player;
        }

        FillMissingDefaults(player, CreateDefaultPlayer(userId, now));

        player["twitchUserId"] = userId;

        if (!string.IsNullOrWhiteSpace(username))
            player["username"] = username;

        if (!string.IsNullOrWhiteSpace(displayName))
            player["displayName"] = displayName;

        JArray badges = player["badges"] as JArray;

        if (badges == null)
        {
            CPH.LogInfo(
                "Hype Train tracking failed: Invalid badges array for " +
                userId
            );

            return false;
        }

        if (HasBadge(player, "hype_train_leader"))
        {
            CPH.LogInfo(
                "Hype Train Leader badge already owned | " +
                username
            );

            return true;
        }

        badges.Add("hype_train_leader");

        CPH.LogInfo(
            "Hype Train Leader badge awarded | " +
            username + " | ID: " + userId
        );

        return true;
    }

    private bool HasBadge(JObject player, string badgeName)
    {
        JArray badges = player["badges"] as JArray;

        if (badges == null)
            return false;

        foreach (JToken badge in badges)
        {
            if (badge.Type == JTokenType.String &&
                string.Equals(
                    (string)badge,
                    badgeName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            JObject badgeObject = badge as JObject;

            if (badgeObject != null &&
                string.Equals(
                    (string)badgeObject["name"],
                    badgeName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private JObject CreateDefaultPlayer(
        string userId,
        DateTimeOffset now
    )
    {
        JObject player = new JObject();

        player["twitchUserId"] = userId;
        player["username"] = "";
        player["displayName"] = "";
        player["firstSeenUtc"] = now.ToString("o");

        player["watchtimeSeconds"] = 0;
        player["followSeconds"] = 0;
        player["isFollowing"] = false;
        player["followStartedUtc"] = JValue.CreateNull();
        player["followHistoryInitialized"] = false;

        JObject subscription = new JObject();
        subscription["currentTier"] = 0;
        subscription["lifetimeSeconds"] = 0;
        subscription["isSubscribed"] = false;

        player["subscription"] = subscription;

        JObject moderator = new JObject();
        moderator["isModerator"] = false;
        moderator["moderatorSeconds"] = 0;
        moderator["moderatorStartedUtc"] = JValue.CreateNull();
        moderator["moderatorLastUpdatedUtc"] = JValue.CreateNull();
        moderator["isHeadModerator"] = false;
        moderator["headModeratorSeconds"] = 0;
        moderator["headModeratorStartedUtc"] = JValue.CreateNull();
        moderator["headModeratorLastUpdatedUtc"] = JValue.CreateNull();

        player["moderator"] = moderator;

        player["isVip"] = false;
        player["isBroadcaster"] = false;
        player["badges"] = new JArray();
        player["activeTrait"] = JValue.CreateNull();
        player["successfulCatches"] = 0;
        player["collection"] = new JArray();

        return player;
    }

    private void FillMissingDefaults(
        JObject existing,
        JObject defaults
    )
    {
        foreach (JProperty property in defaults.Properties())
        {
            JToken current = existing[property.Name];

            JObject currentObject = current as JObject;
            JObject defaultObject = property.Value as JObject;

            if (current == null)
            {
                existing[property.Name] =
                    property.Value.DeepClone();
            }
            else if (currentObject != null &&
                     defaultObject != null)
            {
                FillMissingDefaults(
                    currentObject,
                    defaultObject
                );
            }
        }
    }
}