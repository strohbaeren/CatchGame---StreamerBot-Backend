// Extracted from Streamer.bot 1.1.5 action: CatchGame - Management Core
// Action ID: 6f75d783-8120-4f42-8ff7-d42059841e2c
// Sub-action index: 0
// Updated 1.1.7: all private management responses try Bot first, then Broadcaster.

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string HeadModeratorGroup = "CatchGame - Head Moderators";
    private const string CalculateAction = "CatchGame - Calculate Catch Difficulty";
    private string activeCallerId = "";
    private bool activeCallerIsBroadcaster = false;

    public bool Execute()
    {
        string operation = GetStringArg("catchManagementOperation", "").Trim();
        string callerId = GetStringArg("userId", "").Trim();
        activeCallerId = callerId;
        // These legacy/newer trigger arguments differ between event types.
        // The help path resolves the true Twitch login from callerId instead of
        // assuming that userName is always a login.
        string callerLogin = GetStringArg("userLogin", "").Trim();
        if (string.IsNullOrWhiteSpace(callerLogin))
            callerLogin = GetStringArg("userName", "").Trim();
        if (callerLogin.StartsWith("@", StringComparison.Ordinal)) callerLogin = callerLogin.Substring(1);
        callerLogin = callerLogin.ToLowerInvariant();
        string callerDisplay = GetStringArg("user", callerLogin).Trim();
        if (string.IsNullOrWhiteSpace(callerDisplay)) callerDisplay = callerLogin;

        try
        {
            if (string.IsNullOrWhiteSpace(operation))
            {
                CPH.LogInfo("Management command stopped: operation was missing.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(callerId))
            {
                CPH.LogInfo("Management command stopped: caller Twitch user ID was missing.");
                return false;
            }

            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data");
            string playersPath = Path.Combine(dataFolder, "players.json");
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(playersPath) || !File.Exists(configPath))
            {
                SendCommandResponse("The catch game data isn't ready yet. Please ask the broadcaster for help.");
                CPH.LogInfo("Management command failed: players.json or config.json was missing.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(playersPath));
            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("Management command failed: players object was missing.");
                return false;
            }

            bool callerIsBroadcaster;
            bool callerIsHeadModerator;
            bool headModsEnabled;
            bool authorized = CheckAuthorization(callerId, players, config,
                out callerIsBroadcaster, out callerIsHeadModerator, out headModsEnabled);
            activeCallerId = callerId;
            activeCallerIsBroadcaster = callerIsBroadcaster;
            if (!authorized)
            {
                CPH.LogInfo("Management access denied | Caller: " + callerDisplay +
                    " | Broadcaster: " + callerIsBroadcaster +
                    " | Head Moderator: " + callerIsHeadModerator +
                    " | Head Mods Enabled: " + headModsEnabled +
                    " | Operation: " + operation);
                SendCommandResponse("You don't have permission to use that management command.");
                return true;
            }

            List<string> args = ReadCommandArguments();
            if (operation == "ToggleCatchSilent")
            {
                JObject catchCommand = config["catchCommand"] as JObject;
                if (catchCommand == null)
                {
                    catchCommand = new JObject();
                    config["catchCommand"] = catchCommand;
                }

                bool enabled = !ReadBool(catchCommand["deleteCatchCommandMessages"]);
                catchCommand["deleteCatchCommandMessages"] = enabled;
                File.Copy(configPath, configPath + ".bak", true);
                File.WriteAllText(configPath, config.ToString(Newtonsoft.Json.Formatting.Indented));

                SendCommandResponse(enabled
                    ? "Silent catch mode is ON. Only !catch command messages will be deleted."
                    : "Silent catch mode is OFF. !catch command messages will stay in chat.");
                CPH.LogInfo("Silent catch mode toggled | Enabled: " + enabled + " | Caller: " + callerDisplay);
                return true;
            }

            if (operation == "Help")
            {
                SendHelp(args, callerId, callerIsBroadcaster);
                CPH.LogInfo("Management help command processed | Caller: " + callerDisplay +
                    " | Login: " + (string.IsNullOrWhiteSpace(callerLogin) ? "missing" : callerLogin) +
                    " | Topic: " + (args.Count > 0 ? args[0] : "overview"));
                return true;
            }

            string playersBackupPath = playersPath + ".bak";

            if (operation == "AddCatches" || operation == "SetCatches" || operation == "SetWatchtime")
            {
                if (args.Count < 2)
                {
                    SendUsage(operation);
                    return true;
                }

                string requestedTarget = JoinArguments(args, 0, args.Count - 1);
                string valueText = args[args.Count - 1];
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null)
                {
                    SendMissingPlayer(requestedTarget);
                    return true;
                }

                if (operation == "AddCatches" || operation == "SetCatches")
                {
                    long value;
                    if (!long.TryParse(valueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value < 0)
                    {
                        SendCommandResponse("The catch amount must be a whole number of 0 or greater.");
                        return true;
                    }

                    long oldValue = ReadLong(target["successfulCatches"]);
                    long newValue;
                    if (operation == "AddCatches")
                    {
                        if (value <= 0 || oldValue > long.MaxValue - value)
                        {
                            SendCommandResponse("The amount must be greater than 0 and the total cannot exceed the supported limit.");
                            return true;
                        }
                        newValue = oldValue + value;
                    }
                    else
                    {
                        newValue = value;
                    }

                    target["successfulCatches"] = newValue;
                    SavePlayers(playersPath, playersBackupPath, root);
                    string verb = operation == "AddCatches" ? "Added " + value.ToString("N0", CultureInfo.InvariantCulture) + " successful catches to " : "Set successful catches for ";
                    LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), oldValue.ToString(CultureInfo.InvariantCulture), newValue.ToString(CultureInfo.InvariantCulture));
                    return true;
                }
                else
                {
                    decimal hours;
                    if (!decimal.TryParse(valueText, NumberStyles.Number, CultureInfo.InvariantCulture, out hours) || hours < 0m || hours > ((decimal)long.MaxValue / 3600m))
                    {
                        SendCommandResponse("Watchtime must be a non-negative number of hours.");
                        return true;
                    }
                    long seconds = (long)Math.Round(hours * 3600m, 0, MidpointRounding.AwayFromZero);
                    long oldSeconds = ReadLong(target["watchtimeSeconds"]);
                    target["watchtimeSeconds"] = seconds;
                    SavePlayers(playersPath, playersBackupPath, root);
                    LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), oldSeconds.ToString(CultureInfo.InvariantCulture), seconds.ToString(CultureInfo.InvariantCulture));
                    return true;
                }
            }

            if (operation == "SetModTime" || operation == "SetHeadModTime")
            {
                if (args.Count < 2)
                {
                    SendUsage(operation);
                    return true;
                }

                string requestedTarget = JoinArguments(args, 0, args.Count - 1);
                string monthsText = args[args.Count - 1];
                decimal months;
                if (!decimal.TryParse(monthsText, NumberStyles.Number, CultureInfo.InvariantCulture, out months) ||
                    months < 0m || months > ((decimal)long.MaxValue / 2629746m))
                {
                    SendCommandResponse("Tenure must be a non-negative number of months.");
                    return true;
                }

                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null)
                {
                    SendMissingPlayer(requestedTarget);
                    return true;
                }

                JObject moderator = target["moderator"] as JObject;
                if (moderator == null)
                {
                    moderator = new JObject();
                    target["moderator"] = moderator;
                }

                // Use the same average Gregorian month as the catch calculator:
                // 30.436875 days = 2,629,746 seconds. Preserve fractional months.
                long newSeconds = (long)Math.Round(months * 2629746m, 0, MidpointRounding.AwayFromZero);
                DateTimeOffset now = DateTimeOffset.UtcNow;
                bool setHeadMod = operation == "SetHeadModTime";
                string secondsField = setHeadMod ? "headModeratorSeconds" : "moderatorSeconds";
                string startedField = setHeadMod ? "headModeratorStartedUtc" : "moderatorStartedUtc";
                string updatedField = setHeadMod ? "headModeratorLastUpdatedUtc" : "moderatorLastUpdatedUtc";
                long oldSeconds = ReadLong(moderator[secondsField]);
                bool currentlyActive = ReadBool(moderator[setHeadMod ? "isHeadModerator" : "isModerator"]);

                moderator[secondsField] = newSeconds;
                // Keep current Twitch/group role status unchanged. If the role is active,
                // restart its live-session anchor at now so the configured historical
                // baseline is not counted twice. If inactive, retain the historical
                // seconds and leave the session anchor empty for a future role add.
                moderator[startedField] = currentlyActive
                    ? (JToken)new JValue(now.ToString("o"))
                    : JValue.CreateNull();
                moderator[updatedField] = now.ToString("o");

                SavePlayers(playersPath, playersBackupPath, root);
                string roleLabel = setHeadMod ? "Head Moderator" : "Moderator";
                LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId),
                    oldSeconds.ToString(CultureInfo.InvariantCulture), newSeconds.ToString(CultureInfo.InvariantCulture));
                CPH.LogInfo("Historical role tenure set | By: " + callerDisplay +
                    " | Role: " + roleLabel +
                    " | Target: " + GetPlayerDisplay(target, targetId) +
                    " | Months: " + months.ToString("0.###", CultureInfo.InvariantCulture) +
                    " | Seconds: " + newSeconds.ToString(CultureInfo.InvariantCulture) +
                    " | Currently active: " + currentlyActive);
                return true;
            }

            if (operation == "SetCatchPercent")
            {
                if (args.Count < 2) { SendUsage(operation); return true; }
                string requestedTarget = JoinArguments(args, 0, args.Count - 1);
                string percentText = args[args.Count - 1].Trim().TrimEnd('%');
                decimal percent;
                if (!decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out percent) || percent < 0m || percent > 100m)
                {
                    SendCommandResponse("Catch percentage must be between 0 and 100. Examples: 9, 25, 0.5, or 100.");
                    return true;
                }
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null) { SendMissingPlayer(requestedTarget); return true; }
                string oldValue = target["manualCatchChancePercent"] == null ? "Natural" : target["manualCatchChancePercent"].ToString();
                target["manualCatchChancePercent"] = (double)percent;
                target["manualCatchChanceSetUtc"] = DateTimeOffset.UtcNow.ToString("o");
                target["manualCatchChanceSetBy"] = callerId;
                SavePlayers(playersPath, playersBackupPath, root);
                LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), oldValue, percent.ToString("0.###", CultureInfo.InvariantCulture) + "%");
                SendCommandResponse("Set " + GetPlayerDisplay(target, targetId) + "'s catch chance to " + percent.ToString("0.###", CultureInfo.InvariantCulture) + "%. This override stays until !cgrecalculate is used.");
                return true;
            }

            if (operation == "Recalculate")
            {
                if (args.Count < 1) { SendUsage(operation); return true; }
                string requestedTarget = JoinArguments(args, 0, args.Count);
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null) { SendMissingPlayer(requestedTarget); return true; }

                bool importAttempted = false;
                bool importSucceeded = false;
                if (root["historicalWatchtimeImport"] == null)
                {
                    importAttempted = true;
                    try
                    {
                        CPH.SetArgument("forceHistoricalImport", true);
                        importSucceeded = CPH.RunAction("TwitchCatchGame - Import StreamElements Watchtime", true);
                        CPH.SetArgument("forceHistoricalImport", false);
                    }
                    catch (Exception importException)
                    {
                        CPH.SetArgument("forceHistoricalImport", false);
                        CPH.LogInfo("Recalculate: one-time StreamElements import could not run: " + importException.Message);
                    }
                    // The import runs on its own queue and may update every matched player.
                    // Reload before saving so the target edit cannot overwrite those updates.
                    root = JObject.Parse(File.ReadAllText(playersPath));
                    players = root["players"] as JObject;
                    target = players == null ? null : players[targetId] as JObject;
                    if (target == null) { CPH.LogInfo("Recalculate stopped after import: target record disappeared."); return false; }
                }

                // A targeted recalculation can safely re-check this one user's current
                // Twitch subscription status. A positive result repairs stale local
                // inactive/tier flags. Twitch's status helper does not provide a paid-
                // through timestamp, so never fabricate one or accrue guessed tenure.
                bool liveSubscriptionConfirmed = false;
                try
                {
                    string liveTierText = "";
                    liveSubscriptionConfirmed = CPH.TwitchIsUserSubscribed(targetId, out liveTierText);
                    if (liveSubscriptionConfirmed)
                    {
                        int liveTier = 0;
                        string normalizedLiveTier = (liveTierText ?? "").Trim().ToLowerInvariant();
                        if (normalizedLiveTier == "1000" || normalizedLiveTier == "tier 1" || normalizedLiveTier == "tier1" || normalizedLiveTier == "prime") liveTier = 1;
                        else if (normalizedLiveTier == "2000" || normalizedLiveTier == "tier 2" || normalizedLiveTier == "tier2") liveTier = 2;
                        else if (normalizedLiveTier == "3000" || normalizedLiveTier == "tier 3" || normalizedLiveTier == "tier3") liveTier = 3;
                        if (liveTier > 0)
                        {
                            JObject liveSub = target["subscription"] as JObject;
                            if (liveSub == null) { liveSub = new JObject(); target["subscription"] = liveSub; }
                            liveSub["isSubscribed"] = true;
                            liveSub["currentTier"] = liveTier;
                            DateTimeOffset knownPaidThrough;
                            bool paidThroughKnown = DateTimeOffset.TryParse((string)liveSub["paidThroughUtc"], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out knownPaidThrough) && knownPaidThrough > DateTimeOffset.UtcNow;
                            if (!paidThroughKnown)
                            {
                                liveSub["paidThroughUtc"] = JValue.CreateNull();
                                liveSub["lastUpdatedUtc"] = JValue.CreateNull();
                                liveSub["paidThroughNeedsRefresh"] = true;
                            }
                            else
                            {
                                DateTimeOffset knownLastUpdated;
                                bool lastUpdatedKnown = DateTimeOffset.TryParse((string)liveSub["lastUpdatedUtc"], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out knownLastUpdated) && knownLastUpdated <= DateTimeOffset.UtcNow;
                                if (!lastUpdatedKnown)
                                    liveSub["lastUpdatedUtc"] = DateTimeOffset.UtcNow.ToString("o");
                                liveSub["paidThroughNeedsRefresh"] = false;
                            }
                            liveSub["statusVerifiedUtc"] = DateTimeOffset.UtcNow.ToString("o");
                        }
                        else
                        {
                            liveSubscriptionConfirmed = false;
                            CPH.LogInfo("Recalculate: Twitch reported a subscription but returned an unrecognized tier ('" + liveTierText + "'); saved subscription data was preserved.");
                        }
                    }
                }
                catch (Exception subscriptionCheckException)
                {
                    CPH.LogInfo("Recalculate: live Twitch subscription check unavailable; saved subscription data was preserved: " + subscriptionCheckException.Message);
                }

                string oldOverride = target["manualCatchChancePercent"] == null ? "None" : target["manualCatchChancePercent"].ToString() + "%";
                target.Remove("manualCatchChancePercent");
                target.Remove("manualCatchChanceSetUtc");
                target.Remove("manualCatchChanceSetBy");
                SavePlayers(playersPath, playersBackupPath, root);

                CPH.SetArgument("targetUserId", targetId);
                CPH.SetArgument("targetUsername", (string)target["username"] ?? requestedTarget);
                bool calculationSucceeded = CPH.RunAction(CalculateAction, true);
                double restoredChance = calculationSucceeded ? GetNumberArg("catchChancePercent", -1.0) : -1.0;
                CPH.LogInfo("Recalculate completed | Target: " + GetPlayerDisplay(target, targetId) +
                    " | Removed manual override: " + oldOverride +
                    " | Historical import attempted: " + importAttempted +
                    " | Historical import succeeded: " + importSucceeded +
                    " | Live Twitch subscription confirmed: " + liveSubscriptionConfirmed +
                    " | Catch calculation succeeded: " + calculationSucceeded +
                    " | Restored chance: " + restoredChance.ToString("0.###", CultureInfo.InvariantCulture) + "%");
                string importNote = importAttempted ? (importSucceeded ? " Historical StreamElements watchtime import was completed (up to 400 hours per matched viewer)." : " Historical import was attempted but did not complete; check the Streamer.bot log and JWT file.") : " Historical watchtime had already been imported, so it was not added again.";
                SendCommandResponse("Removed " + GetPlayerDisplay(target, targetId) + "'s manual catch override. Natural catch chance is restored." +
                    (liveSubscriptionConfirmed ? " Twitch currently confirms their subscription; saved tier status was reconciled. If the paid-through timestamp is unavailable, tenure accrual waits for the next authoritative sub/resub event." : "") + importNote);
                return calculationSucceeded;
            }

            if (operation == "TenureAudit")
            {
                string requestedTarget = args.Count > 0 ? JoinArguments(args, 0, args.Count) : "";
                List<JProperty> auditEntries = new List<JProperty>();
                foreach (JProperty entry in players.Properties()) auditEntries.Add(entry);
                int checkedCount = 0; int warningCount = 0;
                List<string> auditFindings = new List<string>();
                foreach (JProperty entry in auditEntries)
                {
                    if (!string.IsNullOrWhiteSpace(requestedTarget))
                    {
                        string matchId; JObject match = FindPlayer(players, requestedTarget, out matchId);
                        if (match == null || !string.Equals(matchId, entry.Name, StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    JObject person = entry.Value as JObject; if (person == null) continue;
                    checkedCount++;
                    string label = GetPlayerDisplay(person, entry.Name);
                    JObject modData = person["moderator"] as JObject;
                    JObject subData = person["subscription"] as JObject;
                    AuditTenureField(label, "Follow", ReadBool(person["isFollowing"]), (string)person["followStartedUtc"], ReadLong(person["followSeconds"]), auditFindings, ref warningCount);
                    AuditTenureField(label, "Moderator", ReadBool(modData == null ? null : modData["isModerator"]), (string)(modData == null ? null : modData["moderatorStartedUtc"]), ReadLong(modData == null ? null : modData["moderatorSeconds"]), auditFindings, ref warningCount);
                    AuditTenureField(label, "Head Moderator", ReadBool(modData == null ? null : modData["isHeadModerator"]), (string)(modData == null ? null : modData["headModeratorStartedUtc"]), ReadLong(modData == null ? null : modData["headModeratorSeconds"]), auditFindings, ref warningCount);
                    if (subData != null && ReadBool(subData["isSubscribed"]))
                    {
                        DateTimeOffset paid; DateTimeOffset updated;
                        bool hasPaid = DateTimeOffset.TryParse((string)subData["paidThroughUtc"], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out paid);
                        bool hasUpdated = DateTimeOffset.TryParse((string)subData["lastUpdatedUtc"], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out updated);
                        if (!hasPaid || !hasUpdated || ReadLong(subData["lifetimeSeconds"]) < 0 || ReadLong(subData["currentTier"]) < 1 || ReadLong(subData["currentTier"]) > 3)
                        { warningCount++; auditFindings.Add(label + " | Subscription data incomplete/invalid (tier " + (string)subData["currentTier"] + ", paid-through " + (string)subData["paidThroughUtc"] + ")"); }
                        else if (paid <= DateTimeOffset.UtcNow)
                        { warningCount++; auditFindings.Add(label + " | Subscription marked active but paid-through date has passed (" + paid.ToString("yyyy-MM-dd") + ")"); }
                    }
                    if (ReadLong(person["watchtimeSeconds"]) < 0) { warningCount++; auditFindings.Add(label + " | Negative watchtimeSeconds"); }
                }
                CPH.LogInfo("TENURE AUDIT SUMMARY | Checked players: " + checkedCount + " | Warnings: " + warningCount + " | Read-only: true");
                string auditMessage = "Tenure audit (read-only): checked " + checkedCount + " player(s); found " + warningCount + " warning(s).";
                if (auditFindings.Count > 0)
                    auditMessage += " Findings: " + string.Join("; ", auditFindings.ToArray());
                else
                    auditMessage += " No issues found.";
                SendCommandResponse(auditMessage);
                return true;
            }

            if (operation == "ResetProgress")
            {
                if (args.Count < 1) { SendUsage(operation); return true; }
                string requestedTarget = JoinArguments(args, 0, args.Count);
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null) { SendMissingPlayer(requestedTarget); return true; }
                long oldValue = ReadLong(target["successfulCatches"]);
                if (oldValue == 0)
                {
                    SendCommandResponse("@" + GetPlayerDisplay(target, targetId) + " already has zero successful catches.");
                    return true;
                }
                target["successfulCatches"] = 0;
                SavePlayers(playersPath, playersBackupPath, root);
                LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), oldValue.ToString(CultureInfo.InvariantCulture), "0");
                return true;
            }

            if (operation == "SetTrait")
            {
                if (args.Count < 2) { SendUsage(operation); return true; }
                string requestedTarget = args[0];
                string requestedTrait = JoinArguments(args, 1, args.Count);
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null) { SendMissingPlayer(requestedTarget); return true; }

                string canonicalTrait;
                string tierName;
                if (!FindConfiguredTrait(config, requestedTrait, out canonicalTrait, out tierName))
                {
                    SendCommandResponse("That trait isn't configured. Use !cghelp to review the trait command format.");
                    CPH.LogInfo("Management trait grant rejected: unknown trait " + requestedTrait + ".");
                    return true;
                }
                string oldTrait = GetTraitName(target["activeTrait"]);
                target["activeTrait"] = canonicalTrait;
                target["activeTraitTier"] = tierName;
                SavePlayers(playersPath, playersBackupPath, root);
                LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), oldTrait, canonicalTrait + " (" + tierName + ")");
                return true;
            }

            if (operation == "ClearTrait" || operation == "ResetTraitCooldown")
            {
                if (args.Count < 1) { SendUsage(operation); return true; }
                string requestedTarget = JoinArguments(args, 0, args.Count);
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null) { SendMissingPlayer(requestedTarget); return true; }

                if (operation == "ClearTrait")
                {
                    string oldTrait = GetTraitName(target["activeTrait"]);
                    if (string.IsNullOrWhiteSpace(oldTrait))
                    {
                        SendCommandResponse("@" + GetPlayerDisplay(target, targetId) + " doesn't currently have an active trait.");
                        return true;
                    }
                    target["activeTrait"] = JValue.CreateNull();
                    target["activeTraitTier"] = JValue.CreateNull();
                    SavePlayers(playersPath, playersBackupPath, root);
                    LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), oldTrait, "None");
                }
                else
                {
                    target["lastTraitRollUtc"] = JValue.CreateNull();
                    SavePlayers(playersPath, playersBackupPath, root);
                    LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), "Cooldown", "Ready");
                }
                return true;
            }

            if (operation == "GrantCollectible")
            {
                if (args.Count < 2) { SendUsage(operation); return true; }
                string recipientSearch = args[0];
                string targetSearch = args[1];
                string mutationText = args.Count > 2 ? JoinArguments(args, 2, args.Count) : "";
                string recipientId;
                string targetId;
                JObject recipient = FindPlayer(players, recipientSearch, out recipientId);
                if (recipient == null) { SendMissingPlayer(recipientSearch); return true; }
                JObject target = FindPlayer(players, targetSearch, out targetId);
                if (target == null) { SendMissingPlayer(targetSearch); return true; }

                List<string> mutations;
                string mutationError;
                if (!TryParseMutations(mutationText, out mutations, out mutationError))
                {
                    SendCommandResponse("Invalid mutation list: " + mutationError + ". Use names joined with +, such as Golden+Frozen.");
                    return true;
                }

                CPH.SetArgument("targetUserId", targetId);
                CPH.SetArgument("targetUsername", (string)target["username"] ?? targetSearch);
                bool calculationSucceeded = CPH.RunAction(CalculateAction, true);
                if (!calculationSucceeded)
                {
                    SendCommandResponse("I couldn't calculate the target's current catch rarity, so the collectible wasn't granted.");
                    CPH.LogInfo("Management grant failed: catch difficulty calculation failed for " + targetSearch + ".");
                    return false;
                }

                double catchChancePercent = GetNumberArg("catchChancePercent", 0.0);
                string rarityTier = GetStringArg("catchRarityTier", "Unclassified");
                if (catchChancePercent <= 0.0 || catchChancePercent > 100.0)
                {
                    SendCommandResponse("The target's calculated catch chance was invalid. No collectible was granted.");
                    return false;
                }

                JObject catchCommand = config["catchCommand"] as JObject;
                JObject mutationChanceConfig = catchCommand == null ? null : catchCommand["mutationChancePercent"] as JObject;
                JObject targetTraitConfig = catchCommand == null ? null : catchCommand["traitMutationMultipliers"] as JObject;
                JObject catcherTraitConfig = catchCommand == null ? null : catchCommand["catcherTraitMutationMultipliers"] as JObject;
                string targetTrait = NormalizeTrait(GetTraitName(target["activeTrait"]));
                string recipientTrait = NormalizeTrait(GetTraitName(recipient["activeTrait"]));

                double actualMutationRollProbability = 1.0;
                double mutationRarityProbability = 1.0;
                JObject mutationBaseChancePercent = new JObject();
                JArray mutationArray = new JArray();
                foreach (string mutation in mutations)
                {
                    double baseChance = ReadDouble(mutationChanceConfig == null ? null : mutationChanceConfig[mutation], GetDefaultMutationChance(mutation));
                    double traitMultiplier = GetCombinedMutationTraitMultiplier(targetTrait, recipientTrait, mutation, targetTraitConfig, catcherTraitConfig);
                    double adjustedChance = Math.Max(0.0, Math.Min(100.0, baseChance * traitMultiplier));
                    if (adjustedChance <= 0.0)
                    {
                        SendCommandResponse("That mutation currently has zero configured chance for this target/recipient combination.");
                        return true;
                    }
                    actualMutationRollProbability *= adjustedChance / 100.0;
                    mutationRarityProbability *= baseChance / 100.0;
                    mutationBaseChancePercent[mutation] = baseChance;
                    mutationArray.Add(mutation);
                }

                double baseOddsDenominator = 100.0 / catchChancePercent;
                double combinedProbability = (catchChancePercent / 100.0) * mutationRarityProbability;
                double combinedChancePercent = combinedProbability * 100.0;
                double combinedOddsDenominator = combinedProbability > 0.0 ? 1.0 / combinedProbability : double.PositiveInfinity;
                string targetDisplay = GetPlayerDisplay(target, targetId);
                JObject collectible = new JObject
                {
                    ["targetUserId"] = targetId,
                    ["username"] = (string)target["username"] ?? targetSearch,
                    ["displayName"] = targetDisplay,
                    ["baseRarityTier"] = rarityTier,
                    ["baseCatchChancePercent"] = catchChancePercent,
                    ["baseOddsDenominator"] = baseOddsDenominator,
                    ["mutations"] = mutationArray,
                    ["mutationProbability"] = mutationRarityProbability,
                    ["mutationRarityProbability"] = mutationRarityProbability,
                    ["actualMutationRollProbability"] = actualMutationRollProbability,
                    ["mutationBaseChancePercent"] = mutationBaseChancePercent,
                    ["rarityCalculationVersion"] = 2,
                    ["combinedChancePercent"] = combinedChancePercent,
                    ["combinedOddsDenominator"] = combinedOddsDenominator,
                    ["caughtAtUtc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture)
                };

                JArray originalCollection = recipient["collection"] as JArray;
                if (originalCollection == null) originalCollection = new JArray();
                int originalCount = originalCollection.Count;
                JArray collection = DeduplicateCollection(originalCollection);
                string updateStatus = UpsertCollectible(collection, collectible);
                recipient["collection"] = collection;
                bool changed = updateStatus != "KeptExisting" || collection.Count != originalCount;
                if (changed) SavePlayers(playersPath, playersBackupPath, root);

                string mutationLabel = mutations.Count == 0 ? "No mutations" : string.Join("+", mutations.ToArray());
                string statusText = updateStatus == "Added" ? "added" : updateStatus == "Upgraded" ? "upgraded to a rarer copy" : "already owned; kept the rarer copy";
                CPH.LogInfo("Management collectible grant | By: " + callerDisplay + " | Recipient: " + GetPlayerDisplay(recipient, recipientId) + " | Target: " + targetDisplay + " | Mutations: " + mutationLabel + " | Result: " + updateStatus + " | Saved: " + changed);
                return true;
            }

            if (operation == "RemoveCollectible")
            {
                if (args.Count < 2) { SendUsage(operation); return true; }
                string recipientSearch = args[0];
                string targetSearch = args[1];
                string mutationText = args.Count > 2 ? JoinArguments(args, 2, args.Count) : "";
                string recipientId;
                string targetId;
                JObject recipient = FindPlayer(players, recipientSearch, out recipientId);
                if (recipient == null) { SendMissingPlayer(recipientSearch); return true; }
                JObject target = FindPlayer(players, targetSearch, out targetId);
                if (target == null) { SendMissingPlayer(targetSearch); return true; }

                List<string> mutations;
                string mutationError;
                if (!TryParseMutations(mutationText, out mutations, out mutationError))
                {
                    SendCommandResponse("Invalid mutation list: " + mutationError + ". Use names joined with +, such as Golden+Frozen.");
                    return true;
                }
                JObject variant = new JObject();
                variant["targetUserId"] = targetId;
                variant["mutations"] = new JArray();
                foreach (string mutation in mutations) ((JArray)variant["mutations"]).Add(mutation);
                string requestedKey = GetCollectionVariantKey(variant);

                JArray sourceCollection = recipient["collection"] as JArray;
                JArray collection = sourceCollection == null ? new JArray() : DeduplicateCollection(sourceCollection);
                int removed = 0;
                for (int i = collection.Count - 1; i >= 0; i--)
                {
                    JObject entry = collection[i] as JObject;
                    if (entry != null && string.Equals(GetCollectionVariantKey(entry), requestedKey, StringComparison.OrdinalIgnoreCase))
                    {
                        collection.RemoveAt(i);
                        removed++;
                    }
                }
                if (removed == 0)
                {
                    SendCommandResponse("That exact collectible variant wasn't found in @" + GetPlayerDisplay(recipient, recipientId) + "'s collection. For a plain copy, omit the mutation argument.");
                    return true;
                }
                recipient["collection"] = collection;
                SavePlayers(playersPath, playersBackupPath, root);
                string mutationLabel = mutations.Count == 0 ? "plain" : string.Join("+", mutations.ToArray());
                CPH.LogInfo("Management collectible removed | By: " + callerDisplay + " | Recipient: " + GetPlayerDisplay(recipient, recipientId) + " | Target: " + GetPlayerDisplay(target, targetId) + " | Mutations: " + mutationLabel + " | Removed: " + removed);
                return true;
            }

            if (operation == "ClearAllCollections")
            {
                const string requiredConfirmation = "WIPE ALL COLLECTIONS";
                string suppliedConfirmation = JoinArguments(args, 0, args.Count);
                if (!string.Equals(suppliedConfirmation, requiredConfirmation, StringComparison.OrdinalIgnoreCase))
                {
                    SendCommandResponse("This permanently clears every player's collection while preserving all other player data. To confirm, type: !cgclearallcollections WIPE ALL COLLECTIONS");
                    CPH.LogInfo("Global collection wipe confirmation required | By: " + callerDisplay + " | Confirmation received: " + (string.IsNullOrWhiteSpace(suppliedConfirmation) ? "<none>" : suppliedConfirmation));
                    return true;
                }

                int playersAffected = 0;
                long collectiblesRemoved = 0;
                foreach (JProperty playerProperty in players.Properties())
                {
                    JObject playerRecord = playerProperty.Value as JObject;
                    if (playerRecord == null) continue;
                    JArray collection = playerRecord["collection"] as JArray;
                    if (collection == null || collection.Count == 0) continue;

                    collectiblesRemoved += collection.Count;
                    playersAffected++;
                    playerRecord["collection"] = new JArray();
                }

                if (collectiblesRemoved == 0)
                {
                    SendCommandResponse("All player collections are already empty. No changes were made.");
                    CPH.LogInfo("Global collection wipe skipped | By: " + callerDisplay + " | All collections were already empty.");
                    return true;
                }

                // SavePlayers creates players.json.bak before replacing players.json.
                // Only the collection property of each affected player is changed.
                SavePlayers(playersPath, playersBackupPath, root);
                LogChange(callerDisplay, operation, "ALL PLAYERS",
                    collectiblesRemoved.ToString(CultureInfo.InvariantCulture), "0");
                CPH.LogInfo("Global collection wipe complete | By: " + callerDisplay +
                    " | Player collections cleared: " + playersAffected.ToString(CultureInfo.InvariantCulture) +
                    " | Collectibles removed: " + collectiblesRemoved.ToString(CultureInfo.InvariantCulture) +
                    " | Other player data preserved: True");
                SendCommandResponse("Global collection wipe complete | Removed " +
                    collectiblesRemoved.ToString("N0", CultureInfo.InvariantCulture) +
                    " collectibles from " + playersAffected.ToString("N0", CultureInfo.InvariantCulture) +
                    " player collections. All other player data was preserved.");
                return true;
            }

            if (operation == "ClearCollection")
            {
                if (args.Count < 1) { SendUsage(operation); return true; }
                string requestedTarget = JoinArguments(args, 0, args.Count);
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null) { SendMissingPlayer(requestedTarget); return true; }
                JArray collection = target["collection"] as JArray;
                int removedCount = collection == null ? 0 : collection.Count;
                if (removedCount == 0)
                {
                    SendCommandResponse("@" + GetPlayerDisplay(target, targetId) + " already has an empty collection.");
                    return true;
                }
                target["collection"] = new JArray();
                SavePlayers(playersPath, playersBackupPath, root);
                LogChange(callerDisplay, operation, GetPlayerDisplay(target, targetId), removedCount.ToString(CultureInfo.InvariantCulture), "0");
                return true;
            }

            if (operation == "Profile")
            {
                if (args.Count < 1) { SendUsage(operation); return true; }
                string requestedTarget = JoinArguments(args, 0, args.Count);
                string targetId;
                JObject target = FindPlayer(players, requestedTarget, out targetId);
                if (target == null) { SendMissingPlayer(requestedTarget); return true; }

                long catches = ReadLong(target["successfulCatches"]);
                int level = GetCatcherLevel(config["catcherProgression"], catches);
                double watchHours = ReadLong(target["watchtimeSeconds"]) / 3600.0;
                string trait = GetTraitName(target["activeTrait"]);
                if (string.IsNullOrWhiteSpace(trait)) trait = "None";
                JArray collectionData = target["collection"] as JArray;
                int collectionCount = collectionData == null ? 0 : DeduplicateCollection(collectionData).Count;
                // Use the exact rank selected by CatchGame - Calculate Catch Difficulty.
                // This prevents the admin profile from showing a different rank than !catch uses.
                string rank = GetStoredRankFallback(target);
                double difficulty = 0.0;
                double chance = 0.0;
                CPH.SetArgument("targetUserId", targetId);
                CPH.SetArgument("targetUsername", (string)target["username"] ?? requestedTarget);
                if (CPH.RunAction(CalculateAction, true))
                {
                    difficulty = GetNumberArg("catchDifficultyMultiplier", 0.0);
                    chance = GetNumberArg("catchChancePercent", 0.0);
                    rank = FormatCatchRank(GetStringArg("catchRankName", "Follower"));
                }

                string message = "@" + GetPlayerDisplay(target, targetId) + " | " + rank +
                    " | Lv. " + level.ToString(CultureInfo.InvariantCulture) +
                    " | Catches: " + catches.ToString("N0", CultureInfo.InvariantCulture) +
                    " | Watchtime: " + watchHours.ToString("0.##", CultureInfo.InvariantCulture) + "h" +
                    " | Trait: " + trait +
                    " | Collection: " + collectionCount.ToString("N0", CultureInfo.InvariantCulture);
                if (difficulty > 0.0 && chance > 0.0)
                {
                    double oneIn = 100.0 / chance;
                    message += " | Difficulty: " + difficulty.ToString("0.##", CultureInfo.InvariantCulture) + "x | Chance: 1/" + oneIn.ToString("N2", CultureInfo.InvariantCulture);
                }
                SendCommandResponse(message);
                CPH.LogInfo("Management profile inspected | By: " + callerDisplay + " | Target: " + GetPlayerDisplay(target, targetId));
                return true;
            }

            CPH.LogInfo("Management command stopped: unknown operation " + operation + ".");
            return false;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Management command error | Operation: " + operation + " | Caller: " + callerDisplay + " | " + ex.Message);
            if (!string.Equals(operation, "Help", StringComparison.OrdinalIgnoreCase))
                SendCommandResponse("The management command ran into an error. No changes should be assumed; check the Streamer.bot log.");
            else
                CPH.LogInfo("Management help failed without posting a public chat message.");
            return false;
        }
    }

    private bool CheckAuthorization(string callerId, JObject players, JObject config,
        out bool isBroadcaster, out bool isHeadModerator, out bool headModsEnabled)
    {
        isBroadcaster = false;
        isHeadModerator = false;
        headModsEnabled = ReadHeadModsEnabled(config);

        bool broadcasterLookupSucceeded = false;
        try
        {
            var broadcaster = CPH.TwitchGetBroadcaster();
            if (broadcaster != null && !string.IsNullOrWhiteSpace(broadcaster.UserId))
            {
                broadcasterLookupSucceeded = true;
                isBroadcaster = string.Equals(callerId, broadcaster.UserId.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Management permission check: broadcaster lookup failed: " + ex.Message);
        }

        JObject caller = players[callerId] as JObject;
        if (!broadcasterLookupSucceeded && caller != null && ReadBool(caller["isBroadcaster"]))
            isBroadcaster = true;

        // The broadcaster bypasses the Head Mod toggle and is always allowed.
        if (isBroadcaster) return true;

        try
        {
            // Check membership by the invoking Twitch user ID and the portable group name.
            // This avoids relying on a GroupUser enumeration or a source-instance group GUID.
            isHeadModerator = CPH.UserIdInGroup(
                callerId,
                Streamer.bot.Plugin.Interface.Enums.Platform.Twitch,
                HeadModeratorGroup
            );
            CPH.LogInfo("Management permission check | Head Moderator group: " +
                HeadModeratorGroup + " | Caller ID: " + callerId +
                " | Is Head Moderator: " + isHeadModerator);
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Management permission check: Head Moderator group lookup failed: " + ex.Message);
        }

        // Resolve group membership first so a Head Mod receives a clear disabled-access message.
        return isHeadModerator && headModsEnabled;
    }

    private bool ReadHeadModsEnabled(JObject config)
    {
        JObject settings = config == null ? null : config["managementCommands"] as JObject;
        if (settings == null || settings["headModsEnabled"] == null) return true;
        JToken token = settings["headModsEnabled"];
        if (token.Type == JTokenType.Boolean) return (bool)token;
        bool parsed;
        if (bool.TryParse(token.ToString(), out parsed)) return parsed;
        CPH.LogInfo("Management config warning: managementCommands.headModsEnabled is invalid; Head Moderator access is disabled until it is corrected.");
        return false;
    }

    private List<string> ReadCommandArguments()
    {
        List<string> result = new List<string>();
        string rawInput = GetStringArg("rawInput", "").Trim();
        if (!string.IsNullOrWhiteSpace(rawInput))
        {
            string[] parts = rawInput.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            result.AddRange(parts);
            return result;
        }

        for (int i = 0; i < 10; i++)
        {
            string value = GetStringArg("input" + i.ToString(CultureInfo.InvariantCulture), "").Trim();
            if (string.IsNullOrWhiteSpace(value)) continue;
            string[] parts = value.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            result.AddRange(parts);
        }
        return result;
    }

    private string JoinArguments(List<string> args, int start, int endExclusive)
    {
        if (args == null || start < 0 || endExclusive > args.Count || start >= endExclusive) return "";
        return string.Join(" ", args.GetRange(start, endExclusive - start).ToArray()).Trim();
    }

    private void SendUsage(string operation)
    {
        string usage = "";
        if (operation == "AddCatches") usage = "Usage: !cgaddcatches <user> <amount>";
        else if (operation == "SetCatches") usage = "Usage: !cgsetcatches <user> <amount>";
        else if (operation == "SetWatchtime") usage = "Usage: !cgsetwatchtime <user> <hours>";
        else if (operation == "SetModTime") usage = "Usage: !cgsetmodtime <user> <months>";
        else if (operation == "SetHeadModTime") usage = "Usage: !cgsetheadmodtime <user> <months>";
        else if (operation == "SetCatchPercent") usage = "Usage: !cgsetcatchpercent <user> <percent 0-100>";
        else if (operation == "Recalculate") usage = "Usage: !cgrecalculate <user>";
        else if (operation == "TenureAudit") usage = "Usage: !cgtenureaudit [user]";
        else if (operation == "ResetProgress") usage = "Usage: !cgresetprogress <user>";
        else if (operation == "SetTrait") usage = "Usage: !cgtrait <user> <trait name>";
        else if (operation == "ClearTrait") usage = "Usage: !cgcleartrait <user>";
        else if (operation == "ResetTraitCooldown") usage = "Usage: !cgresettraitcooldown <user>";
        else if (operation == "GrantCollectible") usage = "Usage: !cggrant <recipient> <target> [mutation+mutation]";
        else if (operation == "RemoveCollectible") usage = "Usage: !cgremove <recipient> <target> [mutation+mutation]";
        else if (operation == "ClearCollection") usage = "Usage: !cgclearcollection <user>";
        else if (operation == "ClearAllCollections") usage = "Usage: !cgclearallcollections WIPE ALL COLLECTIONS";
        else if (operation == "Profile") usage = "Usage: !cgprofile <user>";
        SendCommandResponse(usage);
    }

    private void SendHelp(List<string> args, string callerId, bool callerIsBroadcaster)
    {
        string topic = args != null && args.Count > 0 ? args[0].Trim().ToLowerInvariant() : "";
        string message;

        if (topic == "progress")
        {
            message = "Progress: !cgaddcatches <user> <amount> adds catches; !cgsetcatches <user> <amount> sets the total; !cgsetwatchtime <user> <hours> sets watchtime in hours; !cgresetprogress <user> sets catches to 0. Resetting progress does not change watchtime, traits, or collection.";
        }
        else if (topic == "traits")
        {
            message = "Traits: !cgtrait <user> <trait name> assigns or replaces their active trait; !cgcleartrait <user> removes it; !cgresettraitcooldown <user> lets them use !trait again today. Use a configured trait name; spaces are okay (e.g. Golden Soul).";
        }
        else if (topic == "roles" || topic == "tenure")
        {
            message = "Historical role tenure: !cgsetmodtime <user> <months> sets lifetime Moderator tenure; !cgsetheadmodtime <user> <months> sets lifetime Head Moderator tenure. !cgtenureaudit [user] runs a read-only timestamp audit. Decimal months are allowed. These commands do not grant or remove roles; current role membership is still tracked separately.";
        }
        else if (topic == "collection")
        {
            message = "Collection: !cggrant <recipient> <target> [mutations] grants a collectible; !cgremove <recipient> <target> [mutations] removes one variant; !cgclearcollection <user> empties one collection; !cgclearallcollections WIPE ALL COLLECTIONS clears every collection (confirmation required). Mutation names: Golden, Frozen, Void, Rainbow, Celestial, Corrupted, Just_; join multiple with +.";
        }
        else if (topic == "profile" || topic == "other" || topic == "info")
        {
            message = "Profile: !cgprofile <user> shows their rank, catcher level, successful catches, watchtime, active trait, collection size, catch difficulty, and current catch chance.";
        }
        else if (string.IsNullOrWhiteSpace(topic))
        {
            message = "Admin help: !cghelp progress | !cghelp roles | !cghelp traits | !cghelp collection | !cghelp profile. Each topic is sent to you privately.";
        }
        else
        {
            message = "Unknown help topic. Choose: !cghelp progress | !cghelp roles | !cghelp traits | !cghelp collection | !cghelp profile.";
        }

        string recipientLogin = ResolveTwitchLogin(callerId);
        if (string.IsNullOrWhiteSpace(recipientLogin))
        {
            CPH.LogInfo("Management help whisper skipped: could not resolve the caller's Twitch login from userId " + callerId + ". Check Twitch user lookup/connection and the command trigger's userId argument.");
            return;
        }

        if (message.Length > 500)
        {
            CPH.LogInfo("Management help whisper skipped: message exceeded Twitch's 500-character first-contact limit. Length: " + message.Length);
            return;
        }

        SendWhisperWithFallback(recipientLogin, callerId, message, "Management help");
    }

    private void SendCommandResponse(string message)
    {
        if (string.IsNullOrWhiteSpace(activeCallerId))
        {
            CPH.LogInfo("Management command response could not be whispered: caller Twitch user ID was unavailable. Message: " + message);
            return;
        }

        string recipientLogin = ResolveTwitchLogin(activeCallerId);
        if (string.IsNullOrWhiteSpace(recipientLogin))
        {
            CPH.LogInfo("Management command response could not be whispered: could not resolve caller login for user ID " + activeCallerId + ". Message: " + message);
            return;
        }

        SendWhisperWithFallback(recipientLogin, activeCallerId, message, "Management command");
    }

    // Every private management response tries the Bot account first, then the
    // Broadcaster account. Twitch does not permit an account to whisper itself,
    // so an account matching the recipient is skipped automatically.
    private bool SendWhisperWithFallback(string recipientLogin, string recipientId, string message, string context)
    {
        const int maxChunkLength = 430;
        string remaining = message ?? "";
        if (remaining.Length == 0) return true;

        while (remaining.Length > 0)
        {
            int take = Math.Min(maxChunkLength, remaining.Length);
            if (take < remaining.Length)
            {
                int split = remaining.LastIndexOf(' ', take - 1, take);
                if (split > maxChunkLength / 2) take = split;
            }
            string chunk = remaining.Substring(0, take).Trim();

            bool sent = TrySendWhisperFromAccount(recipientLogin, recipientId, chunk, true, context);
            if (!sent)
                sent = TrySendWhisperFromAccount(recipientLogin, recipientId, chunk, false, context);

            if (!sent)
            {
                CPH.LogInfo(context + " whisper failed from both Bot and Broadcaster accounts. Recipient: " + recipientLogin + ". No public fallback was sent.");
                return false;
            }

            remaining = remaining.Substring(take).TrimStart();
        }

        return true;
    }

    private bool TrySendWhisperFromAccount(string recipientLogin, string recipientId, string message, bool useBotAccount, string context)
    {
        string senderAccount = useBotAccount ? "Bot" : "Broadcaster";
        try
        {
            string senderUserId = "";
            if (useBotAccount)
            {
                var botInfo = CPH.TwitchGetBot();
                if (botInfo != null) senderUserId = botInfo.UserId;
            }
            else
            {
                var broadcasterInfo = CPH.TwitchGetBroadcaster();
                if (broadcasterInfo != null) senderUserId = broadcasterInfo.UserId;
            }

            if (string.IsNullOrWhiteSpace(senderUserId))
            {
                CPH.LogInfo(context + " whisper attempt skipped: " + senderAccount + " account is unavailable or not connected.");
                return false;
            }

            if (string.Equals(senderUserId, recipientId, StringComparison.Ordinal))
            {
                CPH.LogInfo(context + " whisper attempt skipped: " + senderAccount + " is the recipient; Twitch does not permit self-whispers.");
                return false;
            }

            bool accepted = CPH.SendWhisper(recipientLogin, message, useBotAccount);
            CPH.LogInfo(context + " whisper attempt | Sender: " + senderAccount + " | Recipient: " + recipientLogin + " | Streamer.bot accepted request: " + accepted + " | Delivery confirmed: False");
            if (!accepted)
                CPH.LogInfo(context + " whisper was not accepted from " + senderAccount + ". Trying the next account if available.");
            return accepted;
        }
        catch (Exception ex)
        {
            CPH.LogInfo(context + " whisper attempt failed from " + senderAccount + ": " + ex.Message + ". Trying the next account if available.");
            return false;
        }
    }

    private string ResolveTwitchLogin(string userId)
    {
        // This avoids confusing display names with login names. SendWhisper requires a login.
        try
        {
            var userInfo = CPH.TwitchGetUserInfoById(userId);
            if (userInfo != null && !string.IsNullOrWhiteSpace(userInfo.UserLogin))
                return NormalizeLogin(userInfo.UserLogin);
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Management help recipient lookup by ID failed: " + ex.Message);
        }

        // Fallback only when an argument looks like a valid Twitch login.
        string candidate = GetStringArg("userLogin", "");
        if (!LooksLikeTwitchLogin(candidate)) candidate = GetStringArg("userName", "");
        return LooksLikeTwitchLogin(candidate) ? NormalizeLogin(candidate) : "";
    }

    private string NormalizeLogin(string value)
    {
        value = (value ?? "").Trim();
        if (value.StartsWith("@", StringComparison.Ordinal)) value = value.Substring(1);
        return value.ToLowerInvariant();
    }

    private bool LooksLikeTwitchLogin(string value)
    {
        value = NormalizeLogin(value);
        if (value.Length < 1 || value.Length > 25) return false;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_'))
                return false;
        }
        return true;
    }

    private string FormatCatchRank(string rankName)
    {
        switch ((rankName ?? "").Trim())
        {
            case "Broadcaster": return "Broadcaster";
            case "HeadModerator": return "Head Mod";
            case "Moderator": return "Moderator";
            case "VIP": return "VIP";
            case "Tier1Subscriber": return "Tier 1 Sub";
            case "Tier2Subscriber": return "Tier 2 Sub";
            case "Tier3Subscriber": return "Tier 3 Sub";
            case "Follower": return "Follower";
            default: return string.IsNullOrWhiteSpace(rankName) ? "Follower" : rankName;
        }
    }

    private string GetStoredRankFallback(JObject player)
    {
        JObject moderator = player["moderator"] as JObject;
        JObject subscription = player["subscription"] as JObject;
        bool isBroadcaster = ReadBool(player["isBroadcaster"]);
        bool isHeadModerator = moderator != null && ReadBool(moderator["isHeadModerator"]);
        bool isModerator = moderator != null && ReadBool(moderator["isModerator"]);
        bool isVip = ReadBool(player["isVip"]);
        int currentTier = subscription == null ? 0 : (int)ReadLong(subscription["currentTier"]);
        bool isSubscribed = subscription != null && ReadBool(subscription["isSubscribed"]);

        if (isBroadcaster) return "Broadcaster";
        if (isHeadModerator) return "Head Mod";
        if (isModerator) return "Moderator";
        if (isVip) return "VIP";
        if (isSubscribed && currentTier > 0) return "Tier " + currentTier + " Sub";
        return "Follower";
    }

    private bool FindConfiguredTrait(JObject config, string requested, out string canonicalTrait, out string tierName)
    {
        canonicalTrait = "";
        tierName = "";
        string query = (requested ?? "").Trim();
        if (string.Equals(query, "Untouchable", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(query, "Unobtainable", StringComparison.OrdinalIgnoreCase))
            query = "Critical";

        JObject traits = config == null ? null : config["traits"] as JObject;
        JArray tiers = traits == null ? null : traits["rollTiers"] as JArray;
        if (tiers == null) return false;
        foreach (JToken tierToken in tiers)
        {
            JObject tier = tierToken as JObject;
            if (tier == null) continue;
            string name = (string)tier["name"] ?? "Unknown";
            JArray names = tier["traits"] as JArray;
            if (names == null) continue;
            foreach (JToken item in names)
            {
                string candidate = item == null ? "" : item.ToString().Trim();
                if (string.Equals(candidate, query, StringComparison.OrdinalIgnoreCase))
                {
                    canonicalTrait = candidate;
                    tierName = name;
                    return true;
                }
            }
        }
        return false;
    }

    private bool TryParseMutations(string mutationText, out List<string> mutations, out string error)
    {
        mutations = new List<string>();
        error = "";
        string text = (mutationText ?? "").Trim();
        if (text.Length == 0 || string.Equals(text, "none", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, "plain", StringComparison.OrdinalIgnoreCase) || text == "-")
            return true;

        string[] parts = text.Split(new char[] { '+', ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string part in parts)
        {
            string canonical = CanonicalMutation(part.Trim());
            if (canonical.Length == 0)
            {
                error = "unknown mutation " + part;
                return false;
            }
            bool alreadyPresent = false;
            foreach (string current in mutations)
                if (string.Equals(current, canonical, StringComparison.OrdinalIgnoreCase)) alreadyPresent = true;
            if (!alreadyPresent) mutations.Add(canonical);
        }
        mutations.Sort(StringComparer.OrdinalIgnoreCase);
        return true;
    }

    private JObject FindPlayer(JObject players, string search, out string resolvedId)
    {
        resolvedId = "";
        string query = CleanUserSearch(search);
        if (players == null || string.IsNullOrWhiteSpace(query)) return null;
        JObject direct = players[query] as JObject;
        if (direct != null)
        {
            resolvedId = query;
            return direct;
        }

        foreach (JProperty entry in players.Properties())
        {
            JObject player = entry.Value as JObject;
            if (player == null) continue;
            string username = (string)player["username"] ?? "";
            if (string.Equals(username, query, StringComparison.OrdinalIgnoreCase))
            {
                resolvedId = entry.Name;
                return player;
            }
        }
        foreach (JProperty entry in players.Properties())
        {
            JObject player = entry.Value as JObject;
            if (player == null) continue;
            string display = (string)player["displayName"] ?? "";
            if (string.Equals(display, query, StringComparison.OrdinalIgnoreCase))
            {
                resolvedId = entry.Name;
                return player;
            }
        }
        return null;
    }

    private string CleanUserSearch(string value)
    {
        string result = (value ?? "").Trim();
        if (result.StartsWith("@", StringComparison.Ordinal)) result = result.Substring(1);
        return result.Trim().TrimEnd(',', ':');
    }

    private string GetPlayerDisplay(JObject player, string id)
    {
        string display = player == null ? "" : ((string)player["displayName"] ?? (string)player["username"] ?? "");
        if (string.IsNullOrWhiteSpace(display)) display = id;
        return display.Trim().TrimStart('@');
    }

    private void SendMissingPlayer(string requested)
    {
        SendCommandResponse("@" + CleanUserSearch(requested) + " hasn't been added to the catch game yet. They need to send a chat message first.");
    }

    private void SavePlayers(string path, string backupPath, JObject root)
    {
        File.Copy(path, backupPath, true);
        File.WriteAllText(path, root.ToString());
    }

    private void LogChange(string actor, string operation, string target, string oldValue, string newValue)
    {
        CPH.LogInfo("Management change | By: " + actor + " | Operation: " + operation + " | Target: " + target + " | Before: " + oldValue + " | After: " + newValue);
    }

    private string GetTraitName(JToken token)
    {
        if (token == null || token.Type == JTokenType.Null) return "";
        if (token.Type == JTokenType.String) return token.ToString().Trim();
        JObject obj = token as JObject;
        if (obj != null) return ((string)obj["name"] ?? (string)obj["trait"] ?? (string)obj["traitName"] ?? "").Trim();
        return token.ToString().Trim();
    }

    private string NormalizeTrait(string name)
    {
        string value = (name ?? "").Trim();
        if (string.Equals(value, "Untouchable", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "Unobtainable", StringComparison.OrdinalIgnoreCase))
            return "Critical";
        return value;
    }

    private string CanonicalMutation(string name)
    {
        string[] values = new string[] { "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_" };
        foreach (string value in values)
            if (string.Equals(value, name, StringComparison.OrdinalIgnoreCase)) return value;
        return "";
    }

    private double GetDefaultMutationChance(string mutation)
    {
        if (mutation == "Golden") return 15.0;
        if (mutation == "Frozen") return 8.0;
        if (mutation == "Void") return 5.0;
        if (mutation == "Rainbow") return 3.0;
        if (mutation == "Celestial") return 1.5;
        if (mutation == "Corrupted") return 1.0;
        if (mutation == "Just_") return 0.05;
        return 0.0;
    }

    private double GetCombinedMutationTraitMultiplier(string targetTrait, string catcherTrait, string mutation,
        JObject targetTraitConfig, JObject catcherTraitConfig)
    {
        // In a grant, the recipient is the simulated catcher. Only that player's
        // active trait can improve the mutation chance.
        return GetCatcherTraitMutationMultiplier(catcherTrait, mutation, catcherTraitConfig, targetTraitConfig);
    }

    private double GetCatcherTraitMutationMultiplier(string trait, string mutation,
        JObject catcherConfig, JObject legacyTargetConfig)
    {
        JObject traitObject = catcherConfig == null ? null : catcherConfig[trait] as JObject;
        JToken configured = traitObject == null ? null : traitObject[mutation];
        if (configured != null)
            return Math.Max(0.0, ReadDouble(configured, 1.0));
        if (trait == "Prismatic" && mutation == "Rainbow") return 2.0;
        if (trait == "Golden Soul" && mutation == "Golden") return 3.0;
        if (trait == "Voidborn" && mutation == "Void") return 3.0;
        if (trait == "Celestial Bloodline" && mutation == "Celestial") return 2.0;
        if (trait == "Critical" && mutation == "Just_")
        {
            JObject oldCritical = legacyTargetConfig == null ? null : legacyTargetConfig["Critical"] as JObject;
            JObject oldUntouchable = legacyTargetConfig == null ? null : legacyTargetConfig["Untouchable"] as JObject;
            JObject oldUnobtainable = legacyTargetConfig == null ? null : legacyTargetConfig["Unobtainable"] as JObject;
            if (oldCritical == null || oldCritical["Just_"] == null)
                oldCritical = oldUntouchable != null && oldUntouchable["Just_"] != null ? oldUntouchable : oldUnobtainable;
            if (oldCritical != null && oldCritical["Just_"] != null)
                return Math.Max(0.0, ReadDouble(oldCritical["Just_"], 100.0));
            return 100.0;
        }
        return 1.0;
    }

    private JArray DeduplicateCollection(JArray source)
    {
        List<string> keyOrder = new List<string>();
        Dictionary<string, JObject> bestByKey = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
        int index = 0;
        foreach (JToken token in source)
        {
            JObject item = token as JObject;
            if (item == null) { index++; continue; }
            string key = GetCollectionVariantKey(item);
            if (string.IsNullOrWhiteSpace(key)) key = "__unkeyed_entry_" + index.ToString(CultureInfo.InvariantCulture);
            JObject existing;
            if (!bestByKey.TryGetValue(key, out existing))
            {
                bestByKey[key] = item;
                keyOrder.Add(key);
            }
            else if (GetStoredCombinedOddsDenominator(item) > GetStoredCombinedOddsDenominator(existing))
                bestByKey[key] = item;
            index++;
        }
        JArray result = new JArray();
        foreach (string key in keyOrder) result.Add(bestByKey[key].DeepClone());
        return result;
    }

    private string UpsertCollectible(JArray collection, JObject candidate)
    {
        string candidateKey = GetCollectionVariantKey(candidate);
        if (string.IsNullOrWhiteSpace(candidateKey)) { collection.Add(candidate); return "Added"; }
        for (int i = 0; i < collection.Count; i++)
        {
            JObject existing = collection[i] as JObject;
            if (existing == null) continue;
            if (!string.Equals(GetCollectionVariantKey(existing), candidateKey, StringComparison.OrdinalIgnoreCase)) continue;
            double oldOdds = GetStoredCombinedOddsDenominator(existing);
            double newOdds = GetStoredCombinedOddsDenominator(candidate);
            if (newOdds > oldOdds) { collection[i] = candidate; return "Upgraded"; }
            return "KeptExisting";
        }
        collection.Add(candidate);
        return "Added";
    }

    private string GetCollectionVariantKey(JObject item)
    {
        string targetKey = ((string)item["targetUserId"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["username"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["displayName"] ?? "").Trim();
        if (targetKey.Length == 0) return "";
        List<string> mutations = new List<string>();
        JArray mutationArray = item["mutations"] as JArray;
        if (mutationArray != null)
        {
            foreach (JToken token in mutationArray)
            {
                string raw = token == null ? "" : token.ToString().Trim();
                if (raw.Length == 0) continue;
                string canonical = CanonicalMutation(raw);
                if (canonical.Length == 0) canonical = raw;
                bool duplicate = false;
                foreach (string current in mutations)
                    if (string.Equals(current, canonical, StringComparison.OrdinalIgnoreCase)) duplicate = true;
                if (!duplicate) mutations.Add(canonical);
            }
        }
        else if (item["mutations"] != null && item["mutations"].Type == JTokenType.String)
        {
            string raw = item["mutations"].ToString().Trim();
            if (raw.Length > 0)
            {
                string[] parts = raw.Split(new char[] { '+', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    string value = part.Trim();
                    string canonical = CanonicalMutation(value);
                    if (canonical.Length == 0) canonical = value;
                    if (canonical.Length == 0) continue;
                    bool duplicate = false;
                    foreach (string current in mutations)
                        if (string.Equals(current, canonical, StringComparison.OrdinalIgnoreCase)) duplicate = true;
                    if (!duplicate) mutations.Add(canonical);
                }
            }
        }
        mutations.Sort(StringComparer.OrdinalIgnoreCase);
        return targetKey.ToUpperInvariant() + "\u001f" + (mutations.Count == 0 ? "NONE" : string.Join("+", mutations.ToArray()).ToUpperInvariant());
    }

    private double GetStoredCombinedOddsDenominator(JObject item)
    {
        int calculationVersion = (int)ReadDouble(item["rarityCalculationVersion"], 0.0);
        double baseOdds = ReadDouble(item["baseOddsDenominator"], 0.0);
        if (calculationVersion >= 2)
        {
            double combined = ReadDouble(item["combinedOddsDenominator"], 0.0);
            if (combined > 0.0 && !double.IsInfinity(combined) && !double.IsNaN(combined)) return combined;
        }
        if (baseOdds > 0.0)
        {
            double baseMutationProbability = 1.0;
            JArray mutations = item["mutations"] as JArray;
            if (mutations != null)
            {
                JObject storedBaseChances = item["mutationBaseChancePercent"] as JObject;
                foreach (JToken mutationToken in mutations)
                {
                    string mutation = mutationToken == null ? "" : mutationToken.ToString().Trim();
                    double chance = ReadDouble(storedBaseChances == null ? null : storedBaseChances[mutation], GetDefaultMutationChance(mutation));
                    if (chance > 0.0) baseMutationProbability *= chance / 100.0;
                }
            }
            return baseMutationProbability > 0.0 ? baseOdds / baseMutationProbability : baseOdds;
        }
        double legacyCombined = ReadDouble(item["combinedOddsDenominator"], 0.0);
        return legacyCombined > 0.0 && !double.IsInfinity(legacyCombined) && !double.IsNaN(legacyCombined) ? legacyCombined : 0.0;
    }

    private int GetCatcherLevel(JToken progressionToken, long successfulCatches)
    {
        if (successfulCatches < 0) successfulCatches = 0;
        int level = 1;
        JArray rows = progressionToken as JArray;
        if (rows != null)
        {
            foreach (JToken token in rows)
            {
                JObject row = token as JObject;
                if (row == null) continue;
                int rowLevel;
                long required;
                if (int.TryParse(Convert.ToString(row["level"], CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out rowLevel) &&
                    long.TryParse(Convert.ToString(row["catches"], CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out required) &&
                    successfulCatches >= required && rowLevel > level)
                    level = rowLevel;
            }
        }
        if (successfulCatches >= 75)
        {
            long calculated = 10L + ((successfulCatches - 75L) / 5L);
            if (calculated > int.MaxValue) return int.MaxValue;
            if (calculated > level) level = (int)calculated;
        }
        return level;
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
    }

    private double GetNumberArg(string name, double fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        double parsed;
        return double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed) &&
            !double.IsNaN(parsed) && !double.IsInfinity(parsed) ? parsed : fallback;
    }

    private long ReadLong(JToken token)
    {
        if (token == null) return 0;
        long parsed;
        return long.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed) ? parsed : 0;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double parsed;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed) &&
            !double.IsNaN(parsed) && !double.IsInfinity(parsed) ? parsed : fallback;
    }

    private bool ReadBool(JToken token)
    {
        if (token == null) return false;
        bool parsed;
        return bool.TryParse(token.ToString(), out parsed) && parsed;
    }

    private void AuditTenureField(string player, string label, bool active, string startText, long storedSeconds, List<string> findings, ref int warnings)
    {
        DateTimeOffset start = DateTimeOffset.MinValue;
        bool hasStart = !string.IsNullOrWhiteSpace(startText) && DateTimeOffset.TryParse(startText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out start);
        if (storedSeconds < 0)
        { warnings++; findings.Add(player + " | " + label + " | Negative stored seconds: " + storedSeconds); return; }
        if (active && !hasStart)
        { warnings++; findings.Add(player + " | " + label + " | Active but missing/invalid start timestamp (stored seconds=" + storedSeconds + ")"); }
        else if (!active && !string.IsNullOrWhiteSpace(startText))
        { warnings++; findings.Add(player + " | " + label + " | Inactive but has a start timestamp"); }
        else if (hasStart && start > DateTimeOffset.UtcNow.AddMinutes(5))
        { warnings++; findings.Add(player + " | " + label + " | Start timestamp is in the future: " + start.ToString("yyyy-MM-dd HH:mm 'UTC'")); }
    }

}
