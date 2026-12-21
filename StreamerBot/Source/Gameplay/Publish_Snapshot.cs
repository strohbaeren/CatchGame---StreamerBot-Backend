// Extracted from Streamer.bot action: CatchGame - Publish Snapshot
// Action ID: 5c81f7e3-2d44-4c4a-9b77-6f6d88e2a101
// Sub-action index: 0
// Keep this file as one Streamer.bot CPHInline script.

// Streamer.bot action: CatchGame - Publish Snapshot
// Sends a read-only public snapshot to the broadcaster-side local relay.
// The relay forwards this snapshot to viewers through Twitch Extension PubSub.

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.IO.Compression;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string playersPath = Path.Combine(dataFolder, "players.json");
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(playersPath) || !File.Exists(configPath))
            {
                CPH.LogWarn("Catch Game snapshot skipped: players.json or config.json is missing.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(playersPath));
            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject pubsubSettings = config["extensionPubSub"] as JObject;
            if (pubsubSettings == null)
            {
                config["extensionPubSub"] = new JObject
                {
                    ["enabled"] = false,
                    ["clientId"] = "",
                    ["ownerUserId"] = "",
                    ["broadcasterId"] = "",
                    ["sharedSecretBase64"] = ""
                };
                File.Copy(configPath, configPath + ".bak", true);
                File.WriteAllText(configPath, config.ToString());
                CPH.LogInfo("Catch Game PubSub settings were added to config.json. Add your private Twitch Extension credentials and set enabled to true.");
                return true;
            }
            if (!ReadBool(pubsubSettings["enabled"]))
                return true;

            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogWarn("Catch Game snapshot skipped: players object is missing.");
                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            Dictionary<string, JObject> twitchProfiles = BuildTwitchProfiles(players);
            List<JObject> leaderboardRows = BuildLeaderboard(players, twitchProfiles);
            Dictionary<string, int> leaderboardRanks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < leaderboardRows.Count; i++)
            {
                string id = (string)leaderboardRows[i]["twitchUserId"] ?? "";
                if (id.Length > 0) leaderboardRanks[id] = i + 1;
            }

            double priorCatchChancePercent = -1.0;
            bool hadPriorCatchChancePercent = CPH.TryGetArg("catchChancePercent", out priorCatchChancePercent);
            string priorTargetUserId = "";
            string priorTargetUsername = "";
            bool hadPriorTargetUserId = CPH.TryGetArg("targetUserId", out priorTargetUserId);
            bool hadPriorTargetUsername = CPH.TryGetArg("targetUsername", out priorTargetUsername);

            JArray publicPlayers = new JArray();
            foreach (JProperty entry in players.Properties())
            {
                JObject player = entry.Value as JObject;
                if (player == null) continue;

                JObject progress = GetCatcherProgress(player, config);
                JObject collectionSummary = GetCollectionSummary(player["collection"] as JArray);
                string playerId = (string)player["twitchUserId"] ?? entry.Name;
                int leaderboardRank = leaderboardRanks.ContainsKey(playerId) ? leaderboardRanks[playerId] : 0;
                JObject twitchProfile = twitchProfiles.ContainsKey(playerId) ? twitchProfiles[playerId] : null;

                // Reuse the exact authoritative calculator used by !catch so the
                // profile's difficulty and success percentage cannot drift.
                double catchDifficulty = 1.0;
                double catchChancePercent = -1.0;
                CPH.SetArgument("targetUserId", entry.Name);
                CPH.SetArgument("targetUsername", (string)player["username"] ?? "");
                CPH.SetArgument("catchSilentCalculation", true);
                if (CPH.RunAction("CatchGame - Calculate Catch Difficulty", true))
                {
                    CPH.TryGetArg("catchDifficultyMultiplier", out catchDifficulty);
                    CPH.TryGetArg("catchChancePercent", out catchChancePercent);
                }
                CPH.SetArgument("catchSilentCalculation", false);

                JObject publicProfile = new JObject
                {
                    ["twitchUserId"] = playerId,
                    ["username"] = twitchProfile == null ? (string)player["username"] ?? "" : (string)twitchProfile["username"] ?? (string)player["username"] ?? "",
                    ["displayName"] = twitchProfile == null ? (string)player["displayName"] ?? (string)player["username"] ?? "" : (string)twitchProfile["displayName"] ?? (string)player["displayName"] ?? (string)player["username"] ?? "",
                    ["profileImageUrl"] = twitchProfile == null ? "" : (string)twitchProfile["profileImageUrl"] ?? "",
                    ["successfulCatches"] = Math.Max(0L, ReadLong(player["successfulCatches"])),
                    ["collectionCount"] = collectionSummary["collectionCount"],
                    ["uniquePlayersCount"] = collectionSummary["uniquePlayersCount"],
                    ["rarestCatchDenominator"] = collectionSummary["rarestCatchDenominator"],
                    ["catcherLevel"] = progress["level"],
                    ["mutationLuckMultiplier"] = progress["mutationLuckMultiplier"],
                    ["mutationLuckPercent"] = progress["mutationLuckPercent"],
                    ["catchesIntoLevel"] = progress["catchesIntoLevel"],
                    ["catchesForLevel"] = progress["catchesForLevel"],
                    ["catchesUntilNextLevel"] = progress["catchesUntilNextLevel"],
                    ["progressPercent"] = progress["progressPercent"],
                    ["nextLevel"] = progress["nextLevel"],
                    ["catchDifficultyMultiplier"] = catchDifficulty,
                    ["catchChancePercent"] = catchChancePercent,
                    ["rankName"] = GetRankName(player, config, now),
                    ["activeTrait"] = GetTraitName(player["activeTrait"]),
                    ["traitTier"] = GetTraitTier(GetTraitName(player["activeTrait"]), config),
                    ["traitLastRolledUtc"] = player["lastTraitRollUtc"] == null ? JValue.CreateNull() : player["lastTraitRollUtc"].DeepClone(),
                    ["leaderboardRank"] = leaderboardRank,
                    ["collection"] = BuildPublicCollection(player["collection"] as JArray, twitchProfiles)
                };
                publicPlayers.Add(publicProfile);
            }

            // Do not leak the per-player calculator arguments back into the caller
            // (for example, the catch command that requested this snapshot).
            CPH.SetArgument("catchChancePercent", hadPriorCatchChancePercent ? priorCatchChancePercent : -1.0);
            CPH.SetArgument("targetUserId", hadPriorTargetUserId ? priorTargetUserId : "");
            CPH.SetArgument("targetUsername", hadPriorTargetUsername ? priorTargetUsername : "");

            JArray publicLeaderboard = new JArray();
            int topCount = Math.Min(10, leaderboardRows.Count);
            for (int i = 0; i < topCount; i++)
            {
                JObject row = leaderboardRows[i];
                publicLeaderboard.Add(new JObject
                {
                    ["rank"] = i + 1,
                    ["twitchUserId"] = row["twitchUserId"],
                    ["displayName"] = row["displayName"],
                    ["username"] = row["username"],
                    ["profileImageUrl"] = row["profileImageUrl"],
                    ["rarityPoints"] = row["rarityPoints"],
                    ["uniqueCollectibles"] = row["uniqueCollectibles"],
                    ["uniquePeople"] = row["uniquePeople"]
                });
            }

            JArray publicEvents = new JArray();
            JArray events = root["events"] as JArray;
            if (events != null)
            {
                int start = Math.Max(0, events.Count - 50);
                for (int i = start; i < events.Count; i++)
                    publicEvents.Add(events[i].DeepClone());
            }

            JObject catchCommand = config["catchCommand"] as JObject;
            JObject mutationRates = catchCommand == null ? null : catchCommand["mutationChancePercent"] as JObject;
            JObject publicConfig = new JObject
            {
                ["traitRollTiers"] = config["traits"] == null || config["traits"]["rollTiers"] == null
                    ? new JArray() : config["traits"]["rollTiers"].DeepClone(),
                ["mutationBaseChancePercent"] = mutationRates == null
                    ? new JObject() : mutationRates.DeepClone()
            };

            JObject snapshot = new JObject
            {
                ["type"] = "snapshot",
                ["version"] = 1,
                ["snapshotId"] = now.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture),
                ["generatedAtUtc"] = now.ToString("o", CultureInfo.InvariantCulture),
                ["players"] = publicPlayers,
                ["leaderboard"] = publicLeaderboard,
                ["events"] = publicEvents,
                ["publicConfig"] = publicConfig
            };
            byte[] snapshotBytes = Encoding.UTF8.GetBytes(snapshot.ToString(Newtonsoft.Json.Formatting.None));
            byte[] compressedBytes;
            using (MemoryStream output = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(output, CompressionMode.Compress, true))
                    gzip.Write(snapshotBytes, 0, snapshotBytes.Length);
                compressedBytes = output.ToArray();
            }

            string encodedSnapshot = Convert.ToBase64String(compressedBytes);
            const int chunkSize = 2800;
            int chunkTotal = (int)Math.Ceiling(encodedSnapshot.Length / (double)chunkSize);
            for (int chunkIndex = 0; chunkIndex < chunkTotal; chunkIndex++)
            {
                int start = chunkIndex * chunkSize;
                int length = Math.Min(chunkSize, encodedSnapshot.Length - start);
                JObject chunk = new JObject
                {
                    ["kind"] = "catchgame.snapshot.chunk",
                    ["snapshotId"] = (string)snapshot["snapshotId"],
                    ["index"] = chunkIndex,
                    ["total"] = chunkTotal,
                    ["encoding"] = "gzip+base64",
                    ["data"] = encodedSnapshot.Substring(start, length)
                };
                CPH.SetArgument("pubsubMessage", chunk.ToString(Newtonsoft.Json.Formatting.None));
                if (!CPH.RunAction("CatchGame - Publish PubSub Message", true))
                {
                    CPH.LogWarn("Catch Game snapshot stopped: Twitch PubSub chunk " +
                        (chunkIndex + 1) + " of " + chunkTotal + " failed.");
                    return false;
                }
            }

            CPH.LogInfo("Catch Game snapshot published through Twitch Extension PubSub | Players: " + publicPlayers.Count +
                " | Leaderboard entries: " + publicLeaderboard.Count +
                " | Recent events: " + publicEvents.Count + " | Chunks: " + chunkTotal);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError("Catch Game snapshot failed: " + ex.Message);
            return false;
        }
    }

    private Dictionary<string, JObject> BuildTwitchProfiles(JObject players)
    {
        Dictionary<string, JObject> profiles = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> userIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (JProperty entry in players.Properties())
        {
            JObject player = entry.Value as JObject;
            if (player == null) continue;
            string playerId = (string)player["twitchUserId"] ?? entry.Name;
            if (!string.IsNullOrWhiteSpace(playerId)) userIds.Add(playerId);
            JArray collection = player["collection"] as JArray;
            if (collection == null) continue;
            foreach (JToken token in collection)
            {
                JObject item = token as JObject;
                string targetId = item == null ? "" : (string)item["targetUserId"] ?? "";
                if (!string.IsNullOrWhiteSpace(targetId)) userIds.Add(targetId);
            }
        }
        foreach (string userId in userIds)
        {
            try
            {
                var userInfo = CPH.TwitchGetExtendedUserInfoById(userId);
                if (userInfo == null) continue;
                profiles[userId] = new JObject
                {
                    ["username"] = userInfo.UserLogin ?? "",
                    ["displayName"] = userInfo.UserName ?? userInfo.UserLogin ?? "",
                    ["profileImageUrl"] = userInfo.ProfileImageUrl ?? ""
                };
            }
            catch (Exception ex)
            {
                CPH.LogWarn("Catch Game could not load Twitch profile details for user " + userId + ": " + ex.Message);
            }
        }
        return profiles;
    }
    private List<JObject> BuildLeaderboard(JObject players, Dictionary<string, JObject> twitchProfiles)
    {
        List<JObject> rows = new List<JObject>();
        foreach (JProperty entry in players.Properties())
        {
            JObject player = entry.Value as JObject;
            if (player == null) continue;
            JArray collection = player["collection"] as JArray;
            double points = 0.0;
            int uniqueCollectibles = collection == null ? 0 : collection.Count;
            List<string> uniquePeople = new List<string>();
            if (collection != null)
            {
                foreach (JToken itemToken in collection)
                {
                    JObject item = itemToken as JObject;
                    if (item == null) continue;
                    string targetId = (string)item["targetUserId"] ?? (string)item["username"] ?? "";
                    if (!string.IsNullOrWhiteSpace(targetId)) AddUnique(uniquePeople, targetId);
                    double odds = ReadDouble(item["combinedOddsDenominator"], 0.0);
                    if (odds <= 0.0 || double.IsNaN(odds) || double.IsInfinity(odds))
                        odds = ReadDouble(item["baseOddsDenominator"], 0.0);
                    if (odds > 0.0 && !double.IsNaN(odds) && !double.IsInfinity(odds))
                        points += odds;
                }
            }
            string playerId = (string)player["twitchUserId"] ?? entry.Name;
            JObject twitchProfile = twitchProfiles.ContainsKey(playerId) ? twitchProfiles[playerId] : null;
            rows.Add(new JObject
            {
                ["twitchUserId"] = playerId,
                ["displayName"] = twitchProfile == null ? (string)player["displayName"] ?? (string)player["username"] ?? entry.Name : (string)twitchProfile["displayName"] ?? (string)player["displayName"] ?? entry.Name,
                ["username"] = twitchProfile == null ? (string)player["username"] ?? "" : (string)twitchProfile["username"] ?? (string)player["username"] ?? "",
                ["profileImageUrl"] = twitchProfile == null ? "" : (string)twitchProfile["profileImageUrl"] ?? "",
                ["rarityPoints"] = points,
                ["uniqueCollectibles"] = uniqueCollectibles,
                ["uniquePeople"] = uniquePeople.Count
            });
        }

        rows.Sort(delegate(JObject left, JObject right)
        {
            return ReadDouble(right["rarityPoints"], 0.0).CompareTo(ReadDouble(left["rarityPoints"], 0.0));
        });
        return rows;
    }

    private JArray BuildPublicCollection(JArray collection, Dictionary<string, JObject> twitchProfiles)
    {
        JArray result = new JArray();
        if (collection == null) return result;
        foreach (JToken token in collection)
        {
            JObject item = token as JObject;
            if (item == null) continue;
            string targetId = (string)item["targetUserId"] ?? "";
            JObject twitchProfile = twitchProfiles.ContainsKey(targetId) ? twitchProfiles[targetId] : null;
            result.Add(new JObject
            {
                ["targetUserId"] = item["targetUserId"] == null ? JValue.CreateNull() : item["targetUserId"].DeepClone(),
                ["username"] = twitchProfile == null ? (string)item["username"] ?? "" : (string)twitchProfile["username"] ?? (string)item["username"] ?? "",
                ["displayName"] = twitchProfile == null ? (string)item["displayName"] ?? (string)item["username"] ?? "" : (string)twitchProfile["displayName"] ?? (string)item["displayName"] ?? (string)item["username"] ?? "",
                ["profileImageUrl"] = twitchProfile == null ? "" : (string)twitchProfile["profileImageUrl"] ?? "",
                ["baseRarityTier"] = (string)item["baseRarityTier"] ?? "Unclassified",
                ["baseOddsDenominator"] = ReadDouble(item["baseOddsDenominator"], 0.0),
                ["combinedOddsDenominator"] = ReadDouble(item["combinedOddsDenominator"], ReadDouble(item["baseOddsDenominator"], 0.0)),
                ["mutations"] = item["mutations"] == null ? new JArray() : item["mutations"].DeepClone(),
                ["caughtAtUtc"] = item["caughtAtUtc"] == null ? JValue.CreateNull() : item["caughtAtUtc"].DeepClone()
            });
        }
        return result;
    }

    private void AddUnique(List<string> values, string value)
    {
        foreach (string existing in values)
            if (string.Equals(existing, value, StringComparison.OrdinalIgnoreCase)) return;
        values.Add(value);
    }

    private JObject GetCollectionSummary(JArray collection)
    {
        int count = collection == null ? 0 : collection.Count;
        List<string> uniqueTargets = new List<string>();
        double rarestDenominator = 0.0;
        if (collection != null)
        {
            foreach (JToken token in collection)
            {
                JObject item = token as JObject;
                if (item == null) continue;
                string targetId = (string)item["targetUserId"] ?? (string)item["username"] ?? "";
                if (!string.IsNullOrWhiteSpace(targetId)) AddUnique(uniqueTargets, targetId);
                double denominator = ReadDouble(item["combinedOddsDenominator"], ReadDouble(item["baseOddsDenominator"], 0.0));
                if (denominator > rarestDenominator && !double.IsInfinity(denominator) && !double.IsNaN(denominator))
                    rarestDenominator = denominator;
            }
        }
        return new JObject
        {
            ["collectionCount"] = count,
            ["uniquePlayersCount"] = uniqueTargets.Count,
            ["rarestCatchDenominator"] = rarestDenominator
        };
    }

    private JObject GetCatcherProgress(JObject player, JObject config)
    {
        long catches = Math.Max(0L, ReadLong(player["successfulCatches"]));
        JArray rows = config == null ? null : config["catcherProgression"] as JArray;
        JObject selected = null;
        JObject lastRow = null;
        if (rows != null)
        {
            foreach (JToken token in rows)
            {
                JObject row = token as JObject;
                if (row == null) continue;
                lastRow = row;
                if (catches >= ReadLong(row["catches"])) selected = row;
                else break;
            }
        }

        int level = selected == null ? 1 : (int)Math.Max(1L, ReadLong(selected["level"]));
        long currentThreshold = selected == null ? 0L : Math.Max(0L, ReadLong(selected["catches"]));
        double luckBonus = selected == null ? 0.0 : Math.Max(0.0, ReadDouble(selected["mutationLuck"], 0.0));
        long lastThreshold = lastRow == null ? currentThreshold : Math.Max(0L, ReadLong(lastRow["catches"]));
        int lastLevel = lastRow == null ? level : (int)Math.Max(1L, ReadLong(lastRow["level"]));

        if (selected != null && lastRow != null && level == lastLevel && catches > lastThreshold)
        {
            long extraLevels = (catches - lastThreshold) / 5L;
            level += (int)extraLevels;
            luckBonus += extraLevels * 0.01;
            currentThreshold = lastThreshold + (extraLevels * 5L);
        }

        long nextThreshold = currentThreshold + 5L;
        if (rows != null)
        {
            foreach (JToken token in rows)
            {
                JObject row = token as JObject;
                if (row == null) continue;
                long required = ReadLong(row["catches"]);
                if (required > catches)
                {
                    nextThreshold = required;
                    break;
                }
            }
        }

        long catchesForLevel = Math.Max(1L, nextThreshold - currentThreshold);
        long catchesIntoLevel = Math.Max(0L, catches - currentThreshold);
        double progress = Math.Max(0.0, Math.Min(100.0, (catchesIntoLevel / (double)catchesForLevel) * 100.0));
        return new JObject
        {
            ["level"] = level,
            ["nextLevel"] = level + 1,
            ["mutationLuckMultiplier"] = 1.0 + luckBonus,
            ["mutationLuckPercent"] = luckBonus * 100.0,
            ["catchesIntoLevel"] = catchesIntoLevel,
            ["catchesForLevel"] = catchesForLevel,
            ["catchesUntilNextLevel"] = Math.Max(0L, nextThreshold - catches),
            ["progressPercent"] = progress
        };
    }

    private string GetRankName(JObject player, JObject config, DateTimeOffset now)
    {
        JObject catchConfig = config == null ? null : config["catch"] as JObject;
        JObject ranks = catchConfig == null ? null : catchConfig["difficultyMultipliers"] as JObject;
        if (ReadBool(player["isBroadcaster"])) return "Broadcaster";

        JObject subscription = player["subscription"] as JObject;
        bool isSubscribed = subscription != null && ReadBool(subscription["isSubscribed"]);
        DateTimeOffset paidThrough;
        if (isSubscribed && TryDate((string)subscription["paidThroughUtc"], out paidThrough) && paidThrough <= now)
            isSubscribed = false;
        int tier = isSubscribed ? (int)ReadLong(subscription["currentTier"]) : 0;

        JObject moderator = player["moderator"] as JObject;
        string selected = "Follower";
        double selectedMultiplier = ReadDouble(ranks == null ? null : ranks["Follower"], 1.0);
        ChooseRank(ReadBool(moderator == null ? null : moderator["isHeadModerator"]), "HeadModerator", ranks, ref selected, ref selectedMultiplier);
        ChooseRank(ReadBool(moderator == null ? null : moderator["isModerator"]), "Moderator", ranks, ref selected, ref selectedMultiplier);
        if (tier == 3) ChooseRank(true, "Tier3Subscriber", ranks, ref selected, ref selectedMultiplier);
        else if (tier == 2) ChooseRank(true, "Tier2Subscriber", ranks, ref selected, ref selectedMultiplier);
        else if (tier == 1) ChooseRank(true, "Tier1Subscriber", ranks, ref selected, ref selectedMultiplier);
        ChooseRank(ReadBool(player["isVip"]), "VIP", ranks, ref selected, ref selectedMultiplier);
        return selected;
    }

    private void ChooseRank(bool applies, string name, JObject ranks, ref string selected, ref double selectedMultiplier)
    {
        if (!applies || ranks == null || ranks[name] == null) return;
        double multiplier = ReadDouble(ranks[name], 1.0);
        if (multiplier > selectedMultiplier)
        {
            selected = name;
            selectedMultiplier = multiplier;
        }
    }

    private string GetTraitName(JToken token)
    {
        if (token == null || token.Type == JTokenType.Null) return "None";
        if (token.Type == JTokenType.String) return token.ToString();
        JObject obj = token as JObject;
        if (obj != null)
            return (string)obj["name"] ?? (string)obj["trait"] ?? (string)obj["traitName"] ?? "None";
        return token.ToString();
    }

    private string GetTraitTier(string traitName, JObject config)
    {
        if (string.IsNullOrWhiteSpace(traitName) || traitName == "None") return "None";
        JObject traits = config == null ? null : config["traits"] as JObject;
        JArray tiers = traits == null ? null : traits["rollTiers"] as JArray;
        if (tiers == null) return "Unknown";
        foreach (JToken token in tiers)
        {
            JObject tier = token as JObject;
            JArray names = tier == null ? null : tier["traits"] as JArray;
            if (names == null) continue;
            foreach (JToken name in names)
                if (string.Equals(name.ToString(), traitName, StringComparison.OrdinalIgnoreCase))
                    return (string)tier["name"] ?? "Unknown";
        }
        return "Unknown";
    }

    private bool ReadBool(JToken token)
    {
        if (token == null) return false;
        bool value;
        return bool.TryParse(token.ToString(), out value) && value;
    }

    private long ReadLong(JToken token)
    {
        if (token == null) return 0L;
        long value;
        return long.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) ? value : 0L;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
    }

    private bool TryDate(string value, out DateTimeOffset date)
    {
        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out date);
    }
}
