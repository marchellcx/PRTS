using System.Net;

using Newtonsoft.Json.Linq;

using NiveraAPI.IO.Configs;

using NiveraAPI.Logs;

using NiveraAPI.Rest.Routes;
using NiveraAPI.Rest.Server;

namespace PRTS.Reels;

public class ReelsWebhook : RestRoute
{
    public LogSink Log = LogManager.GetSource("Reels", "Webhook");
    
    [Config("reels",  "verify-token", "The verification token for the Reels webhook.")]
    public static string VerifyToken = "prts_reels";

    /// <summary>
    /// Gets the collection of HTTP methods supported by the route.
    /// </summary>
    /// <remarks>
    /// This property defines the HTTP methods (e.g., GET, POST, PUT, DELETE) supported by the route.
    /// It allows you to specify which methods the route will handle during HTTP request processing.
    /// </remarks>
    public override HttpMethod[] Methods { get; } = [HttpMethod.Get, HttpMethod.Post];

    /// <summary>Gets the URL pattern for the HTTP route.</summary>
    /// <remarks>
    /// This property defines the URL structure associated with the route.
    /// The URL is used to match incoming HTTP requests to this route during request processing.
    /// Custom implementation can specify dynamic or static URL patterns based on requirements.
    /// </remarks>
    public override string Url { get; } = "/reels";
    
    /// <summary>Handles incoming HTTP requests for the defined route.</summary>
    /// <remarks>
    /// This method is invoked when an HTTP request matches the route defined by the derived class.
    /// It processes the request based on the implementation provided in the subclass.
    /// </remarks>
    /// <param name="ctx">The <see cref="T:NiveraAPI.Rest.Server.RestServerContext" /> instance containing contextual information about the HTTP request.</param>
    public override void OnRequest(RestServerContext ctx)
    {
        try
        {
            Log.Debug($"Received &3{ctx.Request.HttpMethod}&r request from &3{ctx.Origin}&r:");

            if (string.Equals(ctx.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                var query = ctx.Request.QueryString;

                Log.Debug($"Query string: {query}");

                var mode = query.Get("hub.mode");
                var token = query.Get("hub.verify_token");
                var challenge = query.Get("hub.challenge");

                if (string.Equals(mode, "subscribe", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Debug($"Received subscription request with token &3{token}&r and challenge &3{challenge}&r");

                    if (string.Equals(token, VerifyToken, StringComparison.OrdinalIgnoreCase))
                    {
                        ctx.RespondText(challenge);

                        Log.Debug("Subscription request verified.");
                    }
                    else
                    {
                        ctx.RespondError("Forbidden", HttpStatusCode.Forbidden);

                        Log.Debug("Subscription request failed verification.");
                    }
                }
                else
                {
                    ctx.RespondError("Bad Request");

                    Log.Debug("Received unknown request mode.");
                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(ctx.String))
            {
                string? url = null;

                Log.Debug(ctx.String);

                if (string.Equals(ctx.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase) && ctx.IsJson<JObject>(out var obj))
                {
                    if (!obj.TryGetValue("entry", out var entryToken))
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (missing entry).");
                        return;
                    }

                    if (entryToken is not JObject entryObj && (entryObj = entryToken.ToObject<JObject>()!) == null)
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (entry is not an object).");
                        return;
                    }

                    if (!entryObj.TryGetValue("messaging", out var messagingToken))
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (missing messaging).");
                        return;
                    }

                    if (messagingToken is not JObject messagingObj && (messagingObj = messagingToken.ToObject<JObject>()!) == null)
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (messaging is not an object).");
                        return;
                    }

                    if (!messagingObj.TryGetValue("message", out var messageToken))
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (missing message).");
                        return;
                    }

                    if (messageToken is not JObject messageObj && (messageObj = messageToken.ToObject<JObject>()!) == null)
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (message is not an object).");
                        return;
                    }

                    if (!messageObj.TryGetValue("attachments", out var attachmentsToken))
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (missing attachments).");
                        return;
                    }

                    if (attachmentsToken is not JArray attachmentsArray && (attachmentsArray = attachmentsToken.ToObject<JArray>()!) == null)
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Invalid JSON object received (attachments is not an array).");
                        return;
                    }

                    foreach (var attachmentToken in attachmentsArray)
                    {
                        if (attachmentToken is not JObject attachmentObj && (attachmentObj = attachmentToken.ToObject<JObject>()!) == null)
                        {
                            Log.Debug("Invalid JSON object received (attachment is not an object).");
                            continue;
                        }

                        if (!attachmentObj.TryGetValue("payload", out var payloadToken))
                        {
                            Log.Debug("Invalid JSON object received (missing payload).");
                            continue;
                        }

                        if (payloadToken is not JObject payloadObj && (payloadObj = payloadToken.ToObject<JObject>()!) == null)
                        {
                            Log.Debug("Invalid JSON object received (payload is not an object).");
                            continue;
                        }

                        if (!payloadObj.TryGetValue("url", out var urlToken))
                        {
                            Log.Debug("Invalid JSON object received (missing url).");
                            continue;
                        }

                        if (urlToken is not JObject urlObj && (urlObj = urlToken.ToObject<JObject>()!) == null)
                        {
                            Log.Debug("Invalid JSON object received (url is not an object).");
                            continue;
                        }

                        url = urlToken.ToObject<string>();

                        Log.Debug($"Found URL: &3{url}&r");
                        break;
                    }

                    if (string.IsNullOrWhiteSpace(url))
                    {
                        ctx.RespondError("Bad Request");

                        Log.Debug("Failed to find URL");
                        return;
                    }

                    ReelsManager.ReelsQueue.Enqueue(url);
                    
                    Log.Debug($"Queued URL: &3{url}&r");

                    ctx.RespondText("OK");
                }
                else
                {
                    ctx.RespondError("Bad Request");
                }
            }
            else
            {
                ctx.RespondError("Bad Request");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            
            ctx.RespondError(ex.Message, HttpStatusCode.InternalServerError);
        }
    }
}