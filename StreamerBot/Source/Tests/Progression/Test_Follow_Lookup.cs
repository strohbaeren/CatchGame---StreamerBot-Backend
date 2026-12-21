// Extracted from Streamer.bot 1.1.5 action: CatchGame - Test Follow Lookup
// Action ID: d7858adf-6180-4589-8662-06e150c7cbd6
// Sub-action index: 2
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        if (CPH.TryGetArg("isFollowing", out bool following))
            CPH.LogInfo("Currently following: " + following);

        if (CPH.TryGetArg("followAgeSeconds", out string seconds))
            CPH.LogInfo("Follow age seconds: " + seconds);

        if (CPH.TryGetArg("followDate", out string date))
            CPH.LogInfo("Follow date: " + date);

        if (CPH.TryGetArg("followUserId", out string id))
            CPH.LogInfo("Follow user ID: " + id);

        return true;
    }
}