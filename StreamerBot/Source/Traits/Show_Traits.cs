// Extracted from Streamer.bot 1.1.5 action: CatchGame - Show Traits
// Action ID: 86e94df5-d9a2-47e6-bb22-35c24e824227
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
        try
        {
            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(configPath))
            {
                CPH.SendMessage("Trait information is unavailable right now.", true, true);
                CPH.LogInfo("Traits command failed: config.json was not found.");
                return false;
            }

            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject traitSettings = config["traits"] as JObject;
            JArray tiers = traitSettings == null ? null : traitSettings["rollTiers"] as JArray;
            if (tiers == null || tiers.Count == 0)
            {
                CPH.SendMessage("Trait information is unavailable because the trait settings are missing.", true, true);
                CPH.LogInfo("Traits command failed: traits.rollTiers is missing.");
                return false;
            }

            double totalTierChance = 0.0;
            List<string> tierDescriptions = new List<string>();
            List<string> seenTraits = new List<string>();

            foreach (JToken token in tiers)
            {
                JObject tier = token as JObject;
                if (tier == null)
                    return SendConfigError("A trait tier entry is invalid.");

                string tierName = (string)tier["name"] ?? "";
                double tierChance;
                if (string.IsNullOrWhiteSpace(tierName) ||
                    !TryReadNumber(tier["chance"], out tierChance) ||
                    tierChance < 0.0 || tierChance > 100.0)
                    return SendConfigError("A trait tier has an invalid name or chance.");

                JArray tierTraits = tier["traits"] as JArray;
                if (tierTraits == null || tierTraits.Count == 0)
                    return SendConfigError("A trait tier has no traits assigned.");

                totalTierChance += tierChance;
                List<string> traitDescriptions = new List<string>();
                double perTraitChance = tierChance / tierTraits.Count;

                foreach (JToken traitToken in tierTraits)
                {
                    string traitName = traitToken == null ? "" : traitToken.ToString().Trim();
                    if (string.IsNullOrWhiteSpace(traitName))
                        return SendConfigError("A trait name is empty.");

                    foreach (string seen in seenTraits)
                    {
                        if (string.Equals(seen, traitName, StringComparison.OrdinalIgnoreCase))
                            return SendConfigError("A trait appears more than once in the roll tiers.");
                    }
                    seenTraits.Add(traitName);
                    traitDescriptions.Add(traitName + " " + FormatPercent(perTraitChance) + "%");
                }

                tierDescriptions.Add(tierName + " (" + FormatPercent(tierChance) + "%): " +
                    string.Join(", ", traitDescriptions.ToArray()));
            }

            if (Math.Abs(totalTierChance - 100.0) > 0.0001 || seenTraits.Count == 0)
                return SendConfigError("The trait tier chances do not add up to 100%.");

            string message = "Trait roll chances — " + string.Join("; ", tierDescriptions.ToArray()) + ".";
            if (message.Length > 450)
            {
                CPH.SendMessage("The trait list is too long for one chat message. Please check the trait configuration.", true, true);
                CPH.LogInfo("Traits command stopped: generated message exceeded 450 characters (" + message.Length + ").");
                return false;
            }

            CPH.SendMessage(message, true, true);
            CPH.LogInfo("Traits command completed | Tiers: " + tiers.Count +
                " | Traits: " + seenTraits.Count + " | Total tier chance: " +
                totalTierChance.ToString("0.####", CultureInfo.InvariantCulture) + "%");
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Traits command error: " + ex.Message);
            CPH.SendMessage("Trait information is unavailable right now.", true, true);
            return false;
        }
    }

    private bool SendConfigError(string detail)
    {
        CPH.LogInfo("Traits command config error: " + detail);
        CPH.SendMessage("Trait information is unavailable because the trait settings are invalid.", true, true);
        return false;
    }

    private bool TryReadNumber(JToken token, out double value)
    {
        value = 0.0;
        return token != null && double.TryParse(token.ToString(), NumberStyles.Any,
            CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value);
    }

    private string FormatPercent(double value)
    {
        return value.ToString("0.########", CultureInfo.InvariantCulture);
    }
}