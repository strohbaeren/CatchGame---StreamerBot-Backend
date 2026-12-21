// Extracted from Streamer.bot 1.1.5 action: CatchGame - Execute Catch
// Action ID: 5385fe0b-92c2-4bf3-bc29-0fd502f4750a
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string CalculateAction = "CatchGame - Calculate Catch Difficulty";

    public bool Execute()
    {
        bool testMode = GetBoolArg("catchTestMode", false);
        try
        {
            string catcherId = GetStringArg("userId", "").Trim();
            string catcherLogin = GetStringArg("userName", "").Trim();
            string catcherDisplay = GetStringArg("user", catcherLogin).Trim();
            if (testMode)
            {
                catcherId = GetStringArg("userId", catcherId).Trim();
                catcherLogin = GetStringArg("userName", catcherLogin).Trim();
                catcherDisplay = GetStringArg("user", catcherDisplay).Trim();
            }

            if (string.IsNullOrWhiteSpace(catcherId))
            {
                CPH.LogInfo("Catch command stopped: Twitch user ID is missing.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(catcherDisplay)) catcherDisplay = catcherLogin;
            if (string.IsNullOrWhiteSpace(catcherDisplay)) catcherDisplay = catcherId;

            string targetSearch = testMode
                ? GetStringArg("catchTestTargetUsername", "")
                : GetStringArg("input0", "");
            if (string.IsNullOrWhiteSpace(targetSearch) && !testMode)
            {
                targetSearch = GetStringArg("rawInput", "");

                if (!string.IsNullOrWhiteSpace(targetSearch))
                {
                    string[] rawParts = targetSearch.Split(
                        new char[] { ' ', '\t', '\r', '\n' },
                        StringSplitOptions.RemoveEmptyEntries
                    );
                    targetSearch = rawParts.Length > 0 ? rawParts[0] : "";
                }
            }
            targetSearch = (targetSearch ?? "").Trim();
            while (targetSearch.StartsWith("@", StringComparison.Ordinal))
                targetSearch = targetSearch.Substring(1).Trim();

            CPH.LogInfo(
                "Catch request | Catcher: " + catcherDisplay +
                " | input0: " + GetStringArg("input0", "<missing>") +
                " | rawInput: " + GetStringArg("rawInput", "<missing>") +
                " | target: " + (string.IsNullOrWhiteSpace(targetSearch) ? "<missing>" : targetSearch)
            );

            if (string.IsNullOrWhiteSpace(targetSearch))
            {
                if (!testMode) CPH.SendMessage("Use !catch <username>.", true, true);
                CPH.LogInfo("Catch command stopped: no target was supplied.");
                return true;
            }

            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string playersPath = Path.Combine(dataFolder, "players.json");
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(playersPath) || !File.Exists(configPath))
            {
                CPH.LogInfo("Catch command failed: players.json or config.json is missing.");
                if (!testMode) CPH.SendMessage("The catch game is not ready yet.", true, true);
                return false;
            }

            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject commandConfig = config["catchCommand"] as JObject;
            bool deleteCatchCommandMessages = !testMode &&
                ReadBool(commandConfig == null ? null : commandConfig["deleteCatchCommandMessages"]);
            if (deleteCatchCommandMessages)
            {
                string catchMessageId = GetStringArg("msgId", "");
                if (!string.IsNullOrWhiteSpace(catchMessageId))
                {
                    bool deleted = CPH.TwitchDeleteChatMessage(catchMessageId, true);
                    if (!deleted) deleted = CPH.TwitchDeleteChatMessage(catchMessageId, false);
                    if (!deleted)
                        CPH.LogWarn("Silent catch mode is enabled, but Twitch did not delete the !catch message " + catchMessageId + ".");
                }
                else
                {
                    CPH.LogWarn("Silent catch mode is enabled, but this chat event did not provide msgId.");
                }
            }

            JObject initialRoot = JObject.Parse(File.ReadAllText(playersPath));
            JObject initialPlayers = initialRoot["players"] as JObject;
            if (initialPlayers == null)
            {
                CPH.LogInfo("Catch command failed: players object is missing.");
                return false;
            }

            string targetId = FindPlayerId(initialPlayers, targetSearch);
            if (string.IsNullOrWhiteSpace(targetId))
            {
                CPH.LogInfo("Catch target not found: " + targetSearch);
                if (!testMode)
                    CPH.SendMessage("@" + catcherDisplay + ", I can't find " + targetSearch + " yet. They need to chat once first.", true, true);
                return true;
            }

            JObject targetBeforeCalculation = initialPlayers[targetId] as JObject;
            string targetLogin = (string)targetBeforeCalculation["username"] ?? targetSearch;
            CPH.SetArgument("targetUserId", targetId);
            CPH.SetArgument("targetUsername", targetLogin);

            bool calculationSucceeded = CPH.RunAction(CalculateAction, true);
            if (!calculationSucceeded)
            {
                CPH.LogInfo("Catch command stopped: catch difficulty calculation failed for " + targetLogin + ".");
                if (!testMode)
                    CPH.SendMessage("I couldn't calculate the catch odds for " + targetSearch + ".", true, true);
                return false;
            }

            double catchChancePercent = GetNumberArg("catchChancePercent", 0.0);
            if (testMode)
            {
                double testChance = GetNumberArg("catchTestCatchChancePercent", -1.0);
                if (testChance > 0.0 && testChance <= 100.0)
                    catchChancePercent = testChance;
            }
            string rarityTier = GetStringArg("catchRarityTier", "Unclassified");
            string resolvedTargetId = GetStringArg("catchTargetUserId", targetId);
            string targetDisplayName = GetStringArg("catchTargetUsername", targetSearch);
            if (catchChancePercent < 0.0 || catchChancePercent > 100.0)
            {
                CPH.LogInfo("Catch command stopped: calculator returned invalid chance " + catchChancePercent + ".");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(playersPath));
            JObject players = root["players"] as JObject;
            if (players == null) return false;
            JObject target = players[resolvedTargetId] as JObject;
            if (target == null)
            {
                CPH.LogInfo("Catch command stopped: target disappeared from players.json.");
                return false;
            }

            bool announceFailedCatches = ReadBool(commandConfig == null ? null : commandConfig["announceFailedCatches"]);
            string targetTrait = NormalizeTrait(GetTraitName(target["activeTrait"]));
            JObject mutationChanceConfig = commandConfig == null ? null : commandConfig["mutationChancePercent"] as JObject;
            JObject traitMutationConfig = commandConfig == null ? null : commandConfig["traitMutationMultipliers"] as JObject;
            JObject catcherTraitMutationConfig = commandConfig == null ? null : commandConfig["catcherTraitMutationMultipliers"] as JObject;
            JObject catcher = players[catcherId] as JObject;
            if (catcher == null)
            {
                catcher = CreateDefaultPlayer(catcherId, catcherLogin, catcherDisplay);
                players[catcherId] = catcher;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(catcherLogin)) catcher["username"] = catcherLogin;
                if (!string.IsNullOrWhiteSpace(catcherDisplay)) catcher["displayName"] = catcherDisplay;
                EnsureCatchFields(catcher);
            }

            string catcherTrait = NormalizeTrait(GetTraitName(catcher["activeTrait"]));
            double mutationLuckBonus = GetMutationLuckBonus(catcher, config);

            string targetNameForChat = !string.IsNullOrWhiteSpace(targetDisplayName)
                ? targetDisplayName
                : (string)target["displayName"] ?? (string)target["username"] ?? resolvedTargetId;

            bool forceSuccess = testMode && GetBoolArg("catchTestForceSuccess", false);
            bool forceFailure = testMode && GetBoolArg("catchTestForceFailure", false);
            Random random = new Random(unchecked(Guid.NewGuid().GetHashCode() ^ Environment.TickCount));
            double baseOddsDenominator = catchChancePercent > 0.0
                ? 100.0 / catchChancePercent
                : double.PositiveInfinity;

            bool caught = forceFailure
                ? false
                : (forceSuccess || random.NextDouble() * 100.0 < catchChancePercent);
            if (!caught)
            {
                CPH.SetArgument("catchSuccess", false);
                CPH.SetArgument("catchChancePercent", catchChancePercent);
                string failureMessage = "@" + catcherDisplay + " failed to catch @" + targetNameForChat + "!";
                CPH.SetArgument("catchMessage", failureMessage);
                if (testMode)
                    CPH.LogInfo("CATCH TEST MESSAGE: " + failureMessage);
                else if (announceFailedCatches)
                    CPH.SendMessage(failureMessage, true, true);
                CPH.LogInfo(
                    "Catch failed | Catcher: " + catcherDisplay +
                    " | Target: " + targetNameForChat +
                    " | Chance: " + FormatPercent(catchChancePercent) + "%"
                );
                PublishCatchGameEvent("failed", catcherId, catcherDisplay, resolvedTargetId,
                    targetNameForChat, rarityTier, new List<string>(), 0.0);
                return true;
            }

            List<string> rolledMutations = new List<string>();
            string forcedMutationText = testMode ? GetStringArg("catchTestForcedMutations", "") : "";
            string[] mutationOrder = new string[]
            {
                "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_"
            };

            bool skipMutationRolls = testMode && GetBoolArg("catchTestNoMutations", false);
            if (skipMutationRolls)
            {
                // nothing woahhhh
            }
            else if (testMode && !string.IsNullOrWhiteSpace(forcedMutationText))
            {
                string[] forced = forcedMutationText.Split(new char[] { ',', ';', '+' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string item in forced)
                {
                    string name = CanonicalMutation(item.Trim());
                    if (name != "" && !rolledMutations.Contains(name))
                        rolledMutations.Add(name);
                }
            }
            else
            {
                foreach (string mutation in mutationOrder)
                {
                    double baseChance = ReadDouble(
                        mutationChanceConfig == null ? null : mutationChanceConfig[mutation],
                        GetDefaultMutationChance(mutation)
                    );
                    if (baseChance <= 0.0) continue;

                    double traitMultiplier = GetCombinedMutationTraitMultiplier(
                        targetTrait, catcherTrait, mutation, traitMutationConfig, catcherTraitMutationConfig
                    );
                    double luckMultiplier = mutation == "Just_" ? 1.0 : 1.0 + mutationLuckBonus;
                    double adjustedChance = mutation == "Just_" && catcherTrait == "Critical"
                        ? 5.0
                        : Math.Max(0.0, Math.Min(100.0, baseChance * traitMultiplier * luckMultiplier));
                    if (random.NextDouble() * 100.0 < adjustedChance)
                        rolledMutations.Add(mutation);
                }
            }

            // Keep acquisition probability separate from collectible rarity.
            // Traits/levels affect actualMutationRollProbability only. Rarity always
            // uses the original configured base chance for each rolled mutation.
            double actualMutationRollProbability = 1.0;
            double mutationRarityProbability = 1.0;
            JObject mutationBaseChancePercent = new JObject();
            foreach (string mutation in rolledMutations)
            {
                double baseChance = ReadDouble(
                    mutationChanceConfig == null ? null : mutationChanceConfig[mutation],
                    GetDefaultMutationChance(mutation)
                );
                double traitMultiplier = GetCombinedMutationTraitMultiplier(
                    targetTrait, catcherTrait, mutation, traitMutationConfig, catcherTraitMutationConfig
                );
                double luckMultiplier = mutation == "Just_" ? 1.0 : 1.0 + mutationLuckBonus;
                double adjustedChance = mutation == "Just_" && catcherTrait == "Critical"
                    ? 5.0
                    : Math.Max(0.0, Math.Min(100.0, baseChance * traitMultiplier * luckMultiplier));
                actualMutationRollProbability *= adjustedChance / 100.0;
                mutationRarityProbability *= baseChance / 100.0;
                mutationBaseChancePercent[mutation] = baseChance;
            }

            if (rolledMutations.Count == 0)
            {
                actualMutationRollProbability = 1.0;
                mutationRarityProbability = 1.0;
            }
            double combinedProbability = (catchChancePercent / 100.0) * mutationRarityProbability;
            double combinedChancePercent = combinedProbability * 100.0;
            double combinedOddsDenominator = combinedProbability > 0.0
                ? 1.0 / combinedProbability : double.PositiveInfinity;

            string mutationLabel = rolledMutations.Count > 0
                ? " [" + string.Join(" + ", rolledMutations.ToArray()) + "]"
                : "";
            string message = "@" + catcherDisplay + " caught " + mutationLabel + "@" +
                targetNameForChat + " (" + rarityTier + ")!";

            JArray collection = catcher["collection"] as JArray;
            if (collection == null)
            {
                collection = new JArray();
                catcher["collection"] = collection;
            }
            JArray mutationArray = new JArray();
            foreach (string mutation in rolledMutations) mutationArray.Add(mutation);

            JObject collectible = new JObject
            {
                ["targetUserId"] = resolvedTargetId,
                ["username"] = (string)target["username"] ?? targetSearch,
                ["displayName"] = targetNameForChat,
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

            collection = DeduplicateCollection(collection);
            catcher["collection"] = collection;
            string collectionUpdate = UpsertCollectible(collection, collectible);

            long successfulCatches = ReadLong(catcher["successfulCatches"]);
            catcher["successfulCatches"] = successfulCatches + 1;
            catcher["lastCatchUtc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            // Keep a small recent activity history for the display-only extension.
            // This is written by Streamer.bot alongside the authoritative player data.
            JArray recentEvents = root["events"] as JArray;
            if (recentEvents == null)
            {
                recentEvents = new JArray();
                root["events"] = recentEvents;
            }
            recentEvents.Add(new JObject
            {
                ["type"] = "catch",
                ["catcherId"] = catcherId,
                ["catcher"] = catcherDisplay,
                ["targetId"] = resolvedTargetId,
                ["target"] = targetNameForChat,
                ["tier"] = rarityTier,
                ["rarity"] = double.IsInfinity(combinedOddsDenominator) || double.IsNaN(combinedOddsDenominator)
                    ? 0.0 : combinedOddsDenominator,
                ["mutations"] = mutationArray.DeepClone(),
                ["occurredAtUtc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
            while (recentEvents.Count > 50) recentEvents.RemoveAt(0);

            File.Copy(playersPath, playersPath + ".bak", true);
            File.WriteAllText(playersPath, root.ToString());

            PublishCatchGameEvent("catch", catcherId, catcherDisplay, resolvedTargetId,
                targetNameForChat, rarityTier, rolledMutations, combinedOddsDenominator);

            // Publish the refreshed profile, collection, and leaderboard after a successful catch.
            // Failed catches only change the activity feed, which is already sent as a live event.
            if (!testMode) CPH.RunAction("CatchGame - Publish Snapshot", true);

            CPH.SetArgument("catchSuccess", true);
            CPH.SetArgument("catcherSuccessfulCatches", successfulCatches + 1);
            CPH.SetArgument("catchMutations", string.Join(",", rolledMutations.ToArray()));
            CPH.SetArgument("catchMutationLuckPercent", mutationLuckBonus * 100.0);
            CPH.SetArgument("catchBaseOddsDenominator", baseOddsDenominator);
            CPH.SetArgument("catchCombinedOddsDenominator", combinedOddsDenominator);
            CPH.SetArgument("catchCombinedChancePercent", combinedChancePercent);
            CPH.SetArgument("catchCollectionUpdateStatus", collectionUpdate);
            CPH.SetArgument("catchCollectionUniqueCount", collection.Count);
            CPH.SetArgument("catchTargetTraitName", targetTrait);
            CPH.SetArgument("catchCatcherTraitName", catcherTrait);
            CPH.SetArgument("catchCriticalJustMultiplier", GetCatcherTraitMutationMultiplier(catcherTrait, "Just_", catcherTraitMutationConfig, traitMutationConfig));
            CPH.SetArgument("catchGoldenSoulGoldenMultiplier", GetCatcherTraitMutationMultiplier(catcherTrait, "Golden", catcherTraitMutationConfig, traitMutationConfig));
            CPH.SetArgument("catchMessage", message);

            if (testMode)
                CPH.LogInfo("CATCH TEST MESSAGE: " + message);
            else
                CPH.SendMessage(message, true, true);

            CPH.LogInfo(
                "Catch saved | Catcher: " + catcherDisplay +
                " | Target: " + targetNameForChat +
                " | Base chance: " + FormatPercent(catchChancePercent) + "%" +
                " | Mutations: " + (rolledMutations.Count == 0 ? "None" : string.Join(" + ", rolledMutations.ToArray())) +
                " | Mutation luck: " + (mutationLuckBonus * 100.0).ToString("0.########", CultureInfo.InvariantCulture) + "%"
                + " | Combined odds denominator: " + FormatOddsDenominator(combinedOddsDenominator) +
                " | Collection update: " + collectionUpdate +
                " | Unique collection count: " + collection.Count +
                " | Target trait: " + (string.IsNullOrWhiteSpace(targetTrait) ? "None" : targetTrait) +
                " | Catcher trait: " + (string.IsNullOrWhiteSpace(catcherTrait) ? "None" : catcherTrait) +
                " | Catcher Critical Just_ multiplier: " + GetCatcherTraitMutationMultiplier(catcherTrait, "Just_", catcherTraitMutationConfig, traitMutationConfig).ToString("0.##", CultureInfo.InvariantCulture) + "x" +
                " | Catcher Prismatic/Rainbow: " + GetCatcherTraitMutationMultiplier(catcherTrait, "Rainbow", catcherTraitMutationConfig, traitMutationConfig).ToString("0.##", CultureInfo.InvariantCulture) + "x" +
                " | Catcher Golden Soul/Golden: " + GetCatcherTraitMutationMultiplier(catcherTrait, "Golden", catcherTraitMutationConfig, traitMutationConfig).ToString("0.##", CultureInfo.InvariantCulture) + "x" +
                " | Catcher Voidborn/Void: " + GetCatcherTraitMutationMultiplier(catcherTrait, "Void", catcherTraitMutationConfig, traitMutationConfig).ToString("0.##", CultureInfo.InvariantCulture) + "x" +
                " | Catcher Celestial Bloodline/Celestial: " + GetCatcherTraitMutationMultiplier(catcherTrait, "Celestial", catcherTraitMutationConfig, traitMutationConfig).ToString("0.##", CultureInfo.InvariantCulture) + "x" +
                " | Catcher Critical/Just_: " + GetCatcherTraitMutationMultiplier(catcherTrait, "Just_", catcherTraitMutationConfig, traitMutationConfig).ToString("0.##", CultureInfo.InvariantCulture) + "x"
            );
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catch command error: " + ex.Message);
            return false;
        }
    }


    private void PublishCatchGameEvent(
        string resultType,
        string catcherId,
        string catcherName,
        string targetId,
        string targetName,
        string rarityTier,
        List<string> mutations,
        double combinedOddsDenominator)
    {
        try
        {
            JArray mutationArray = new JArray();
            if (mutations != null)
                foreach (string mutation in mutations) mutationArray.Add(mutation);

            JObject data = new JObject
            {
                ["type"] = resultType,
                ["catcherId"] = catcherId ?? "",
                ["catcher"] = catcherName ?? "",
                ["targetId"] = targetId ?? "",
                ["target"] = targetName ?? "",
                ["tier"] = rarityTier ?? "Unclassified",
                ["rarity"] = double.IsNaN(combinedOddsDenominator) || double.IsInfinity(combinedOddsDenominator)
                    ? 0.0 : combinedOddsDenominator,
                ["mutations"] = mutationArray,
                ["occurredAtUtc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            };
            JObject envelope = new JObject
            {
                ["event"] = "CatchGame",
                ["data"] = data
            };

            JObject pubsubMessage = new JObject
            {
                ["kind"] = "catchgame.event",
                ["data"] = data
            };
            CPH.SetArgument("pubsubMessage", pubsubMessage.ToString(Newtonsoft.Json.Formatting.None));
            if (!CPH.RunAction("CatchGame - Publish PubSub Message", true))
                CPH.LogWarn("Catch Game event was saved, but Twitch PubSub delivery failed.");
        }
        catch (Exception ex)
        {
            // A disconnected extension relay must never interrupt a real catch.
            CPH.LogWarn("Catch Game local relay event was not sent: " + ex.Message);
        }
    }

    private JArray DeduplicateCollection(JArray source)
    {
        List<string> keyOrder = new List<string>();
        Dictionary<string, JObject> bestByKey = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
        int index = 0;
        foreach (JToken token in source)
        {
            JObject item = token as JObject;
            if (item == null)
            {
                index++;
                continue;
            }

            string key = GetCollectionVariantKey(item);
            if (string.IsNullOrWhiteSpace(key)) key = "__unkeyed_entry_" + index.ToString(CultureInfo.InvariantCulture);

            JObject existing;
            if (!bestByKey.TryGetValue(key, out existing))
            {
                bestByKey[key] = item;
                keyOrder.Add(key);
            }
            else if (GetStoredCombinedOddsDenominator(item) > GetStoredCombinedOddsDenominator(existing))
            {
                bestByKey[key] = item;
            }
            index++;
        }

        JArray result = new JArray();
        foreach (string key in keyOrder)
            result.Add(bestByKey[key].DeepClone());
        return result;
    }

    private string UpsertCollectible(JArray collection, JObject candidate)
    {
        string candidateKey = GetCollectionVariantKey(candidate);
        if (string.IsNullOrWhiteSpace(candidateKey))
        {
            collection.Add(candidate);
            return "Added";
        }

        for (int i = 0; i < collection.Count; i++)
        {
            JObject existing = collection[i] as JObject;
            if (existing == null) continue;
            string existingKey = GetCollectionVariantKey(existing);
            if (!string.Equals(existingKey, candidateKey, StringComparison.OrdinalIgnoreCase)) continue;

            double oldOdds = GetStoredCombinedOddsDenominator(existing);
            double newOdds = GetStoredCombinedOddsDenominator(candidate);
            if (newOdds > oldOdds)
            {
                collection[i] = candidate;
                return "Upgraded";
            }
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
                bool alreadyPresent = false;
                foreach (string current in mutations)
                    if (string.Equals(current, canonical, StringComparison.OrdinalIgnoreCase))
                    {
                        alreadyPresent = true;
                        break;
                    }
                if (!alreadyPresent) mutations.Add(canonical);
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
                    if (canonical.Length > 0 && !mutations.Contains(canonical)) mutations.Add(canonical);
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

    private string FindPlayerId(JObject players, string search)
    {
        if (players == null || string.IsNullOrWhiteSpace(search)) return "";
        foreach (JProperty entry in players.Properties())
        {
            JObject p = entry.Value as JObject;
            if (p == null) continue;
            string login = (string)p["username"] ?? "";
            string display = (string)p["displayName"] ?? "";
            if (string.Equals(login, search, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(display, search, StringComparison.OrdinalIgnoreCase))
                return entry.Name;
        }
        return "";
    }

    private JObject CreateDefaultPlayer(string id, string login, string display)
    {
        JObject p = new JObject
        {
            ["twitchUserId"] = id,
            ["username"] = login ?? "",
            ["displayName"] = display ?? login ?? id,
            ["firstSeenUtc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            ["watchtimeSeconds"] = 0,
            ["followSeconds"] = 0,
            ["isFollowing"] = false,
            ["followStartedUtc"] = JValue.CreateNull(),
            ["followHistoryInitialized"] = false,
            ["isVip"] = false,
            ["isBroadcaster"] = false,
            ["badges"] = new JArray(),
            ["leaderboardBadges"] = new JObject(),
            ["activeTrait"] = JValue.CreateNull(),
            ["successfulCatches"] = 0,
            ["collection"] = new JArray()
        };
        p["subscription"] = new JObject
        {
            ["currentTier"] = 0,
            ["lifetimeSeconds"] = 0,
            ["isSubscribed"] = false
        };
        p["moderator"] = new JObject
        {
            ["isModerator"] = false,
            ["moderatorSeconds"] = 0,
            ["moderatorStartedUtc"] = JValue.CreateNull(),
            ["moderatorLastUpdatedUtc"] = JValue.CreateNull(),
            ["isHeadModerator"] = false,
            ["headModeratorSeconds"] = 0,
            ["headModeratorStartedUtc"] = JValue.CreateNull(),
            ["headModeratorLastUpdatedUtc"] = JValue.CreateNull()
        };
        return p;
    }

    private void EnsureCatchFields(JObject p)
    {
        if (p["successfulCatches"] == null) p["successfulCatches"] = 0;
        if (!(p["collection"] is JArray)) p["collection"] = new JArray();
        if (p["firstSeenUtc"] == null) p["firstSeenUtc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture);
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
    }

    private bool GetBoolArg(string name, bool fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        bool parsed;
        return bool.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out parsed) ? parsed : fallback;
    }

    private bool ReadBool(JToken token)
    {
        if (token == null) return false;
        bool value;
        return bool.TryParse(token.ToString(), out value) && value;
    }

    private double GetNumberArg(string name, double fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        double parsed;
        return double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed) &&
            !double.IsNaN(parsed) && !double.IsInfinity(parsed) ? parsed : fallback;
    }

    private string GetTraitName(JToken token)
    {
        if (token == null || token.Type == JTokenType.Null) return "";
        if (token.Type == JTokenType.String) return token.ToString().Trim();
        JObject obj = token as JObject;
        if (obj != null)
            return ((string)obj["name"] ?? (string)obj["trait"] ?? (string)obj["traitName"] ?? "").Trim();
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
        foreach (string value in new string[] { "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_" })
            if (string.Equals(value, name, StringComparison.OrdinalIgnoreCase)) return value;
        return "";
    }

    private double GetMutationLuckBonus(JObject catcher, JObject config)
    {
        long successfulCatches = Math.Max(0L, ReadLong(catcher == null ? null : catcher["successfulCatches"]));
        JArray rows = config == null ? null : config["catcherProgression"] as JArray;
        if (rows == null || rows.Count == 0) return 0.0;

        JObject selected = null;
        foreach (JToken token in rows)
        {
            JObject row = token as JObject;
            if (row == null) continue;
            long requiredCatches = ReadLong(row["catches"]);
            if (successfulCatches >= requiredCatches) selected = row;
            else break;
        }
        if (selected == null) return 0.0;

        double luck = Math.Max(0.0, ReadDouble(selected["mutationLuck"], 0.0));
        long lastThreshold = Math.Max(0L, ReadLong(selected["catches"]));
        int lastLevel = (int)Math.Max(1L, ReadLong(selected["level"]));

        // The configured table defines early progression. After its final row,
        // levels continue every five successful catches with +0.01 (one percentage
        // point) per level. Values are fractional bonuses: 0.30 means +30%.
        JObject lastRow = rows[rows.Count - 1] as JObject;
        int configuredLastLevel = lastRow == null ? lastLevel : (int)Math.Max(1L, ReadLong(lastRow["level"]));
        if (lastLevel == configuredLastLevel && successfulCatches > lastThreshold)
        {
            long extraLevels = (successfulCatches - lastThreshold) / 5L;
            luck += extraLevels * 0.01;
        }
        return Math.Max(0.0, luck);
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

    private double GetCombinedMutationTraitMultiplier(
        string targetTrait,
        string catcherTrait,
        string mutation,
        JObject targetTraitConfig,
        JObject catcherTraitConfig)
    {
        // All configured mutation bonuses are catcher-side. The target's trait
        // never changes the mutation probabilities rolled by the person catching.
        return GetCatcherTraitMutationMultiplier(catcherTrait, mutation, catcherTraitConfig, targetTraitConfig);
    }

    private double GetCatcherTraitMutationMultiplier(
        string trait,
        string mutation,
        JObject catcherConfig,
        JObject legacyTargetConfig)
    {
        // Just_ is exclusive to the Critical trait. Target Critical and every other
        // catcher trait leave this mutation at 0%; only Critical receives its 100x boost.
        bool hasCritical = string.Equals(trait, "Critical", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(trait, "Untouchable", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(trait, "Unobtainable", StringComparison.OrdinalIgnoreCase);
        if (mutation == "Just_" && !hasCritical)
            return 0.0;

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
            // Compatibility for old configs that stored Critical under the target map.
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

    private long ReadLong(JToken token)
    {
        if (token == null) return 0;
        long value;
        return long.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) ? value : 0;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        if (!double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value)) return fallback;
        return double.IsNaN(value) || double.IsInfinity(value) ? fallback : value;
    }

    private string FormatPercent(double value)
    {
        return value.ToString("0.########", CultureInfo.InvariantCulture);
    }

    private string FormatOddsDenominator(double value)
    {
        if (double.IsInfinity(value) || double.IsNaN(value)) return "∞";
        if (value >= 1000000000000.0) return value.ToString("0.###E+0", CultureInfo.InvariantCulture);
        double nearest = Math.Round(value);
        if (Math.Abs(value - nearest) < 0.005)
            return nearest.ToString("N0", CultureInfo.InvariantCulture);
        return value.ToString("N2", CultureInfo.InvariantCulture);
    }
}
