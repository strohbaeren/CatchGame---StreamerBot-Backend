// Extracted from Streamer.bot 1.1.5 action: CatchGame - Initialize Trait Config
// Action ID: c3870fbc-37ff-4de0-b722-c3068b837e34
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
            string dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TwitchCatchGame", "Data");
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(configPath))
            {
                CPH.LogInfo("Trait config setup failed: config.json was not found.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(configPath));
            bool changed = false;
            JObject traits = root["traits"] as JObject;
            if (traits == null)
            {
                traits = new JObject();
                root["traits"] = traits;
                changed = true;
            }

            JObject multipliers = traits["multipliers"] as JObject;
            if (multipliers == null)
            {
                multipliers = new JObject();
                traits["multipliers"] = multipliers;
                changed = true;
            }

            JObject defaultMultipliers = CreateDefaultMultipliers();
            foreach (JProperty property in defaultMultipliers.Properties())
            {
                if (multipliers[property.Name] != null && multipliers[property.Name].Type != JTokenType.Null)
                    continue;
                if (property.Name == "Critical")
                {
                    JToken oldValue = multipliers["Untouchable"];
                    if (oldValue == null)
                        oldValue = multipliers["Unobtainable"];
                    multipliers[property.Name] = oldValue == null ? property.Value.DeepClone() : oldValue.DeepClone();
                }
                else
                {
                    multipliers[property.Name] = property.Value.DeepClone();
                }

                changed = true;
            }

            if (traits["rollTiers"] == null || traits["rollTiers"].Type == JTokenType.Null)
            {
                traits["rollTiers"] = CreateDefaultRollTiers();
                changed = true;
            }

            JObject catchCommand = root["catchCommand"] as JObject;
            if (catchCommand == null)
            {
                catchCommand = new JObject();
                root["catchCommand"] = catchCommand;
                changed = true;
            }

            JObject catcherMutationMultipliers = catchCommand["catcherTraitMutationMultipliers"] as JObject;
            if (catcherMutationMultipliers == null)
            {
                catcherMutationMultipliers = new JObject();
                catchCommand["catcherTraitMutationMultipliers"] = catcherMutationMultipliers;
                changed = true;
            }

            JObject criticalMutationMultipliers = catcherMutationMultipliers["Critical"] as JObject;
            if (criticalMutationMultipliers == null)
            {
                criticalMutationMultipliers = new JObject();
                catcherMutationMultipliers["Critical"] = criticalMutationMultipliers;
                changed = true;
            }

            if (criticalMutationMultipliers["Just_"] == null || criticalMutationMultipliers["Just_"].Type == JTokenType.Null)
            {
                double legacyValue = ReadLegacyCriticalMultiplier(catchCommand);
                criticalMutationMultipliers["Just_"] = legacyValue;
                changed = true;
            }

            // Ensure all established mutation bonuses are saved on the catcher, not the target.
            JObject legacyMutationMap = catchCommand["traitMutationMultipliers"] as JObject;
            if (legacyMutationMap == null)
            {
                legacyMutationMap = new JObject();
                catchCommand["traitMutationMultipliers"] = legacyMutationMap;
                changed = true;
            }
            string[] mutationTraits = new string[] { "Prismatic", "Golden Soul", "Voidborn", "Celestial Bloodline" };
            string[] mutationNames = new string[] { "Rainbow", "Golden", "Void", "Celestial" };
            double[] mutationDefaults = new double[] { 2.0, 3.0, 3.0, 2.0 };
            for (int i = 0; i < mutationTraits.Length; i++)
            {
                JObject oldTrait = legacyMutationMap[mutationTraits[i]] as JObject;
                JObject catcherTrait = catcherMutationMultipliers[mutationTraits[i]] as JObject;
                if (catcherTrait == null)
                {
                    catcherTrait = new JObject();
                    catcherMutationMultipliers[mutationTraits[i]] = catcherTrait;
                    changed = true;
                }
                string mutation = mutationNames[i];
                if (oldTrait != null)
                {
                    foreach (JProperty legacyProperty in oldTrait.Properties())
                    {
                        if (catcherTrait[legacyProperty.Name] == null)
                        {
                            catcherTrait[legacyProperty.Name] = legacyProperty.Value.DeepClone();
                            changed = true;
                        }
                    }
                }
                if (catcherTrait[mutation] == null)
                {
                    catcherTrait[mutation] = mutationDefaults[i];
                    changed = true;
                }
                if (legacyMutationMap[mutationTraits[i]] != null)
                {
                    legacyMutationMap.Remove(mutationTraits[i]);
                    changed = true;
                }
            }

            // Remove legacy Critical aliases after the catcher-side value has been recovered.
            if (legacyMutationMap["Critical"] != null) { legacyMutationMap.Remove("Critical"); changed = true; }
            if (legacyMutationMap["Untouchable"] != null) { legacyMutationMap.Remove("Untouchable"); changed = true; }
            if (legacyMutationMap["Unobtainable"] != null) { legacyMutationMap.Remove("Unobtainable"); changed = true; }

            if (changed)
            {
                File.Copy(configPath, configPath + ".bak", true);
                File.WriteAllText(configPath, root.ToString());
                CPH.LogInfo("Trait config initialized. Existing config values were preserved; only missing trait settings were added. Backup: config.json.bak");
            }
            else
            {
                CPH.LogInfo("Trait config already contains all required settings. No config values were changed.");
            }

            double chanceTotal = GetTierChanceTotal(traits["rollTiers"] as JArray);
            CPH.LogInfo("Trait config check | Tier chance total: " + chanceTotal.ToString("0.####", CultureInfo.InvariantCulture) + "% | Critical Just_ multiplier: " + ReadDouble(criticalMutationMultipliers["Just_"], 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "x");
            return Math.Abs(chanceTotal - 100.0) < 0.0001;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Trait config setup error: " + ex.Message);
            return false;
        }
    }

    private JObject CreateDefaultMultipliers()
    {
        return new JObject
        {
            ["Prismatic"] = 1.25,
            ["Golden Soul"] = 1.25,
            ["Celestial Bloodline"] = 1.50,
            ["Blessed"] = 1.25,
            ["Voidborn"] = 1.50,
            ["Elusive"] = 2.00,
            ["Unstable"] = 1.75,
            ["Legendary"] = 1.75,
            ["Critical"] = 3.00
        };
    }

    private JArray CreateDefaultRollTiers()
    {
        JArray tiers = new JArray();
        JObject common = new JObject();
        common["name"] = "Common";
        common["chance"] = 50.0;
        JArray commonTraits = new JArray();
        commonTraits.Add("Prismatic");
        commonTraits.Add("Golden Soul");
        common["traits"] = commonTraits;
        tiers.Add(common);
        JObject uncommon = new JObject();
        uncommon["name"] = "Uncommon";
        uncommon["chance"] = 25.0;
        JArray uncommonTraits = new JArray();
        uncommonTraits.Add("Celestial Bloodline");
        uncommonTraits.Add("Blessed");
        uncommon["traits"] = uncommonTraits;
        tiers.Add(uncommon);
        JObject rare = new JObject();
        rare["name"] = "Rare";
        rare["chance"] = 15.0;
        JArray rareTraits = new JArray();
        rareTraits.Add("Voidborn");
        rareTraits.Add("Elusive");
        rare["traits"] = rareTraits;
        tiers.Add(rare);
        JObject epic = new JObject();
        epic["name"] = "Epic";
        epic["chance"] = 7.0;
        JArray epicTraits = new JArray();
        epicTraits.Add("Unstable");
        epic["traits"] = epicTraits;
        tiers.Add(epic);
        JObject legendary = new JObject();
        legendary["name"] = "Legendary";
        legendary["chance"] = 2.0;
        JArray legendaryTraits = new JArray();
        legendaryTraits.Add("Legendary");
        legendary["traits"] = legendaryTraits;
        tiers.Add(legendary);
        JObject mythic = new JObject();
        mythic["name"] = "Mythic";
        mythic["chance"] = 1.0;
        JArray mythicTraits = new JArray();
        mythicTraits.Add("Critical");
        mythic["traits"] = mythicTraits;
        tiers.Add(mythic);
        return tiers;
    }

    private double ReadLegacyCriticalMultiplier(JObject catchCommand)
    {
        JObject old = catchCommand["traitMutationMultipliers"] as JObject;
        if (old != null)
        {
            JObject untouchable = old["Untouchable"] as JObject;
            if (untouchable == null)
                untouchable = old["Unobtainable"] as JObject;
            if (untouchable != null && untouchable["Just_"] != null)
                return ReadDouble(untouchable["Just_"], 100.0);
        }

        return 100.0;
    }

    private double GetTierChanceTotal(JArray tiers)
    {
        if (tiers == null)
            return 0.0;
        double total = 0.0;
        foreach (JToken tier in tiers)
            total += ReadDouble(tier["chance"], 0.0);
        return total;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null)
            return fallback;
        double value;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) && !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
    }
}