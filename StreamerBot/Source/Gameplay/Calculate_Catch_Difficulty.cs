// Extracted from Streamer.bot 1.1.5 action: CatchGame - Calculate Catch Difficulty
// Action ID: b0308aa9-5588-4a8d-ae00-15682ad3835f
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
            string targetUserId = "";
            string targetUsername = "";
            CPH.TryGetArg("targetUserId", out targetUserId);
            CPH.TryGetArg("targetUsername", out targetUsername);
            if (string.IsNullOrWhiteSpace(targetUserId))
                CPH.TryGetArg("userId", out targetUserId);
            if (string.IsNullOrWhiteSpace(targetUsername))
                CPH.TryGetArg("userName", out targetUsername);

            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string playersPath = Path.Combine(dataFolder, "players.json");
            string configPath = Path.Combine(dataFolder, "config.json");

            if (!File.Exists(playersPath) || !File.Exists(configPath))
            {
                CPH.LogInfo("Catch calculation failed: players.json or config.json is missing.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(playersPath));
            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("Catch calculation failed: players object is missing.");
                return false;
            }

            JObject player = null;
            string resolvedId = "";
            if (!string.IsNullOrWhiteSpace(targetUserId))
            {
                player = players[targetUserId.Trim()] as JObject;
                if (player != null) resolvedId = targetUserId.Trim();
            }
            if (player == null && !string.IsNullOrWhiteSpace(targetUsername))
            {
                foreach (JProperty entry in players.Properties())
                {
                    JObject candidate = entry.Value as JObject;
                    if (candidate == null) continue;
                    string login = (string)candidate["username"] ?? "";
                    string display = (string)candidate["displayName"] ?? "";
                    if (string.Equals(login, targetUsername.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(display, targetUsername.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        player = candidate;
                        resolvedId = entry.Name;
                        break;
                    }
                }
            }
            if (player == null)
            {
                CPH.LogInfo("Catch calculation failed: target player was not found. Supply targetUserId or targetUsername.");
                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            string username = (string)player["displayName"] ??
                              (string)player["username"] ?? resolvedId;
            JObject catchConfig = config["catch"] as JObject;
            if (catchConfig == null)
            {
                CPH.LogInfo("Catch calculation failed: config.catch is missing.");
                return false;
            }

            JObject ranks = catchConfig["difficultyMultipliers"] as JObject;
            if (ranks == null)
            {
                CPH.LogInfo("Catch calculation failed: catch.difficultyMultipliers is missing.");
                return false;
            }
            JObject moderator = player["moderator"] as JObject;
            JObject subscription = player["subscription"] as JObject;
            bool isBroadcaster = ReadBool(player["isBroadcaster"]);
            bool isVip = ReadBool(player["isVip"]);
            bool isModerator = moderator != null && ReadBool(moderator["isModerator"]);
            bool isHeadModerator = moderator != null && ReadBool(moderator["isHeadModerator"]);
            bool isSubscribed = subscription != null && ReadBool(subscription["isSubscribed"]);
            int currentTier = subscription == null ? 0 : ReadTier(subscription["currentTier"]);

            DateTimeOffset paidThrough = DateTimeOffset.MinValue;
            string paidThroughText = subscription == null ? null : (string)subscription["paidThroughUtc"];
            if (isSubscribed && TryDate(paidThroughText, out paidThrough) && paidThrough <= now)
                isSubscribed = false;
            if (!isSubscribed) currentTier = 0;

            string rankName = "Follower";
            double rankMultiplier = ReadDouble(ranks["Follower"], 1.0);
            if (isBroadcaster)
            {
                // Broadcaster is an explicit rank override. Independent tenure,
                // badge, watchtime, and trait factors still stack below.
                rankName = "Broadcaster";
                rankMultiplier = ReadDouble(ranks["Broadcaster"], 1.0);
            }
            else
            {
                ChooseRank(isHeadModerator, "HeadModerator", ranks, ref rankName, ref rankMultiplier);
                ChooseRank(isModerator, "Moderator", ranks, ref rankName, ref rankMultiplier);
                if (isSubscribed && currentTier == 3)
                    ChooseRank(true, "Tier3Subscriber", ranks, ref rankName, ref rankMultiplier);
                else if (isSubscribed && currentTier == 2)
                    ChooseRank(true, "Tier2Subscriber", ranks, ref rankName, ref rankMultiplier);
                else if (isSubscribed && currentTier == 1)
                    ChooseRank(true, "Tier1Subscriber", ranks, ref rankName, ref rankMultiplier);
                ChooseRank(isVip, "VIP", ranks, ref rankName, ref rankMultiplier);
            }

            long watchtimeSeconds = ReadLong(player["watchtimeSeconds"]);
            double watchtimeHours = Math.Max(0.0, watchtimeSeconds / 3600.0);
            JObject watchConfig = config["watchtime"] as JObject;
            double watchScale = watchConfig == null ? 0.0 : ReadDouble(watchConfig["scale"], 0.0);
            double watchDivisor = watchConfig == null ? 0.0 : ReadDouble(watchConfig["divisor"], 0.0);
            double watchtimeMultiplier = 1.0;
            if (watchScale > 0.0 && watchDivisor > 0.0)
            {
                watchtimeMultiplier = 1.0 +
                    (watchScale / Math.Log(11.0, 2.0)) *
                    Math.Log(1.0 + watchtimeHours / watchDivisor, 2.0);
            }
            else if (watchConfig != null)
            {
                watchtimeMultiplier = GetTableMultiplier(watchConfig["milestones"] as JArray, watchtimeHours, "hours");
            }

            long storedFollowSeconds = Math.Max(0L, ReadLong(player["followSeconds"]));
            bool isFollowingNow = ReadBool(player["isFollowing"]);
            long activeFollowSeconds = isFollowingNow
                ? ActiveSessionSeconds((string)player["followStartedUtc"], now) : 0L;
            long followSeconds = storedFollowSeconds + activeFollowSeconds;
            double followMonths = SecondsToMonths(followSeconds);
            double followMultiplier = GetTableMultiplier(config["followAge"] as JArray, followMonths, "months");

            long storedSubscriptionSeconds = subscription == null ? 0L : Math.Max(0L, ReadLong(subscription["lifetimeSeconds"]));
            long subscriptionLiveAccrualSeconds = 0L;
            long subscriptionSeconds = storedSubscriptionSeconds;
            bool hasValidPaidThrough = subscription != null && TryDate((string)subscription["paidThroughUtc"], out paidThrough);
            DateTimeOffset subscriptionLastUpdated = DateTimeOffset.MinValue;
            bool hasValidSubscriptionLastUpdated = subscription != null && TryDate((string)subscription["lastUpdatedUtc"], out subscriptionLastUpdated);
            if (isSubscribed && subscription != null)
            {
                // Do not accrue indefinitely from a lastUpdatedUtc when no trustworthy
                // paid-through date exists. Historical lifetime remains usable; active
                // period time is accrued only inside a verified paid period.
                if (hasValidPaidThrough && hasValidSubscriptionLastUpdated && paidThrough > subscriptionLastUpdated)
                {
                    DateTimeOffset accrualEnd = now < paidThrough ? now : paidThrough;
                    if (accrualEnd > subscriptionLastUpdated)
                    {
                        subscriptionLiveAccrualSeconds = (long)(accrualEnd - subscriptionLastUpdated).TotalSeconds;
                        if (subscriptionLiveAccrualSeconds > 0L)
                            subscriptionSeconds += subscriptionLiveAccrualSeconds;
                    }
                }
                else
                {
                    CPH.LogInfo("Subscription live tenure accrual skipped: missing/invalid paid-through or last-updated timestamp. Stored lifetime was preserved.");
                }
            }
            double subscriptionMonths = SecondsToMonths(subscriptionSeconds);
            double subscriptionMultiplier = 1.0;
            JObject subscriptionTenure = config["subscriptionTenure"] as JObject;
            JObject tierTables = subscriptionTenure == null ? null : subscriptionTenure["tiers"] as JObject;
            string tierTableName = currentTier == 3 ? "Tier3" : currentTier == 2 ? "Tier2" : currentTier == 1 ? "Tier1" : "";
            if (isSubscribed && tierTableName != "" && tierTables != null)
                subscriptionMultiplier = GetTableMultiplier(tierTables[tierTableName] as JArray, subscriptionMonths, "months");

            bool moderatorTenureActive = moderator != null &&
                (ReadBool(moderator["moderatorTenureActive"]) || isModerator || isHeadModerator || isBroadcaster);
            bool headModeratorTenureActive = moderator != null &&
                (ReadBool(moderator["headModeratorTenureActive"]) || isHeadModerator || isBroadcaster);
            bool broadcasterTenureActive = isBroadcaster ||
                (moderator != null && ReadBool(moderator["isBroadcaster"]));

            long moderatorSeconds = moderator == null ? 0 : ReadLong(moderator["moderatorSeconds"]);
            long headModeratorSeconds = moderator == null ? 0 : ReadLong(moderator["headModeratorSeconds"]);
            long broadcasterSeconds = moderator == null ? 0 : ReadLong(moderator["broadcasterSeconds"]);
            if (moderatorTenureActive && moderator != null)
                moderatorSeconds += ActiveSessionSeconds((string)moderator["moderatorStartedUtc"], now);
            if (headModeratorTenureActive && moderator != null)
                headModeratorSeconds += ActiveSessionSeconds((string)moderator["headModeratorStartedUtc"], now);
            if (broadcasterTenureActive && moderator != null)
                broadcasterSeconds += ActiveSessionSeconds((string)moderator["broadcasterStartedUtc"], now);
            double moderatorMonths = SecondsToMonths(moderatorSeconds);
            double headModeratorMonths = SecondsToMonths(headModeratorSeconds);
            double broadcasterMonths = SecondsToMonths(broadcasterSeconds);
            double moderatorMultiplier = moderatorTenureActive
                ? GetTableMultiplier(config["moderatorTenure"] as JArray, moderatorMonths, "months") : 1.0;
            double headModeratorMultiplier = headModeratorTenureActive
                ? GetTableMultiplier(config["headModeratorTenure"] as JArray, headModeratorMonths, "months") : 1.0;

            JObject badgeConfig = config["badges"] as JObject;
            JObject badgeMultipliers = badgeConfig == null ? null : badgeConfig["multipliers"] as JObject;
            bool useHighestBadgeOnly = badgeConfig == null || ReadBool(badgeConfig["useHighestOnly"]);
            JArray permanentBadges = player["badges"] as JArray;
            JObject leaderboardBadges = player["leaderboardBadges"] as JObject;
            double badgeMultiplier = 1.0;
            double badgeProduct = 1.0;
            string highestBadge = "None";
            ApplyBadge(HasBadge(permanentBadges, "founder"), "Founder", badgeMultipliers, ref badgeMultiplier, ref badgeProduct, ref highestBadge);
            ApplyBadge(HasBadge(permanentBadges, "hype_train_leader"), "HypeTrainLeader", badgeMultipliers, ref badgeMultiplier, ref badgeProduct, ref highestBadge);
            ApplyBadge(IsTopThree(leaderboardBadges, "top_clipper"), "Top3ClipCreator", badgeMultipliers, ref badgeMultiplier, ref badgeProduct, ref highestBadge);
            ApplyBadge(IsTopThree(leaderboardBadges, "top_bits_cheerer"), "Top3BitsDonator", badgeMultipliers, ref badgeMultiplier, ref badgeProduct, ref highestBadge);
            ApplyBadge(IsTopThree(leaderboardBadges, "top_sub_gifter"), "Top3SubGifter", badgeMultipliers, ref badgeMultiplier, ref badgeProduct, ref highestBadge);
            if (!useHighestBadgeOnly) badgeMultiplier = badgeProduct;

            string traitName = GetTraitName(player["activeTrait"]);
            string canonicalTraitName = NormalizeTraitName(traitName);
            JObject traitConfig = config["traits"] as JObject;
            JObject traitMultipliers = traitConfig == null ? null : traitConfig["multipliers"] as JObject;
            double traitMultiplier = 1.0;
            if (!string.IsNullOrWhiteSpace(canonicalTraitName) && traitMultipliers != null)
            {
                JToken traitValue = traitMultipliers[canonicalTraitName];

                if (traitValue == null && canonicalTraitName == "Critical")
                {
                    traitValue = traitMultipliers["Untouchable"];
                    if (traitValue == null) traitValue = traitMultipliers["Unobtainable"];
                }
                traitMultiplier = ReadDouble(traitValue, 1.0);
            }

            double difficulty = rankMultiplier * watchtimeMultiplier * followMultiplier *
                subscriptionMultiplier * moderatorMultiplier * headModeratorMultiplier *
                badgeMultiplier * traitMultiplier;
            if (difficulty < 1.0 || double.IsNaN(difficulty) || double.IsInfinity(difficulty))
                difficulty = 1.0;

            double baseChancePercent = ReadDouble(catchConfig["baseChancePercent"], 90.0);
            double coefficient = ReadDouble(catchConfig["difficultyCoefficient"], 0.03426);
            double catchChancePercent = baseChancePercent /
                (1.0 + coefficient * (difficulty - 1.0));
            if (catchChancePercent < 0.0) catchChancePercent = 0.0;
            if (catchChancePercent > baseChancePercent) catchChancePercent = baseChancePercent;

            // A manual percentage is stored separately from natural progression.
            // Automatic watchtime, follow, subscription, role, badge, and trait updates
            // never write this field, so the override remains in force until an admin
            // explicitly runs !cgrecalculate for this player.
            bool manualCatchOverrideActive = false;
            double manualCatchChancePercent = -1.0;
            if (player["manualCatchChancePercent"] != null &&
                double.TryParse(player["manualCatchChancePercent"].ToString(), NumberStyles.Any,
                    CultureInfo.InvariantCulture, out manualCatchChancePercent) &&
                !double.IsNaN(manualCatchChancePercent) && !double.IsInfinity(manualCatchChancePercent) &&
                manualCatchChancePercent >= 0.0 && manualCatchChancePercent <= 100.0)
            {
                manualCatchOverrideActive = true;
                catchChancePercent = manualCatchChancePercent;
                // Keep rarity-tier diagnostics directionally consistent with the
                // requested chance while preserving all underlying natural stats.
                if (catchChancePercent <= 0.0)
                    difficulty = 2500.0;
                else if (coefficient > 0.0 && catchChancePercent < baseChancePercent)
                    difficulty = 1.0 + ((baseChancePercent / catchChancePercent) - 1.0) / coefficient;
                else
                    difficulty = 1.0;
            }

            double oneIn = catchChancePercent > 0.0 ? 100.0 / catchChancePercent : double.PositiveInfinity;
            string chanceFraction = double.IsInfinity(oneIn) ? "0% (impossible)" :
                catchChancePercent.ToString("0.###", CultureInfo.InvariantCulture) + "% (1 in " +
                oneIn.ToString("0.###", CultureInfo.InvariantCulture) + ")";
            string rarityTier = GetRarityTier(config["baseRarities"] as JArray, difficulty);

            CPH.SetArgument("catchTargetUserId", resolvedId);
            CPH.SetArgument("catchTargetUsername", username);
            CPH.SetArgument("catchRankName", rankName);
            CPH.SetArgument("catchRankMultiplier", rankMultiplier);
            CPH.SetArgument("catchWatchtimeMultiplier", watchtimeMultiplier);
            CPH.SetArgument("catchFollowMultiplier", followMultiplier);
            CPH.SetArgument("catchSubscriptionMultiplier", subscriptionMultiplier);
            CPH.SetArgument("catchModeratorTenureMultiplier", moderatorMultiplier);
            CPH.SetArgument("catchHeadModeratorTenureMultiplier", headModeratorMultiplier);
            CPH.SetArgument("catchBadgeMultiplier", badgeMultiplier);
            CPH.SetArgument("catchHighestBadge", highestBadge);
            CPH.SetArgument("catchTraitName", canonicalTraitName);
            CPH.SetArgument("catchTraitMultiplier", traitMultiplier);
            CPH.SetArgument("catchDifficultyMultiplier", difficulty);
            CPH.SetArgument("catchChancePercent", catchChancePercent);
            CPH.SetArgument("catchManualOverrideActive", manualCatchOverrideActive);
            CPH.SetArgument("catchManualChancePercent", manualCatchOverrideActive ? manualCatchChancePercent : -1.0);
            CPH.SetArgument("catchChanceFraction", chanceFraction);
            CPH.SetArgument("catchRarityTier", rarityTier);
            CPH.SetArgument("catchWatchtimeHours", watchtimeHours);
            CPH.SetArgument("catchFollowMonths", followMonths);
            CPH.SetArgument("catchSubscriptionMonths", subscriptionMonths);
            CPH.SetArgument("catchSubscriptionLiveAccrualSeconds", subscriptionLiveAccrualSeconds);
            CPH.SetArgument("catchSubscriptionPaidThroughValid", hasValidPaidThrough);
            CPH.SetArgument("catchModeratorMonths", moderatorMonths);
            CPH.SetArgument("catchHeadModeratorMonths", headModeratorMonths);
            CPH.SetArgument("catchBroadcasterMonths", broadcasterMonths);

            CPH.LogInfo("=== CATCH DIFFICULTY CALCULATION ===");
            CPH.LogInfo("Target: " + username + " | ID: " + resolvedId);
            CPH.LogInfo("Rank: " + rankName + " | " + FormatMultiplier(rankMultiplier));
            CPH.LogInfo("Watchtime: " + watchtimeHours.ToString("0.##", CultureInfo.InvariantCulture) + "h | " + FormatMultiplier(watchtimeMultiplier));
            CPH.LogInfo("Follow tenure: " + followMonths.ToString("0.##", CultureInfo.InvariantCulture) + " months | " + FormatMultiplier(followMultiplier));
            CPH.LogInfo("Follow source fields | IsFollowing: " + isFollowingNow + " | History initialized: " + ReadBool(player["followHistoryInitialized"]) + " | Stored seconds: " + storedFollowSeconds.ToString(CultureInfo.InvariantCulture) + " | Active session seconds: " + activeFollowSeconds.ToString(CultureInfo.InvariantCulture) + " | Follow started UTC: " + ((string)player["followStartedUtc"] ?? "missing"));
            CPH.LogInfo("Subscription tenure: " + (isSubscribed ? subscriptionMonths.ToString("0.##", CultureInfo.InvariantCulture) + " months at current tier " + currentTier : "inactive") + " | " + FormatMultiplier(subscriptionMultiplier));
            CPH.LogInfo("Subscription source fields | Active: " + isSubscribed + " | Tier: " + currentTier + " | Stored lifetime seconds: " + storedSubscriptionSeconds.ToString(CultureInfo.InvariantCulture) + " | Live accrual seconds: " + subscriptionLiveAccrualSeconds.ToString(CultureInfo.InvariantCulture) + " | Last updated: " + (subscription == null ? "missing" : ((string)subscription["lastUpdatedUtc"] ?? "missing")) + " | Paid through: " + (subscription == null ? "missing" : ((string)subscription["paidThroughUtc"] ?? "missing")) + " | Paid-through valid: " + hasValidPaidThrough);
            CPH.LogInfo("Moderator tenure: " + moderatorMonths.ToString("0.##", CultureInfo.InvariantCulture) + " months | " + FormatMultiplier(moderatorMultiplier));
            CPH.LogInfo("Head moderator tenure: " + headModeratorMonths.ToString("0.##", CultureInfo.InvariantCulture) + " months | " + FormatMultiplier(headModeratorMultiplier));
            CPH.LogInfo("Broadcaster tenure: " + broadcasterMonths.ToString("0.##", CultureInfo.InvariantCulture) + " months | tracked (no separate multiplier configured)");
            CPH.LogInfo("Role source fields | IsModerator: " + isModerator + " | Moderator tenure active: " + moderatorTenureActive + " | Moderator seconds: " + moderatorSeconds.ToString(CultureInfo.InvariantCulture) + " | IsHeadModerator: " + isHeadModerator + " | Head moderator tenure active: " + headModeratorTenureActive + " | Head moderator seconds: " + headModeratorSeconds.ToString(CultureInfo.InvariantCulture) + " | IsBroadcaster: " + isBroadcaster + " | Broadcaster seconds: " + broadcasterSeconds.ToString(CultureInfo.InvariantCulture));
            CPH.LogInfo("Achievement badge: " + highestBadge + " | " + FormatMultiplier(badgeMultiplier));
            CPH.LogInfo("Active trait: " + (string.IsNullOrWhiteSpace(canonicalTraitName) ? "None" : canonicalTraitName) + " | " + FormatMultiplier(traitMultiplier));
            CPH.LogInfo("Combined difficulty: " + difficulty.ToString("0.####", CultureInfo.InvariantCulture) + "x");
            CPH.LogInfo("Manual catch override: " + (manualCatchOverrideActive ? manualCatchChancePercent.ToString("0.###", CultureInfo.InvariantCulture) + "%" : "inactive"));
            CPH.LogInfo("Catch chance: " + chanceFraction);
            CPH.LogInfo("Base rarity tier: " + rarityTier);
            CPH.LogInfo("Calculation complete. Player data was not modified.");
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catch calculation error: " + ex.Message);
            return false;
        }
    }

    private void ChooseRank(bool applies, string key, JObject ranks, ref string name, ref double multiplier)
    {
        if (!applies) return;
        double value = ReadDouble(ranks[key], 1.0);
        if (value > multiplier)
        {
            multiplier = value;
            name = key;
        }
    }

    private double GetTableMultiplier(JArray rows, double value, string thresholdKey)
    {
        if (rows == null) return 1.0;
        double bestThreshold = double.NegativeInfinity;
        double bestMultiplier = 1.0;
        foreach (JToken row in rows)
        {
            double threshold = ReadDouble(row[thresholdKey], 0.0);
            if (value + 0.0000001 >= threshold && threshold >= bestThreshold)
            {
                bestThreshold = threshold;
                bestMultiplier = ReadDouble(row["multiplier"], 1.0);
            }
        }
        return bestMultiplier > 0.0 ? bestMultiplier : 1.0;
    }

    private double SecondsToMonths(long seconds)
    {
        return Math.Max(0.0, seconds) / (86400.0 * 30.436875);
    }

    private long ActiveSessionSeconds(string startText, DateTimeOffset now)
    {
        DateTimeOffset started;
        if (!TryDate(startText, out started)) return 0;
        double elapsed = (now - started.ToUniversalTime()).TotalSeconds;
        return elapsed > 0.0 ? (long)elapsed : 0;
    }

    private bool TryDate(string value, out DateTimeOffset parsed)
    {
        return DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out parsed
        );
    }

    private bool ReadBool(JToken token)
    {
        if (token == null) return false;
        bool value;
        return bool.TryParse(token.ToString(), out value) && value;
    }

    private long ReadLong(JToken token)
    {
        if (token == null) return 0;
        long value;
        return long.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) ? value : 0;
    }

    private int ReadTier(JToken token)
    {
        if (token == null) return 0;
        string text = token.ToString().Trim().ToLowerInvariant();
        if (text == "1000" || text == "1" || text == "tier 1" || text == "tier1" || text == "prime") return 1;
        if (text == "2000" || text == "2" || text == "tier 2" || text == "tier2") return 2;
        if (text == "3000" || text == "3" || text == "tier 3" || text == "tier3") return 3;
        return 0;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        if (!double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value))
            return fallback;
        return double.IsNaN(value) || double.IsInfinity(value) ? fallback : value;
    }

    private bool HasBadge(JArray badges, string name)
    {
        if (badges == null) return false;
        foreach (JToken badge in badges)
        {
            if (badge.Type == JTokenType.String &&
                string.Equals((string)badge, name, StringComparison.OrdinalIgnoreCase))
                return true;
            JObject badgeObject = badge as JObject;
            if (badgeObject != null &&
                string.Equals((string)badgeObject["name"], name, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private bool IsTopThree(JObject leaderboardBadges, string category)
    {
        if (leaderboardBadges == null) return false;
        int rank;
        return int.TryParse(leaderboardBadges[category] == null ? "" : leaderboardBadges[category].ToString(), out rank) && rank >= 1 && rank <= 3;
    }

    private void ApplyBadge(bool applies, string key, JObject config, ref double highest, ref double product, ref string highestName)
    {
        if (!applies || config == null || config[key] == null) return;
        double value = ReadDouble(config[key], 1.0);
        if (value <= 0.0) value = 1.0;
        product *= value;
        if (value > highest)
        {
            highest = value;
            highestName = key;
        }
    }

    private string NormalizeTraitName(string name)
    {
        string value = (name ?? "").Trim();
        if (string.Equals(value, "Untouchable", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "Unobtainable", StringComparison.OrdinalIgnoreCase))
            return "Critical";
        return value;
    }

    private string GetTraitName(JToken token)
    {
        if (token == null || token.Type == JTokenType.Null) return "";
        if (token.Type == JTokenType.String) return token.ToString().Trim();
        JObject obj = token as JObject;
        if (obj != null)
            return ((string)obj["name"] ?? (string)obj["trait"] ?? (string)obj["traitName"] ?? "").Trim();
        return token.ToString().Trim();
    }

    private string GetRarityTier(JArray rows, double difficulty)
    {
        if (rows == null) return "Unclassified";
        double bestMinimum = double.NegativeInfinity;
        string bestName = "Unclassified";
        foreach (JToken row in rows)
        {
            double minimum = ReadDouble(row["minimum"], 0.0);
            if (difficulty < minimum) continue;
            JToken maximumToken = row["maximum"];
            if (maximumToken != null && maximumToken.Type != JTokenType.Null)
            {
                double maximum = ReadDouble(maximumToken, double.PositiveInfinity);
                if (difficulty > maximum) continue;
            }
            if (minimum >= bestMinimum)
            {
                bestMinimum = minimum;
                bestName = (string)row["name"] ?? bestName;
            }
        }
        return bestName;
    }

    private string FormatMultiplier(double value)
    {
        return value.ToString("0.####", CultureInfo.InvariantCulture) + "x";
    }
}
