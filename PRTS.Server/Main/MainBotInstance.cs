using Discord;
using Discord.WebSocket;
using NiveraAPI.IO.Configs;
using NiveraAPI.Utilities;

using PRTS.Discord;
using PRTS.Profiles;
using PRTS.Punishments;
using PRTS.RoleSync;
using PRTS.ScpSl;
using PRTS.ScpSl.Modules.Profiles;
using PRTS.ScpSl.Modules.Reports;

namespace PRTS.Main;

/// <summary>
/// Represents the main bot instance that extends the functionality of a Discord bot.
/// Handles operations such as managing roles and interacting with the primary guild.
/// This singleton class functions as the centralized entry point for bot-related operations within the PRTS system.
/// </summary>
public class MainBotInstance : DiscordBot
{
    /// <summary>
    /// Represents the animated loading emote string for the bot.
    /// Used to display a loading animation or icon during operations requiring wait states.
    /// Configurable via the "discord" configuration file under the key "loading-emote".
    /// </summary>
    [Config("discord", "loading-emote", "Sets the animated loading emote string for the bot.")]
    public static volatile string LoadingEmote = string.Empty;
    
    /// <summary>
    /// Gets the singleton instance of the MainBotInstance.
    /// </summary>
    public static volatile MainBotInstance Instance;

    /// <summary>
    /// Event triggered when the bot is ready and fully initialized.
    /// </summary>
    public static event Action? Ready;
    
    internal MainBotInstance(ulong? primaryGuildId = null) : base("main", primaryGuildId)
    {
        if (Instance != null)
            throw new InvalidOperationException("An instance of MainBotInstance already exists.");

        Instance = this;
    }

    /// <summary>
    /// Executes actions when the bot is disconnected from Discord.
    /// </summary>
    public override void OnDisconnected()
    {
        base.OnDisconnected();
        
        Client.ButtonExecuted -= _OnButtonExecuted;
        Client.GuildMemberUpdated -= _OnUserUpdated;
    }

    /// <summary>
    /// Executes actions when the bot successfully connects to the primary guild.
    /// </summary>
    public override void OnPrimaryGuildReached()
    {
        base.OnPrimaryGuildReached();
        
        Client.ButtonExecuted += _OnButtonExecuted;
        Client.GuildMemberUpdated += _OnUserUpdated;

        Status = UserStatus.Idle;
        
        ActivityText = "Primitive Rhodes Island Terminal Service";
        
        RegisterCommands<MainCommands>();

        Ready?.Invoke();
    }

    private Task _OnUserUpdated(Cacheable<SocketGuildUser, ulong> prevUser, SocketGuildUser currUser)
    {
        if (!prevUser.HasValue)
            return Task.CompletedTask;

        if (!ProfileManager.TryGetProfileByDiscordId(currUser.Id, out var profile) || string.IsNullOrWhiteSpace(profile.Value.UserId))
            return Task.CompletedTask;

        ScpSlManager.BroadcastEntities<ProfileModule>(profileModule =>
        {
            var prevRoles = RoleSyncRoles.GetRoles(profileModule.Server.ServerAlias, prevUser.Value.Roles.Select(r => r.Id).ToList(), prevUser.Id);
            var currRoles = RoleSyncRoles.GetRoles(profileModule.Server.ServerAlias, currUser.Roles.Select(r => r.Id).ToList(), currUser.Id);
            
            if (!prevRoles.SequenceEqual(currRoles))
                profileModule.CallRpcSetRoles(profile.Value.UserId, currRoles);
        });

        return Task.CompletedTask;
    }

    private Task _OnButtonExecuted(SocketMessageComponent component)
    {
        ThreadHelper.RunOnMainThread(() =>
        {
            ScpSlMonitor.OnButton(component);
            ReportModule.OnButtonExecuted(component);    
            PunishmentManager.OnButtonExecuted(component);
        });
        
        return Task.CompletedTask;
    }
}