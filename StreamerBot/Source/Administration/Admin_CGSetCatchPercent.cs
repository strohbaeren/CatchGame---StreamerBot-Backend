// Extracted from Streamer.bot 1.1.6 action: CatchGame - Admin - CGSetCatchPercent
// Action ID: c29afea5-b66e-4e8d-abc6-159f3e5686e5
// Sub-action index: 0
// New in 1.1.6.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "SetCatchPercent");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
