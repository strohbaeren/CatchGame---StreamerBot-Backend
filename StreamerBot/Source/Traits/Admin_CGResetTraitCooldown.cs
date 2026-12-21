// Extracted from Streamer.bot 1.1.5 action: CatchGame - Admin - CGResetTraitCooldown
// Action ID: 8c37d1b0-5bc4-4ef3-82ad-5f77b8bd6125
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "ResetTraitCooldown");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
