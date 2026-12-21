// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Top Catchers
// Action ID: cf8a5b87-e771-4bd5-8fd1-5fc5233de053
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        bool actionRan = false;
        bool rankingCorrect = false;
        bool combinedPointsCorrect = false;
        bool duplicatesIgnored = false;
        bool topThreeOnly = false;
        bool outputMessageCorrect = false;
        string originalMessage = GetStringArg("topCatchersMessage", "");

        try
        {
            JObject fixtureRoot = new JObject();
            JObject players = new JObject();

            players["1001"] = MakePlayer("alpha", "Alpha", 120,
                MakeItem("target-1", "personone", "PersonOne", "", 50000.0),
                MakeItem("target-1", "personone", "PersonOne", "", 5000.0),
                MakeItem("target-1", "personone", "PersonOne", "Golden", 20000.0),
                MakeItem("target-2", "persontwo", "PersonTwo", "Frozen", 25000.0),
                MakeItem("target-2", "persontwo", "PersonTwo", "Frozen", 1000.0)
            );

            players["1002"] = MakePlayer("beta", "Beta", 80,
                MakeItem("target-3", "personthree", "PersonThree", "", 40000.0),
                MakeItem("target-4", "personfour", "PersonFour", "Golden", 30000.0)
            );
            players["1003"] = MakePlayer("gamma", "Gamma", 15,
                MakeItem("target-5", "personfive", "PersonFive", "", 90000.0)
            );
            players["1004"] = MakePlayer("delta", "Delta", 45,
                MakeItem("target-6", "personsix", "PersonSix", "Void", 60000.0)
            );

            fixtureRoot["players"] = players;
            CPH.SetArgument("topCatchersTestMode", true);
            CPH.SetArgument("topCatchersTestPlayersJson", fixtureRoot.ToString(Newtonsoft.Json.Formatting.None));
            CPH.SetArgument("topCatchersMessage", "");
            CPH.SetArgument("topCatchersResultsJson", "");
            CPH.SetArgument("topCatchersResultCount", 0);

            CPH.LogInfo("Starting top catchers test: ranking should use the sum of all unique collectible rarity points...");
            actionRan = CPH.RunAction("CatchGame - Show Top Catchers", true);

            string resultsJson = GetStringArg("topCatchersResultsJson", "");
            string message = GetStringArg("topCatchersMessage", "");
            int resultCount = ReadIntArg("topCatchersResultCount", 0);
            JArray results = string.IsNullOrWhiteSpace(resultsJson) ? new JArray() : JArray.Parse(resultsJson);

            rankingCorrect = results.Count >= 3 &&
                string.Equals((string)results[0]["username"], "alpha", StringComparison.OrdinalIgnoreCase) &&
                string.Equals((string)results[1]["username"], "gamma", StringComparison.OrdinalIgnoreCase) &&
                string.Equals((string)results[2]["username"], "beta", StringComparison.OrdinalIgnoreCase);

            double alphaPoints = results.Count > 0 ? ReadDouble(results[0]["rarityPoints"], 0.0) : 0.0;
            double gammaPoints = results.Count > 1 ? ReadDouble(results[1]["rarityPoints"], 0.0) : 0.0;
            double betaPoints = results.Count > 2 ? ReadDouble(results[2]["rarityPoints"], 0.0) : 0.0;
            combinedPointsCorrect = Math.Abs(alphaPoints - 95000.0) < 0.001 &&
                Math.Abs(gammaPoints - 90000.0) < 0.001 &&
                Math.Abs(betaPoints - 70000.0) < 0.001;

            int alphaUnique = results.Count > 0 ? ReadInt(results[0]["uniqueCollectibles"], -1) : -1;
            duplicatesIgnored = alphaUnique == 3 &&
                results.Count > 0 && Math.Abs(alphaPoints - 95000.0) < 0.001;
            topThreeOnly = resultCount == 3 && results.Count == 3 &&
                !string.Equals(GetStringArg("topCatchersMessage", ""), "", StringComparison.Ordinal);
            outputMessageCorrect = message.StartsWith("Top Catchers | #1 @Alpha 95K pts (3 unique) | #2 @Gamma 90K pts (1 unique) | #3 @Beta 70K pts (2 unique)", StringComparison.Ordinal);

            CPH.LogInfo("Top catchers test result | Action: " + actionRan +
                " | Ranking correct: " + rankingCorrect +
                " | Combined points correct: " + combinedPointsCorrect +
                " | Duplicate variants ignored: " + duplicatesIgnored +
                " | Only top 3 shown: " + topThreeOnly +
                " | Message correct: " + outputMessageCorrect);
            return actionRan && rankingCorrect && combinedPointsCorrect && duplicatesIgnored && topThreeOnly && outputMessageCorrect;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Top catchers test error: " + ex.Message);
            return false;
        }
        finally
        {
            CPH.SetArgument("topCatchersTestMode", false);
            CPH.SetArgument("topCatchersTestPlayersJson", "");
            CPH.SetArgument("topCatchersMessage", originalMessage);
        }
    }

    private JObject MakePlayer(string username, string displayName, long catches, params JObject[] items)
    {
        JArray collection = new JArray();
        foreach (JObject item in items) collection.Add(item);
        return new JObject
        {
            ["username"] = username,
            ["displayName"] = displayName,
            ["successfulCatches"] = catches,
            ["collection"] = collection
        };
    }

    private JObject MakeItem(string targetId, string username, string displayName, string mutations, double odds)
    {
        JArray mutationArray = new JArray();
        if (!string.IsNullOrWhiteSpace(mutations))
        {
            string[] parts = mutations.Split(new char[] { '+', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts) mutationArray.Add(part.Trim());
        }
        return new JObject
        {
            ["targetUserId"] = targetId,
            ["username"] = username,
            ["displayName"] = displayName,
            ["mutations"] = mutationArray,
            ["combinedOddsDenominator"] = odds
        };
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
    }

    private int ReadIntArg(string name, int fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        int parsed;
        return int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
    }

    private int ReadInt(JToken token, int fallback)
    {
        if (token == null) return fallback;
        int parsed;
        return int.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
    }

    private double ReadDouble(JToken token, double fallback)
    {
        if (token == null) return fallback;
        double parsed;
        return double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed) &&
            !double.IsNaN(parsed) && !double.IsInfinity(parsed) ? parsed : fallback;
    }
}
