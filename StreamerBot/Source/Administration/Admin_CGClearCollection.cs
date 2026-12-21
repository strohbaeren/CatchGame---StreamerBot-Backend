// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGClearCollection
// Action ID: 4b606dd8-e940-43b9-bfcb-ccf616023e2f
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "ClearCollection");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
