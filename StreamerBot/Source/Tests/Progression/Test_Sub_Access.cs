// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Sub Access
// Action ID: 035314bc-eaa2-4a62-81eb-f3d78e5d3750
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.TryGetArg("subscriberCount", out int count);
        CPH.TryGetArg("subscriberPoints", out int points);

        CPH.LogInfo("=== SUBSCRIBER ACCESS TEST ===");
        CPH.LogInfo("Subscriber count: " + count);
        CPH.LogInfo("Subscriber points: " + points);

        return true;
    }
}