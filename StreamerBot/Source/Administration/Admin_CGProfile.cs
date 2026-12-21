// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGProfile
// Action ID: 0db14a79-fa10-4b26-9844-beb5b80a29a9
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "Profile");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
