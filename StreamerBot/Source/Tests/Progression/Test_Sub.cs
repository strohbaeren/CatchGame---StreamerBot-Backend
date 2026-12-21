// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Sub
// Action ID: 8cec11f0-1192-4ee2-849a-9f0bd5614b0e
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        string userId = "999999999999";
        string username = "TestSubscriber";
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "TwitchCatchGame", "Data", "players.json"
        );

        try
        {
            // Reset only the synthetic test account so each run represents one new month.
            // Keep lifetimeSeconds untouched; it is cumulative subscription history.
            if (File.Exists(path))
            {
                JObject root = JObject.Parse(File.ReadAllText(path));
                JObject players = root["players"] as JObject;
                JObject player = players == null ? null : players[userId] as JObject;
                JObject sub = player == null ? null : player["subscription"] as JObject;
                if (sub != null)
                {
                    sub["currentTier"] = 0;
                    sub["isSubscribed"] = false;
                    sub["paidThroughUtc"] = "2026-12-12T00:00:00Z";
                    sub["lastUpdatedUtc"] = JValue.CreateNull();
                    File.Copy(path, path + ".bak", true);
                    File.WriteAllText(path, root.ToString());
                }
            }
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Test subscription fixture reset failed: " + ex.Message);
            return false;
        }

        CPH.SetArgument("subUserId", userId);
        CPH.SetArgument("subUsername", username);
        CPH.SetArgument("subTier", "1000");
        CPH.SetArgument("subEvent", "subscription");
        CPH.SetArgument("cumulativeMonths", "1");
        CPH.SetArgument("subMonthsGifted", "0");

        CPH.LogInfo("Starting simulated subscription event (one month)...");
        bool result = CPH.RunAction("CatchGame - Update Sub", true);
        CPH.LogInfo("Simulated subscription completed: " + result);
        return result;
    }
}