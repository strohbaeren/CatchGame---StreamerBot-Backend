// Extracted from Streamer.bot 1.1.5 action: CatchGame - Show Catch Stats
// Action ID: ff975d9d-a39e-492d-a14b-74640249b7f2
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string CalculateAction = "CatchGame - Calculate Catch Difficulty";

    public bool Execute()
    {
        bool testMode = GetBoolArg("catchStatsTestMode", false);
        try
        {
            string callerId = GetStringArg("userId", "").Trim();
            string callerLogin = GetStringArg("userName", "").Trim();
            string callerDisplay = GetStringArg("user", callerLogin).Trim();

            string commandInput0 = testMode
                ? GetStringArg("catchStatsTestInput0", "")
                : GetStringArg("input0", "");
            string commandRawInput = testMode
                ? GetStringArg("catchStatsTestRawInput", "")
                : GetStringArg("rawInput", "");
            string requestedTarget = GetFirstCommandArgument(commandInput0, commandRawInput);
            CPH.LogInfo("Catch stats request | Caller: " + callerDisplay +
                " | input0: [" + commandInput0 + "] | rawInput: [" + commandRawInput +
                "] | Selected target: [" + requestedTarget + "]");

            if (testMode)
            {
                callerId = GetStringArg("catchStatsTestUserId", callerId).Trim();
                callerLogin = GetStringArg("catchStatsTestUsername", callerLogin).Trim();
                callerDisplay = GetStringArg("catchStatsTestDisplayName", callerDisplay).Trim();
            }

            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string playersPath = Path.Combine(dataFolder, "players.json");
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(playersPath) || !File.Exists(configPath))
            {
                if (!testMode) CPH.SendMessage("The catch game is not ready yet.", true, true);
                CPH.LogInfo("Catch stats failed: players.json or config.json is missing.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(playersPath));
            JObject config = JObject.Parse(File.ReadAllText(configPath));

            if (testMode && GetBoolArg("catchStatsTestLevelOnly", false))
            {
                string testCountText = GetStringArg("catchStatsTestSuccessfulCatches", "0");
                long testCatchCount;
                if (!long.TryParse(testCountText, NumberStyles.Integer, CultureInfo.InvariantCulture, out testCatchCount))
                {
                    CPH.LogInfo("Catch stats progression test received an invalid catch count: " + testCountText);
                    return false;
                }

                bool testConfigValid;
                int testLevel = GetCatcherLevel(config["catcherProgression"], testCatchCount, out testConfigValid);
                CPH.SetArgument("catchStatsTestedLevel", testLevel);
                CPH.SetArgument("catchStatsTestedCatches", testCatchCount);
                CPH.SetArgument("catchStatsTestProgressionConfigValid", testConfigValid);
                CPH.LogInfo("Catch stats progression check | Catches: " + testCatchCount +
                    " | Level: " + testLevel + " | Config valid: " + testConfigValid);
                return true;
            }

            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("Catch stats failed: players object is missing.");
                return false;
            }

            string resolvedId;
            JObject player = FindPlayer(players, requestedTarget, callerId, callerLogin, callerDisplay, out resolvedId);
            bool viewingOtherPlayer = !string.IsNullOrWhiteSpace(requestedTarget);
            if (player == null)
            {
                string missingName = CleanTargetName(requestedTarget);
                if (string.IsNullOrWhiteSpace(missingName)) missingName = callerDisplay;
                if (!testMode)
                {
                    string missingProfileMessage = viewingOtherPlayer
                        ? "@" + missingName + " hasn't been added to the catch game yet. They need to send a chat message first."
                        : "@" + missingName + ", your catch profile isn't ready yet. Send a chat message and try again.";
                    CPH.SendMessage(missingProfileMessage, true, true);
                }
                CPH.LogInfo("Catch stats stopped: player profile not found for " + missingName + ".");
                return true;
            }

            string targetLogin = (string)player["username"] ?? callerLogin;
            string targetDisplay = (string)player["displayName"] ?? targetLogin;
            if (string.IsNullOrWhiteSpace(targetDisplay)) targetDisplay = targetLogin;
            if (string.IsNullOrWhiteSpace(targetDisplay)) targetDisplay = resolvedId;

            long successfulCatches = ReadLong(player["successfulCatches"]);
            bool progressionConfigValid;
            int level = GetCatcherLevel(config["catcherProgression"], successfulCatches, out progressionConfigValid);

            CPH.SetArgument("targetUserId", resolvedId);
            CPH.SetArgument("targetUsername", targetLogin);
            bool calculationSucceeded = CPH.RunAction(CalculateAction, true);
            if (!calculationSucceeded)
            {
                if (!testMode)
                    CPH.SendMessage("@" + targetDisplay + ", I couldn't calculate catch stats right now.", true, true);
                CPH.LogInfo("Catch stats failed: difficulty calculator returned false for " + targetDisplay + ".");
                return false;
            }

            double difficulty = GetNumberArg("catchDifficultyMultiplier", 0.0);
            double catchChancePercent = GetNumberArg("catchChancePercent", 0.0);
            string traitName = GetStringArg("catchTraitName", "").Trim();
            if (string.IsNullOrWhiteSpace(traitName)) traitName = "None";

            if (difficulty <= 0.0 || catchChancePercent < 0.0 || catchChancePercent > 100.0)
            {
                CPH.LogInfo("Catch stats failed: calculator returned invalid values. Difficulty=" + difficulty + ", chance=" + catchChancePercent);
                return false;
            }

            double oneIn = catchChancePercent > 0.0 ? 100.0 / catchChancePercent : double.PositiveInfinity;
            string chanceText = catchChancePercent <= 0.0
                ? "impossible (0%)"
                : "1/" + oneIn.ToString("N3", CultureInfo.InvariantCulture) + " (" + catchChancePercent.ToString("0.###", CultureInfo.InvariantCulture) + "%)";
            string message = "@" + targetDisplay +
                " | Lv. " + level.ToString(CultureInfo.InvariantCulture) +
                " | Catches: " + successfulCatches.ToString("N0", CultureInfo.InvariantCulture) +
                " | Trait: " + traitName +
                " | Difficulty: " + difficulty.ToString("N2", CultureInfo.InvariantCulture) + "x" +
                " | Chance others catch you: " + chanceText;

            CPH.SetArgument("catchStatsLevel", level);
            CPH.SetArgument("catchStatsProgressionConfigValid", progressionConfigValid);
            CPH.SetArgument("catchStatsSuccessfulCatches", successfulCatches);
            CPH.SetArgument("catchStatsTrait", traitName);
            CPH.SetArgument("catchStatsDifficulty", difficulty);
            CPH.SetArgument("catchStatsChancePercent", catchChancePercent);
            CPH.SetArgument("catchStatsOddsDenominator", oneIn);
            CPH.SetArgument("catchStatsTargetUserId", resolvedId);
            CPH.SetArgument("catchStatsTargetUsername", targetLogin);
            CPH.SetArgument("catchStatsTargetDisplayName", targetDisplay);
            CPH.SetArgument("catchStatsMessage", message);

            if (testMode)
                CPH.LogInfo("CATCH STATS TEST MESSAGE: " + message);
            else
                CPH.SendMessage(message, true, true);

            CPH.LogInfo(
                "Catch stats shown | User: " + targetDisplay +
                " | User ID: " + resolvedId +
                " | Level: " + level +
                " | Successful catches: " + successfulCatches +
                " | Trait: " + traitName +
                " | Difficulty: " + difficulty.ToString("0.####", CultureInfo.InvariantCulture) +
                " | Chance: " + (catchChancePercent <= 0.0 ? "impossible (0%)" : "1/" + oneIn.ToString("0.####", CultureInfo.InvariantCulture) + " (" + catchChancePercent.ToString("0.####", CultureInfo.InvariantCulture) + "%)")
            );
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catch stats error: " + ex.Message);
            return false;
        }
    }

    private JObject FindPlayer(JObject players, string requestedTarget, string callerId, string callerLogin, string callerDisplay, out string resolvedId)
    {
        resolvedId = "";
        string target = CleanTargetName(requestedTarget);
        if (!string.IsNullOrWhiteSpace(target))
        {
            JObject byId = players[target] as JObject;
            if (byId != null)
            {
                resolvedId = target;
                return byId;
            }

            foreach (JProperty entry in players.Properties())
            {
                JObject candidate = entry.Value as JObject;
                if (candidate == null) continue;
                string login = (string)candidate["username"] ?? "";
                string display = (string)candidate["displayName"] ?? "";
                if (string.Equals(login, target, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(display, target, StringComparison.OrdinalIgnoreCase))
                {
                    resolvedId = entry.Name;
                    return candidate;
                }
            }
            return null;
        }

        JObject player = !string.IsNullOrWhiteSpace(callerId) ? players[callerId] as JObject : null;
        if (player != null)
        {
            resolvedId = callerId;
            return player;
        }

        foreach (JProperty entry in players.Properties())
        {
            JObject candidate = entry.Value as JObject;
            if (candidate == null) continue;
            string login = (string)candidate["username"] ?? "";
            string display = (string)candidate["displayName"] ?? "";
            if ((!string.IsNullOrWhiteSpace(callerLogin) && string.Equals(login, callerLogin, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(callerDisplay) && string.Equals(display, callerDisplay, StringComparison.OrdinalIgnoreCase)))
            {
                resolvedId = entry.Name;
                return candidate;
            }
        }
        return null;
    }

    private string CleanTargetName(string value)
    {
        return (value ?? "").Trim().TrimStart('@').Trim();
    }

    private string GetFirstCommandArgument(string input0, string rawInput)
    {
        string candidate = GetArgumentText(input0);
        if (string.IsNullOrWhiteSpace(candidate))
            candidate = GetArgumentText(rawInput);
        if (string.IsNullOrWhiteSpace(candidate))
            return "";

        const string command = "!catchstats";
        if (candidate.StartsWith(command, StringComparison.OrdinalIgnoreCase))
            candidate = candidate.Substring(command.Length).Trim();

        if (string.IsNullOrWhiteSpace(candidate))
            return "";

        string[] parts = candidate.Split(
            new char[] { ' ', '\t', '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries
        );
        if (parts.Length == 0)
            return "";

        string first = parts[0].Trim();
        if (string.Equals(first, command, StringComparison.OrdinalIgnoreCase))
            return parts.Length > 1 ? CleanTargetName(parts[1]) : "";
        return CleanTargetName(first);
    }

    private string GetArgumentText(string value)
    {
        string candidate = (value ?? "").Trim();
        const string command = "!catchstats";
        if (candidate.StartsWith(command, StringComparison.OrdinalIgnoreCase))
            candidate = candidate.Substring(command.Length).Trim();
        return candidate;
    }

    private int GetCatcherLevel(JToken progressionToken, long successfulCatches, out bool configValid)
    {
        long[] requirements = new long[] { 0, 5, 10, 15, 20, 30, 40, 50, 60, 75 };
        const int catchesPerLevelAfterTen = 5;
        const long requiredLevelTenCatches = 75;
        configValid = false;

        JArray configuredProgression = progressionToken as JArray;
        if (configuredProgression != null && configuredProgression.Count >= 10)
        {
            long[] parsedRequirements = new long[10];
            bool valid = true;

            for (int i = 0; i < 10; i++)
            {
                JObject row = configuredProgression[i] as JObject;
                if (row == null)
                {
                    valid = false;
                    break;
                }

                int configuredLevel;
                long configuredCatches;
                if (!int.TryParse(Convert.ToString(row["level"], CultureInfo.InvariantCulture),
                        NumberStyles.Integer, CultureInfo.InvariantCulture, out configuredLevel) ||
                    !long.TryParse(Convert.ToString(row["catches"], CultureInfo.InvariantCulture),
                        NumberStyles.Integer, CultureInfo.InvariantCulture, out configuredCatches))
                {
                    valid = false;
                    break;
                }

                double configuredMutationLuck;
                if (row["mutationLuck"] == null ||
                    !double.TryParse(row["mutationLuck"].ToString(), NumberStyles.Any,
                        CultureInfo.InvariantCulture, out configuredMutationLuck) ||
                    double.IsNaN(configuredMutationLuck) || double.IsInfinity(configuredMutationLuck) ||
                    configuredMutationLuck < 0.0)
                {
                    valid = false;
                    break;
                }

                if (configuredLevel != i + 1 || configuredCatches < 0)
                {
                    valid = false;
                    break;
                }
                if (i == 0 && configuredCatches != 0) valid = false;
                if (i > 0 && configuredCatches <= parsedRequirements[i - 1]) valid = false;
                parsedRequirements[i] = configuredCatches;
            }

            if (valid && parsedRequirements[9] != requiredLevelTenCatches)
                valid = false;

            if (valid)
            {
                for (int i = 10; i < configuredProgression.Count; i++)
                {
                    JObject row = configuredProgression[i] as JObject;
                    if (row == null)
                    {
                        valid = false;
                        break;
                    }

                    int configuredLevel;
                    long configuredCatches;
                    if (!int.TryParse(Convert.ToString(row["level"], CultureInfo.InvariantCulture),
                            NumberStyles.Integer, CultureInfo.InvariantCulture, out configuredLevel) ||
                        !long.TryParse(Convert.ToString(row["catches"], CultureInfo.InvariantCulture),
                            NumberStyles.Integer, CultureInfo.InvariantCulture, out configuredCatches))
                    {
                        valid = false;
                        break;
                    }

                    double configuredMutationLuck;
                    if (row["mutationLuck"] == null ||
                        !double.TryParse(row["mutationLuck"].ToString(), NumberStyles.Any,
                            CultureInfo.InvariantCulture, out configuredMutationLuck) ||
                        double.IsNaN(configuredMutationLuck) || double.IsInfinity(configuredMutationLuck) ||
                        configuredMutationLuck < 0.0)
                    {
                        valid = false;
                        break;
                    }

                    long expectedCatches = requiredLevelTenCatches + ((long)(i + 1) - 10L) * catchesPerLevelAfterTen;
                    if (configuredLevel != i + 1 || configuredCatches != expectedCatches)
                    {
                        valid = false;
                        break;
                    }
                }
            }

            if (valid)
            {
                requirements = parsedRequirements;
                configValid = true;
            }
        }

        if (successfulCatches < 0) successfulCatches = 0;

        int level = 1;
        for (int i = 1; i < requirements.Length; i++)
        {
            if (successfulCatches >= requirements[i])
                level = i + 1;
            else
                break;
        }

        if (successfulCatches >= requirements[9])
        {
            long extraCatches = successfulCatches - requirements[9];
            long extraLevels = extraCatches / catchesPerLevelAfterTen;
            long totalLevel = 10L + extraLevels;
            if (totalLevel >= int.MaxValue) return int.MaxValue;
            return (int)totalLevel;
        }

        return level;
    }

    private long ReadLong(JToken token)
    {
        if (token == null) return 0;
        long result;
        return long.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out result) ? result : 0;
    }

    private double GetNumberArg(string name, double fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        double result;
        return double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any,
            CultureInfo.InvariantCulture, out result) && !double.IsNaN(result) && !double.IsInfinity(result)
            ? result : fallback;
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
        bool result;
        return bool.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out result) ? result : fallback;
    }
}
