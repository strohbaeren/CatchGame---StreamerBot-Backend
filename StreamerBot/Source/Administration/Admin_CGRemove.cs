// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGRemove
// Action ID: e69ae637-a3fe-414e-b4ac-5752e1fc4e95
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "RemoveCollectible");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
