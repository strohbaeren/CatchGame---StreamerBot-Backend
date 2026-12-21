// Extracted from Streamer.bot 1.1.5 action: CatchGame - Show Top Catchers
// Action ID: 937c7e72-ae19-407e-a1a1-30c34299ced7
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const int LeaderboardSize = 3;

    private class PlayerScore
    {
        public string PlayerId;
        public string Username;
        public string DisplayName;
        public long SuccessfulCatches;
        public int UniqueCollectibles;
        public double RarityPoints;
    }

    public bool Execute()
    {
        bool testMode = GetBoolArg("topCatchersTestMode", false);
        try
        {
            JObject players;
            if (testMode)
            {
                string fixture = GetStringArg("topCatchersTestPlayersJson", "");
                if (string.IsNullOrWhiteSpace(fixture))
                {
                    CPH.LogInfo("Top catchers test failed: test players JSON was not supplied.");
                    return false;
                }
                JObject fixtureRoot = JObject.Parse(fixture);
                players = fixtureRoot["players"] as JObject;
            }
            else
            {
                string dataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "TwitchCatchGame", "Data"
                );
                string playersPath = Path.Combine(dataFolder, "players.json");
                if (!File.Exists(playersPath))
                {
                    CPH.SendMessage("The catch game is not ready yet.", true, true);
                    CPH.LogInfo("Top catchers failed: players.json is missing.");
                    return false;
                }

                JObject root = JObject.Parse(File.ReadAllText(playersPath));
                players = root["players"] as JObject;
            }

            if (players == null)
            {
                CPH.LogInfo("Top catchers failed: players object is missing.");
                if (!testMode) CPH.SendMessage("The catch game data could not be read.", true, true);
                return false;
            }

            List<PlayerScore> scores = new List<PlayerScore>();
            foreach (JProperty playerProperty in players.Properties())
            {
                JObject player = playerProperty.Value as JObject;
                if (player == null) continue;

                JArray collection = player["collection"] as JArray;
                if (collection == null || collection.Count == 0) continue;

                List<JObject> uniqueEntries = GetBestUniqueEntries(collection);
                double points = 0.0;
                int scoredEntries = 0;
                foreach (JObject collectible in uniqueEntries)
                {
                    double entryPoints = GetCombinedOddsDenominator(collectible);
                    if (entryPoints <= 0.0 || double.IsNaN(entryPoints) || double.IsInfinity(entryPoints))
                        continue;

                    if (points > double.MaxValue - entryPoints)
                        points = double.MaxValue;
                    else
                        points += entryPoints;
                    scoredEntries++;
                }

                if (scoredEntries == 0 || points <= 0.0) continue;

                string username = ((string)player["username"] ?? "").Trim();
                string displayName = ((string)player["displayName"] ?? username).Trim();
                if (string.IsNullOrWhiteSpace(displayName)) displayName = username;
                if (string.IsNullOrWhiteSpace(displayName)) displayName = playerProperty.Name;

                PlayerScore score = new PlayerScore();
                score.PlayerId = playerProperty.Name;
                score.Username = username;
                score.DisplayName = displayName;
                score.SuccessfulCatches = ReadLong(player["successfulCatches"]);
                score.UniqueCollectibles = scoredEntries;
                score.RarityPoints = points;
                scores.Add(score);
            }

            scores.Sort(delegate(PlayerScore a, PlayerScore b)
            {
                int pointsComparison = b.RarityPoints.CompareTo(a.RarityPoints);
                if (pointsComparison != 0) return pointsComparison;

                int collectionComparison = b.UniqueCollectibles.CompareTo(a.UniqueCollectibles);
                if (collectionComparison != 0) return collectionComparison;

                int catchesComparison = b.SuccessfulCatches.CompareTo(a.SuccessfulCatches);
                if (catchesComparison != 0) return catchesComparison;

                return StringComparer.OrdinalIgnoreCase.Compare(a.DisplayName, b.DisplayName);
            });

            int resultCount = Math.Min(LeaderboardSize, scores.Count);
            string message = BuildLeaderboardMessage(scores, resultCount);
            JArray resultJson = new JArray();
            for (int i = 0; i < resultCount; i++)
            {
                PlayerScore score = scores[i];
                resultJson.Add(new JObject
                {
                    ["rank"] = i + 1,
                    ["playerId"] = score.PlayerId,
                    ["username"] = score.Username,
                    ["displayName"] = score.DisplayName,
                    ["rarityPoints"] = score.RarityPoints,
                    ["uniqueCollectibles"] = score.UniqueCollectibles,
                    ["successfulCatches"] = score.SuccessfulCatches
                });
            }

            CPH.SetArgument("topCatchersMessage", message);
            CPH.SetArgument("topCatchersResultsJson", resultJson.ToString(Newtonsoft.Json.Formatting.None));
            CPH.SetArgument("topCatchersResultCount", resultCount);
            CPH.SetArgument("topCatchersScoredPlayerCount", scores.Count);

            if (testMode)
                CPH.LogInfo("TOP CATCHERS TEST MESSAGE: " + message);
            else
                CPH.SendMessage(message, true, true);

            CPH.LogInfo("Top catchers shown | Ranked: " + resultCount + " | Players with rarity scores: " + scores.Count);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Top catchers error: " + ex.Message);
            if (!testMode) CPH.SendMessage("I couldn't load the top catchers leaderboard right now.", true, true);
            return false;
        }
    }

    private string BuildLeaderboardMessage(List<PlayerScore> scores, int resultCount)
    {
        if (resultCount <= 0)
            return "Top Catchers | No scored collectibles yet. Be the first to start collecting!";

        List<string> parts = new List<string>();
        for (int i = 0; i < resultCount; i++)
        {
            PlayerScore score = scores[i];
            string part = "#" + (i + 1).ToString(CultureInfo.InvariantCulture) +
                " @" + score.DisplayName + " " + FormatPoints(score.RarityPoints) + " pts" +
                " (" + score.UniqueCollectibles.ToString("N0", CultureInfo.InvariantCulture) + " unique)";
            parts.Add(part);
        }
        return "Top Catchers | " + string.Join(" | ", parts.ToArray());
    }

    private List<JObject> GetBestUniqueEntries(JArray collection)
    {
        List<string> keyOrder = new List<string>();
        Dictionary<string, JObject> bestByKey = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
        int index = 0;
        foreach (JToken token in collection)
        {
            JObject item = token as JObject;
            if (item == null)
            {
                index++;
                continue;
            }

            string key = GetVariantKey(item);
            if (string.IsNullOrWhiteSpace(key))
                key = "__UNKEYED_ENTRY__" + index.ToString(CultureInfo.InvariantCulture);

            JObject existing;
            if (!bestByKey.TryGetValue(key, out existing))
            {
                bestByKey[key] = item;
                keyOrder.Add(key);
            }
            else if (GetCombinedOddsDenominator(item) > GetCombinedOddsDenominator(existing))
            {
                bestByKey[key] = item;
            }
            index++;
        }

        List<JObject> result = new List<JObject>();
        foreach (string key in keyOrder)
            result.Add(bestByKey[key]);
        return result;
    }

    private string GetVariantKey(JObject item)
    {
        string targetKey = ((string)item["targetUserId"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["username"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["displayName"] ?? "").Trim();
        if (targetKey.Length == 0) return "";

        List<string> mutations = new List<string>();
        JArray mutationArray = item["mutations"] as JArray;
        if (mutationArray != null)
        {
            foreach (JToken token in mutationArray)
            {
                string raw = token == null ? "" : token.ToString().Trim();
                if (raw.Length == 0) continue;
                string canonical = CanonicalMutation(raw);
                if (canonical.Length == 0) canonical = raw;
                bool found = false;
                foreach (string existing in mutations)
                    if (string.Equals(existing, canonical, StringComparison.OrdinalIgnoreCase)) { found = true; break; }
                if (!found) mutations.Add(canonical);
            }
        }
        else if (item["mutations"] != null && item["mutations"].Type == JTokenType.String)
        {
            string[] parts = item["mutations"].ToString().Split(new char[] { '+', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string raw = part.Trim();
                string canonical = CanonicalMutation(raw);
                if (canonical.Length == 0) canonical = raw;
                bool found = false;
                foreach (string existing in mutations)
                    if (string.Equals(existing, canonical, StringComparison.OrdinalIgnoreCase)) { found = true; break; }
                if (canonical.Length > 0 && !found) mutations.Add(canonical);
            }
        }

        mutations.Sort(StringComparer.OrdinalIgnoreCase);
        return targetKey.ToUpperInvariant() + "\u001f" +
            (mutations.Count == 0 ? "NONE" : string.Join("+", mutations.ToArray()).ToUpperInvariant());
    }

    private string CanonicalMutation(string value)
    {
        string[] known = new string[] { "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_" };
        foreach (string mutation in known)
            if (string.Equals(mutation, value, StringComparison.OrdinalIgnoreCase)) return mutation;
        return "";
    }

    private double GetCombinedOddsDenominator(JObject item)
    {
        int calculationVersion = (int)ReadDouble(item["rarityCalculationVersion"], 0.0);
        double baseOdds = ReadDouble(item["baseOddsDenominator"], 0.0);
        if (calculationVersion >= 2)
        {
            double combined = ReadDouble(item["combinedOddsDenominator"], 0.0);
            if (combined > 0.0 && !double.IsInfinity(combined) && !double.IsNaN(combined)) return combined;
        }
        if (baseOdds > 0.0)
        {
            double baseMutationProbability = 1.0;
            JArray mutations = item["mutations"] as JArray;
            if (mutations != null)
            {
                JObject storedBaseChances = item["mutationBaseChancePercent"] as JObject;
                foreach (JToken mutationToken in mutations)
                {
                    string mutation = mutationToken == null ? "" : mutationToken.ToString().Trim();
                    double chance = ReadDouble(storedBaseChances == null ? null : storedBaseChances[mutation], GetDefaultMutationChance(mutation));
                    if (chance > 0.0) baseMutationProbability *= chance / 100.0;
                }
            }
            return baseMutationProbability > 0.0 ? baseOdds / baseMutationProbability : baseOdds;
        }
        double legacyCombined = ReadDouble(item["combinedOddsDenominator"], 0.0);
        return legacyCombined > 0.0 && !double.IsInfinity(legacyCombined) && !double.IsNaN(legacyCombined) ? legacyCombined : 0.0;
    }

    private double GetDefaultMutationChance(string mutation)
    {
        if (mutation == "Golden") return 15.0;
        if (mutation == "Frozen") return 8.0;
        if (mutation == "Void") return 5.0;
        if (mutation == "Rainbow") return 3.0;
        if (mutation == "Celestial") return 1.5;
        if (mutation == "Corrupted") return 1.0;
        if (mutation == "Just_") return 0.05;
        return 0.0;
    }

    private string FormatPoints(double value)
    {
        if (value >= 1000000000000.0)
            return (value / 1000000000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "T";
        if (value >= 1000000000.0)
            return (value / 1000000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "B";
        if (value >= 1000000.0)
            return (value / 1000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "M";
        if (value >= 1000.0)
            return (value / 1000.0).ToString("0.##", CultureInfo.InvariantCulture) + "K";
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
    }

    private long ReadLong(JToken token)
    {
        if (token == null) return 0;
        long value;
        return long.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
    }

    private bool GetBoolArg(string name, bool fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        bool parsed;
        return bool.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out parsed) ? parsed : fallback;
    }
}
