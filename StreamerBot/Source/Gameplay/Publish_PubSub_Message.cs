// Extracted from Streamer.bot action: CatchGame - Publish PubSub Message
// Action ID: 7d4f4b29-9a4e-4e91-9d2b-1d7e4a1c2f10
// Sub-action index: 0
// Keep this file as one Streamer.bot CPHInline script.

using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            string message = "";
            if (!CPH.TryGetArg("pubsubMessage", out message) || string.IsNullOrWhiteSpace(message))
            {
                CPH.LogWarn("Catch Game PubSub: message argument is missing.");
                return false;
            }
            if (Encoding.UTF8.GetByteCount(message) > 5000)
            {
                CPH.LogWarn("Catch Game PubSub: message exceeds Twitch's 5 KB limit.");
                return false;
            }

            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string configPath = Path.Combine(dataFolder, "config.json");
            string playersPath = Path.Combine(dataFolder, "players.json");
            if (!File.Exists(configPath) || !File.Exists(playersPath))
            {
                CPH.LogWarn("Catch Game PubSub: game config or player data is missing.");
                return false;
            }

            JObject config = JObject.Parse(File.ReadAllText(configPath));
            JObject settings = config["extensionPubSub"] as JObject;
            if (settings == null || !ReadBool(settings["enabled"]))
            {
                // Disabled by default. The broadcaster can enable this after
                // adding their private Twitch Extension credentials to config.json.
                return true;
            }

            string clientId = ((string)settings["clientId"] ?? "").Trim();
            string ownerUserId = ((string)settings["ownerUserId"] ?? "").Trim();
            string secretBase64 = ((string)settings["sharedSecretBase64"] ?? "").Trim();
            string broadcasterId = ((string)settings["broadcasterId"] ?? "").Trim();

            if (string.IsNullOrWhiteSpace(broadcasterId))
                broadcasterId = FindBroadcasterId(playersPath);
            if (string.IsNullOrWhiteSpace(ownerUserId))
                ownerUserId = broadcasterId;

            if (string.IsNullOrWhiteSpace(clientId) ||
                string.IsNullOrWhiteSpace(ownerUserId) ||
                string.IsNullOrWhiteSpace(broadcasterId) ||
                string.IsNullOrWhiteSpace(secretBase64))
            {
                CPH.LogWarn("Catch Game PubSub is not configured. Required: clientId, ownerUserId, sharedSecretBase64; broadcasterId may be left blank if the broadcaster profile exists.");
                return false;
            }

            byte[] secret;
            try { secret = Convert.FromBase64String(secretBase64); }
            catch
            {
                CPH.LogWarn("Catch Game PubSub: sharedSecretBase64 is not valid Base64.");
                return false;
            }

            // Serialize all messages through this Streamer.bot action queue and
            // persist the last-send time so the channel stays within Twitch's
            // one-message-per-second PubSub limit across action invocations.
            string throttlePath = Path.Combine(dataFolder, "pubsub-last-send.txt");
            long lastSent = 0L;
            if (File.Exists(throttlePath))
                long.TryParse(File.ReadAllText(throttlePath).Trim(), out lastSent);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (lastSent > 0L)
            {
                long elapsed = now - lastSent;
                if (elapsed < 0L) elapsed = 0L;
                if (elapsed < 1100L)
                    Thread.Sleep((int)(1100L - elapsed));
            }

            now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            JObject jwtHeader = new JObject { ["alg"] = "HS256", ["typ"] = "JWT" };
            JObject jwtPayload = new JObject
            {
                ["exp"] = now + 60L,
                ["user_id"] = ownerUserId,
                ["role"] = "external",
                ["channel_id"] = broadcasterId,
                ["pubsub_perms"] = new JObject { ["send"] = new JArray("broadcast") }
            };
            string unsignedToken = Base64Url(Encoding.UTF8.GetBytes(jwtHeader.ToString(Newtonsoft.Json.Formatting.None))) +
                "." + Base64Url(Encoding.UTF8.GetBytes(jwtPayload.ToString(Newtonsoft.Json.Formatting.None)));
            byte[] signature;
            using (HMACSHA256 hmac = new HMACSHA256(secret))
                signature = hmac.ComputeHash(Encoding.ASCII.GetBytes(unsignedToken));
            string jwt = unsignedToken + "." + Base64Url(signature);

            JObject body = new JObject
            {
                ["target"] = new JArray("broadcast"),
                ["broadcaster_id"] = broadcasterId,
                ["is_global_broadcast"] = false,
                ["message"] = message
            };
            byte[] bodyBytes = Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None));

            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create("https://api.twitch.tv/helix/extensions/pubsub");
            request.Method = "POST";
            request.ContentType = "application/json";
            request.Headers["Client-ID"] = clientId;
            request.Headers["Authorization"] = "Bearer " + jwt;
            request.ContentLength = bodyBytes.Length;
            using (Stream stream = request.GetRequestStream())
                stream.Write(bodyBytes, 0, bodyBytes.Length);

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            {
                if ((int)response.StatusCode != 204)
                {
                    CPH.LogWarn("Catch Game PubSub: Twitch returned HTTP " + (int)response.StatusCode + ".");
                    return false;
                }
            }

            File.WriteAllText(throttlePath, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString());
            CPH.LogInfo("Catch Game PubSub message published.");
            return true;
        }
        catch (WebException ex)
        {
            string detail = ex.Message;
            try
            {
                using (Stream stream = ex.Response == null ? null : ex.Response.GetResponseStream())
                using (StreamReader reader = stream == null ? null : new StreamReader(stream))
                    if (reader != null) detail += " | " + reader.ReadToEnd();
            }
            catch { }
            CPH.LogWarn("Catch Game PubSub request failed: " + detail);
            return false;
        }
        catch (Exception ex)
        {
            CPH.LogWarn("Catch Game PubSub failed: " + ex.Message);
            return false;
        }
    }

    private string FindBroadcasterId(string playersPath)
    {
        JObject root = JObject.Parse(File.ReadAllText(playersPath));
        JObject players = root["players"] as JObject;
        if (players == null) return "";
        foreach (JProperty entry in players.Properties())
        {
            JObject player = entry.Value as JObject;
            if (player != null && ReadBool(player["isBroadcaster"]))
                return (string)player["twitchUserId"] ?? entry.Name;
        }
        return "";
    }

    private bool ReadBool(JToken token)
    {
        bool value;
        return token != null && bool.TryParse(token.ToString(), out value) && value;
    }

    private string Base64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
