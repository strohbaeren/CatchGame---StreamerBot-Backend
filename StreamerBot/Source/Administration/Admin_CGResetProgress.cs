// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGResetProgress
// Action ID: b7956ea6-83da-4f89-aa83-1ae96f898962
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "ResetProgress");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
