// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Sub Event IDs
// Action ID: 933dfaaf-12db-436e-8c82-6999da7281f8
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        string msgId = "";
        string messageId = "";
        string eventId = "";

        CPH.TryGetArg("msgId", out msgId);
        CPH.TryGetArg("messageId", out messageId);
        CPH.TryGetArg("subEventId", out eventId);

        CPH.LogInfo(
            "SUB EVENT ID CHECK | " +
            CPH.GetEventType() +
            " | msgId: [" + msgId + "]" +
            " | messageId: [" + messageId + "]" +
            " | subEventId: [" + eventId + "]"
        );

        return true;
    }
}