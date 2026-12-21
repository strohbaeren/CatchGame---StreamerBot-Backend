// Extracted from Streamer.bot 1.1.5 action: CatchGame - Sync Twitch Roles
// Action ID: 1836be26-9afe-4b52-aa45-73b3fb8674ec
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string HeadModeratorGroup =
        "CatchGame - Head Moderators";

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
            if (!File.Exists(path))
            {
                CPH.LogInfo("Role sync failed: players.json not found.");
                return false;
            }

            // Retrieve all current Twitch roles before changing the file.
            List<TwitchUserInfo> mods = CPH.TwitchGetMods();
            List<TwitchUserInfo> vips = CPH.TwitchGetVips();
            List<GroupUser> headUsers =
                CPH.UsersInGroup(HeadModeratorGroup);

            TwitchUserInfo broadcaster = CPH.TwitchGetBroadcaster();

            if (mods == null || vips == null ||
                headUsers == null || broadcaster == null)
            {
                CPH.LogInfo(
                    "Role sync failed: A Twitch role lookup returned no data."
                );
                return false;
            }

            string broadcasterId =
                (broadcaster.UserId ?? "").Trim();

            if (string.IsNullOrWhiteSpace(broadcasterId))
            {
                CPH.LogInfo("Role sync failed: Broadcaster ID missing.");
                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;

            if (players == null)
            {
                CPH.LogInfo("Role sync failed: Player data missing.");
                return false;
            }

            List<string> modIds = new List<string>();
            List<string> vipIds = new List<string>();
            List<string> headIds = new List<string>();

            // Import current moderators.
            foreach (TwitchUserInfo user in mods)
            {
                if (user == null)
                    continue;

                string id = (user.UserId ?? "").Trim();

                if (string.IsNullOrWhiteSpace(id))
                    continue;

                modIds.Add(id);

                GetOrCreatePlayer(
                    players,
                    id,
                    user.UserLogin,
                    user.UserName,
                    now
                );
            }

            // Import current VIPs.
            foreach (TwitchUserInfo user in vips)
            {
                if (user == null)
                    continue;

                string id = (user.UserId ?? "").Trim();

                if (string.IsNullOrWhiteSpace(id))
                    continue;

                vipIds.Add(id);

                GetOrCreatePlayer(
                    players,
                    id,
                    user.UserLogin,
                    user.UserName,
                    now
                );
            }

            // Import the dedicated head-moderator group.
            foreach (GroupUser user in headUsers)
            {
                if (user == null)
                    continue;

                if (!string.Equals(
                    (user.Type ?? "").Trim(),
                    "twitch",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string id = (user.Id ?? "").Trim();

                if (string.IsNullOrWhiteSpace(id))
                {
                    CPH.LogInfo(
                        "Role sync skipped a head moderator with no Twitch ID: " +
                        user.Login
                    );
                    continue;
                }

                headIds.Add(id);

                GetOrCreatePlayer(
                    players,
                    id,
                    user.Login,
                    user.Username,
                    now
                );
            }

            // Make sure the broadcaster has a player record.
            GetOrCreatePlayer(
                players,
                broadcasterId,
                broadcaster.UserLogin,
                broadcaster.UserName,
                now
            );

            // Reconcile every saved player's role status.
            List<JProperty> savedPlayers =
                new List<JProperty>();

            foreach (JProperty property in players.Properties())
                savedPlayers.Add(property);

            foreach (JProperty property in savedPlayers)
            {
                JObject player = property.Value as JObject;

                if (player == null)
                    continue;

                string id =
                    ((string)player["twitchUserId"] ??
                     property.Name).Trim();

                if (string.IsNullOrWhiteSpace(id))
                    continue;

                JObject moderator =
                    EnsureModeratorData(player);

                // Keep actual Twitch roles separate from cumulative tenure.
                bool shouldBeBroadcaster = string.Equals(
                    id,
                    broadcasterId,
                    StringComparison.OrdinalIgnoreCase
                );
                // TwitchGetMods may include the broadcaster. Keep the actual
                // Moderator role flag false for the broadcaster; tenure is
                // handled independently below.
                bool shouldBeMod = modIds.Contains(id) && !shouldBeBroadcaster;
                bool shouldBeHeadMod = headIds.Contains(id);

                moderator["isModerator"] = shouldBeMod;
                moderator["isHeadModerator"] = shouldBeHeadMod;

                // Higher ranks continue accumulating every lower role's tenure.
                bool moderatorTenureActive =
                    shouldBeMod || shouldBeHeadMod || shouldBeBroadcaster;
                bool headModeratorTenureActive =
                    shouldBeHeadMod || shouldBeBroadcaster;

                UpdateTenure(
                    moderator,
                    "moderatorTenureActive",
                    "moderatorSeconds",
                    "moderatorStartedUtc",
                    "moderatorLastUpdatedUtc",
                    moderatorTenureActive,
                    now
                );

                UpdateTenure(
                    moderator,
                    "headModeratorTenureActive",
                    "headModeratorSeconds",
                    "headModeratorStartedUtc",
                    "headModeratorLastUpdatedUtc",
                    headModeratorTenureActive,
                    now
                );

                UpdateTenure(
                    moderator,
                    "isBroadcaster",
                    "broadcasterSeconds",
                    "broadcasterStartedUtc",
                    "broadcasterLastUpdatedUtc",
                    shouldBeBroadcaster,
                    now
                );

                // Repair nested historical tenure: Broadcaster time is also
                // Head Moderator and Moderator time; Head Moderator time is
                // also Moderator time. Active session start dates are aligned
                // so the live portion is counted only once and at every lower tier.
                EnsureCumulativeTenure(moderator);

                player["isVip"] = vipIds.Contains(id);
                player["isBroadcaster"] = shouldBeBroadcaster;
            }

            // Back up the existing data before saving.
            File.Copy(path, path + ".bak", true);
            File.WriteAllText(path, root.ToString());

            CPH.LogInfo(
                "Role sync complete | " +
                "Moderators: " + modIds.Count +
                " | VIPs: " + vipIds.Count +
                " | Head moderators: " + headIds.Count +
                " | Broadcaster: " + broadcaster.UserName
            );

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Role sync error: " + ex.Message);
            return false;
        }
    }

    private JObject GetOrCreatePlayer(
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

        JObject sub = player["subscription"] as JObject;

        if (sub == null)
        {
            sub = new JObject();
            player["subscription"] = sub;
        }

        if (sub["currentTier"] == null)
            sub["currentTier"] = 0;

        if (sub["lifetimeSeconds"] == null)
            sub["lifetimeSeconds"] = 0;

        if (sub["isSubscribed"] == null)
            sub["isSubscribed"] = false;

        EnsureModeratorData(player);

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

    private JObject EnsureModeratorData(JObject player)
    {
        JObject moderator =
            player["moderator"] as JObject;

        if (moderator == null)
        {
            moderator = new JObject();
            player["moderator"] = moderator;
        }

        if (moderator["isModerator"] == null)
            moderator["isModerator"] = false;

        if (moderator["moderatorTenureActive"] == null)
            moderator["moderatorTenureActive"] = false;

        if (moderator["moderatorSeconds"] == null)
            moderator["moderatorSeconds"] = 0;

        if (moderator["moderatorStartedUtc"] == null)
            moderator["moderatorStartedUtc"] = JValue.CreateNull();

        if (moderator["moderatorLastUpdatedUtc"] == null)
            moderator["moderatorLastUpdatedUtc"] = JValue.CreateNull();

        if (moderator["isHeadModerator"] == null)
            moderator["isHeadModerator"] = false;

        if (moderator["headModeratorTenureActive"] == null)
            moderator["headModeratorTenureActive"] = false;

        if (moderator["headModeratorSeconds"] == null)
            moderator["headModeratorSeconds"] = 0;

        if (moderator["headModeratorStartedUtc"] == null)
            moderator["headModeratorStartedUtc"] = JValue.CreateNull();

        if (moderator["headModeratorLastUpdatedUtc"] == null)
            moderator["headModeratorLastUpdatedUtc"] = JValue.CreateNull();

        if (moderator["isBroadcaster"] == null)
            moderator["isBroadcaster"] = false;

        if (moderator["broadcasterSeconds"] == null)
            moderator["broadcasterSeconds"] = 0;

        if (moderator["broadcasterStartedUtc"] == null)
            moderator["broadcasterStartedUtc"] = JValue.CreateNull();

        if (moderator["broadcasterLastUpdatedUtc"] == null)
            moderator["broadcasterLastUpdatedUtc"] = JValue.CreateNull();

        return moderator;
    }

    private void EnsureCumulativeTenure(JObject data)
    {
        long moderatorSeconds = Math.Max(0L, (long?)data["moderatorSeconds"] ?? 0L);
        long headSeconds = Math.Max(0L, (long?)data["headModeratorSeconds"] ?? 0L);
        long broadcasterSeconds = Math.Max(0L, (long?)data["broadcasterSeconds"] ?? 0L);

        headSeconds = Math.Max(headSeconds, broadcasterSeconds);
        moderatorSeconds = Math.Max(moderatorSeconds, headSeconds);

        data["moderatorSeconds"] = moderatorSeconds;
        data["headModeratorSeconds"] = headSeconds;

        bool broadcasterActive = (bool?)data["isBroadcaster"] ?? false;
        bool headActive = ((bool?)data["headModeratorTenureActive"] ?? false) || broadcasterActive;
        bool moderatorActive = ((bool?)data["moderatorTenureActive"] ?? false) ||
            ((bool?)data["isModerator"] ?? false) || headActive;

        data["headModeratorTenureActive"] = headActive;
        data["moderatorTenureActive"] = moderatorActive;

        if (broadcasterActive)
            AlignEarlierStart(data, "headModeratorStartedUtc", "broadcasterStartedUtc");
        if (headActive)
            AlignEarlierStart(data, "moderatorStartedUtc", "headModeratorStartedUtc");
    }

    private void AlignEarlierStart(JObject data, string primaryField, string lowerField)
    {
        string primaryText = (string)data[primaryField];
        string lowerText = (string)data[lowerField];
        DateTimeOffset primary = DateTimeOffset.MinValue;
        DateTimeOffset lower = DateTimeOffset.MinValue;

        bool hasPrimary = !string.IsNullOrWhiteSpace(primaryText) &&
            DateTimeOffset.TryParse(primaryText, out primary);
        bool hasLower = !string.IsNullOrWhiteSpace(lowerText) &&
            DateTimeOffset.TryParse(lowerText, out lower);

        if (!hasPrimary && hasLower)
            data[primaryField] = lower.ToString("o");
        else if (hasPrimary && hasLower && lower < primary)
            data[primaryField] = lower.ToString("o");
    }

    private void UpdateTenure(
        JObject data,
        string activeField,
        string secondsField,
        string startedField,
        string updatedField,
        bool active,
        DateTimeOffset now
    )
    {
        bool wasActive = (bool?)data[activeField] ?? false;
        string startedText = (string)data[startedField];

        if (wasActive == active)
        {
            if (active && string.IsNullOrWhiteSpace(startedText))
            {
                data[startedField] = now.ToString("o");
                data[updatedField] = now.ToString("o");
            }

            return;
        }

        if (active)
        {
            data[activeField] = true;
            data[startedField] = now.ToString("o");
        }
        else
        {
            long previousSeconds =
                (long?)data[secondsField] ?? 0;

            long elapsedSeconds =
                GetElapsedSeconds(startedText, now);

            data[secondsField] =
                previousSeconds + elapsedSeconds;

            data[activeField] = false;
            data[startedField] = JValue.CreateNull();
        }

        data[updatedField] = now.ToString("o");
    }

    private long GetElapsedSeconds(
        string startedText,
        DateTimeOffset now
    )
    {
        if (string.IsNullOrWhiteSpace(startedText))
            return 0;

        DateTimeOffset started;

        if (!DateTimeOffset.TryParse(
            startedText,
            out started))
        {
            return 0;
        }

        long elapsed =
            (long)(now - started.ToUniversalTime()).TotalSeconds;

        return elapsed > 0 ? elapsed : 0;
    }
}