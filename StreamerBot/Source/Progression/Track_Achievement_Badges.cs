// Extracted from Streamer.bot 1.1.5 action: CatchGame - Track Achievement Badges
// Action ID: 19519b05-e588-4010-8e64-676ccdc8006a
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
            string userId = "";
            string username = "";
            string displayName = "";

            CPH.TryGetArg("userId", out userId);
            CPH.TryGetArg("userName", out username);
            CPH.TryGetArg("user", out displayName);

            userId = (userId ?? "").Trim();
            username = (username ?? "").Trim();
            displayName = (displayName ?? "").Trim();

            if (string.IsNullOrWhiteSpace(userId))
                return true;

            // Twitch chat messages include the user's live subscription snapshot.
            // These values are read independently from the chat badge collection.
            bool chatIsSubscribed = false;
            bool hasSubscriptionState = TryGetBoolArgument(
                "isSubscribed", out chatIsSubscribed
            );
            if (!hasSubscriptionState)
            {
                hasSubscriptionState = TryGetBoolArgument(
                    "subscribed", out chatIsSubscribed
                );
            }

            string tierText = "";
            bool hasTierArgument = TryGetStringArgument(
                "subscriptionTier", out tierText
            );
            int chatTier = NormalizeTier(tierText);

            int reportedMonths = 0;
            bool hasMonthsArgument = TryGetIntArgument(
                "monthsSubscribed", out reportedMonths
            );

            object badgeObject = null;
            bool badgeArgumentPresent = CPH.TryGetArg("badges", out badgeObject);
            bool hasBadgeSnapshot = badgeArgumentPresent && badgeObject != null &&
                !(badgeObject is string) && (badgeObject is IEnumerable);
            IEnumerable badges = hasBadgeSnapshot ? (IEnumerable)badgeObject : null;

            bool isFounder = false;
            Dictionary<string, int> currentRanks =
                new Dictionary<string, int>();
            Dictionary<string, string> badgeNames =
                new Dictionary<string, string>();

            if (hasBadgeSnapshot)
            {
                foreach (object badge in badges)
                {
                    if (badge == null)
                        continue;

                    string name = GetProperty(badge, "Name");
                    string version = GetProperty(badge, "Version");
                    name = (name ?? "").Trim().ToLowerInvariant();

                    if (name == "founder")
                    {
                        isFounder = true;
                        continue;
                    }

                    string category = "";
                    if (name == "bits-leader")
                        category = "top_bits_cheerer";
                    else if (name == "clips-leader")
                        category = "top_clipper";
                    else if (name == "sub-gift-leader")
                        category = "top_sub_gifter";

                    if (string.IsNullOrWhiteSpace(category))
                        continue;

                    int rank = 0;
                    if (!int.TryParse(version, out rank))
                        continue;
                    if (rank < 1 || rank > 3)
                        continue;

                    currentRanks[category] = rank;
                    badgeNames[category] = name;
                }
            }

            if (!File.Exists(path))
            {
                CPH.LogInfo("Chat tracking failed: players.json not found.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;
            if (players == null)
                return false;

            JObject player = players[userId] as JObject;
            JObject existingSubscription = player == null
                ? null
                : player["subscription"] as JObject;

            bool existingIsSubscribed = existingSubscription == null
                ? false
                : (bool?)existingSubscription["isSubscribed"] ?? false;
            // A regular non-subscriber with zero months should not get a new player
            // record just because they sent a chat message. Only positive subscription
            // state or a positive cumulative-month report is useful historical data.
            // A negative/false chat snapshot is NOT authoritative for expiry: ordinary
            // chat metadata can be absent or stale. Check Sub Status and real sub events
            // are responsible for changing isSubscribed/currentTier to inactive/zero.
            bool hasSubscriptionSnapshot =
                (hasSubscriptionState && chatIsSubscribed) ||
                (hasMonthsArgument && reportedMonths > 0);

            JObject slots = root["leaderboardSlots"] as JObject;
            if (root["leaderboardSlots"] != null && slots == null)
            {
                CPH.LogInfo("Badge tracking failed: Invalid leaderboard slots.");
                return false;
            }

            // Find any leaderboard positions previously attributed to this user.
            List<string> ownedSlots = new List<string>();
            if (hasBadgeSnapshot && slots != null)
            {
                foreach (JProperty slot in slots.Properties())
                {
                    if (string.Equals(
                        (string)slot.Value,
                        userId,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        ownedSlots.Add(slot.Name);
                    }
                }
            }

            List<string> desiredSlots = new List<string>();
            foreach (KeyValuePair<string, int> entry in currentRanks)
            {
                desiredSlots.Add(
                    badgeNames[entry.Key] + ":" + entry.Value
                );
            }

            // Ignore ordinary chat messages when there is nothing to update.
            if (!isFounder && currentRanks.Count == 0 &&
                player == null && ownedSlots.Count == 0 &&
                !hasSubscriptionSnapshot)
            {
                return true;
            }

            if (player == null)
            {
                player = new JObject();
                players[userId] = player;
            }

            FillMissingDefaults(player, CreateDefaultPlayer(userId));
            player["twitchUserId"] = userId;

            if (!string.IsNullOrWhiteSpace(username))
                player["username"] = username;
            if (!string.IsNullOrWhiteSpace(displayName))
                player["displayName"] = displayName;

            bool changed = false;
            DateTimeOffset now = DateTimeOffset.UtcNow;

            // Import existing Twitch subscription tenure without adding it on every
            // chat message. monthsSubscribed is cumulative; use max(saved, reported).
            if (hasSubscriptionSnapshot)
            {
                JObject subscription = player["subscription"] as JObject;
                if (subscription == null)
                {
                    subscription = new JObject();
                    player["subscription"] = subscription;
                }

                if (subscription["currentTier"] == null)
                    subscription["currentTier"] = 0;
                if (subscription["lifetimeSeconds"] == null)
                    subscription["lifetimeSeconds"] = 0;
                if (subscription["isSubscribed"] == null)
                    subscription["isSubscribed"] = false;

                bool subscriptionChanged = false;

                // Positive chat snapshots may confirm/refresh a current subscription.
                // False snapshots are intentionally ignored here; only authoritative
                // subscription events or paid-through expiry checks may deactivate it.
                if (hasSubscriptionState && chatIsSubscribed)
                {
                    bool savedSubscribed =
                        (bool?)subscription["isSubscribed"] ?? false;
                    if (!savedSubscribed)
                    {
                        subscription["isSubscribed"] = true;
                        subscriptionChanged = true;
                    }

                    if (chatTier >= 1 && chatTier <= 3)
                    {
                        int savedTier = (int?)subscription["currentTier"] ?? 0;
                        if (savedTier != chatTier)
                        {
                            subscription["currentTier"] = chatTier;
                            subscriptionChanged = true;
                        }
                    }
                }

                if (hasMonthsArgument && reportedMonths > 0)
                {
                    long savedLifetimeSeconds =
                        (long?)subscription["lifetimeSeconds"] ?? 0;

                    // Match the historical-month estimate already used by Update Sub.
                    long estimatedLifetimeSeconds = (long)(
                        reportedMonths * 30.436875 * 24.0 * 60.0 * 60.0
                    );

                    if (estimatedLifetimeSeconds > savedLifetimeSeconds)
                    {
                        subscription["lifetimeSeconds"] =
                            estimatedLifetimeSeconds;
                        subscriptionChanged = true;

                        // Prevent an old lastUpdatedUtc from re-accruing time that is
                        // already represented by this historical monthsSubscribed value.
                        bool activeAtSnapshot =
                            (bool?)subscription["isSubscribed"] ?? existingIsSubscribed;
                        if (activeAtSnapshot)
                            subscription["lastUpdatedUtc"] = now.ToString("o");
                    }
                }

                if (subscriptionChanged)
                {
                    changed = true;
                    CPH.LogInfo(
                        "Subscription chat sync | " +
                        (string.IsNullOrWhiteSpace(username) ? displayName : username) +
                        " | Active: " +
                        ((bool?)subscription["isSubscribed"] ?? false) +
                        " | Tier: " +
                        ((int?)subscription["currentTier"] ?? 0) +
                        " | Reported months: " +
                        (hasMonthsArgument ? reportedMonths.ToString() : "not provided") +
                        " | Lifetime seconds: " +
                        ((long?)subscription["lifetimeSeconds"] ?? 0)
                    );
                }
            }

            JArray permanentBadges = player["badges"] as JArray;
            if (permanentBadges == null)
            {
                CPH.LogInfo("Badge tracking failed: Invalid badges array.");
                return false;
            }

            // Founder is a permanent achievement.
            if (isFounder && !HasBadge(permanentBadges, "founder"))
            {
                permanentBadges.Add("founder");
                changed = true;
                CPH.LogInfo("Founder badge awarded | " + username);
            }

            if (hasBadgeSnapshot)
            {
                // Create the global leaderboard slot registry when needed.
                if (slots == null &&
                    (currentRanks.Count > 0 || ownedSlots.Count > 0))
                {
                    slots = new JObject();
                    root["leaderboardSlots"] = slots;
                    changed = true;
                }

                // Remove positions this user no longer displays.
                foreach (string slotKey in ownedSlots)
                {
                    if (!desiredSlots.Contains(slotKey))
                    {
                        slots.Remove(slotKey);
                        changed = true;
                    }
                }

                // Claim currently observed positions.
                foreach (KeyValuePair<string, int> entry in currentRanks)
                {
                    string category = entry.Key;
                    int rank = entry.Value;
                    string slotKey = badgeNames[category] + ":" + rank;
                    string previousOwner = (string)slots[slotKey];

                    if (!string.IsNullOrWhiteSpace(previousOwner) &&
                        !string.Equals(previousOwner, userId,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        JObject previousPlayer = players[previousOwner] as JObject;
                        if (previousPlayer != null)
                        {
                            JObject previousBadges =
                                previousPlayer["leaderboardBadges"] as JObject;
                            if (previousBadges != null &&
                                (int?)previousBadges[category] == rank)
                            {
                                previousBadges.Remove(category);
                                previousPlayer["leaderboardBadgesUpdatedUtc"] =
                                    DateTimeOffset.UtcNow.ToString("o");
                                changed = true;
                            }
                        }
                    }

                    if (!string.Equals(previousOwner, userId,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        slots[slotKey] = userId;
                        changed = true;
                    }
                }

                // Save the user's latest observed leaderboard positions.
                JObject newRanks = new JObject();
                foreach (KeyValuePair<string, int> entry in currentRanks)
                    newRanks[entry.Key] = entry.Value;

                if (!JToken.DeepEquals(player["leaderboardBadges"], newRanks))
                {
                    player["leaderboardBadges"] = newRanks;
                    player["leaderboardBadgesUpdatedUtc"] =
                        DateTimeOffset.UtcNow.ToString("o");
                    changed = true;
                }

            }

            if (changed)
            {
                File.Copy(path, path + ".bak", true);
                File.WriteAllText(path, root.ToString());

                CPH.LogInfo(
                    "Chat profile data saved | " +
                    username +
                    " | Founder: " + isFounder +
                    " | Leaderboard badges: " + currentRanks.Count
                );
            }

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Chat profile tracking error: " + ex.Message);
            return false;
        }
    }

    private bool TryGetBoolArgument(string name, out bool value)
    {
        value = false;
        object raw = null;
        if (!CPH.TryGetArg(name, out raw) || raw == null)
            return false;

        if (raw is bool)
        {
            value = (bool)raw;
            return true;
        }

        return bool.TryParse(
            Convert.ToString(raw, CultureInfo.InvariantCulture),
            out value
        );
    }

    private bool TryGetStringArgument(string name, out string value)
    {
        value = "";
        object raw = null;
        if (!CPH.TryGetArg(name, out raw) || raw == null)
            return false;

        value = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "";
        return !string.IsNullOrWhiteSpace(value);
    }

    private bool TryGetIntArgument(string name, out int value)
    {
        value = 0;
        object raw = null;
        if (!CPH.TryGetArg(name, out raw) || raw == null)
            return false;

        string text = Convert.ToString(raw, CultureInfo.InvariantCulture);
        return int.TryParse(
            text,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out value
        );
    }

    private int NormalizeTier(string tierText)
    {
        string value = (tierText ?? "").Trim().ToLowerInvariant();
        value = value.Replace(" ", "");

        if (value == "1000" || value == "tier1" || value == "1" || value == "prime")
            return 1;
        if (value == "2000" || value == "tier2" || value == "2")
            return 2;
        if (value == "3000" || value == "tier3" || value == "3")
            return 3;
        return 0;
    }

    private string GetProperty(object obj, string name)
    {
        PropertyInfo property = obj.GetType().GetProperty(name);
        if (property == null)
            return "";
        object value = property.GetValue(obj, null);
        return value == null ? "" : value.ToString();
    }

    private bool HasBadge(JArray badges, string name)
    {
        foreach (JToken badge in badges)
        {
            if (badge.Type == JTokenType.String &&
                string.Equals((string)badge, name,
                    StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private JObject CreateDefaultPlayer(string userId)
    {
        JObject player = new JObject();
        player["twitchUserId"] = userId;
        player["username"] = "";
        player["displayName"] = "";
        player["firstSeenUtc"] = DateTimeOffset.UtcNow.ToString("o");
        player["watchtimeSeconds"] = 0;
        player["followSeconds"] = 0;
        player["isFollowing"] = false;
        player["followStartedUtc"] = JValue.CreateNull();
        player["followHistoryInitialized"] = false;

        JObject sub = new JObject();
        sub["currentTier"] = 0;
        sub["lifetimeSeconds"] = 0;
        sub["isSubscribed"] = false;
        player["subscription"] = sub;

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
        player["leaderboardBadges"] = new JObject();
        player["activeTrait"] = JValue.CreateNull();
        player["successfulCatches"] = 0;
        player["collection"] = new JArray();
        return player;
    }

    private void FillMissingDefaults(JObject existing, JObject defaults)
    {
        foreach (JProperty property in defaults.Properties())
        {
            JToken current = existing[property.Name];
            JObject currentObject = current as JObject;
            JObject defaultObject = property.Value as JObject;

            if (current == null)
            {
                existing[property.Name] = property.Value.DeepClone();
            }
            else if (currentObject != null && defaultObject != null)
            {
                FillMissingDefaults(currentObject, defaultObject);
            }
        }
    }
}