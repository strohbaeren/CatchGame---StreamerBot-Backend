// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGSetCatches
// Action ID: 852e67f0-a7dd-475c-946c-8c58e507487a
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "SetCatches");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
