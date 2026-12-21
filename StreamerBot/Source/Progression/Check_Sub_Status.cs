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

                JObject sub = player["subscription"] as JObject;
                if (sub == null)
                    continue;

                bool isSubscribed = (bool?)sub["isSubscribed"] ?? false;
                if (!isSubscribed)
                    continue;

                checkedPlayers++;

                try
                {
                    string paidThroughText = (string)sub["paidThroughUtc"];
                    string lastUpdatedText = (string)sub["lastUpdatedUtc"];
                    DateTimeOffset paidThrough = DateTimeOffset.MinValue;
                    DateTimeOffset lastUpdated = DateTimeOffset.MinValue;

                    bool validPaidThrough = !string.IsNullOrWhiteSpace(paidThroughText) &&
                        DateTimeOffset.TryParse(paidThroughText, CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind, out paidThrough);
                    bool validLastUpdated = !string.IsNullOrWhiteSpace(lastUpdatedText) &&
                        DateTimeOffset.TryParse(lastUpdatedText, CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind, out lastUpdated);

                    bool needsRefresh = (bool?)sub["paidThroughNeedsRefresh"] ?? false;
                    bool isBroadcaster = (bool?)player["isBroadcaster"] ?? false;

                    // Older imported player records may have lifetime subscription
                    // seconds but no live-accrual timestamps. Preserve that history
                    // and establish a one-month provisional window instead of
                    // silently disabling live accrual or resetting the stored total.
                    if (!validPaidThrough || !validLastUpdated)
                    {
                        string verifiedTier = "";
                        if (!isBroadcaster)
                        {
                            // Verify a legacy active flag against Twitch before
                            // granting a new live-accrual window. API errors throw
                            // and are caught below, preserving the saved record.
                            bool verifiedActive = CPH.TwitchIsUserSubscribed(entry.Name, out verifiedTier);
                            if (!verifiedActive)
                            {
                                sub["isSubscribed"] = false;
                                sub["currentTier"] = 0;
                                sub["lastUpdatedUtc"] = now.ToString("o", CultureInfo.InvariantCulture);
                                changed = true;
                                expiredPlayers++;
                                CPH.LogInfo("Legacy subscription not active on Twitch | " + entry.Name +
                                    " | Historical lifetime preserved.");
                                continue;
                            }

                            int verifiedTierNumber = ParseTier(verifiedTier);
                            if (verifiedTierNumber > 0)
                                sub["currentTier"] = verifiedTierNumber;
                        }

                        sub["lastUpdatedUtc"] = now.ToString("o", CultureInfo.InvariantCulture);
                        sub["paidThroughUtc"] = now.AddMonths(1).ToString("o", CultureInfo.InvariantCulture);
                        sub["paidThroughNeedsRefresh"] = true;
                        changed = true;
                        activePlayers++;
                        CPH.LogInfo("Legacy subscription accrual initialized | " + entry.Name +
                            " | Stored lifetime preserved | Tier: " + ((int?)sub["currentTier"] ?? 0));
                        continue;
                    }

                    paidThrough = paidThrough.ToUniversalTime();
                    lastUpdated = lastUpdated.ToUniversalTime();

                    long lifetimeSeconds = Math.Max(0L, (long?)sub["lifetimeSeconds"] ?? 0L);

                    // A provisional legacy window is renewed only after a live
                    // Twitch subscription check. Broadcaster records are exempt
                    // because Twitch does not allow a broadcaster to subscribe to
                    // their own channel; this also preserves deliberately seeded
                    // broadcaster test profiles.
                    if (now >= paidThrough && needsRefresh)
                    {
                        bool stillSubscribed = isBroadcaster;
                        string liveTier = "";

                        if (!isBroadcaster)
                        {
                            stillSubscribed = CPH.TwitchIsUserSubscribed(entry.Name, out liveTier);
                        }

                        if (stillSubscribed)
                        {
                            if (now > lastUpdated)
                                lifetimeSeconds += (long)(now - lastUpdated).TotalSeconds;

                            int parsedTier = ParseTier(liveTier);
                            if (parsedTier > 0)
                                sub["currentTier"] = parsedTier;

                            sub["lifetimeSeconds"] = lifetimeSeconds;
                            sub["lastUpdatedUtc"] = now.ToString("o", CultureInfo.InvariantCulture);
                            sub["paidThroughUtc"] = now.AddMonths(1).ToString("o", CultureInfo.InvariantCulture);
                            sub["paidThroughNeedsRefresh"] = true;
                            activePlayers++;
                            changed = true;
                            CPH.LogInfo("Legacy subscription window refreshed | " + entry.Name +
                                " | Tier: " + ((int?)sub["currentTier"] ?? 0));
                        }
                        else
                        {
                            // Keep lifetimeSeconds intact; only the active status ends.
                            sub["isSubscribed"] = false;
                            sub["currentTier"] = 0;
                            sub["lastUpdatedUtc"] = paidThrough.ToString("o", CultureInfo.InvariantCulture);
                            expiredPlayers++;
                            changed = true;
                            CPH.LogInfo("Subscription expired after live verification | " + entry.Name);
                        }

                        continue;
                    }

                    // Normal paid periods are accrued only up to their paid-through date.
                    DateTimeOffset accrualEnd = now < paidThrough ? now : paidThrough;
                    if (accrualEnd > lastUpdated)
                    {
                        long elapsedSeconds = (long)(accrualEnd - lastUpdated).TotalSeconds;
                        if (elapsedSeconds > 0)
                            lifetimeSeconds += elapsedSeconds;

                        sub["lifetimeSeconds"] = lifetimeSeconds;
                        sub["lastUpdatedUtc"] = accrualEnd.ToString("o", CultureInfo.InvariantCulture);
                        changed = true;
                    }

                    if (now >= paidThrough)
                    {
                        sub["isSubscribed"] = false;
                        sub["currentTier"] = 0;
                        sub["lastUpdatedUtc"] = paidThrough.ToString("o", CultureInfo.InvariantCulture);
                        expiredPlayers++;
                        changed = true;
                        CPH.LogInfo("Subscription expired: " + entry.Name);
                    }
                    else
                    {
                        activePlayers++;
                    }
                }
                catch (Exception playerException)
                {
                    skippedPlayers++;
                    CPH.LogInfo("Subscription check failed for " + entry.Name + ": " + playerException.Message);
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
    private int ParseTier(string tierText)
    {
        string normalized = (tierText ?? "").Trim().ToLowerInvariant();
        if (normalized == "1000" || normalized == "tier 1" || normalized == "prime") return 1;
        if (normalized == "2000" || normalized == "tier 2") return 2;
        if (normalized == "3000" || normalized == "tier 3") return 3;
        return 0;
    }

    }
}
