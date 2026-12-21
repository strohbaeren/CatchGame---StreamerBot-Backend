// Extracted from Streamer.bot 1.1.5 action: CatchGame - Show Mutations
// Action ID: b4e8835a-92f4-41b0-8b62-0304d491f80e
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private static readonly string[] MutationNames = new string[]
    {
        "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_"
    };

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
                CPH.SendMessage("Mutation information is unavailable right now.", true, true);
                CPH.LogInfo("Mutations command failed: config.json was not found.");
                return false;
            }

            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject catchCommand = config["catchCommand"] as JObject;
            JObject configuredRates = catchCommand == null ? null : catchCommand["mutationChancePercent"] as JObject;

            List<string> rateDescriptions = new List<string>();
            foreach (string mutation in MutationNames)
            {
                double rate = GetDefaultRate(mutation);
                JToken configuredToken = configuredRates == null ? null : configuredRates[mutation];
                if (configuredToken != null)
                {
                    if (!TryReadNumber(configuredToken, out rate) || rate < 0.0 || rate > 100.0)
                    {
                        CPH.LogInfo("Mutations command config error: invalid rate for " + mutation + ".");
                        CPH.SendMessage("Mutation information is unavailable because the mutation settings are invalid.", true, true);
                        return false;
                    }
                }

                string description = mutation + " " + FormatPercent(rate) + "%";
                if (rate > 0.0)
                    description += " (1/" + FormatOddsDenominator(100.0 / rate) + ")";
                rateDescriptions.Add(description);
            }

            string message = "Base mutation rates — " + string.Join(", ", rateDescriptions.ToArray()) +
                ". Active traits can increase their matching mutation rates.";
            if (message.Length > 450)
            {
                CPH.SendMessage("The mutation list is too long for one chat message. Please check the mutation configuration.", true, true);
                CPH.LogInfo("Mutations command stopped: generated message exceeded 450 characters (" + message.Length + ").");
                return false;
            }

            CPH.SendMessage(message, true, true);
            CPH.LogInfo("Mutations command completed | Mutations listed: " + rateDescriptions.Count +
                " | Rates read from catchCommand.mutationChancePercent where configured.");
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Mutations command error: " + ex.Message);
            CPH.SendMessage("Mutation information is unavailable right now.", true, true);
            return false;
        }
    }

    private double GetDefaultRate(string mutation)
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

    private string FormatOddsDenominator(double value)
    {
        double nearest = Math.Round(value);
        if (Math.Abs(value - nearest) < 0.0000001)
            return nearest.ToString("N0", CultureInfo.InvariantCulture);
        return value.ToString("N2", CultureInfo.InvariantCulture);
    }
}