using System.Collections.Concurrent;

using Discord.WebSocket;

using NiveraAPI.Logs;
using NiveraAPI.IO.Configs;

using PRTS.Core.Attributes;

using PRTS.Main;
using PRTS.ScpSl;

namespace PRTS.Reels;

public static class ReelsManager
{
    private static volatile LogSink log = LogManager.GetSource("Reels", "Manager");
    
    public static volatile ConcurrentQueue<string> ReelsQueue = new();

    [Config("reels", "channel", "The alias of the channel to post reels to.")]
    public static volatile string ChannelAlias = "reels";
    
    [Config("reels", "provider", "The provider to use for reels.")]
    public static volatile string EmbedProvider = "kkinstagram";

    [Init]
    private static void Initialize()
    {
        log.Info("Initializing reels manager...");
        
        Network.RestServer.AddRoute(new ReelsWebhook());

        Task.Run(UpdateAsync);
        
        log.Info("Reels manager initialized.");
    }

    private static async Task UpdateAsync()
    {
        if (!ScpSlServer.ChannelAliases.TryGetValue(ChannelAlias, out var channelId))
        {
            log.Error($"No channel with alias &3{ChannelAlias}&r has been configured.");
            return;
        }
        
        while (true)
        {
            await Task.Delay(1000);
            
            try
            {
                if (MainBotInstance.Instance == null)
                    continue;
                
                if (!MainBotInstance.Instance.IsConnected)
                    continue;

                if (MainBotInstance.Instance.Client == null)
                    continue;

                if (ReelsQueue.TryDequeue(out var reelUrl))
                {
                    reelUrl = reelUrl.Replace("instagram", EmbedProvider);
                    
                    var channel = await MainBotInstance.Instance.Client.GetChannelAsync(channelId);

                    if (channel is not SocketTextChannel textChannel)
                    {
                        log.Warn($"Could not find text channel &3{channelId}&r");
                        continue;
                    }

                    await textChannel.SendMessageAsync(reelUrl);
                }
            }
            catch (Exception ex)
            {
                log.Error(ex);
            }
        }
    }
}