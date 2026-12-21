// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Catch Command
// Action ID: cd559cef-34c6-4fef-aa10-ec70f43a3320
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        string dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "TwitchCatchGame", "Data"
        );
        string playersPath = Path.Combine(dataFolder, "players.json");
        if (!File.Exists(playersPath))
        {
            CPH.LogInfo("Catch deduplication test failed: players.json was not found.");
            return false;
        }

        string originalPlayers = File.ReadAllText(playersPath);
        string backupPath = playersPath + ".bak";
        bool backupExisted = File.Exists(backupPath);
        string originalBackup = backupExisted ? File.ReadAllText(backupPath) : null;
        const string syntheticCatcherId = "999999999995";

        bool plainAdded = false;
        bool weakerDuplicateRejected = false;
        bool differentMutationVariantAdded = false;
        bool rarerSameVariantUpgraded = false;
        bool mutationOrderIgnored = false;
        bool legacyDuplicateCleaned = false;
        bool failedCatchUnchanged = false;
        bool successfulCatchCountPreserved = false;
        bool messagesCorrect = false;
        bool restored = false;
        string plainMessage = "";
        string failureMessage = "";

        try
        {
            CPH.SetArgument("userId", syntheticCatcherId);
            CPH.SetArgument("userName", "catch_test_user");
            CPH.SetArgument("user", "Catch Test User");
            CPH.SetArgument("catchTestMode", true);
            CPH.SetArgument("catchTestTargetUsername", "ca11meoskar");
            CPH.SetArgument("catchTestForceSuccess", true);
            CPH.SetArgument("catchTestForceFailure", false);
            CPH.SetArgument("catchTestCatchChancePercent", 20.0);
            CPH.SetArgument("catchTestNoMutations", true);
            CPH.SetArgument("catchTestForcedMutations", "");

            CPH.SetArgument("catchMessage", "");
            CPH.LogInfo("Catch dedup test 1/7: first basic catch should be added...");
            bool run1 = CPH.RunAction("CatchGame - Execute Catch", true);
            plainMessage = GetStringArg("catchMessage", "");
            JObject catcher = GetTestCatcher(playersPath, syntheticCatcherId);
            JArray collection = catcher == null ? null : catcher["collection"] as JArray;
            JObject plain = FindVariant(collection, "ca11meoskar", "");
            double originalPlainOdds = GetOdds(plain);
            plainAdded = run1 && GetStringArg("catchCollectionUpdateStatus", "") == "Added" &&
                collection != null && collection.Count == 1 && plain != null &&
                Math.Abs(originalPlainOdds - 5.0) < 0.0001;

            CPH.SetArgument("catchTestCatchChancePercent", 50.0);
            CPH.SetArgument("catchMessage", "");
            CPH.LogInfo("Catch dedup test 2/7: weaker repeat of the same basic variant should not be stored...");
            bool run2 = CPH.RunAction("CatchGame - Execute Catch", true);
            catcher = GetTestCatcher(playersPath, syntheticCatcherId);
            collection = catcher == null ? null : catcher["collection"] as JArray;
            plain = FindVariant(collection, "ca11meoskar", "");
            weakerDuplicateRejected = run2 && GetStringArg("catchCollectionUpdateStatus", "") == "KeptExisting" &&
                collection != null && collection.Count == 1 && plain != null &&
                Math.Abs(GetOdds(plain) - originalPlainOdds) < 0.0001;

            CPH.SetArgument("catchTestCatchChancePercent", 20.0);
            CPH.SetArgument("catchTestNoMutations", false);
            CPH.SetArgument("catchTestForcedMutations", "Golden,Frozen");
            CPH.SetArgument("catchMessage", "");
            CPH.LogInfo("Catch dedup test 3/7: Golden + Frozen should be stored separately from basic...");
            bool run3 = CPH.RunAction("CatchGame - Execute Catch", true);
            catcher = GetTestCatcher(playersPath, syntheticCatcherId);
            collection = catcher == null ? null : catcher["collection"] as JArray;
            JObject combo = FindVariant(collection, "ca11meoskar", "Frozen+Golden");
            double originalComboOdds = GetOdds(combo);
            differentMutationVariantAdded = run3 && GetStringArg("catchCollectionUpdateStatus", "") == "Added" &&
                collection != null && collection.Count == 2 && FindVariant(collection, "ca11meoskar", "") != null &&
                combo != null && originalComboOdds > originalPlainOdds;

            CPH.SetArgument("catchTestCatchChancePercent", 1.0);
            CPH.SetArgument("catchTestForcedMutations", "Frozen,Golden");
            CPH.SetArgument("catchMessage", "");
            CPH.LogInfo("Catch dedup test 4/7: rarer Golden + Frozen repeat should upgrade the existing variant...");
            bool run4 = CPH.RunAction("CatchGame - Execute Catch", true);
            catcher = GetTestCatcher(playersPath, syntheticCatcherId);
            collection = catcher == null ? null : catcher["collection"] as JArray;
            JObject upgradedCombo = FindVariant(collection, "ca11meoskar", "Golden+Frozen");
            rarerSameVariantUpgraded = run4 && GetStringArg("catchCollectionUpdateStatus", "") == "Upgraded" &&
                collection != null && collection.Count == 2 && upgradedCombo != null &&
                GetOdds(upgradedCombo) > originalComboOdds;
            mutationOrderIgnored = upgradedCombo != null &&
                GetMutationKey(upgradedCombo) == "FROZEN+GOLDEN";

            CPH.SetArgument("catchTestCatchChancePercent", 10.0);
            CPH.SetArgument("catchTestForcedMutations", "Golden");
            CPH.SetArgument("catchMessage", "");
            CPH.LogInfo("Catch dedup test 5/7: Golden-only should be a separate variant...");
            bool run5 = CPH.RunAction("CatchGame - Execute Catch", true);
            catcher = GetTestCatcher(playersPath, syntheticCatcherId);
            collection = catcher == null ? null : catcher["collection"] as JArray;
            differentMutationVariantAdded = differentMutationVariantAdded && run5 &&
                GetStringArg("catchCollectionUpdateStatus", "") == "Added" && collection != null &&
                collection.Count == 3 && FindVariant(collection, "ca11meoskar", "Golden") != null;

            JObject root = JObject.Parse(File.ReadAllText(playersPath));
            JObject players = root["players"] as JObject;
            catcher = players == null ? null : players[syntheticCatcherId] as JObject;
            collection = catcher == null ? null : catcher["collection"] as JArray;
            plain = FindVariant(collection, "ca11meoskar", "");
            if (collection != null && plain != null)
            {
                JObject weakLegacyDuplicate = (JObject)plain.DeepClone();
                weakLegacyDuplicate["combinedOddsDenominator"] = 1.0;
                weakLegacyDuplicate["baseOddsDenominator"] = 1.0;
                collection.Add(weakLegacyDuplicate);
                File.WriteAllText(playersPath, root.ToString());
            }

            CPH.SetArgument("catchTestCatchChancePercent", 10.0);
            CPH.SetArgument("catchTestForcedMutations", "Void");
            CPH.SetArgument("catchMessage", "");
            CPH.LogInfo("Catch dedup test 6/7: successful catch should consolidate a legacy duplicate...");
            bool run6 = CPH.RunAction("CatchGame - Execute Catch", true);
            catcher = GetTestCatcher(playersPath, syntheticCatcherId);
            collection = catcher == null ? null : catcher["collection"] as JArray;
            int plainVariantCount = CountVariants(collection, "ca11meoskar", "");
            JObject voidVariant = FindVariant(collection, "ca11meoskar", "Void");
            legacyDuplicateCleaned = run6 && GetStringArg("catchCollectionUpdateStatus", "") == "Added" &&
                collection != null && collection.Count == 4 && plainVariantCount == 1 && voidVariant != null;

            CPH.SetArgument("catchTestForceSuccess", false);
            CPH.SetArgument("catchTestForceFailure", true);
            CPH.SetArgument("catchTestNoMutations", true);
            CPH.SetArgument("catchTestForcedMutations", "");
            CPH.SetArgument("catchTestCatchChancePercent", 20.0);
            CPH.SetArgument("catchMessage", "");
            CPH.LogInfo("Catch dedup test 7/7: failed catch must leave the unique collection unchanged...");
            bool run7 = CPH.RunAction("CatchGame - Execute Catch", true);
            failureMessage = GetStringArg("catchMessage", "");
            catcher = GetTestCatcher(playersPath, syntheticCatcherId);
            collection = catcher == null ? null : catcher["collection"] as JArray;
            long successfulCatches = catcher == null ? -1 : ReadLong(catcher["successfulCatches"]);
            failedCatchUnchanged = run7 && collection != null && collection.Count == 4 &&
                CountVariants(collection, "ca11meoskar", "") == 1;
            successfulCatchCountPreserved = successfulCatches == 6;
            messagesCorrect = !string.IsNullOrWhiteSpace(plainMessage) &&
                plainMessage.Contains("Catch chance:") &&
                failureMessage == "@Catch Test User failed to catch @Ca11MeOskar!";
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catch deduplication test error: " + ex.Message);
        }
        finally
        {
            try
            {
                File.WriteAllText(playersPath, originalPlayers);
                if (backupExisted) File.WriteAllText(backupPath, originalBackup);
                else if (File.Exists(backupPath)) File.Delete(backupPath);
                restored = File.ReadAllText(playersPath) == originalPlayers &&
                    (backupExisted ? File.ReadAllText(backupPath) == originalBackup : !File.Exists(backupPath));
            }
            catch (Exception ex)
            {
                CPH.LogInfo("WARNING: Catch dedup test could not fully restore player data: " + ex.Message);
            }
            CPH.SetArgument("catchTestMode", false);
            CPH.SetArgument("catchTestCatchChancePercent", -1.0);
            CPH.SetArgument("catchTestForceSuccess", false);
            CPH.SetArgument("catchTestForceFailure", false);
            CPH.SetArgument("catchTestNoMutations", false);
            CPH.SetArgument("catchTestForcedMutations", "");
        }

        CPH.LogInfo(
            "Catch deduplication test result | Basic catch added: " + plainAdded +
            " | Weaker basic duplicate rejected: " + weakerDuplicateRejected +
            " | Different mutation variants retained: " + differentMutationVariantAdded +
            " | Rarer same variant upgraded: " + rarerSameVariantUpgraded +
            " | Mutation order ignored: " + mutationOrderIgnored +
            " | Legacy duplicate consolidated: " + legacyDuplicateCleaned +
            " | Failed catch unchanged: " + failedCatchUnchanged +
            " | Successful catches still counted: " + successfulCatchCountPreserved +
            " | Messages correct: " + messagesCorrect +
            " | Original files restored: " + restored
        );

        return plainAdded && weakerDuplicateRejected && differentMutationVariantAdded &&
            rarerSameVariantUpgraded && mutationOrderIgnored && legacyDuplicateCleaned &&
            failedCatchUnchanged && successfulCatchCountPreserved && messagesCorrect && restored;
    }

    private JObject GetTestCatcher(string playersPath, string catcherId)
    {
        JObject root = JObject.Parse(File.ReadAllText(playersPath));
        JObject players = root["players"] as JObject;
        return players == null ? null : players[catcherId] as JObject;
    }

    private JObject FindVariant(JArray collection, string username, string mutationKey)
    {
        if (collection == null) return null;
        foreach (JToken token in collection)
        {
            JObject item = token as JObject;
            if (item == null) continue;
            string target = (string)item["username"] ?? "";
            string id = (string)item["targetUserId"] ?? "";
            if (!string.Equals(target, username, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(id, username, StringComparison.OrdinalIgnoreCase)) continue;
            if (GetMutationKey(item) == NormalizeMutationKey(mutationKey)) return item;
        }
        return null;
    }

    private int CountVariants(JArray collection, string username, string mutationKey)
    {
        int count = 0;
        if (collection == null) return 0;
        foreach (JToken token in collection)
        {
            JObject item = token as JObject;
            if (item == null) continue;
            string target = (string)item["username"] ?? "";
            string id = (string)item["targetUserId"] ?? "";
            if ((string.Equals(target, username, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(id, username, StringComparison.OrdinalIgnoreCase)) &&
                GetMutationKey(item) == NormalizeMutationKey(mutationKey)) count++;
        }
        return count;
    }

    private string GetMutationKey(JObject item)
    {
        JArray array = item["mutations"] as JArray;
        System.Collections.Generic.List<string> values = new System.Collections.Generic.List<string>();
        if (array != null)
            foreach (JToken token in array)
            {
                string value = token == null ? "" : token.ToString().Trim().ToUpperInvariant();
                if (value.Length > 0 && !values.Contains(value)) values.Add(value);
            }
        values.Sort(StringComparer.OrdinalIgnoreCase);
        return string.Join("+", values.ToArray());
    }

    private string NormalizeMutationKey(string key)
    {
        System.Collections.Generic.List<string> values = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrWhiteSpace(key))
            foreach (string part in key.Split(new char[] { '+', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string value = part.Trim().ToUpperInvariant();
                if (value.Length > 0 && !values.Contains(value)) values.Add(value);
            }
        values.Sort(StringComparer.OrdinalIgnoreCase);
        return string.Join("+", values.ToArray());
    }

    private double GetOdds(JObject item)
    {
        if (item == null) return 0.0;
        double value;
        if (double.TryParse(item["combinedOddsDenominator"] == null ? "" : item["combinedOddsDenominator"].ToString(),
            System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out value)) return value;
        return 0.0;
    }

    private long ReadLong(JToken token)
    {
        long value;
        return token != null && long.TryParse(token.ToString(), out value) ? value : 0;
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? fallback;
    }
}
