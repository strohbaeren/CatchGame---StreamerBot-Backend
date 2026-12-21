// Extracted from Streamer.bot 1.1.6 action: CatchGame - Admin - CGTenureAudit
// Action ID: 155baf46-3b5e-4112-85a2-b0dd8f6eadf8
// Sub-action index: 0
// New in 1.1.6.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.SetArgument("catchManagementOperation", "TenureAudit");
        return CPH.RunAction("CatchGame - Management Core", true);
    }
}
