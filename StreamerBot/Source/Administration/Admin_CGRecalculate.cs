// Extracted from Streamer.bot 1.1.6 action: CatchGame - Admin - CGRecalculate
// Action ID: 070429cb-ceb7-4827-938f-bff213e29156
// Sub-action index: 0
// New in 1.1.6.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "Recalculate");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
