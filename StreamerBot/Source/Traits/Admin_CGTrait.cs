// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGTrait
// Action ID: 123e90f2-b7e1-4601-a7bd-bccd6dc8e9af
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "SetTrait");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
