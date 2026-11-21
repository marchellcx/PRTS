using Discord;
using Discord.WebSocket;

using NiveraAPI.IO.Configs;

using PRTS.Core.Attributes;
using PRTS.Profiles.Objects;

using PRTS.Main;
using PRTS.Discord;
using PRTS.Extensions;

namespace PRTS.CommandLog;

/// <summary>
/// Provides an interface for handling logging operations related to commands
/// within the application. This static class acts as a centralized mechanism
/// to facilitate logging of command-related activities in a consistent and
/// efficient manner.
/// </summary>
public static class CommandLogChannel
{
    /// <summary>
    /// Represents the collection of channels used as sources for the command log,
    /// utilizing server aliases as keys and Discord channel IDs when the source is Discord.
    /// This collection maps the logging sources to their respective identifiers, enabling
    /// streamlined and context-aware logging operations.
    /// </summary>
    [Config("command-log", "channels", "Channels for command log sources (uses server aliases for keys and discord channel IDs when it's a Discord source)")]
    public static volatile Dictionary<string, ulong> Channels = new();

    private static void OnLogAdded(ProfileInfo profile, CommandLogInstance commandLogInstance)
    {
        if (MainBotInstance.Instance == null || MainBotInstance.Instance.Client == null || !MainBotInstance.Instance.IsConnected)
            return;
        
        ulong channelId = 0;

        if (commandLogInstance.Source is CommandLogSource.Server && !Channels.TryGetValue(commandLogInstance.ServerAlias, out channelId))
            return;

        if (commandLogInstance.Source is CommandLogSource.Discord && !Channels.TryGetValue(commandLogInstance.DiscordGuildId.ToString(), out channelId))
            return;

        Task.Run(async () =>
        {
            var channel = MainBotInstance.Instance.Client.GetChannel(channelId);

            if (channel is not SocketTextChannel textChannel)
                return;
            
            var embed = new EmbedBuilder();

            embed.WithTitle("🔗 | Command Log");
            embed.WithColor(Color.Red);
            embed.WithCurrentTimestamp();

            embed.AddField("👮 | Administrátor", 
                $"**ID**: {profile.Id}\n" +
                $"**User ID**: {profile.UserId}\n" +
                $"**Discord ID**: <@{profile.DiscordId}>");

            if (commandLogInstance.Source is CommandLogSource.Server)
            {
                embed.AddField("🌐 | Server", commandLogInstance.ServerAlias);
            }
            else
            {
                embed.AddField("📖 | Kanál", $"<#{commandLogInstance.DiscordChannelId}>");
            }

            embed.AddField("📅 | Datum", commandLogInstance.UtcTime.ToLocalTime().ToVeCzechString());
            embed.AddField("⌨️ | Příkaz", commandLogInstance.Command);
            embed.AddField("📢 | Odpověď", $"```ansi\n{commandLogInstance.Response}\n```");
            
            await textChannel.SendMessageAsync(embed: embed.Build());
        }).LogTaskError(Utils.Log);
    }

    [Init]
    private static void Init()
    {
        CommandLogProperty.LogAdded += OnLogAdded;
    }
}