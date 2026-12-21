// Extracted from Streamer.bot 1.1.5 action: CatchGame - Check One Follow
// Action ID: 4765b00f-b645-4c60-bf31-727352cae1d2
// Sub-action index: 1
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;

public class CPHInline
{
    public bool Execute()
    {
        CPH.TryGetArg("lookupUser", out string username);
        CPH.TryGetArg("isFollowing", out bool following);
        CPH.TryGetArg("followAgeSeconds", out string seconds);
        CPH.TryGetArg("followDate", out string date);
        CPH.TryGetArg("followUserId", out string userId);

        CPH.LogInfo("=== FOLLOW LOOKUP RESULT ===");
        CPH.LogInfo("Requested username: " + username);
        CPH.LogInfo("Returned username: " +
            (CPH.TryGetArg("followUserName", out string returnedName)
                ? returnedName : "Not returned"));
        CPH.LogInfo("Twitch ID: " + (userId ?? "Not returned"));
        CPH.LogInfo("Following: " + following);
        CPH.LogInfo("Follow age seconds: " + (seconds ?? "Not returned"));
        CPH.LogInfo("Follow date: " + (date ?? "Not returned"));

        return true;
    }
}