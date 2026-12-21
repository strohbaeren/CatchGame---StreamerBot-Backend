// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Collection
// Action ID: 921da87d-14aa-453b-b22e-6bcd0b9040b3
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

public class CPHInline
{
    public bool Execute()
    {
        string playersPath = System.IO.Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
            "TwitchCatchGame", "Data", "players.json"
        );
        bool playersFileExists = System.IO.File.Exists(playersPath);
        string originalPlayers = playersFileExists ? System.IO.File.ReadAllText(playersPath) : "";

        string syntheticCollection = "[" +
            "{\"displayName\":\"Middle\",\"username\":\"middle\",\"baseRarityTier\":\"Epic\",\"mutations\":[],\"combinedOddsDenominator\":900,\"caughtAtUtc\":\"2026-12-12T22:32:00.0000000Z\"}," +
            "{\"displayName\":\"Top\",\"username\":\"top\",\"baseRarityTier\":\"Cosmic\",\"mutations\":[\"Golden\",\"Frozen\"],\"combinedOddsDenominator\":50000,\"caughtAtUtc\":\"2026-12-15T02:32:00.0000000Z\"}," +
            "{\"displayName\":\"Bottom\",\"username\":\"bottom\",\"baseRarityTier\":\"Common\",\"mutations\":[],\"combinedOddsDenominator\":1,\"caughtAtUtc\":\"2026-12-10T22:32:00.0000000Z\"}," +
            "{\"displayName\":\"Second\",\"username\":\"second\",\"baseRarityTier\":\"Divine\",\"mutations\":[\"Void\"],\"combinedOddsDenominator\":10000,\"caughtAtUtc\":\"2026-12-13T22:32:00.0000000Z\"}," +
            "{\"displayName\":\"Fourth\",\"username\":\"fourth\",\"baseRarityTier\":\"Uncommon\",\"mutations\":[],\"combinedOddsDenominator\":100,\"caughtAtUtc\":\"2026-12-11T22:32:00.0000000Z\"}," +
            "{\"displayName\":\"Third\",\"username\":\"third\",\"baseRarityTier\":\"Celestial\",\"mutations\":[\"Rainbow\"],\"combinedOddsDenominator\":1000,\"caughtAtUtc\":\"2026-07-13T03:00:00.0000000Z\"}," +
            "{\"displayName\":\"Low\",\"username\":\"low\",\"baseRarityTier\":\"Rare\",\"mutations\":[],\"combinedOddsDenominator\":5,\"caughtAtUtc\":\"2026-12-09T22:32:00.0000000Z\"}," +
            "{\"displayName\":\"Top\",\"username\":\"top\",\"baseRarityTier\":\"Rare\",\"mutations\":[\"Frozen\",\"Golden\"],\"combinedOddsDenominator\":500,\"caughtAtUtc\":\"2026-12-08T22:32:00.0000000Z\"}," +
            "{\"displayName\":\"Top\",\"username\":\"top\",\"baseRarityTier\":\"Rare\",\"mutations\":[\"Golden\"],\"combinedOddsDenominator\":50,\"caughtAtUtc\":\"2026-12-07T22:32:00.0000000Z\"}" +
            "]";

        string syntheticPlayersJson = "{\"players\":{" +
            "\"invoker-id\":{\"username\":\"invoker\",\"displayName\":\"Invoker\",\"collection\":[]}," +
            "\"target-id\":{\"username\":\"targetuser\",\"displayName\":\"TargetUser\",\"collection\":[]}" +
            "}}";

        try
        {
            CPH.SetArgument("catchCollectionTestMode", true);
            CPH.SetArgument("catchCollectionTestUserId", "invoker-id");
            CPH.SetArgument("catchCollectionTestUsername", "invoker");
            CPH.SetArgument("catchCollectionTestDisplayName", "Invoker");
            CPH.SetArgument("catchCollectionTestPlayersJson", syntheticPlayersJson);
            CPH.SetArgument("catchCollectionTestCollectionJson", syntheticCollection);
            CPH.SetArgument("catchCollectionTestInput0", "");
            CPH.SetArgument("catchCollectionTestInput1", "");
            CPH.SetArgument("catchCollectionTestRawInput", "@targetuser");
            CPH.SetArgument("catchCollectionTestPage", 1);

            CPH.LogInfo("Collection dedup test 1/3: page 1 should show five unique variants sorted by rarity...");
            bool page1Action = CPH.RunAction("CatchGame - Show Collection", true);
            string page1Message = GetStringArg("catchCollectionMessage", "");
            int page1Count = GetIntArg("catchCollectionEntryCount", 0);
            int page1 = GetIntArg("catchCollectionPage", 0);
            int totalPages1 = GetIntArg("catchCollectionTotalPages", 0);
            int totalEntries1 = GetIntArg("catchCollectionTotalEntries", 0);
            string targetId1 = GetStringArg("catchCollectionTargetUserId", "");
            string targetDisplay1 = GetStringArg("catchCollectionTargetDisplayName", "");

            bool sorted = AppearsInOrder(page1Message, new string[] { "@Top", "@Second", "@Third", "@Middle", "@Fourth" });
            bool winterTimestampCorrect = page1Message.Contains("12,14,26");
            bool summerTimestampCorrect = page1Message.Contains("07,12,26");
            bool compactOddsCorrect = page1Message.Contains("1/50K");
            bool compactEntryFormatCorrect = page1Message.Contains("[Golden+Frozen] Cosmic @Top");
            bool targetLookupCorrect = targetId1 == "target-id" && targetDisplay1 == "TargetUser" && page1Message.Contains("@TargetUser | Collection 1/2");
            bool legacyDuplicateHidden = CountOccurrences(page1Message, "@Top") == 1 && !page1Message.Contains("1/500");
            bool page1Correct = page1Action && sorted && page1Count == 5 && page1 == 1 && totalPages1 == 2 &&
                totalEntries1 == 8 && targetLookupCorrect && legacyDuplicateHidden;

            CPH.SetArgument("catchCollectionTestRawInput", "@targetuser 2");
            CPH.SetArgument("catchCollectionTestPage", 1);
            CPH.LogInfo("Collection dedup test 2/3: page 2 should retain the different mutation variant and remaining entries...");
            bool page2Action = CPH.RunAction("CatchGame - Show Collection", true);
            string page2Message = GetStringArg("catchCollectionMessage", "");
            int page2Count = GetIntArg("catchCollectionEntryCount", 0);
            int page2 = GetIntArg("catchCollectionPage", 0);
            int totalPages2 = GetIntArg("catchCollectionTotalPages", 0);
            bool differentMutationRetained = page2Message.Contains("[Golden] Rare @Top");
            bool page2Correct = page2Action && page2Count == 3 && page2 == 2 && totalPages2 == 2 &&
                differentMutationRetained && page2Message.Contains("@Low") && page2Message.Contains("@Bottom") &&
                !page2Message.Contains("[Golden+Frozen]") && page2Message.Contains("@TargetUser | Collection 2/2");

            CPH.SetArgument("catchCollectionTestRawInput", "");
            CPH.SetArgument("catchCollectionTestInput0", "");
            CPH.SetArgument("catchCollectionTestInput1", "");
            CPH.SetArgument("catchCollectionTestPage", 1);
            bool selfAction = CPH.RunAction("CatchGame - Show Collection", true);
            string selfMessage = GetStringArg("catchCollectionMessage", "");
            bool selfDefaultCorrect = selfAction && GetStringArg("catchCollectionTargetUserId", "") == "invoker-id" &&
                selfMessage.Contains("@Invoker | Collection 1/2");

            bool dataUnchanged = !playersFileExists || System.IO.File.ReadAllText(playersPath) == originalPlayers;
            CPH.LogInfo("Collection deduplication test result | Page 1 sorted and unique: " + page1Correct +
                " | Page 2 correct: " + page2Correct +
                " | Different mutation variant retained: " + differentMutationRetained +
                " | Toronto winter date correct: " + winterTimestampCorrect +
                " | Toronto summer date correct: " + summerTimestampCorrect +
                " | Compact odds correct: " + compactOddsCorrect +
                " | Compact entry format correct: " + compactEntryFormatCorrect +
                " | Other-user lookup correct: " + targetLookupCorrect +
                " | Default self collection correct: " + selfDefaultCorrect +
                " | Player data unchanged: " + dataUnchanged);

            return page1Correct && page2Correct && differentMutationRetained &&
                winterTimestampCorrect && summerTimestampCorrect && compactOddsCorrect &&
                compactEntryFormatCorrect && selfDefaultCorrect && dataUnchanged;
        }
        catch (System.Exception ex)
        {
            CPH.LogInfo("Collection dedup test error: " + ex.Message);
            return false;
        }
        finally
        {
            CPH.SetArgument("catchCollectionTestMode", false);
            CPH.SetArgument("catchCollectionTestCollectionJson", "");
            CPH.SetArgument("catchCollectionTestPlayersJson", "");
            CPH.SetArgument("catchCollectionTestInput0", "");
            CPH.SetArgument("catchCollectionTestInput1", "");
            CPH.SetArgument("catchCollectionTestRawInput", "");
            CPH.SetArgument("catchCollectionTestTargetUsername", "");
            CPH.SetArgument("catchCollectionTestPage", 1);
        }
    }

    private bool AppearsInOrder(string source, string[] values)
    {
        int previous = -1;
        foreach (string value in values)
        {
            int current = source.IndexOf(value, System.StringComparison.Ordinal);
            if (current < 0 || current <= previous) return false;
            previous = current;
        }
        return true;
    }

    private int CountOccurrences(string source, string value)
    {
        int count = 0;
        int index = 0;
        while ((index = source.IndexOf(value, index, System.StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }

    private string GetStringArg(string name, string fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        return System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? fallback;
    }

    private int GetIntArg(string name, int fallback)
    {
        object value = null;
        if (!CPH.TryGetArg(name, out value) || value == null) return fallback;
        int parsed;
        return int.TryParse(System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
            System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
    }
}
