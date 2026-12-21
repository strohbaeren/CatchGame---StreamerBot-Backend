// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Critical Mutation Stuff
// Action ID: 370c388b-c624-46fc-993c-f7d9408ae4c6
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string CalculateAction = "CatchGame - Calculate Catch Difficulty";
    private const string CatchAction = "CatchGame - Execute Catch";
    private const string SyntheticCatcherId = "999999999992";

    public bool Execute()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TwitchCatchGame", "Data");
        string playersPath = Path.Combine(folder, "players.json");
        string backupPath = playersPath + ".bak";
        string configPath = Path.Combine(folder, "config.json");
        if (!File.Exists(playersPath) || !File.Exists(configPath))
        {
            CPH.LogInfo("Catcher-side mutation test failed: players.json or config.json missing.");
            return false;
        }

        string originalPlayers = File.ReadAllText(playersPath);
        bool backupExisted = File.Exists(backupPath);
        string originalBackup = backupExisted ? File.ReadAllText(backupPath) : null;
        bool allTestsPassed = false;
        bool dataRestored = false;
        int passed = 0;
        int total = 0;

        try
        {
            JObject originalRoot = JObject.Parse(originalPlayers);
            JObject originalPlayerMap = originalRoot["players"] as JObject;
            if (originalPlayerMap == null) throw new Exception("players object missing");
            if (originalPlayerMap[SyntheticCatcherId] != null)
                throw new Exception("Synthetic test ID already exists; refusing to overwrite it.");

            string targetId = "";
            string targetLogin = "";
            JObject target = null;
            foreach (JProperty entry in originalPlayerMap.Properties())
            {
                JObject candidate = entry.Value as JObject;
                if (candidate == null) continue;
                string login = (string)candidate["username"] ?? "";
                if (!string.IsNullOrWhiteSpace(login))
                {
                    target = candidate;
                    targetId = entry.Name;
                    targetLogin = login;
                    break;
                }
            }
            if (target == null) throw new Exception("No existing player with a username is available as a test target.");

            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject catchConfig = config["catchCommand"] as JObject;
            JObject mutationChances = catchConfig == null ? null : catchConfig["mutationChancePercent"] as JObject;
            JObject catcherMultipliers = catchConfig == null ? null : catchConfig["catcherTraitMutationMultipliers"] as JObject;
            if (mutationChances == null || catcherMultipliers == null)
                throw new Exception("catchCommand mutation settings missing. Run setup first.");

            JObject testCatcher = new JObject
            {
                ["twitchUserId"] = SyntheticCatcherId,
                ["username"] = "mutation_test_catcher",
                ["displayName"] = "Mutation Test Catcher",
                ["activeTrait"] = JValue.CreateNull(),
                ["watchtimeSeconds"] = 0,
                ["followSeconds"] = 0,
                ["isFollowing"] = false,
                ["successfulCatches"] = 0,
                ["collection"] = new JArray()
            };
            originalPlayerMap[SyntheticCatcherId] = testCatcher;
            File.WriteAllText(playersPath, originalRoot.ToString());

            string[] traits = new string[] { "Prismatic", "Golden Soul", "Voidborn", "Celestial Bloodline" };
            string[] mutations = new string[] { "Rainbow", "Golden", "Void", "Celestial" };
            double[] fallbacks = new double[] { 2.0, 3.0, 3.0, 2.0 };

            for (int i = 0; i < traits.Length; i++)
            {
                string trait = traits[i];
                string mutation = mutations[i];
                double baseChance = ReadDouble(mutationChances[mutation], -1.0);
                JObject mapping = catcherMultipliers[trait] as JObject;
                double bonus = ReadDouble(mapping == null ? null : mapping[mutation], fallbacks[i]);
                if (baseChance <= 0.0 || bonus <= 0.0)
                    throw new Exception("Invalid configured mutation values for " + trait + ".");

                bool targetUnaffected = RunDirectionCase(playersPath, targetLogin, trait, mutation,
                    baseChance, bonus, false, targetId);
                total++;
                if (targetUnaffected) passed++;
                CPH.LogInfo("Mutation direction test | Target has " + trait + "; catcher has no trait; expected base " + mutation + " chance " + baseChance.ToString("0.###", CultureInfo.InvariantCulture) + "% | Passed: " + targetUnaffected);

                bool catcherBoosted = RunDirectionCase(playersPath, targetLogin, trait, mutation,
                    baseChance, bonus, true, targetId);
                total++;
                if (catcherBoosted) passed++;
                double boostedChance = Math.Min(100.0, baseChance * bonus);
                CPH.LogInfo("Mutation direction test | Catcher has " + trait + "; expected " + mutation + " chance " + boostedChance.ToString("0.###", CultureInfo.InvariantCulture) + "% | Passed: " + catcherBoosted);
            }

            // Critical remains catcher-side: target Critical does not affect Just_; catcher Critical makes it exactly 5%.
            bool targetCriticalUnaffected = RunDirectionCase(playersPath, targetLogin, "Critical", "Just_",
                ReadDouble(mutationChances["Just_"], 0.05), 100.0, false, targetId);
            total++;
            if (targetCriticalUnaffected) passed++;
            bool catcherCriticalBoosted = RunDirectionCase(playersPath, targetLogin, "Critical", "Just_",
                ReadDouble(mutationChances["Just_"], 0.05), 100.0, true, targetId);
            total++;
            if (catcherCriticalBoosted) passed++;

            JObject afterTests = JObject.Parse(File.ReadAllText(playersPath));
            JObject afterPlayers = afterTests["players"] as JObject;
            JObject difficultyTarget = afterPlayers == null ? null : afterPlayers[targetId] as JObject;
            if (difficultyTarget == null) throw new Exception("Test target disappeared before Critical difficulty check.");
            difficultyTarget["activeTrait"] = "Critical";
            File.WriteAllText(playersPath, afterTests.ToString());
            CPH.SetArgument("targetUserId", targetId);
            CPH.SetArgument("targetUsername", targetLogin);
            bool calcRan = CPH.RunAction(CalculateAction, true);
            double difficultyTraitMultiplier = GetNumberArg("catchTraitMultiplier", -1.0);
            bool criticalDifficultyRemainsThree = calcRan && Math.Abs(difficultyTraitMultiplier - 3.0) < 0.0001;
            total++;
            if (criticalDifficultyRemainsThree) passed++;

            allTestsPassed = passed == total;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catcher-side mutation test error: " + ex.Message);
        }
        finally
        {
            try
            {
                File.WriteAllText(playersPath, originalPlayers);
                if (backupExisted) File.WriteAllText(backupPath, originalBackup);
                else if (File.Exists(backupPath)) File.Delete(backupPath);
                dataRestored = File.ReadAllText(playersPath) == originalPlayers &&
                    (backupExisted ? File.Exists(backupPath) && File.ReadAllText(backupPath) == originalBackup : !File.Exists(backupPath));
            }
            catch (Exception ex)
            {
                CPH.LogInfo("WARNING: Mutation test could not fully restore player files: " + ex.Message);
            }
            CPH.SetArgument("catchTestMode", false);
            CPH.SetArgument("catchTestCatchChancePercent", -1.0);
            CPH.SetArgument("catchTestForceSuccess", false);
            CPH.SetArgument("catchTestForceFailure", false);
            CPH.SetArgument("catchTestNoMutations", false);
            CPH.SetArgument("catchTestForcedMutations", "");
        }

        CPH.LogInfo("Catcher-side mutation test result | Passed: " + passed + "/" + total +
            " | All four trait target/catcher directions correct: " + allTestsPassed +
            " | Critical difficulty remains 3x: " + (GetNumberArg("catchTraitMultiplier", -1.0) == 3.0) +
            " | Player files restored: " + dataRestored);
        return allTestsPassed && dataRestored;
    }

    private bool RunDirectionCase(string playersPath, string targetLogin, string trait,
        string mutation, double baseChance, double bonus, bool traitOnCatcher, string targetId)
    {
        JObject root = JObject.Parse(File.ReadAllText(playersPath));
        JObject players = root["players"] as JObject;
        JObject target = players == null ? null : players[targetId] as JObject;
        JObject catcher = players == null ? null : players[SyntheticCatcherId] as JObject;
        if (target == null || catcher == null) throw new Exception("Synthetic test profiles missing.");

        target["activeTrait"] = traitOnCatcher ? JValue.CreateNull() : new JValue(trait);
        catcher["activeTrait"] = traitOnCatcher ? new JValue(trait) : JValue.CreateNull();
        File.WriteAllText(playersPath, root.ToString());

        CPH.SetArgument("userId", SyntheticCatcherId);
        CPH.SetArgument("userName", "mutation_test_catcher");
        CPH.SetArgument("user", "Mutation Test Catcher");
        CPH.SetArgument("catchTestMode", true);
        CPH.SetArgument("catchTestTargetUsername", targetLogin);
        CPH.SetArgument("catchTestForceSuccess", true);
        CPH.SetArgument("catchTestForceFailure", false);
        CPH.SetArgument("catchTestCatchChancePercent", 20.0);
        CPH.SetArgument("catchTestNoMutations", false);
        CPH.SetArgument("catchTestForcedMutations", mutation);
        bool ran = CPH.RunAction(CatchAction, true);
        double actualCombinedChancePercent = GetNumberArg("catchCombinedChancePercent", -1.0);
        double expectedMutationRollChance = mutation == "Just_" && !traitOnCatcher
            ? 0.0
            : Math.Min(100.0, baseChance * (traitOnCatcher ? bonus : 1.0));
        // Displayed combined odds intentionally use the unboosted base mutation chance.
        double expectedCombinedChancePercent = 20.0 * (baseChance / 100.0);
        JObject updatedRoot = JObject.Parse(File.ReadAllText(playersPath));
        JObject updatedPlayers = updatedRoot["players"] as JObject;
        JObject updatedCatcher = updatedPlayers == null ? null : updatedPlayers[SyntheticCatcherId] as JObject;
        JArray updatedCollection = updatedCatcher == null ? null : updatedCatcher["collection"] as JArray;
        JObject latest = null;
        if (updatedCollection != null)
        {
            for (int i = updatedCollection.Count - 1; i >= 0; i--)
            {
                JObject candidate = updatedCollection[i] as JObject;
                if (candidate == null) continue;
                if (string.Equals((string)candidate["username"] ?? "", targetLogin, StringComparison.OrdinalIgnoreCase) &&
                    candidate["mutations"] != null && candidate["mutations"].ToString().IndexOf(mutation, StringComparison.OrdinalIgnoreCase) >= 0)
                { latest = candidate; break; }
            }
        }
        double storedActualMutationProbability = ReadDouble(latest == null ? null : latest["actualMutationRollProbability"], -1.0);
        string catcherTrait = GetStringArg("catchCatcherTraitName", "");
        string expectedTrait = traitOnCatcher ? trait : "";
        bool identityCorrect = string.Equals(catcherTrait, expectedTrait, StringComparison.OrdinalIgnoreCase);
        bool displayProbabilityCorrect = Math.Abs(actualCombinedChancePercent - expectedCombinedChancePercent) <=
            Math.Max(0.0001, expectedCombinedChancePercent * 0.001);
        bool actualRollProbabilityCorrect = Math.Abs(storedActualMutationProbability - expectedMutationRollChance / 100.0) <= 0.000001;
        return ran && displayProbabilityCorrect && actualRollProbabilityCorrect && identityCorrect;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
    }

    private double GetNumberArg(string name, double fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        double parsed;
        return double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any,
            CultureInfo.InvariantCulture, out parsed) && !double.IsNaN(parsed) && !double.IsInfinity(parsed) ? parsed : fallback;
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
    }
}
