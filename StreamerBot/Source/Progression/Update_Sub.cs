// Extracted from Streamer.bot 1.1.5 action: CatchGame - Update Sub
// Action ID: a5aec4a7-5583-435a-b260-df1ef73b65e0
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
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TwitchCatchGame", "Data", "players.json");
        try
        {
            string userId = "";
            string username = "";
            string tierText = "";
            string eventType = "";
            string displayName = "";
            string eventId = "";
            string cumulativeText = "";
            string giftedMonthsText = "";
            CPH.TryGetArg("subUserId", out userId);
            CPH.TryGetArg("subUsername", out username);
            CPH.TryGetArg("subTier", out tierText);
            CPH.TryGetArg("subEvent", out eventType);
            CPH.TryGetArg("subDisplayName", out displayName);
            CPH.TryGetArg("cumulativeMonths", out cumulativeText);

            // EventSub IDs are not exposed by every Streamer.bot trigger/version.
            // Probe the known argument names safely; de-duplication is optional.
            CPH.TryGetArg("subEventId", out eventId);
            if (string.IsNullOrWhiteSpace(eventId)) CPH.TryGetArg("eventId", out eventId);
            if (string.IsNullOrWhiteSpace(eventId)) CPH.TryGetArg("messageId", out eventId);
            if (string.IsNullOrWhiteSpace(eventId)) CPH.TryGetArg("msgId", out eventId);
            CPH.TryGetArg("subMonthsGifted", out giftedMonthsText);
            userId = (userId ?? "").Trim();
            username = (username ?? "").Trim();
            if (string.IsNullOrWhiteSpace(userId))
            {
                CPH.LogInfo("Subscription update failed: Missing user ID.");
                return false;
            }

            if (!File.Exists(path))
            {
                CPH.LogInfo("Subscription update failed: players.json not found.");
                return false;
            }

            int tier = 0;
            string normalizedTier = (tierText ?? "").Trim().ToLowerInvariant();
            if (normalizedTier == "1000" || normalizedTier == "tier 1")
                tier = 1;
            else if (normalizedTier == "2000" || normalizedTier == "tier 2")
                tier = 2;
            else if (normalizedTier == "3000" || normalizedTier == "tier 3")
                tier = 3;
            else if (normalizedTier == "prime")
                tier = 1;
            if (tier == 0)
            {
                CPH.LogInfo("Subscription update failed: Unknown tier " + tierText);
                return false;
            }

            string normalizedEvent = (eventType ?? "").Trim().ToLowerInvariant();
            if (normalizedEvent == "sub")
                normalizedEvent = "subscription";
            if (normalizedEvent != "subscription" && normalizedEvent != "resub" && normalizedEvent != "resubscription" && normalizedEvent != "gift")
            {
                CPH.LogInfo("Subscription update failed: Unknown event " + eventType);
                return false;
            }

            int cumulativeMonths = 0;
            int.TryParse(cumulativeText, out cumulativeMonths);
            int suppliedMonths = 0;
            int.TryParse(giftedMonthsText, out suppliedMonths);
            int monthsAdded = suppliedMonths > 0 ? suppliedMonths : 1;
            DateTimeOffset now = DateTimeOffset.UtcNow;
            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("Subscription update failed: Player data missing.");
                return false;
            }

            JObject player = players[userId] as JObject;
            if (player == null)
            {
                player = new JObject();
                players[userId] = player;
            }

            // Normalize missing fields without overwriting existing progress.
            if (player["twitchUserId"] == null) player["twitchUserId"] = userId;
            if (!string.IsNullOrWhiteSpace(username)) player["username"] = username;
            if (!string.IsNullOrWhiteSpace(displayName)) player["displayName"] = displayName;
            else if (player["displayName"] == null && !string.IsNullOrWhiteSpace(username)) player["displayName"] = username;
            if (player["firstSeenUtc"] == null) player["firstSeenUtc"] = now.ToString("o");
            if (player["watchtimeSeconds"] == null) player["watchtimeSeconds"] = 0;
            if (player["followSeconds"] == null) player["followSeconds"] = 0;
            if (player["isFollowing"] == null) player["isFollowing"] = false;
            if (player["followStartedUtc"] == null) player["followStartedUtc"] = JValue.CreateNull();
            if (player["followHistoryInitialized"] == null) player["followHistoryInitialized"] = false;

            JObject moderator = player["moderator"] as JObject;
            if (moderator == null) { moderator = new JObject(); player["moderator"] = moderator; }
            if (moderator["isModerator"] == null) moderator["isModerator"] = false;
            if (moderator["moderatorSeconds"] == null) moderator["moderatorSeconds"] = 0;
            if (moderator["moderatorStartedUtc"] == null) moderator["moderatorStartedUtc"] = JValue.CreateNull();
            if (moderator["moderatorLastUpdatedUtc"] == null) moderator["moderatorLastUpdatedUtc"] = JValue.CreateNull();
            if (moderator["isHeadModerator"] == null) moderator["isHeadModerator"] = false;
            if (moderator["headModeratorSeconds"] == null) moderator["headModeratorSeconds"] = 0;
            if (moderator["headModeratorStartedUtc"] == null) moderator["headModeratorStartedUtc"] = JValue.CreateNull();
            if (moderator["headModeratorLastUpdatedUtc"] == null) moderator["headModeratorLastUpdatedUtc"] = JValue.CreateNull();
            if (player["isVip"] == null) player["isVip"] = false;
            if (player["isBroadcaster"] == null) player["isBroadcaster"] = false;
            if (player["badges"] == null) player["badges"] = new JArray();
            if (player["activeTrait"] == null) player["activeTrait"] = JValue.CreateNull();
            if (player["successfulCatches"] == null) player["successfulCatches"] = 0;
            if (player["collection"] == null) player["collection"] = new JArray();

            JObject sub = player["subscription"] as JObject;
            if (sub == null)
            {
                sub = new JObject();
                player["subscription"] = sub;
            }
            if (sub["currentTier"] == null) sub["currentTier"] = 0;
            if (sub["lifetimeSeconds"] == null) sub["lifetimeSeconds"] = 0;
            if (sub["isSubscribed"] == null) sub["isSubscribed"] = false;
            // One cumulative subscription-tenure counter is shared across all paid tiers.
            // Remove obsolete fields from the earlier experimental build if they exist.
            sub.Remove("tierSeconds");
            sub.Remove("currentTierStartedUtc");


            // Check whether this exact Twitch event was already processed.
            JArray processedEventIds = sub["processedEventIds"] as JArray;
            if (processedEventIds == null)
            {
                processedEventIds = new JArray();
                sub["processedEventIds"] = processedEventIds;
            }

            if (!string.IsNullOrWhiteSpace(eventId))
            {
                foreach (JToken savedId in processedEventIds)
                {
                    if (string.Equals((string)savedId, eventId, StringComparison.Ordinal))
                    {
                        CPH.LogInfo("Duplicate subscription event ignored | " + username + " | Event ID: " + eventId);
                        return true;
                    }
                }
            }

            bool wasSubscribed = (bool? )sub["isSubscribed"] ?? false;

            string paidThroughText = (string)sub["paidThroughUtc"];
            DateTimeOffset paidThrough = DateTimeOffset.MinValue;
            bool validPaidThrough = !string.IsNullOrWhiteSpace(paidThroughText) && DateTimeOffset.TryParse(paidThroughText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out paidThrough);
            if (validPaidThrough)
                paidThrough = paidThrough.ToUniversalTime();
            bool previousPeriodStillActive = wasSubscribed && validPaidThrough && paidThrough > now;
            DateTimeOffset newPaidThrough = previousPeriodStillActive ? paidThrough.AddMonths(monthsAdded) : now.AddMonths(monthsAdded);
            long lifetimeSeconds = (long? )sub["lifetimeSeconds"] ?? 0;
            
            if (wasSubscribed && validPaidThrough)
            {
                string previousUpdateText = (string)sub["lastUpdatedUtc"];
                DateTimeOffset previousUpdate;
                if (!string.IsNullOrWhiteSpace(previousUpdateText) && DateTimeOffset.TryParse(previousUpdateText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out previousUpdate))
                {
                    previousUpdate = previousUpdate.ToUniversalTime();
                    DateTimeOffset accrualEnd = now < paidThrough ? now : paidThrough;
                    if (accrualEnd > previousUpdate)
                    {
                        long elapsedSeconds = (long)(accrualEnd - previousUpdate).TotalSeconds;
                        lifetimeSeconds += elapsedSeconds;

                    }
                }
            }

            if (cumulativeMonths > 0)
            {
                int historicalMonths = cumulativeMonths - monthsAdded;
                if (historicalMonths < 0)
                    historicalMonths = 0;
                long estimatedHistoricalSeconds = (long)(historicalMonths * 30.436875 * 24 * 60 * 60);
                if (estimatedHistoricalSeconds > lifetimeSeconds)
                    lifetimeSeconds = estimatedHistoricalSeconds;
            }

            if (!previousPeriodStillActive)
                sub["subscriptionStartedUtc"] = now.ToString("o");

            sub["currentTier"] = tier;
            sub["lifetimeSeconds"] = lifetimeSeconds;
            sub["isSubscribed"] = true;
            sub["lastUpdatedUtc"] = now.ToString("o");
            sub["paidThroughUtc"] = newPaidThrough.ToString("o");
            sub["paidThroughNeedsRefresh"] = false;
            // Record the ID only after successfully calculating the update.
            if (!string.IsNullOrWhiteSpace(eventId))
            {
                processedEventIds.Add(eventId);
                // Keep only the most recent 250 event IDs.
                while (processedEventIds.Count > 250)
                    processedEventIds.RemoveAt(0);
            }

            File.Copy(path, path + ".bak", true);
            File.WriteAllText(path, root.ToString());
            CPH.LogInfo("Subscription saved | " + username + " | Tier: " + tier + " | Event: " + normalizedEvent + " | Months added: " + monthsAdded + " | Paid through: " + newPaidThrough.ToString("o"));
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Subscription update error: " + ex.Message);
            return false;
        }
    }
}