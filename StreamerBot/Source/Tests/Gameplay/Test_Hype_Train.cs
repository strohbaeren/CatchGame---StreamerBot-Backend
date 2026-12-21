// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Hype Train
// Action ID: a8b100ca-1926-4032-b9b2-9a8c023bfc72
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "TwitchCatchGame",
            "Data",
            "players.json"
        );

        if (!File.Exists(path))
        {
            CPH.LogInfo("Hype Train simulation failed: players.json not found.");
            return false;
        }

        string originalJson = File.ReadAllText(path);
        const string bitsId = "999999999998";
        const string subId = "999999999997";
        bool actionResult = false;
        bool bitsBadgeVerified = false;
        bool subBadgeVerified = false;
        bool restored = false;

        try
        {
            // Supply the exact argument names consumed by the real event handler.
            CPH.SetArgument("top.bits.userId", bitsId);
            CPH.SetArgument("top.bits.userName", "hype_test_bits");
            CPH.SetArgument("top.bits.user", "Hype Test Bits");

            CPH.SetArgument("top.subscription.userId", subId);
            CPH.SetArgument("top.subscription.userName", "hype_test_sub");
            CPH.SetArgument("top.subscription.user", "Hype Test Sub");

            CPH.LogInfo("Starting simulated Hype Train event...");

            actionResult = CPH.RunAction(
                "CatchGame - Track Hype Train Leaders",
                true
            );

            // Verify the production action actually persisted both test awards.
            JObject savedRoot = JObject.Parse(File.ReadAllText(path));
            JObject savedPlayers = savedRoot["players"] as JObject;
            bitsBadgeVerified = HasBadge(savedPlayers, bitsId);
            subBadgeVerified = HasBadge(savedPlayers, subId);
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Hype Train simulation error: " + ex.Message);
        }
        finally
        {
            // Restore the exact original players.json so synthetic test users
            // and badges are never left in the real collection/player records.
            try
            {
                File.WriteAllText(path, originalJson);
                restored = File.ReadAllText(path) == originalJson;
            }
            catch (Exception restoreEx)
            {
                CPH.LogInfo("WARNING: Could not restore players.json: " + restoreEx.Message);
            }
        }

        CPH.LogInfo(
            "Hype Train simulation result | Action: " + actionResult +
            " | Bits badge verified: " + bitsBadgeVerified +
            " | Subscription badge verified: " + subBadgeVerified +
            " | Original player data restored: " + restored
        );

        return actionResult && bitsBadgeVerified && subBadgeVerified && restored;
    }

    private bool HasBadge(JObject players, string userId)
    {
        if (players == null)
            return false;

        JObject player = players[userId] as JObject;
        if (player == null)
            return false;

        JArray badges = player["badges"] as JArray;
        if (badges == null)
            return false;

        foreach (JToken badge in badges)
        {
            if (badge.Type == JTokenType.String &&
                string.Equals((string)badge, "hype_train_leader", StringComparison.OrdinalIgnoreCase))
                return true;

            JObject badgeObject = badge as JObject;
            if (badgeObject != null &&
                string.Equals((string)badgeObject["name"], "hype_train_leader", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
