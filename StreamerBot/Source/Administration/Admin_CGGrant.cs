// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGGrant
// Action ID: d616ce17-1693-4988-b000-d79a388522dd
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "GrantCollectible");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
