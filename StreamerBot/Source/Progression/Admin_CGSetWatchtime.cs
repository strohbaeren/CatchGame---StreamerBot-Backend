// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGSetWatchtime
// Action ID: 7a4e9721-045b-4f99-9b32-82981953d46c
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "SetWatchtime");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
