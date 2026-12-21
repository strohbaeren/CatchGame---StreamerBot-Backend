// Extracted from Streamer.bot 1.1.5 action: CatchGame - Roll Trait
// Action ID: d9317177-9c95-4050-ac36-2738f66da597
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string DateFormat = "yyyy-MM-dd";

    public bool Execute()
    {
        bool testMode = GetBoolArg("traitRollTestMode", false);
        try
        {
            string userId = testMode
                ? GetStringArg("traitRollTestUserId", GetStringArg("userId", ""))
                : GetStringArg("userId", "");
            string userLogin = testMode
                ? GetStringArg("traitRollTestUsername", GetStringArg("userName", ""))
                : GetStringArg("userName", "");
            string displayName = testMode
                ? GetStringArg("traitRollTestDisplayName", GetStringArg("user", userLogin))
                : GetStringArg("user", userLogin);

            userId = (userId ?? "").Trim();
            userLogin = (userLogin ?? "").Trim();
            displayName = (displayName ?? "").Trim();
            if (string.IsNullOrWhiteSpace(displayName)) displayName = userLogin;
            if (string.IsNullOrWhiteSpace(displayName)) displayName = userId;

            if (string.IsNullOrWhiteSpace(userId))
            {
                CPH.LogInfo("Trait roll stopped: Twitch user ID is missing.");
                return false;
            }

            DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
            if (testMode)
            {
                string testNow = GetStringArg("traitRollTestNowUtc", "");
                DateTimeOffset parsedNow;
                if (!string.IsNullOrWhiteSpace(testNow) && TryParseUtc(testNow, out parsedNow))
                    nowUtc = parsedNow;
            }

            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string playersPath = Path.Combine(dataFolder, "players.json");
            string configPath = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(playersPath) || !File.Exists(configPath))
            {
                SendOrLog(testMode, "The catch game is not ready yet. Please ask a moderator for help.");
                CPH.LogInfo("Trait roll failed: players.json or config.json is missing.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(playersPath));
            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject players = root["players"] as JObject;
            if (players == null)
            {
                CPH.LogInfo("Trait roll failed: players object is missing.");
                return false;
            }

            string resolvedId;
            JObject player = FindPlayer(players, userId, userLogin, displayName, out resolvedId);
            if (player == null)
            {
                SendOrLog(testMode, "@" + displayName + ", your catch profile isn't ready yet. Send a chat message and try again.");
                CPH.LogInfo("Trait roll stopped: player profile not found for " + displayName + ".");
                return true;
            }

            string todayToronto = GetTorontoLocalDate(nowUtc);
            DateTimeOffset? lastRollUtc = ReadUtcDate(player["lastTraitRollUtc"]);
            if (lastRollUtc.HasValue && GetTorontoLocalDate(lastRollUtc.Value) == todayToronto)
            {
                string cooldownMessage = "@" + displayName + ", you've already rolled a trait today. Try again after midnight ET!";
                CPH.LogInfo("Trait cooldown chat text (ET): " + cooldownMessage);
                CPH.SetArgument("traitRollOutcome", "Cooldown");
                CPH.SetArgument("traitRollSelectedDateToronto", todayToronto);
                SendOrLog(testMode, cooldownMessage);
                CPH.LogInfo("Trait roll blocked by daily cooldown | User: " + displayName + " | Toronto date: " + todayToronto);
                return true;
            }

            JObject traitSettings = config["traits"] as JObject;
            JObject difficultyMultipliers = traitSettings == null ? null : traitSettings["multipliers"] as JObject;
            JArray tiers = traitSettings == null ? null : traitSettings["rollTiers"] as JArray;
            JObject catchCommand = config["catchCommand"] as JObject;
            JObject targetMutationMultipliers = catchCommand == null ? null : catchCommand["traitMutationMultipliers"] as JObject;
            JObject catcherMutationMultipliers = catchCommand == null ? null : catchCommand["catcherTraitMutationMultipliers"] as JObject;

            double totalChance;
            if (!ValidateTierConfig(tiers, difficultyMultipliers, out totalChance) || Math.Abs(totalChance - 100.0) > 0.0001)
            {
                SendOrLog(testMode, "The trait system isn't configured correctly yet. Please ask a moderator for help.");
                CPH.LogInfo("Trait roll failed: trait roll tiers or multipliers are missing/invalid. Total tier chance=" + totalChance.ToString("0.####", CultureInfo.InvariantCulture));
                CPH.SetArgument("traitRollOutcome", "InvalidConfig");
                return false;
            }

            Random random = new Random(unchecked(Guid.NewGuid().GetHashCode() ^ Environment.TickCount));
            double tierRoll = random.NextDouble() * totalChance;
            if (testMode)
                tierRoll = GetNumberArg("traitRollTestTierRoll", tierRoll);
            if (tierRoll < 0.0) tierRoll = 0.0;
            if (tierRoll >= totalChance) tierRoll = totalChance - 0.0000001;

            JObject selectedTier = SelectTier(tiers, tierRoll);
            if (selectedTier == null)
            {
                CPH.LogInfo("Trait roll failed: no tier matched roll " + tierRoll.ToString("0.####", CultureInfo.InvariantCulture));
                return false;
            }

            string tierName = (string)selectedTier["name"] ?? "Unknown";
            JArray tierTraits = selectedTier["traits"] as JArray;
            if (tierTraits == null || tierTraits.Count == 0)
            {
                CPH.LogInfo("Trait roll failed: selected tier " + tierName + " has no traits.");
                return false;
            }

            int traitIndex = random.Next(tierTraits.Count);
            if (testMode)
            {
                int requestedIndex = ReadIntArg("traitRollTestTraitIndex", traitIndex);
                if (requestedIndex >= 0 && requestedIndex < tierTraits.Count)
                    traitIndex = requestedIndex;
            }

            string traitName = tierTraits[traitIndex].ToString().Trim();
            if (string.IsNullOrWhiteSpace(traitName) || difficultyMultipliers[traitName] == null)
            {
                CPH.LogInfo("Trait roll failed: selected trait " + traitName + " has no configured difficulty multiplier.");
                return false;
            }

            string effect = BuildEffectDescription(
                traitName,
                difficultyMultipliers,
                targetMutationMultipliers,
                catcherMutationMultipliers
            );
            string message = "@" + displayName + ", you rolled " + traitName + " (" + tierName + ")! Effect: " + effect;

            // A new daily roll always replaces the currently active trait.
            player["activeTrait"] = traitName;
            player["activeTraitTier"] = tierName;
            player["lastTraitRollUtc"] = nowUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);

            File.Copy(playersPath, playersPath + ".bak", true);
            File.WriteAllText(playersPath, root.ToString());


            CPH.SetArgument("traitRollOutcome", "Rolled");
            CPH.SetArgument("traitRollSelectedName", traitName);
            CPH.SetArgument("traitRollSelectedTier", tierName);
            CPH.SetArgument("traitRollSelectedDateToronto", todayToronto);
            CPH.SetArgument("traitRollEffect", effect);
            CPH.SetArgument("traitRollMessage", message);
            CPH.SetArgument("traitRollUserId", resolvedId);

            if (testMode)
                CPH.LogInfo("TRAIT ROLL TEST MESSAGE: " + message);
            else
                CPH.SendMessage(message, true, true);

            // Publish after the chat announcement so PubSub throttling cannot delay it.
            if (!testMode) CPH.RunAction("CatchGame - Publish Snapshot", true);

            CPH.LogInfo(
                "Trait rolled | User: " + displayName +
                " | Trait: " + traitName +
                " | Tier: " + tierName +
                " | Toronto date: " + todayToronto +
                " | Replaced previous active trait: True"
            );
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Trait roll error: " + ex.Message);
            if (!testMode) CPH.SendMessage("I couldn't roll your trait right now. Please try again later.", true, true);
            return false;
        }
    }

    private JObject FindPlayer(JObject players, string userId, string login, string display, out string resolvedId)
    {
        resolvedId = "";
        JObject direct = players[userId] as JObject;
        if (direct != null)
        {
            resolvedId = userId;
            return direct;
        }

        foreach (JProperty entry in players.Properties())
        {
            JObject candidate = entry.Value as JObject;
            if (candidate == null) continue;
            string savedLogin = (string)candidate["username"] ?? "";
            string savedDisplay = (string)candidate["displayName"] ?? "";
            if ((!string.IsNullOrWhiteSpace(login) && string.Equals(savedLogin, login, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(display) && string.Equals(savedDisplay, display, StringComparison.OrdinalIgnoreCase)))
            {
                resolvedId = entry.Name;
                return candidate;
            }
        }
        return null;
    }

    private bool ValidateTierConfig(JArray tiers, JObject multipliers, out double total)
    {
        total = 0.0;
        if (tiers == null || tiers.Count == 0 || multipliers == null) return false;
        // List<T> is supported by the Streamer.bot inline compiler used by this project.
        // Use an explicit case-insensitive scan instead of HashSet<T>, which this
        // installation's compiler cannot resolve.
        List<string> seenTraits = new List<string>();
        foreach (JToken token in tiers)
        {
            JObject tier = token as JObject;
            if (tier == null) return false;
            string tierName = (string)tier["name"] ?? "";
            double chance = ReadDouble(tier["chance"], -1.0);
            JArray traitNames = tier["traits"] as JArray;
            if (string.IsNullOrWhiteSpace(tierName) || chance < 0.0 || traitNames == null || traitNames.Count == 0)
                return false;
            total += chance;
            foreach (JToken nameToken in traitNames)
            {
                string traitName = nameToken == null ? "" : nameToken.ToString().Trim();
                if (string.IsNullOrWhiteSpace(traitName)) return false;
                double multiplier = ReadDouble(multipliers[traitName], -1.0);
                bool duplicateTrait = false;
                foreach (string seenTrait in seenTraits)
                {
                    if (string.Equals(seenTrait, traitName, StringComparison.OrdinalIgnoreCase))
                    {
                        duplicateTrait = true;
                        break;
                    }
                }
                if (multiplier <= 0.0 || double.IsNaN(multiplier) ||
                    double.IsInfinity(multiplier) || duplicateTrait)
                    return false;
                seenTraits.Add(traitName);
            }
        }
        return Math.Abs(total - 100.0) <= 0.0001 && seenTraits.Count > 0;
    }

    private JObject SelectTier(JArray tiers, double roll)
    {
        double cumulative = 0.0;
        foreach (JToken token in tiers)
        {
            JObject tier = token as JObject;
            if (tier == null) continue;
            double chance = ReadDouble(tier["chance"], 0.0);
            cumulative += chance;
            if (roll < cumulative) return tier;
        }
        return tiers[tiers.Count - 1] as JObject;
    }

    private string BuildEffectDescription(string traitName, JObject difficultyMultipliers, JObject targetMutationMultipliers, JObject catcherMutationMultipliers)
    {
        double difficulty = ReadDouble(difficultyMultipliers[traitName], 1.0);
        string difficultyText = FormatMultiplier(difficulty) + "x catch difficulty (harder for others to catch you)";

        if (traitName == "Prismatic")
            return difficultyText + "; " + FormatMultiplier(ReadNestedMultiplier(catcherMutationMultipliers, "Prismatic", "Rainbow", 2.0)) + "x Rainbow mutation chance when you catch someone.";
        if (traitName == "Golden Soul")
            return difficultyText + "; " + FormatMultiplier(ReadNestedMultiplier(catcherMutationMultipliers, "Golden Soul", "Golden", 3.0)) + "x Golden mutation chance when you catch someone.";
        if (traitName == "Voidborn")
            return difficultyText + "; " + FormatMultiplier(ReadNestedMultiplier(catcherMutationMultipliers, "Voidborn", "Void", 3.0)) + "x Void mutation chance when you catch someone.";
        if (traitName == "Celestial Bloodline")
            return difficultyText + "; " + FormatMultiplier(ReadNestedMultiplier(catcherMutationMultipliers, "Celestial Bloodline", "Celestial", 2.0)) + "x Celestial mutation chance when you catch someone.";
        if (traitName == "Critical")
            return difficultyText + "; " + FormatMultiplier(ReadCriticalMultiplier(catcherMutationMultipliers, targetMutationMultipliers)) + "x Just_ mutation chance when you catch someone.";

        return difficultyText + ".";
    }

    private double ReadNestedMultiplier(JObject config, string trait, string mutation, double fallback)
    {
        JObject entry = config == null ? null : config[trait] as JObject;
        return entry == null ? fallback : ReadDouble(entry[mutation], fallback);
    }

    private double ReadCriticalMultiplier(JObject catcherConfig, JObject legacyTargetConfig)
    {
        JObject critical = catcherConfig == null ? null : catcherConfig["Critical"] as JObject;
        if (critical != null && critical["Just_"] != null)
            return ReadDouble(critical["Just_"], 100.0);
        JObject old = legacyTargetConfig == null ? null : legacyTargetConfig["Critical"] as JObject;
        if (old == null || old["Just_"] == null)
        {
            JObject oldUntouchable = legacyTargetConfig == null ? null : legacyTargetConfig["Untouchable"] as JObject;
            JObject oldUnobtainable = legacyTargetConfig == null ? null : legacyTargetConfig["Unobtainable"] as JObject;
            old = oldUntouchable != null && oldUntouchable["Just_"] != null
                ? oldUntouchable : oldUnobtainable;
        }
        return old == null ? 100.0 : ReadDouble(old["Just_"], 100.0);
    }

    private string FormatMultiplier(double value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private string GetTorontoLocalDate(DateTimeOffset utc)
    {
        DateTime utcDate = utc.ToUniversalTime().UtcDateTime;
        return utc.ToOffset(GetTorontoUtcOffset(utcDate)).ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    private TimeSpan GetTorontoUtcOffset(DateTime utcDateTime)
    {
        int year = utcDateTime.Year;
        DateTime daylightStartUtc = GetNthSundayOfMonthUtc(year, 3, 2, 7);
        DateTime daylightEndUtc = GetNthSundayOfMonthUtc(year, 11, 1, 6);
        return utcDateTime >= daylightStartUtc && utcDateTime < daylightEndUtc
            ? TimeSpan.FromHours(-4) : TimeSpan.FromHours(-5);
    }

    private DateTime GetNthSundayOfMonthUtc(int year, int month, int occurrence, int hourUtc)
    {
        DateTime firstDay = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        int daysUntilSunday = ((int)DayOfWeek.Sunday - (int)firstDay.DayOfWeek + 7) % 7;
        int dayOfMonth = 1 + daysUntilSunday + ((occurrence - 1) * 7);
        return new DateTime(year, month, dayOfMonth, hourUtc, 0, 0, DateTimeKind.Utc);
    }

    private DateTimeOffset? ReadUtcDate(JToken token)
    {
        if (token == null || token.Type == JTokenType.Null) return null;

        // Json.NET may parse ISO timestamps ending in Z into Date tokens.
        // Read the underlying value so the UTC kind/offset is not lost by ToString().
        if (token.Type == JTokenType.Date)
        {
            JValue dateValueToken = token as JValue;
            object rawDateValue = dateValueToken == null ? null : dateValueToken.Value;

            if (rawDateValue is DateTimeOffset)
                return ((DateTimeOffset)rawDateValue).ToUniversalTime();

            DateTime parsedDate;
            if (rawDateValue is DateTime)
                parsedDate = (DateTime)rawDateValue;
            else
                parsedDate = Convert.ToDateTime(token.ToString(), CultureInfo.InvariantCulture);

            if (parsedDate.Kind == DateTimeKind.Utc)
                return new DateTimeOffset(parsedDate, TimeSpan.Zero);
            if (parsedDate.Kind == DateTimeKind.Local)
                return new DateTimeOffset(parsedDate).ToUniversalTime();

            // The property is explicitly named lastTraitRollUtc; an unspecified
            // DateTime is therefore treated as UTC, not machine-local time.
            parsedDate = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc);
            return new DateTimeOffset(parsedDate, TimeSpan.Zero);
        }

        DateTimeOffset parsed;
        return TryParseUtc(token.ToString(), out parsed) ? parsed : (DateTimeOffset?)null;
    }

    private bool TryParseUtc(string value, out DateTimeOffset parsed)
    {
        return DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out parsed
        );
    }

    private void SendOrLog(bool testMode, string message)
    {
        CPH.SetArgument("traitRollMessage", message);
        if (testMode) CPH.LogInfo("TRAIT ROLL TEST MESSAGE: " + message);
        else CPH.SendMessage(message, true, true);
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

    private double GetNumberArg(string name, double fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        double parsed;
        return double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed) &&
            !double.IsNaN(parsed) && !double.IsInfinity(parsed) ? parsed : fallback;
    }

    private int ReadIntArg(string name, int fallback)
    {
        string value = GetStringArg(name, "");
        int parsed;
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double value;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value) ? value : fallback;
    }
}
