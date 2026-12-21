// Extracted from Streamer.bot 1.1.5 action: CatchGame - Initialize Management Config
// Action ID: 49ce179a-8107-48b7-8413-cf945defe7f1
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
            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data");
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(configPath))
            {
                CPH.LogInfo("Management config setup failed: config.json was not found. Run CatchGame - Setup Player Data first.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(configPath));
            bool changed = false;
            JObject management = root["managementCommands"] as JObject;
            if (management == null)
            {
                management = new JObject();
                root["managementCommands"] = management;
                changed = true;
            }

            if (management["headModsEnabled"] == null || management["headModsEnabled"].Type == JTokenType.Null)
            {
                management["headModsEnabled"] = true;
                changed = true;
            }
            else if (management["headModsEnabled"].Type != JTokenType.Boolean)
            {
                bool parsed;
                if (bool.TryParse(management["headModsEnabled"].ToString(), out parsed))
                {
                    management["headModsEnabled"] = parsed;
                    changed = true;
                }
                else
                {
                    CPH.LogInfo("Management config setup stopped: managementCommands.headModsEnabled must be true or false. The existing value was preserved.");
                    return false;
                }
            }

            if (changed)
            {
                File.Copy(configPath, configPath + ".bak", true);
                File.WriteAllText(configPath, root.ToString());
                CPH.LogInfo("Management config initialized. Existing config values were preserved; only the missing management setting was added. Backup: config.json.bak");
            }
            else
            {
                CPH.LogInfo("Management config already contains a valid Head Moderator setting. No config values were changed.");
            }

            CPH.LogInfo("Management permission check | Head Mods Enabled: " + (bool)management["headModsEnabled"] + " | Broadcaster always retains access: True");
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Management config setup error: " + ex.Message);
            return false;
        }
    }
}
