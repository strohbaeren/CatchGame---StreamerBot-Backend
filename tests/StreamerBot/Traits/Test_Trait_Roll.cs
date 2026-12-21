// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Trait Roll
// Action ID: 8de24a6e-22de-4b36-95a4-1811123c583f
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
        string dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "TwitchCatchGame", "Data"
        );
        string playersPath = Path.Combine(dataFolder, "players.json");
        string configPath = Path.Combine(dataFolder, "config.json");
        if (!File.Exists(playersPath) || !File.Exists(configPath))
        {
            CPH.LogInfo("Trait roll test failed: players.json or config.json is missing. Run CatchGame - Initialize Trait Config first.");
            return false;
        }

        string originalPlayers = File.ReadAllText(playersPath);
        string backupPath = playersPath + ".bak";
        bool backupExisted = File.Exists(backupPath);
        string originalBackup = backupExisted ? File.ReadAllText(backupPath) : null;
        const string testUserId = "999999999993";

        bool tierConfigValid = false;
        bool commonRollCorrect = false;
        bool dailyCooldownCorrect = false;
        bool nextDayRerollCorrect = false;
        bool criticalEffectMessageCorrect = false;
        bool goldenSoulEffectMessageCorrect = false;
        bool prismaticEffectMessageCorrect = false;
        bool voidbornEffectMessageCorrect = false;
        bool celestialEffectMessageCorrect = false;
        bool playerDataRestored = false;

        try
        {
            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject traits = config["traits"] as JObject;
            JArray tiers = traits == null ? null : traits["rollTiers"] as JArray;
            JObject multipliers = traits == null ? null : traits["multipliers"] as JObject;
            tierConfigValid = ValidateExpectedTiers(tiers, multipliers);

            JObject root = JObject.Parse(originalPlayers);
            JObject players = root["players"] as JObject;
            if (players == null) throw new Exception("players object is missing");

            players[testUserId] = new JObject
            {
                ["twitchUserId"] = testUserId,
                ["username"] = "trait_test_user",
                ["displayName"] = "Trait Test User",
                ["activeTrait"] = "Elusive",
                ["activeTraitTier"] = "Rare",
                ["lastTraitRollUtc"] = JValue.CreateNull(),
                ["successfulCatches"] = 0,
                ["collection"] = new JArray()
            };
            File.WriteAllText(playersPath, root.ToString());

            CPH.SetArgument("traitRollTestMode", true);
            CPH.SetArgument("traitRollTestUserId", testUserId);
            CPH.SetArgument("traitRollTestUsername", "trait_test_user");
            CPH.SetArgument("traitRollTestDisplayName", "Trait Test User");
            CPH.SetArgument("traitRollTestNowUtc", "2026-12-15T15:00:00Z");
            CPH.SetArgument("traitRollTestTierRoll", 0.0);
            CPH.SetArgument("traitRollTestTraitIndex", 0);

            // First roll: tier 0 is Common and index 0 is Prismatic.
            CPH.LogInfo("Trait test 1/3: a Common roll should assign Prismatic and announce its effect...");
            bool run1 = CPH.RunAction("CatchGame - Roll Trait", true);
            JObject afterFirstRoot = JObject.Parse(File.ReadAllText(playersPath));
            JObject afterFirstPlayers = afterFirstRoot["players"] as JObject;
            JObject testPlayer = afterFirstPlayers == null ? null : afterFirstPlayers[testUserId] as JObject;
            string firstTrait = testPlayer == null ? "" : (string)testPlayer["activeTrait"] ?? "";
            string firstTier = testPlayer == null ? "" : (string)testPlayer["activeTraitTier"] ?? "";
            string firstMessage = GetStringArg("traitRollMessage", "");
            commonRollCorrect = run1 && GetStringArg("traitRollOutcome", "") == "Rolled" &&
                firstTrait == "Prismatic" && firstTier == "Common" &&
                firstMessage.Contains("rolled Prismatic (Common)") && firstMessage.Contains("2x Rainbow mutation chance when you catch someone") && !firstMessage.Contains("when someone catches you");
            prismaticEffectMessageCorrect = commonRollCorrect;

            // Second roll on the same Toronto date must be blocked and leave the active trait unchanged.
            CPH.SetArgument("traitRollTestTierRoll", 99.5);
            CPH.SetArgument("traitRollTestTraitIndex", 0);
            CPH.LogInfo("Trait test 2/3: a second roll on the same Toronto date should be blocked...");
            bool run2 = CPH.RunAction("CatchGame - Roll Trait", true);
            JObject afterCooldownRoot = JObject.Parse(File.ReadAllText(playersPath));
            JObject afterCooldownPlayers = afterCooldownRoot["players"] as JObject;
            JObject afterCooldownPlayer = afterCooldownPlayers == null ? null : afterCooldownPlayers[testUserId] as JObject;
            string cooldownMessage = GetStringArg("traitRollMessage", "");
            dailyCooldownCorrect = run2 && GetStringArg("traitRollOutcome", "") == "Cooldown" &&
                afterCooldownPlayer != null && (string)afterCooldownPlayer["activeTrait"] == "Prismatic" &&
                cooldownMessage.Contains("after midnight ET!") &&
                !cooldownMessage.Contains("Toronto time");

            // Next Toronto date: select Golden Soul from the Common tier and verify the
            // announcement describes its catcher-side effect rather than target-side.
            CPH.SetArgument("traitRollTestNowUtc", "2026-12-16T15:00:00Z");
            CPH.SetArgument("traitRollTestTierRoll", 0.0);
            CPH.SetArgument("traitRollTestTraitIndex", 1);
            CPH.LogInfo("Trait test 3/4: after Toronto midnight, a Common roll should select Golden Soul and describe the bonus as catcher-side...");
            bool run3 = CPH.RunAction("CatchGame - Roll Trait", true);
            JObject afterGoldenRoot = JObject.Parse(File.ReadAllText(playersPath));
            JObject afterGoldenPlayers = afterGoldenRoot["players"] as JObject;
            JObject afterGoldenPlayer = afterGoldenPlayers == null ? null : afterGoldenPlayers[testUserId] as JObject;
            string goldenTrait = afterGoldenPlayer == null ? "" : (string)afterGoldenPlayer["activeTrait"] ?? "";
            string goldenTier = afterGoldenPlayer == null ? "" : (string)afterGoldenPlayer["activeTraitTier"] ?? "";
            string goldenMessage = GetStringArg("traitRollMessage", "");
            goldenSoulEffectMessageCorrect = run3 && GetStringArg("traitRollOutcome", "") == "Rolled" &&
                goldenTrait == "Golden Soul" && goldenTier == "Common" &&
                goldenMessage.Contains("3x Golden mutation chance when you catch someone") &&
                !goldenMessage.Contains("Golden mutation chance when someone catches you");

            // Following Toronto date: the Mythic tier should still replace Golden Soul with Critical.
            CPH.SetArgument("traitRollTestNowUtc", "2026-12-17T15:00:00Z");
            CPH.SetArgument("traitRollTestTierRoll", 99.5);
            CPH.SetArgument("traitRollTestTraitIndex", 0);
            CPH.LogInfo("Trait test 4/4: after another Toronto midnight, a Mythic roll should replace Golden Soul with Critical...");
            bool run4 = CPH.RunAction("CatchGame - Roll Trait", true);
            JObject afterNextDayRoot = JObject.Parse(File.ReadAllText(playersPath));
            JObject afterNextDayPlayers = afterNextDayRoot["players"] as JObject;
            JObject afterNextDayPlayer = afterNextDayPlayers == null ? null : afterNextDayPlayers[testUserId] as JObject;
            string nextTrait = afterNextDayPlayer == null ? "" : (string)afterNextDayPlayer["activeTrait"] ?? "";
            string nextTier = afterNextDayPlayer == null ? "" : (string)afterNextDayPlayer["activeTraitTier"] ?? "";
            string criticalMessage = GetStringArg("traitRollMessage", "");
            nextDayRerollCorrect = run4 && GetStringArg("traitRollOutcome", "") == "Rolled" &&
                nextTrait == "Critical" && nextTier == "Mythic";
            criticalEffectMessageCorrect = criticalMessage.Contains("rolled Critical (Mythic)") &&
                criticalMessage.Contains("100x Just_") && criticalMessage.Contains("when you catch someone");
            // Verify Voidborn and Celestial Bloodline descriptions use the same catcher-side wording.
            string voidMessage = RunDescriptionCheck(tiers, "Voidborn", "2026-12-18T15:00:00Z");
            voidbornEffectMessageCorrect = !string.IsNullOrWhiteSpace(voidMessage) &&
                voidMessage.Contains("3x Void mutation chance when you catch someone") &&
                !voidMessage.Contains("when someone catches you");

            string celestialMessage = RunDescriptionCheck(tiers, "Celestial Bloodline", "2026-12-19T15:00:00Z");
            celestialEffectMessageCorrect = !string.IsNullOrWhiteSpace(celestialMessage) &&
                celestialMessage.Contains("2x Celestial mutation chance when you catch someone") &&
                !celestialMessage.Contains("when someone catches you");

        }
        catch (Exception ex)
        {
            CPH.LogInfo("Trait roll test error: " + ex.Message);
        }
        finally
        {
            try
            {
                File.WriteAllText(playersPath, originalPlayers);
                if (backupExisted) File.WriteAllText(backupPath, originalBackup);
                else if (File.Exists(backupPath)) File.Delete(backupPath);
                playerDataRestored = File.ReadAllText(playersPath) == originalPlayers &&
                    (backupExisted ? File.Exists(backupPath) && File.ReadAllText(backupPath) == originalBackup : !File.Exists(backupPath));
            }
            catch (Exception ex)
            {
                CPH.LogInfo("WARNING: Trait roll test could not fully restore player data: " + ex.Message);
            }

            CPH.SetArgument("traitRollTestMode", false);
            CPH.SetArgument("traitRollTestUserId", "");
            CPH.SetArgument("traitRollTestUsername", "");
            CPH.SetArgument("traitRollTestDisplayName", "");
            CPH.SetArgument("traitRollTestNowUtc", "");
            CPH.SetArgument("traitRollTestTierRoll", -1.0);
            CPH.SetArgument("traitRollTestTraitIndex", -1);
        }

        CPH.LogInfo(
            "Trait roll test result | Tier config valid: " + tierConfigValid +
            " | Common roll correct: " + commonRollCorrect +
            " | Daily cooldown enforced: " + dailyCooldownCorrect +
            " | Next-day reroll allowed: " + nextDayRerollCorrect +
            " | Prismatic catcher-side description correct: " + prismaticEffectMessageCorrect +
            " | Golden Soul catcher-side description correct: " + goldenSoulEffectMessageCorrect +
            " | Voidborn catcher-side description correct: " + voidbornEffectMessageCorrect +
            " | Celestial Bloodline catcher-side description correct: " + celestialEffectMessageCorrect +
            " | Critical effect message correct: " + criticalEffectMessageCorrect +
            " | Player data restored: " + playerDataRestored
        );

        return tierConfigValid && commonRollCorrect && dailyCooldownCorrect &&
            nextDayRerollCorrect && goldenSoulEffectMessageCorrect &&
            prismaticEffectMessageCorrect && voidbornEffectMessageCorrect &&
            celestialEffectMessageCorrect && criticalEffectMessageCorrect && playerDataRestored;
    }

    private string RunDescriptionCheck(JArray tiers, string requestedTrait, string testDateUtc)
    {
        if (tiers == null) return "";
        double cumulative = 0.0;
        for (int i = 0; i < tiers.Count; i++)
        {
            JObject row = tiers[i] as JObject;
            JArray names = row == null ? null : row["traits"] as JArray;
            double chance = ReadDouble(row == null ? null : row["chance"], 0.0);
            if (names != null)
            {
                for (int j = 0; j < names.Count; j++)
                {
                    if (!string.Equals((string)names[j], requestedTrait, StringComparison.OrdinalIgnoreCase)) continue;
                    CPH.SetArgument("traitRollTestNowUtc", testDateUtc);
                    CPH.SetArgument("traitRollTestTierRoll", cumulative + (chance / 2.0));
                    CPH.SetArgument("traitRollTestTraitIndex", j);
                    bool ran = CPH.RunAction("CatchGame - Roll Trait", true);
                    if (!ran || GetStringArg("traitRollOutcome", "") != "Rolled") return "";
                    return GetStringArg("traitRollMessage", "");
                }
            }
            cumulative += chance;
        }
        return "";
    }

    private bool ValidateExpectedTiers(JArray tiers, JObject multipliers)
    {
        if (tiers == null || multipliers == null || tiers.Count != 6) return false;
        string[][] expected = new string[][]
        {
            new string[] { "Prismatic", "Golden Soul" },
            new string[] { "Celestial Bloodline", "Blessed" },
            new string[] { "Voidborn", "Elusive" },
            new string[] { "Unstable" },
            new string[] { "Legendary" },
            new string[] { "Critical" }
        };
        double[] chances = new double[] { 50.0, 25.0, 15.0, 7.0, 2.0, 1.0 };
        double total = 0.0;
        for (int i = 0; i < tiers.Count; i++)
        {
            JObject row = tiers[i] as JObject;
            if (row == null) return false;
            JArray traits = row["traits"] as JArray;
            if (traits == null || traits.Count != expected[i].Length) return false;
            if (!string.Equals((string)row["name"], new string[] { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" }[i], StringComparison.Ordinal)) return false;
            double chance = ReadDouble(row["chance"], -1.0);
            if (Math.Abs(chance - chances[i]) > 0.0001) return false;
            total += chance;
            for (int j = 0; j < expected[i].Length; j++)
            {
                if (!string.Equals(traits[j].ToString(), expected[i][j], StringComparison.Ordinal)) return false;
                if (ReadDouble(multipliers[expected[i][j]], -1.0) <= 0.0) return false;
            }
        }
        return Math.Abs(total - 100.0) < 0.0001;
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
    }
}
