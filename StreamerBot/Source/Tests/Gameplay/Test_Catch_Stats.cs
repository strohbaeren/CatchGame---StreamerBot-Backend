// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Catch Stats
// Action ID: e40bdda3-cd70-4f70-8fdb-d6c39a8b92b3
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;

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
            CPH.LogInfo("Catch stats test failed: players.json was not found.");
            return false;
        }

        string originalPlayers = File.ReadAllText(playersPath);
        try
        {
            CPH.SetArgument("catchStatsTestMode", true);
            CPH.SetArgument("catchStatsTestUserId", "catchstats-test-invoker-id");
            CPH.SetArgument("catchStatsTestUsername", "catchstatstester");
            CPH.SetArgument("catchStatsTestDisplayName", "CatchStatsTester");
            CPH.SetArgument("catchStatsTestInput0", "@ca11meoskar");
            CPH.SetArgument("catchStatsTestRawInput", "");

            CPH.LogInfo("Starting catch stats test using the existing Ca11MeOskar profile...");
            bool actionResult = CPH.RunAction("CatchGame - Show Catch Stats", true);

            object levelObject = null;
            object catchesObject = null;
            object traitObject = null;
            object difficultyObject = null;
            object chanceObject = null;
            object messageObject = null;
            object targetIdObject = null;
            object targetNameObject = null;
            CPH.TryGetArg("catchStatsLevel", out levelObject);
            CPH.TryGetArg("catchStatsSuccessfulCatches", out catchesObject);
            CPH.TryGetArg("catchStatsTrait", out traitObject);
            CPH.TryGetArg("catchStatsDifficulty", out difficultyObject);
            CPH.TryGetArg("catchStatsChancePercent", out chanceObject);
            CPH.TryGetArg("catchStatsMessage", out messageObject);
            CPH.TryGetArg("catchStatsTargetUserId", out targetIdObject);
            CPH.TryGetArg("catchStatsTargetDisplayName", out targetNameObject);

            int level = ToInt(levelObject);
            long catches = ToLong(catchesObject);
            double difficulty = ToDouble(difficultyObject);
            double chance = ToDouble(chanceObject);
            string message = Convert.ToString(messageObject, CultureInfo.InvariantCulture) ?? "";

            bool fieldsValid = level >= 1 && catches >= 0 && difficulty >= 1.0 && chance > 0.0 && chance <= 100.0;
            string targetId = Convert.ToString(targetIdObject, CultureInfo.InvariantCulture) ?? "";
            string targetName = Convert.ToString(targetNameObject, CultureInfo.InvariantCulture) ?? "";
            bool targetLookupValid = targetId == "743469019" &&
                string.Equals(targetName, "Ca11MeOskar", StringComparison.OrdinalIgnoreCase);
            bool messageValid = message.Contains("@Ca11MeOskar") && message.Contains("Lv. ") && message.Contains("Catches: ") &&
                message.Contains("Trait: ") && message.Contains("Difficulty: ") &&
                message.Contains("Chance others catch you: 1/");
            CPH.SetArgument("catchStatsTestUserId", "743469019");
            CPH.SetArgument("catchStatsTestUsername", "ca11meoskar");
            CPH.SetArgument("catchStatsTestDisplayName", "Ca11MeOskar");
            CPH.SetArgument("catchStatsTestInput0", "");
            CPH.SetArgument("catchStatsTestRawInput", "");
            bool selfAction = CPH.RunAction("CatchGame - Show Catch Stats", true);
            string selfMessage = GetStringArg("catchStatsMessage", "");
            bool selfDefaultValid = selfAction && selfMessage.Contains("@Ca11MeOskar") &&
                GetStringArg("catchStatsTargetUserId", "") == "743469019";

            CPH.SetArgument("catchStatsTestInput0", "");
            CPH.SetArgument("catchStatsTestRawInput", "!catchstats @ca11meoskar extra");
            bool rawFallbackAction = CPH.RunAction("CatchGame - Show Catch Stats", true);
            string fallbackMessage = GetStringArg("catchStatsMessage", "");
            bool rawFallbackValid = rawFallbackAction && fallbackMessage.Contains("@Ca11MeOskar") &&
                GetStringArg("catchStatsTargetUserId", "") == "743469019";

            long[] progressionCatchCounts = new long[] {
                0, 4, 5, 9, 10, 14, 15, 19, 20, 29, 30, 39, 40, 49, 50, 59,
                60, 69, 70, 71, 74, 75, 79, 80, 84, 85, 89, 90, 94, 95, 99, 100, 104,
                105, 149, 150, 250
            };
            int[] expectedLevels = new int[] {
                1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8,
                9, 9, 9, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13, 14, 14, 15, 15,
                16, 24, 25, 45
            };
            bool progressionValid = true;
            bool progressionConfigValid = true;
            for (int i = 0; i < progressionCatchCounts.Length; i++)
            {
                CPH.SetArgument("catchStatsTestLevelOnly", true);
                CPH.SetArgument("catchStatsTestSuccessfulCatches", progressionCatchCounts[i].ToString(CultureInfo.InvariantCulture));
                bool levelAction = CPH.RunAction("CatchGame - Show Catch Stats", true);
                int actualLevel = ToInt(GetStringArg("catchStatsTestedLevel", "0"));
                bool validConfig = string.Equals(GetStringArg("catchStatsTestProgressionConfigValid", "false"), "true", StringComparison.OrdinalIgnoreCase);
                if (!validConfig) progressionConfigValid = false;
                if (!levelAction || actualLevel != expectedLevels[i])
                {
                    progressionValid = false;
                    CPH.LogInfo("Catch stats progression mismatch | Catches: " + progressionCatchCounts[i] +
                        " | Expected: " + expectedLevels[i] + " | Actual: " + actualLevel +
                        " | Action: " + levelAction);
                }
            }
            CPH.SetArgument("catchStatsTestLevelOnly", false);
            CPH.SetArgument("catchStatsTestSuccessfulCatches", "");

            bool dataUnchanged = File.ReadAllText(playersPath) == originalPlayers;

            CPH.LogInfo("Catch stats test result | Action: " + actionResult +
                " | Fields valid: " + fieldsValid +
                " | Other-user lookup valid: " + targetLookupValid +
                " | Message valid: " + messageValid +
                " | Default self lookup valid: " + selfDefaultValid +
                " | rawInput fallback valid: " + rawFallbackValid +
                " | Level progression valid: " + progressionValid +
                " | Progression config valid: " + progressionConfigValid +
                " | Player data unchanged: " + dataUnchanged);

            return actionResult && fieldsValid && targetLookupValid && messageValid && selfDefaultValid &&
                rawFallbackValid && progressionValid && progressionConfigValid && dataUnchanged;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catch stats test error: " + ex.Message);
            return false;
        }
        finally
        {
            CPH.SetArgument("catchStatsTestMode", false);
            CPH.SetArgument("catchStatsTestInput0", "");
            CPH.SetArgument("catchStatsTestRawInput", "");
            CPH.SetArgument("catchStatsTestLevelOnly", false);
            CPH.SetArgument("catchStatsTestSuccessfulCatches", "");
        }
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
    }
    private int ToInt(object value)
    {
        int result;
        return int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out result) ? result : 0;
    }
    private long ToLong(object value)
    {
        long result;
        return long.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out result) ? result : -1;
    }
    private double ToDouble(object value)
    {
        double result;
        return double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any,
            CultureInfo.InvariantCulture, out result) ? result : 0.0;
    }
}
