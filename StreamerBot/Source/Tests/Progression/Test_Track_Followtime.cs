// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Track Followtime
// Action ID: 8261ff64-09b4-43b4-932a-81b88a3230d8
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("user", "ca11meoskar");
        CPH.SetArgument("followLookupUserId", "743469019");

        CPH.LogInfo("Testing Track Followtime...");

        bool ran = CPH.RunAction(
            "CatchGame - Track Followtime",
            true
        );

        CPH.LogInfo(
            "Track Followtime completed: " + ran
        );

        return ran;
    }
}