// Extracted from Streamer.bot action: CatchGame - Admin - CGSilent
// Action ID: a0c4e71b-0d5c-4b92-8d8e-39c3c4e9f9a0
// Sub-action index: 0
// Keep this file as one Streamer.bot CPHInline script.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "ToggleCatchSilent");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
