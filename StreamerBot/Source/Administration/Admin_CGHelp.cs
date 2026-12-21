// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGHelp
// Action ID: 5a9d03e6-7fbd-47f1-aefb-f248407a7f2c
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "Help");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
