// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Player Data
// Action ID: a7db9860-93bb-4a4e-942b-4ad32ee2609c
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

            string playersPath = Path.Combine(
                documents,
                "TwitchCatchGame",
                "Data",
                "players.json"
            );

            JObject root = JObject.Parse(
                File.ReadAllText(playersPath)
            );

            JObject players = (JObject)root["players"];

            // This is a temporary fake Twitch ID for testing.
            string testId = "TEST_PLAYER_001";

            // Only create the test player if they don't already exist.
            if (players[testId] == null)
            {
                JObject player = new JObject
                {
                    ["twitchUserId"] = testId,
                    ["username"] = "TestPlayer",
                    ["firstSeenUtc"] = DateTime.UtcNow.ToString("o"),

                    ["watchtimeSeconds"] = 0,
                    ["followSeconds"] = 0,
                    ["isFollowing"] = false,

                    ["subscription"] = new JObject
                    {
                        ["currentTier"] = 0,
                        ["lifetimeSeconds"] = 0
                    },

                    ["moderator"] = new JObject
                    {
                        ["isModerator"] = false,
                        ["moderatorSeconds"] = 0,
                        ["isHeadModerator"] = false,
                        ["headModeratorSeconds"] = 0
                    },

                    ["badges"] = new JArray(),
                    ["activeTrait"] = null,
                    ["successfulCatches"] = 0,
                    ["collection"] = new JArray()
                };

                players[testId] = player;

                File.WriteAllText(
                    playersPath,
                    root.ToString()
                );

                CPH.LogInfo("TwitchCatchGame: Created test player.");
            }
            else
            {
                CPH.LogInfo("TwitchCatchGame: Test player already exists.");
            }

            // Read the player back from the saved file.
            JObject savedPlayer = (JObject)players[testId];

            string username = (string)savedPlayer["username"];
            int catches = (int)savedPlayer["successfulCatches"];

            CPH.LogInfo("TwitchCatchGame: Player data loaded successfully!");
            CPH.LogInfo("Username: " + username);
            CPH.LogInfo("Successful catches: " + catches);

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "TwitchCatchGame: Player data test failed: " + ex.Message
            );

            return false;
        }
    }
}
