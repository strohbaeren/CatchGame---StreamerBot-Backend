// Extracted from Streamer.bot 1.1.5 action: CatchGame - Show Collection
// Action ID: 978075ef-cd48-43cf-8ea9-2c94092672c0
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

public class CPHInline
{
    private const int ItemsPerPage = 3;
    private const int MaxChatMessageLength = 450;

    private class CollectionEntry
    {
        public Newtonsoft.Json.Linq.JObject Data;
        public int OriginalIndex;
        public double OddsDenominator;
        public System.DateTimeOffset? CaughtAtUtc;
    }

    public bool Execute()
    {
        bool testMode = GetBoolArg("catchCollectionTestMode", false);
        try
        {
            string callerId = GetStringArg("userId", "").Trim();
            string callerLogin = GetStringArg("userName", "").Trim();
            string callerDisplay = GetStringArg("user", callerLogin).Trim();
            string requestedTarget = "";
            int requestedPage = 1;

            string input0 = testMode ? GetStringArg("catchCollectionTestInput0", "").Trim() : GetStringArg("input0", "").Trim();
            string input1 = testMode ? GetStringArg("catchCollectionTestInput1", "").Trim() : GetStringArg("input1", "").Trim();
            string rawInput = testMode ? GetStringArg("catchCollectionTestRawInput", "").Trim() : GetStringArg("rawInput", "").Trim();
            if (testMode)
            {
                callerId = GetStringArg("catchCollectionTestUserId", callerId).Trim();
                callerLogin = GetStringArg("catchCollectionTestUsername", callerLogin).Trim();
                callerDisplay = GetStringArg("catchCollectionTestDisplayName", callerDisplay).Trim();
                requestedPage = ReadIntArg("catchCollectionTestPage", 1);
                requestedTarget = GetStringArg("catchCollectionTestTargetUsername", "").Trim();
            }

            System.Collections.Generic.List<string> commandParts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrWhiteSpace(rawInput))
            {
                string[] rawParts = rawInput.Split(new char[] { ' ', '\t', '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
                commandParts.AddRange(rawParts);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(input0)) commandParts.Add(input0);
                if (!string.IsNullOrWhiteSpace(input1)) commandParts.Add(input1);
            }

            if (commandParts.Count > 0)
            {
                requestedTarget = "";
                int parsedPage;
                bool lastIsPage = int.TryParse(commandParts[commandParts.Count - 1], System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out parsedPage);

                if (commandParts.Count == 1 && lastIsPage)
                {
                    requestedPage = parsedPage;
                }
                else if (commandParts.Count > 1 && lastIsPage)
                {
                    requestedPage = parsedPage;
                    requestedTarget = string.Join(" ", commandParts.GetRange(0, commandParts.Count - 1).ToArray());
                }
                else
                {
                    requestedTarget = string.Join(" ", commandParts.ToArray());
                }
            }

            if (requestedPage < 1)
            {
                SendOrLog(testMode, "Use !collection [page] or !collection @username [page].");
                return true;
            }

            string dataFolder = System.IO.Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string playersPath = System.IO.Path.Combine(dataFolder, "players.json");
            Newtonsoft.Json.Linq.JObject players = null;

            string testPlayersJson = testMode ? GetStringArg("catchCollectionTestPlayersJson", "") : "";
            if (testMode && !string.IsNullOrWhiteSpace(testPlayersJson))
            {
                Newtonsoft.Json.Linq.JObject testRoot = Newtonsoft.Json.Linq.JObject.Parse(testPlayersJson);
                players = testRoot["players"] as Newtonsoft.Json.Linq.JObject;
                if (players == null) players = testRoot;
            }
            else
            {
                if (!System.IO.File.Exists(playersPath))
                {
                    if (!testMode) CPH.SendMessage("The catch game is not ready yet.", true, true);
                    CPH.LogInfo("Collection command failed: players.json is missing.");
                    return false;
                }
                Newtonsoft.Json.Linq.JObject root = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(playersPath));
                players = root["players"] as Newtonsoft.Json.Linq.JObject;
            }

            if (players == null)
            {
                CPH.LogInfo("Collection command failed: players object is missing.");
                return false;
            }

            string resolvedId;
            Newtonsoft.Json.Linq.JObject player = FindPlayer(players, requestedTarget, callerId, callerLogin, callerDisplay, out resolvedId);
            bool viewingOtherPlayer = !string.IsNullOrWhiteSpace(requestedTarget);
            if (player == null)
            {
                string missingName = CleanTargetName(requestedTarget);
                if (string.IsNullOrWhiteSpace(missingName)) missingName = callerDisplay;
                if (!testMode)
                {
                    string missingMessage = viewingOtherPlayer
                        ? "@" + missingName + " hasn't been added to the catch game yet. They need to send a chat message first."
                        : "@" + missingName + ", your collection profile isn't ready yet. Send a chat message and try again.";
                    CPH.SendMessage(missingMessage, true, true);
                }
                CPH.LogInfo("Collection command stopped: player profile not found for " + missingName + ".");
                return true;
            }

            string displayName = (string)player["displayName"] ?? (string)player["username"] ?? callerDisplay;
            string targetLogin = (string)player["username"] ?? "";
            if (string.IsNullOrWhiteSpace(displayName)) displayName = targetLogin;
            if (string.IsNullOrWhiteSpace(displayName)) displayName = resolvedId;

            Newtonsoft.Json.Linq.JArray collection;
            string testCollectionJson = testMode ? GetStringArg("catchCollectionTestCollectionJson", "") : "";
            if (testMode && !string.IsNullOrWhiteSpace(testCollectionJson))
            {
                collection = Newtonsoft.Json.Linq.JArray.Parse(testCollectionJson);
            }
            else
            {
                collection = player["collection"] as Newtonsoft.Json.Linq.JArray;
                if (collection == null) collection = new Newtonsoft.Json.Linq.JArray();
            }

            CPH.SetArgument("catchCollectionTargetUserId", resolvedId);
            CPH.SetArgument("catchCollectionTargetUsername", targetLogin);
            CPH.SetArgument("catchCollectionTargetDisplayName", displayName);
            CPH.SetArgument("catchCollectionRequestedPage", requestedPage);

            collection = DeduplicateCollectionForDisplay(collection);

            if (collection.Count == 0)
            {
                string emptyMessage = "@" + displayName + " has no catches in their collection yet.";
                CPH.SetArgument("catchCollectionMessage", emptyMessage);
                CPH.SetArgument("catchCollectionEntryCount", 0);
                CPH.SetArgument("catchCollectionTotalPages", 0);
                SendOrLog(testMode, emptyMessage);
                return true;
            }

            System.Collections.Generic.List<CollectionEntry> entries = new System.Collections.Generic.List<CollectionEntry>();
            for (int i = 0; i < collection.Count; i++)
            {
                Newtonsoft.Json.Linq.JObject item = collection[i] as Newtonsoft.Json.Linq.JObject;
                if (item == null) continue;
                CollectionEntry entry = new CollectionEntry();
                entry.Data = item;
                entry.OriginalIndex = i;
                entry.OddsDenominator = GetCombinedOddsDenominator(item);
                entry.CaughtAtUtc = ReadCaughtAtUtc(item);
                entries.Add(entry);
            }

            if (entries.Count == 0)
            {
                string emptyMessage = "@" + displayName + " has no catches in their collection yet.";
                CPH.SetArgument("catchCollectionMessage", emptyMessage);
                CPH.SetArgument("catchCollectionEntryCount", 0);
                CPH.SetArgument("catchCollectionTotalPages", 0);
                SendOrLog(testMode, emptyMessage);
                return true;
            }

            entries.Sort(delegate(CollectionEntry a, CollectionEntry b)
            {
                int rarityComparison = b.OddsDenominator.CompareTo(a.OddsDenominator);
                if (rarityComparison != 0) return rarityComparison;
                return a.OriginalIndex.CompareTo(b.OriginalIndex);
            });

            int totalCount = entries.Count;
            int totalPages = (totalCount + ItemsPerPage - 1) / ItemsPerPage;
            if (requestedPage > totalPages)
            {
                string pageMessage = "@" + displayName + " only has " + totalPages.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                    (totalPages == 1 ? " page" : " pages") + " in their collection.";
                CPH.SetArgument("catchCollectionMessage", pageMessage);
                CPH.SetArgument("catchCollectionEntryCount", 0);
                CPH.SetArgument("catchCollectionTotalPages", totalPages);
                SendOrLog(testMode, pageMessage);
                return true;
            }

            int startIndex = (requestedPage - 1) * ItemsPerPage;
            int endIndex = System.Math.Min(startIndex + ItemsPerPage, totalCount);
            System.Collections.Generic.List<string> formattedEntries = new System.Collections.Generic.List<string>();
            System.Collections.Generic.List<string> sortedNames = new System.Collections.Generic.List<string>();
            for (int i = startIndex; i < endIndex; i++)
            {
                CollectionEntry entry = entries[i];
                string formatted = FormatEntry(entry, i + 1);
                formattedEntries.Add(formatted);
                sortedNames.Add(GetCollectibleName(entry.Data));
            }

            System.Collections.Generic.List<string> messages = BuildChatMessages(displayName, requestedPage, totalPages, totalCount, formattedEntries);
            string combinedMessages = string.Join("\n", messages.ToArray());
            CPH.SetArgument("catchCollectionMessage", combinedMessages);
            CPH.SetArgument("catchCollectionMessages", messages.Count);
            CPH.SetArgument("catchCollectionEntryCount", formattedEntries.Count);
            CPH.SetArgument("catchCollectionTotalEntries", totalCount);
            CPH.SetArgument("catchCollectionPage", requestedPage);
            CPH.SetArgument("catchCollectionTotalPages", totalPages);
            CPH.SetArgument("catchCollectionSortedNames", string.Join("|", sortedNames.ToArray()));

            if (testMode)
            {
                foreach (string message in messages)
                    CPH.LogInfo("COLLECTION TEST MESSAGE: " + message);
            }
            else
            {
                foreach (string message in messages)
                    CPH.SendMessage(message, true, true);
            }

            CPH.LogInfo(
                "Collection shown | User: " + displayName +
                " | User ID: " + resolvedId +
                " | Page: " + requestedPage + "/" + totalPages +
                " | Entries on page: " + formattedEntries.Count +
                " | Total catches: " + totalCount +
                " | Chat messages: " + messages.Count
            );
            return true;
        }
        catch (System.Exception ex)
        {
            CPH.LogInfo("Collection command error: " + ex.Message);
            if (!testMode) CPH.SendMessage("I couldn't load the collection right now.", true, true);
            return false;
        }
    }


    private Newtonsoft.Json.Linq.JArray DeduplicateCollectionForDisplay(Newtonsoft.Json.Linq.JArray source)
    {
        System.Collections.Generic.List<string> keyOrder = new System.Collections.Generic.List<string>();
        System.Collections.Generic.Dictionary<string, Newtonsoft.Json.Linq.JObject> bestByKey =
            new System.Collections.Generic.Dictionary<string, Newtonsoft.Json.Linq.JObject>(System.StringComparer.OrdinalIgnoreCase);
        int index = 0;
        foreach (Newtonsoft.Json.Linq.JToken token in source)
        {
            Newtonsoft.Json.Linq.JObject item = token as Newtonsoft.Json.Linq.JObject;
            if (item == null) { index++; continue; }
            string key = GetCollectionVariantKey(item);
            if (string.IsNullOrWhiteSpace(key)) key = "__unkeyed_entry_" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

            Newtonsoft.Json.Linq.JObject existing;
            if (!bestByKey.TryGetValue(key, out existing))
            {
                bestByKey[key] = item;
                keyOrder.Add(key);
            }
            else if (GetCombinedOddsDenominator(item) > GetCombinedOddsDenominator(existing))
            {
                bestByKey[key] = item;
            }
            index++;
        }

        Newtonsoft.Json.Linq.JArray result = new Newtonsoft.Json.Linq.JArray();
        foreach (string key in keyOrder) result.Add(bestByKey[key].DeepClone());
        return result;
    }

    private string GetCollectionVariantKey(Newtonsoft.Json.Linq.JObject item)
    {
        string targetKey = ((string)item["targetUserId"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["username"] ?? "").Trim();
        if (targetKey.Length == 0) targetKey = ((string)item["displayName"] ?? "").Trim();
        if (targetKey.Length == 0) return "";

        System.Collections.Generic.List<string> mutations = new System.Collections.Generic.List<string>();
        Newtonsoft.Json.Linq.JArray array = item["mutations"] as Newtonsoft.Json.Linq.JArray;
        if (array != null)
        {
            foreach (Newtonsoft.Json.Linq.JToken token in array)
            {
                string value = token == null ? "" : token.ToString().Trim();
                if (value.Length == 0) continue;
                string canonical = CanonicalMutationForKey(value);
                if (canonical.Length == 0) canonical = value;
                bool found = false;
                foreach (string existing in mutations)
                    if (System.String.Equals(existing, canonical, System.StringComparison.OrdinalIgnoreCase)) { found = true; break; }
                if (!found) mutations.Add(canonical);
            }
        }
        else if (item["mutations"] != null && item["mutations"].Type == Newtonsoft.Json.Linq.JTokenType.String)
        {
            string[] parts = item["mutations"].ToString().Split(new char[] { '+', ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string value = part.Trim();
                string canonical = CanonicalMutationForKey(value);
                if (canonical.Length == 0) canonical = value;
                if (canonical.Length > 0 && !mutations.Contains(canonical)) mutations.Add(canonical);
            }
        }
        mutations.Sort(System.StringComparer.OrdinalIgnoreCase);
        return targetKey.ToUpperInvariant() + "\u001f" +
            (mutations.Count == 0 ? "NONE" : string.Join("+", mutations.ToArray()).ToUpperInvariant());
    }

    private string CanonicalMutationForKey(string value)
    {
        string[] known = new string[] { "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_" };
        foreach (string mutation in known)
            if (System.String.Equals(mutation, value, System.StringComparison.OrdinalIgnoreCase)) return mutation;
        return "";
    }

    private Newtonsoft.Json.Linq.JObject FindPlayer(Newtonsoft.Json.Linq.JObject players, string requestedTarget, string callerId, string callerLogin, string callerDisplay, out string resolvedId)
    {
        resolvedId = "";
        string target = CleanTargetName(requestedTarget);
        if (!string.IsNullOrWhiteSpace(target))
        {
            Newtonsoft.Json.Linq.JObject byId = players[target] as Newtonsoft.Json.Linq.JObject;
            if (byId != null)
            {
                resolvedId = target;
                return byId;
            }
            foreach (Newtonsoft.Json.Linq.JProperty entry in players.Properties())
            {
                Newtonsoft.Json.Linq.JObject candidate = entry.Value as Newtonsoft.Json.Linq.JObject;
                if (candidate == null) continue;
                string login = (string)candidate["username"] ?? "";
                string display = (string)candidate["displayName"] ?? "";
                if (System.String.Equals(login, target, System.StringComparison.OrdinalIgnoreCase) ||
                    System.String.Equals(display, target, System.StringComparison.OrdinalIgnoreCase))
                {
                    resolvedId = entry.Name;
                    return candidate;
                }
            }
            return null;
        }

        Newtonsoft.Json.Linq.JObject player = !string.IsNullOrWhiteSpace(callerId) ? players[callerId] as Newtonsoft.Json.Linq.JObject : null;
        if (player != null)
        {
            resolvedId = callerId;
            return player;
        }
        foreach (Newtonsoft.Json.Linq.JProperty entry in players.Properties())
        {
            Newtonsoft.Json.Linq.JObject candidate = entry.Value as Newtonsoft.Json.Linq.JObject;
            if (candidate == null) continue;
            string login = (string)candidate["username"] ?? "";
            string display = (string)candidate["displayName"] ?? "";
            if ((!string.IsNullOrWhiteSpace(callerLogin) && System.String.Equals(login, callerLogin, System.StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(callerDisplay) && System.String.Equals(display, callerDisplay, System.StringComparison.OrdinalIgnoreCase)))
            {
                resolvedId = entry.Name;
                return candidate;
            }
        }
        return null;
    }

    private string CleanTargetName(string value)
    {
        return (value ?? "").Trim().TrimStart('@').Trim();
    }

    private System.Collections.Generic.List<string> BuildChatMessages(string displayName, int page, int totalPages, int totalCount, System.Collections.Generic.List<string> entries)
    {
        System.Collections.Generic.List<string> messages = new System.Collections.Generic.List<string>();
        string header = "@" + displayName + " | Collection " + page.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            "/" + totalPages.ToString(System.Globalization.CultureInfo.InvariantCulture) + " | " +
            totalCount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " catches";
        string current = header;
        int entriesInCurrent = 0;

        foreach (string entry in entries)
        {
            string separator = entriesInCurrent == 0 ? " " : " ; ";
            if (current.Length + separator.Length + entry.Length > MaxChatMessageLength && entriesInCurrent > 0)
            {
                messages.Add(current);
                current = "Collection continued | Page " + page.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/" +
                    totalPages.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": ";
                entriesInCurrent = 0;
                separator = "";
            }
            current += separator + entry;
            entriesInCurrent++;
        }
        if (entriesInCurrent > 0) messages.Add(current);
        return messages;
    }

    private string FormatEntry(CollectionEntry entry, int position)
    {
        Newtonsoft.Json.Linq.JObject item = entry.Data;
        string mutations = GetMutationLabel(item["mutations"]);
        string rarity = (string)item["baseRarityTier"] ?? "Unclassified";
        string name = GetCollectibleName(item);
        string odds = entry.OddsDenominator > 0.0 && !double.IsInfinity(entry.OddsDenominator)
            ? "1/" + FormatOddsDenominator(entry.OddsDenominator)
            : "Odds unknown";
        string date = FormatTorontoDate(entry.CaughtAtUtc);

        return "#" + position.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            (mutations.Length > 0 ? " [" + mutations + "]" : "") +
            " " + rarity + " @" + name +
            " | " + odds +
            " | " + date;
    }

    private string GetCollectibleName(Newtonsoft.Json.Linq.JObject item)
    {
        string name = (string)item["displayName"] ?? (string)item["username"] ?? (string)item["targetUserId"] ?? "Unknown";
        return name.Trim();
    }

    private string GetMutationLabel(Newtonsoft.Json.Linq.JToken token)
    {
        Newtonsoft.Json.Linq.JArray mutations = token as Newtonsoft.Json.Linq.JArray;
        if (mutations != null)
        {
            System.Collections.Generic.List<string> names = new System.Collections.Generic.List<string>();
            foreach (Newtonsoft.Json.Linq.JToken mutation in mutations)
            {
                string name = mutation == null ? "" : mutation.ToString().Trim();
                if (name.Length > 0) names.Add(name);
            }
            return string.Join("+", names.ToArray());
        }
        if (token != null && token.Type == Newtonsoft.Json.Linq.JTokenType.String)
            return token.ToString().Trim();
        return "";
    }

    private double GetCombinedOddsDenominator(Newtonsoft.Json.Linq.JObject item)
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
            Newtonsoft.Json.Linq.JArray mutations = item["mutations"] as Newtonsoft.Json.Linq.JArray;
            if (mutations != null)
            {
                Newtonsoft.Json.Linq.JObject storedBaseChances = item["mutationBaseChancePercent"] as Newtonsoft.Json.Linq.JObject;
                foreach (Newtonsoft.Json.Linq.JToken mutationToken in mutations)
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

    private System.DateTimeOffset? ReadCaughtAtUtc(Newtonsoft.Json.Linq.JObject item)
    {
        Newtonsoft.Json.Linq.JToken timestampToken = item["caughtAtUtc"] ?? item["collectedAtUtc"];
        if (timestampToken == null || timestampToken.Type == Newtonsoft.Json.Linq.JTokenType.Null)
            return null;

        if (timestampToken.Type == Newtonsoft.Json.Linq.JTokenType.Date)
        {
            Newtonsoft.Json.Linq.JValue dateValueToken = timestampToken as Newtonsoft.Json.Linq.JValue;
            object rawDateValue = dateValueToken == null ? null : dateValueToken.Value;

            if (rawDateValue is System.DateTimeOffset)
                return ((System.DateTimeOffset)rawDateValue).ToUniversalTime();

            System.DateTime parsedDate;
            if (rawDateValue is System.DateTime)
                parsedDate = (System.DateTime)rawDateValue;
            else
                parsedDate = System.Convert.ToDateTime(timestampToken.ToString(), System.Globalization.CultureInfo.InvariantCulture);

            if (parsedDate.Kind == System.DateTimeKind.Utc)
                return new System.DateTimeOffset(parsedDate, System.TimeSpan.Zero);
            if (parsedDate.Kind == System.DateTimeKind.Local)
                return new System.DateTimeOffset(parsedDate).ToUniversalTime();

            parsedDate = System.DateTime.SpecifyKind(parsedDate, System.DateTimeKind.Utc);
            return new System.DateTimeOffset(parsedDate, System.TimeSpan.Zero);
        }

        string timestamp = timestampToken.ToString();
        if (string.IsNullOrWhiteSpace(timestamp)) return null;

        System.DateTimeOffset parsed;
        System.Globalization.DateTimeStyles styles =
            System.Globalization.DateTimeStyles.AssumeUniversal |
            System.Globalization.DateTimeStyles.AdjustToUniversal;
        if (System.DateTimeOffset.TryParse(timestamp, System.Globalization.CultureInfo.InvariantCulture, styles, out parsed))
            return parsed.ToUniversalTime();
        return null;
    }

    private string FormatTorontoDate(System.DateTimeOffset? timestampUtc)
    {
        if (!timestampUtc.HasValue) return "Date unknown";

        System.DateTimeOffset utc = timestampUtc.Value.ToUniversalTime();
        System.TimeSpan torontoOffset = GetTorontoUtcOffset(utc.UtcDateTime);
        System.DateTimeOffset local = utc.ToOffset(torontoOffset);
        string formatted = local.ToString("MM,dd,yy", System.Globalization.CultureInfo.InvariantCulture);
        if (GetBoolArg("catchCollectionTestMode", false))
        {
            CPH.LogInfo("Collection timestamp conversion | UTC: " + utc.ToString("o", System.Globalization.CultureInfo.InvariantCulture) +
                " | Toronto offset: " + torontoOffset.ToString() + " | Display: " + formatted);
        }
        return formatted;
    }

    private System.TimeSpan GetTorontoUtcOffset(System.DateTime utcDateTime)
    {
        int year = utcDateTime.Year;
        System.DateTime daylightStartUtc = GetNthSundayOfMonthUtc(year, 3, 2, 7);
        System.DateTime daylightEndUtc = GetNthSundayOfMonthUtc(year, 11, 1, 6);

        if (utcDateTime >= daylightStartUtc && utcDateTime < daylightEndUtc)
            return System.TimeSpan.FromHours(-4);

        return System.TimeSpan.FromHours(-5);
    }

    private System.DateTime GetNthSundayOfMonthUtc(int year, int month, int occurrence, int hourUtc)
    {
        System.DateTime firstDay = new System.DateTime(year, month, 1, 0, 0, 0, System.DateTimeKind.Utc);
        int daysUntilSunday = ((int)System.DayOfWeek.Sunday - (int)firstDay.DayOfWeek + 7) % 7;
        int dayOfMonth = 1 + daysUntilSunday + ((occurrence - 1) * 7);
        return new System.DateTime(year, month, dayOfMonth, hourUtc, 0, 0, System.DateTimeKind.Utc);
    }

    private string FormatOddsDenominator(double value)
    {
        if (double.IsInfinity(value) || double.IsNaN(value)) return "∞";
        if (value >= 1000000000000000.0) return value.ToString("0.##E+0", System.Globalization.CultureInfo.InvariantCulture);
        if (value >= 1000000000000.0) return (value / 1000000000000.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "T";
        if (value >= 1000000000.0) return (value / 1000000000.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "B";
        if (value >= 1000000.0) return (value / 1000000.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "M";
        if (value >= 1000.0) return (value / 1000.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "K";
        double nearest = System.Math.Round(value);
        if (System.Math.Abs(value - nearest) < 0.005)
            return nearest.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        return value.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);
    }

    private void SendOrLog(bool testMode, string message)
    {
        CPH.SetArgument("catchCollectionMessage", message);
        if (testMode) CPH.LogInfo("COLLECTION TEST MESSAGE: " + message);
        else CPH.SendMessage(message, true, true);
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? fallback;
    }

    private bool GetBoolArg(string name, bool fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        bool parsed;
        return bool.TryParse(System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out parsed) ? parsed : fallback;
    }

    private int ReadIntArg(string name, int fallback)
    {
        string value = GetStringArg(name, "");
        int parsed;
        return int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
    }

    private double ReadDouble(Newtonsoft.Json.Linq.JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        return double.TryParse(token.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
    }
}
