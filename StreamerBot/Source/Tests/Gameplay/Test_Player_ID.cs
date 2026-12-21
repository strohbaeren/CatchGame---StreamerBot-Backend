// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Player ID
// Action ID: 5336de87-d8f8-4962-8a75-bf5b38e159cd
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

            string path = Path.Combine(
                documents,
                "TwitchCatchGame",
                "Data",
                "players.json"
            );

            if (!File.Exists(path))
            {
                CPH.LogInfo("TwitchCatchGame: players.json not found.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;

            if (players == null)
            {
                CPH.LogInfo("TwitchCatchGame: No players object found.");
                return false;
            }

            int count = 0;

            foreach (JProperty entry in players.Properties())
            {
                count++;

                CPH.LogInfo(
                    "Player ID: " + entry.Name +
                    " | Username: " + (string)entry.Value["username"]
                );
            }

            CPH.LogInfo(
                "TwitchCatchGame: Player records found: " + count
            );

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "TwitchCatchGame: Player ID reader error: " +
                ex.Message
            );

            return false;
        }
    }
}
