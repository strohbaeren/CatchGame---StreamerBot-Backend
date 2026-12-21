// Extracted from Streamer.bot 1.1.5 action: CatchGame - Collection Cleanup
// Action ID: b163f807-6d3f-471e-bbcc-d14cfd666a75
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        bool testMode = GetBoolArg("catchDedupTestMode", false);
        try
        {
            JObject root;
            string playersPath = "";
            if (testMode)
            {
                string json = GetStringArg("catchDedupTestPlayersJson", "");
                if (string.IsNullOrWhiteSpace(json))
                {
                    CPH.LogInfo("Dedup migration test failed: synthetic player JSON is missing.");
                    return false;
                }
                root = JObject.Parse(json);
            }
            else
            {
                string dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TwitchCatchGame", "Data");
                playersPath = Path.Combine(dataFolder, "players.json");
                if (!File.Exists(playersPath))
                {
                    CPH.LogInfo("Dedup migration stopped: players.json was not found.");
                    return false;
                }
                root = JObject.Parse(File.ReadAllText(playersPath));
            }

            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("Dedup migration stopped: players object is missing.");
                return false;
            }

            int playersChecked = 0;
            int playersChanged = 0;
            int entriesBefore = 0;
            int entriesAfter = 0;
            foreach (JProperty playerProperty in players.Properties())
            {
                JObject player = playerProperty.Value as JObject;
                if (player == null) continue;
                JArray collection = player["collection"] as JArray;
                if (collection == null) continue;

                playersChecked++;
                int before = collection.Count;
                JArray unique = DeduplicateCollection(collection);
                int after = unique.Count;
                entriesBefore += before;
                entriesAfter += after;
                if (after < before)
                {
                    player["collection"] = unique;
                    playersChanged++;
                }
            }

            int removed = entriesBefore - entriesAfter;
            CPH.SetArgument("catchDedupPlayersChecked", playersChecked);
            CPH.SetArgument("catchDedupPlayersChanged", playersChanged);
            CPH.SetArgument("catchDedupEntriesBefore", entriesBefore);
            CPH.SetArgument("catchDedupEntriesAfter", entriesAfter);
            CPH.SetArgument("catchDedupEntriesRemoved", removed);
            CPH.SetArgument("catchDedupResultJson", root.ToString());

            if (!testMode && removed > 0)
            {
                string backupPath = playersPath + ".pre-dedupe-" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".bak";
                File.Copy(playersPath, backupPath, false);
                File.WriteAllText(playersPath, root.ToString());
                CPH.LogInfo("Dedup migration backup created: " + backupPath);
            }

            CPH.LogInfo(
                "Collection dedup migration complete | Players checked: " + playersChecked +
                " | Players changed: " + playersChanged +
                " | Entries before: " + entriesBefore +
                " | Entries after: " + entriesAfter +
                " | Duplicate entries removed: " + removed +
                " | File written: " + (!testMode && removed > 0)
            );
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Collection dedup migration error: " + ex.Message);
            return false;
        }
    }

    private JArray DeduplicateCollection(JArray source)
    {
        List<string> keyOrder = new List<string>();
        Dictionary<string, JObject> bestByKey = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
        int index = 0;
        foreach (JToken token in source)
        {
            JObject item = token as JObject;
            if (item == null) { index++; continue; }
            string key = GetCollectionVariantKey(item);
            if (string.IsNullOrWhiteSpace(key)) key = "__unkeyed_entry_" + index.ToString(CultureInfo.InvariantCulture);
            JObject existing;
            if (!bestByKey.TryGetValue(key, out existing))
            {
                bestByKey[key] = item;
                keyOrder.Add(key);
            }
            else if (GetOdds(item) > GetOdds(existing))
            {
                bestByKey[key] = item;
            }
            index++;
        }
        JArray result = new JArray();
        foreach (string key in keyOrder) result.Add(bestByKey[key].DeepClone());
        return result;
    }

    private string GetCollectionVariantKey(JObject item)
    {
        string targetKey = ((string)item["targetUserId"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["username"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["displayName"] ?? "").Trim();
        if (targetKey.Length == 0) return "";

        List<string> mutations = new List<string>();
        JArray array = item["mutations"] as JArray;
        if (array != null)
        {
            foreach (JToken token in array)
            {
                string raw = token == null ? "" : token.ToString().Trim();
                if (raw.Length == 0) continue;
                string canonical = CanonicalMutation(raw);
                if (canonical.Length == 0) canonical = raw;
                if (!ContainsIgnoreCase(mutations, canonical)) mutations.Add(canonical);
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
                if (canonical.Length > 0 && !ContainsIgnoreCase(mutations, canonical)) mutations.Add(canonical);
            }
        }
        mutations.Sort(StringComparer.OrdinalIgnoreCase);
        return targetKey.ToUpperInvariant() + "\u001f" +
            (mutations.Count == 0 ? "NONE" : string.Join("+", mutations.ToArray()).ToUpperInvariant());
    }

    private bool ContainsIgnoreCase(List<string> values, string target)
    {
        foreach (string value in values)
            if (string.Equals(value, target, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private string CanonicalMutation(string name)
    {
        foreach (string value in new string[] { "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_" })
            if (string.Equals(value, name, StringComparison.OrdinalIgnoreCase)) return value;
        return "";
    }

    private double GetOdds(JObject item)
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

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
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
