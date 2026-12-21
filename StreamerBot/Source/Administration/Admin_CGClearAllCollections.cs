// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGClearAllCollections
// Action ID: 8a4accb2-406e-4678-b218-948b47ef57de
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "ClearAllCollections");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
