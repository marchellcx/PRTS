using NiveraAPI.IO.Configs;

using NiveraAPI.Rest.Routes;
using NiveraAPI.Rest.Server;

namespace PRTS.Reels;

/// <summary>
/// Handles incoming webhook requests for Reels.
/// </summary>
public class ReelsWebhook : RestRoute
{
    /// <summary>
    /// The key used to authenticate requests to the Reels webhook.
    /// </summary>
    [Config("reels", "webhook-key", "The key used to authenticate requests to the Reels webhook.")]
    public static string Key = "IGReelsKey";

    /// <summary>
    /// Gets the HTTP methods supported by the webhook.
    /// </summary>
    public override HttpMethod[] Methods { get; } = [HttpMethod.Post];

    /// <summary>
    /// Gets the URL for the reels webhook endpoint.
    /// </summary>
    public override string Url { get; } = "/reels";

    /// <summary>
    /// Processes an incoming Reels webhook request.
    /// </summary>
    /// <param name="ctx">The REST server context for the incoming request.</param>
    public override void OnRequest(RestServerContext ctx)
    {
        if (!ctx.TryGetHeader("X-Reels-Key", out var key) || key != Key)
        {
            ctx.RespondError("Unauthorized", System.Net.HttpStatusCode.Unauthorized);
            return;
        }

        var reel = ReelsParser.ToCanonicalReelUrl(ctx.String);
        var sender = ctx.TryGetHeader("X-Reels-Sender", out var str) ? str : string.Empty;

        if (string.IsNullOrEmpty(reel))
        {
            Utils.Warn("ReelsWebhook", $"Received an empty or invalid URL");

            ctx.RespondError("Missing body", System.Net.HttpStatusCode.BadRequest);
            return;
        }

        ctx.RespondText("OK");

        Utils.Info("ReelsWebhook", $"Received reel from &3{sender}&r:&1{reel}&r");
        
        ReelsManager.ReelsQueue.Enqueue((sender, reel));
    }
}