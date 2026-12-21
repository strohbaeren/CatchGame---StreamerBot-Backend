// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Subscription Chat Sync
// Action ID: d4f0d2f6-47f5-4cb8-9e11-441cc86babac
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
            "TwitchCatchGame", "Data", "players.json"
        );
        string backupPath = path + ".bak";

        if (!File.Exists(path))
        {
            CPH.LogInfo("Subscription chat-sync test failed: players.json not found.");
            return false;
        }

        string originalJson = File.ReadAllText(path);
        bool backupExisted = File.Exists(backupPath);
        string originalBackup = backupExisted ? File.ReadAllText(backupPath) : null;

        const string testUserId = "999999999996";
        const int testMonths = 50;
        long expectedSeconds = (long)(testMonths * 30.436875 * 24.0 * 60.0 * 60.0);

        bool firstAction = false;
        bool secondAction = false;
        bool firstVerified = false;
        bool secondVerified = false;
        bool idempotent = false;
        bool restored = false;

        try
        {
            CPH.SetArgument("userId", testUserId);
            CPH.SetArgument("userName", "subscription_sync_test");
            CPH.SetArgument("user", "Subscription Sync Test");
            CPH.SetArgument("isSubscribed", true);
            CPH.SetArgument("subscriptionTier", "3000");
            CPH.SetArgument("monthsSubscribed", testMonths);

            CPH.LogInfo("Starting synthetic chat subscription sync test...");
            firstAction = CPH.RunAction("CatchGame - Track Achievement Badges", true);

            JObject firstRoot = JObject.Parse(File.ReadAllText(path));
            JObject firstPlayers = firstRoot["players"] as JObject;
            JObject firstPlayer = firstPlayers == null ? null : firstPlayers[testUserId] as JObject;
            JObject firstSub = firstPlayer == null ? null : firstPlayer["subscription"] as JObject;

            firstVerified = firstSub != null &&
                (bool?)firstSub["isSubscribed"] == true &&
                (int?)firstSub["currentTier"] == 3 &&
                (long?)firstSub["lifetimeSeconds"] == expectedSeconds;

            long firstLifetime = firstSub == null
                ? -1
                : (long?)firstSub["lifetimeSeconds"] ?? -1;

            CPH.LogInfo("Running the same chat snapshot a second time to verify it is not added again...");
            secondAction = CPH.RunAction("CatchGame - Track Achievement Badges", true);

            JObject secondRoot = JObject.Parse(File.ReadAllText(path));
            JObject secondPlayers = secondRoot["players"] as JObject;
            JObject secondPlayer = secondPlayers == null ? null : secondPlayers[testUserId] as JObject;
            JObject secondSub = secondPlayer == null ? null : secondPlayer["subscription"] as JObject;
            long secondLifetime = secondSub == null
                ? -1
                : (long?)secondSub["lifetimeSeconds"] ?? -1;

            secondVerified = secondSub != null &&
                (bool?)secondSub["isSubscribed"] == true &&
                (int?)secondSub["currentTier"] == 3 &&
                secondLifetime == expectedSeconds;
            idempotent = firstLifetime == secondLifetime;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Subscription chat-sync test error: " + ex.Message);
        }
        finally
        {
            try
            {
                File.WriteAllText(path, originalJson);
                if (backupExisted)
                    File.WriteAllText(backupPath, originalBackup);
                else if (File.Exists(backupPath))
                    File.Delete(backupPath);

                restored = File.ReadAllText(path) == originalJson &&
                    (backupExisted
                        ? File.Exists(backupPath) && File.ReadAllText(backupPath) == originalBackup
                        : !File.Exists(backupPath));
            }
            catch (Exception restoreEx)
            {
                CPH.LogInfo("WARNING: Could not fully restore test data: " + restoreEx.Message);
            }
        }

        CPH.LogInfo(
            "Subscription chat-sync test result | " +
            "First action: " + firstAction +
            " | First snapshot verified: " + firstVerified +
            " | Second action: " + secondAction +
            " | Second snapshot verified: " + secondVerified +
            " | No duplicate tenure added: " + idempotent +
            " | Original files restored: " + restored +
            " | Expected seconds for 50 months: " + expectedSeconds
        );

        return firstAction && firstVerified && secondAction &&
            secondVerified && idempotent && restored;
    }
}