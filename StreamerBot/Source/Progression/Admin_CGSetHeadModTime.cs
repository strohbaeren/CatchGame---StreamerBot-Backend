// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGSetHeadModTime
// Action ID: 14f3f793-8b7b-44b1-8ad5-70de4e0a10c9
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "SetHeadModTime");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
