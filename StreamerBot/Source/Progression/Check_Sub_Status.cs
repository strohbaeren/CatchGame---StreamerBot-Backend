// Extracted from Streamer.bot 1.1.5 action: CatchGame - Check Sub Status
// Action ID: dcfb848e-a113-4ce8-8f8c-72ed4e9f1660
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments
            ),
            "TwitchCatchGame",
            "Data",
            "players.json"
        );

        try
        {
            CPH.LogInfo("=== SUBSCRIPTION STATUS CHECK ===");

            if (!File.Exists(path))
            {
                CPH.LogInfo("players.json not found.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject players = root["players"] as JObject;

            if (players == null)
            {
                CPH.LogInfo("Player data missing.");
                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;

            int checkedPlayers = 0;
            int activePlayers = 0;
            int expiredPlayers = 0;
            int skippedPlayers = 0;

            bool changed = false;

            foreach (JProperty entry in players.Properties())
            {
                JObject player = entry.Value as JObject;

                if (player == null)
                    continue;

                JObject sub =
                    player["subscription"] as JObject;

                if (sub == null)
                    continue;

                bool isSubscribed =
                    (bool?)sub["isSubscribed"] ?? false;

                if (!isSubscribed)
                    continue;

                checkedPlayers++;

                try
                {
                    // Read the paid-through date.
                    string paidThroughText =
                        (string)sub["paidThroughUtc"];

                    DateTimeOffset paidThrough;

                    if (string.IsNullOrWhiteSpace(paidThroughText) ||
                        !DateTimeOffset.TryParse(
                            paidThroughText,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind,
                            out paidThrough))
                    {
                        skippedPlayers++;

                        CPH.LogInfo(
                            "Missing or invalid paid-through date; " +
                            "preserving player " + entry.Name
                        );

                        continue;
                    }

                    paidThrough = paidThrough.ToUniversalTime();

                    // Read the last time tenure was updated.
                    string lastUpdatedText =
                        (string)sub["lastUpdatedUtc"];

                    DateTimeOffset lastUpdated;

                    if (string.IsNullOrWhiteSpace(lastUpdatedText) ||
                        !DateTimeOffset.TryParse(
                            lastUpdatedText,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind,
                            out lastUpdated))
                    {
                        skippedPlayers++;

                        CPH.LogInfo(
                            "Missing or invalid last update; " +
                            "preserving player " + entry.Name
                        );

                        continue;
                    }

                    lastUpdated = lastUpdated.ToUniversalTime();

                    long lifetimeSeconds =
                        (long?)sub["lifetimeSeconds"] ?? 0;
                    // One cumulative tenure total covers all paid tiers. The active tier
                    // selects the applicable multiplier table; it does not have its own counter.
                    sub.Remove("tierSeconds");
                    sub.Remove("currentTierStartedUtc");


                    // Never accrue beyond the paid-through date.
                    DateTimeOffset accrualEnd =
                        now < paidThrough ? now : paidThrough;

                    if (accrualEnd > lastUpdated)
                    {
                        long elapsedSeconds =
                            (long)(accrualEnd - lastUpdated).TotalSeconds;

                        if (elapsedSeconds > 0)
                        {
                            lifetimeSeconds += elapsedSeconds;

                        }

                        sub["lifetimeSeconds"] = lifetimeSeconds;
                        sub["lastUpdatedUtc"] = accrualEnd.ToString("o");

                        changed = true;
                    }

                    // Expire only when the locally recorded paid period ends.
                    if (now >= paidThrough)
                    {
                        sub["isSubscribed"] = false;
                        sub["currentTier"] = 0;


                        // Ensure the final update time is the expiry time.
                        sub["lastUpdatedUtc"] = paidThrough.ToString("o");

                        expiredPlayers++;
                        changed = true;

                        CPH.LogInfo(
                            "Subscription expired: " + entry.Name
                        );
                    }
                    else
                    {
                        activePlayers++;
                    }
                }
                catch (Exception playerException)
                {
                    skippedPlayers++;

                    CPH.LogInfo(
                        "Subscription check failed for " +
                        entry.Name + ": " +
                        playerException.Message
                    );
                }
            }

            if (changed)
            {
                File.Copy(path, path + ".bak", true);

                File.WriteAllText(
                    path,
                    root.ToString()
                );
            }

            CPH.LogInfo(
                "Subscription check complete | " +
                "Checked: " + checkedPlayers +
                " | Active: " + activePlayers +
                " | Expired: " + expiredPlayers +
                " | Skipped: " + skippedPlayers
            );

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(
                "Subscription status check error: " +
                ex.Message
            );

            return false;
        }
    }
}
