// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Player Manager
// Action ID: 01d73b4a-6ac1-47a6-a494-596192671e6f
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private string GetPlayersPath()
    {
        string documents = Environment.GetFolderPath(
            Environment.SpecialFolder.MyDocuments
        );

        return Path.Combine(
            documents,
            "TwitchCatchGame",
            "Data",
            "players.json"
        );
    }

    // Loads the complete player database.
    private JObject LoadPlayers(string path)
    {
        JObject root = JObject.Parse(File.ReadAllText(path));

        if (root["players"] == null)
        {
            root["players"] = new JObject();
        }

        return root;
    }

    // Finds a player or creates a new player record.
    private JObject GetOrCreatePlayer(
        JObject root,
        string twitchUserId,
        string username
    )
    {
        JObject players = (JObject)root["players"];

        if (players[twitchUserId] == null)
        {
            JObject player = new JObject
            {
                ["twitchUserId"] = twitchUserId,
                ["username"] = username,
                ["firstSeenUtc"] = DateTime.UtcNow.ToString("o"),
                ["watchtimeSeconds"] = 0,
                ["followSeconds"] = 0,
                ["successfulCatches"] = 0,
                ["badges"] = new JArray(),
                ["activeTrait"] = null,
                ["collection"] = new JArray()
            };

            players[twitchUserId] = player;

            CPH.LogInfo(
                "TwitchCatchGame: Created player " + username
            );
        }

        return (JObject)players[twitchUserId];
    }

    // Saves the complete database.
    private void SavePlayers(string path, JObject root)
    {
        File.WriteAllText(path, root.ToString());
    }

    public bool Execute()
    {
        try
        {
            string path = GetPlayersPath();

            // Load the database.
            JObject root = LoadPlayers(path);

            // Get our existing test player.
            JObject player = GetOrCreatePlayer(
                root,
                "TEST_PLAYER_001",
                "TestPlayer"
            );

            // Update a temporary test counter.
            int testCounter = (int?)player["testCounter"] ?? 0;
            testCounter++;

            player["testCounter"] = testCounter;
            player["lastUpdatedUtc"] = DateTime.UtcNow.ToString("o");

            // Save the database.
            SavePlayers(path, root);

            // Reload the database to verify the save.
            JObject reloadedRoot = LoadPlayers(path);
            JObject reloadedPlayer =
                (JObject)reloadedRoot["players"]["TEST_PLAYER_001"];

            int savedCounter = (int)reloadedPlayer["testCounter"];

            CPH.LogInfo("TwitchCatchGame: Player Manager test successful!");
            CPH.LogInfo("Username: " + (string)reloadedPlayer["username"]);
            CPH.LogInfo("Test counter: " + savedCounter);

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "TwitchCatchGame: Player Manager error: " + ex.Message
            );

            return false;
        }
    }
}
