// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Config
// Action ID: d30cbbcf-3590-4a4a-b64e-c3963bc373dd
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            string documents = Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments
            );

            string configPath = Path.Combine(
                documents,
                "TwitchCatchGame",
                "Data",
                "config.json"
            );

            if (!File.Exists(configPath))
            {
                CPH.LogInfo("TwitchCatchGame: config.json not found: " + configPath);
                return false;
            }

            string json = File.ReadAllText(configPath);
            JObject root = JObject.Parse(json);

            string gameName = (string)root["gameName"];
            JObject settings = root["settings"] as JObject;
            string timezone = settings == null ? null : (string)settings["dailyTraitResetTimezone"];

            if (string.IsNullOrWhiteSpace(gameName) || string.IsNullOrWhiteSpace(timezone))
            {
                CPH.LogInfo("TwitchCatchGame: config.json is missing gameName or settings.dailyTraitResetTimezone.");
                return false;
            }

            CPH.LogInfo("TwitchCatchGame: Configuration loaded successfully!");
            CPH.LogInfo("Game: " + gameName);
            CPH.LogInfo("Timezone: " + timezone);

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("TwitchCatchGame: Configuration error: " + ex.Message);
            return false;
        }
    }
}
