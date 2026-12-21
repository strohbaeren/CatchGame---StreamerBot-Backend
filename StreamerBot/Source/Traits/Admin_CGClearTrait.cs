// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGClearTrait
// Action ID: b6786bc6-aa47-40a9-af66-7710127637a6
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "ClearTrait");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
