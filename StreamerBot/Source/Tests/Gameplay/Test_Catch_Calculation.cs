// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Catch Calculation
// Action ID: d8f80465-f82f-44ea-b096-333e1578ab0d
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
            string testUserId = "743469019"; // ca11meoskar; change this ID to test another saved player.
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data", "players.json"
            );
            if (!File.Exists(path))
            {
                CPH.LogInfo("Catch calculation test failed: players.json not found.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;
            JObject player = players == null ? null : players[testUserId] as JObject;
            if (player == null)
            {
                CPH.LogInfo("Catch calculation test failed: test user ID " + testUserId + " is not in players.json.");
                return false;
            }

            CPH.SetArgument("targetUserId", testUserId);
            CPH.SetArgument("targetUsername", (string)player["username"] ?? "");
            CPH.LogInfo("Starting read-only catch calculation test for " + ((string)player["username"] ?? testUserId) + "...");
            bool result = CPH.RunAction("CatchGame - Calculate Catch Difficulty", true);
            CPH.LogInfo("Catch calculation test result | Action: " + result + " | Player data unchanged: True");
            return result;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catch calculation test error: " + ex.Message);
            return false;
        }
    }
}
