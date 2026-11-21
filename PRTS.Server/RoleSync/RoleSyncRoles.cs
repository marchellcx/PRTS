using NiveraAPI;
using NiveraAPI.Extensions;

using NiveraAPI.IO.Storage;
using NiveraAPI.Logs;

using PRTS.Database.Attributes;
using PRTS.Database.Serializers;
using PRTS.Discord;

namespace PRTS.RoleSync;

/// <summary>
/// Provides a set of static methods to manage role synchronization for a specific Discord server.
/// This includes adding, removing, clearing, and retrieving roles associated with Discord users.
/// </summary>
public static class RoleSyncRoles
{
    /// <summary>
    /// Represents a structure containing information about a synchronized role in a role synchronization system.
    /// This includes role identification, associated group name, and the applicable servers where the role is valid.
    /// </summary>
    public class RoleSyncInfo
    {
        /// <summary>
        /// Represents the unique identifier for a role in the role synchronization system.
        /// </summary>
        public ulong RoleId;

        /// <summary>
        /// Represents the name of a group associated with a role in the role synchronization system.
        /// </summary>
        public volatile string GroupName = string.Empty;

        /// <summary>
        /// Specifies the list of server aliases where a role is applicable within the role synchronization system.
        /// An empty array indicates the role is applicable to all servers.
        /// </summary>
        public volatile string[] ApplicableServers = [];
    }
    
    private static volatile LogSink log;
    
    /// <summary>
    /// The directory containing role storage information.
    /// </summary>
    [DbStorage("role-sync", typeof(ByteReaderWriterSerializer<RoleSyncInfo>))]
    public static volatile StorageDirectory Roles;

    /// <summary>
    /// Attempts to clear all roles from the local role storage.
    /// </summary>
    /// <returns>A boolean value indicating whether the roles were successfully cleared. Returns false if the role storage is uninitialized.</returns>
    public static bool TryClearRoles()
    {
        if (Roles == null)
            return false;
        
        Roles.ClearValues(true);
        return true;
    }

    /// <summary>
    /// Attempts to remove a specified role from a Discord user's local role configuration, if it exists.
    /// </summary>
    /// <param name="discordId">The unique identifier of the Discord user whose role is being removed.</param>
    /// <returns>A boolean value indicating whether the role was successfully removed. Returns false if the role does not exist, the role storage is uninitialized, or if an error occurred.</returns>
    public static bool TryRemoveRole(ulong discordId)
    {
        log.Info($"Removing role &1{discordId}&r");
        
        if (Roles == null)
        {
            log.Warn("Role storage is not initialized!");
            return false;
        }

        return Roles.RemoveStorageValue(discordId.ToString());
    }

    /// <summary>
    /// Attempts to add a specified role to a Discord user if the role does not already exist in their local role configuration.
    /// </summary>
    /// <param name="discordId">The unique identifier of the Discord user to whom the role is being added.</param>
    /// <param name="roleName">The name of the role to be added to the user.</param>
    /// <returns>A boolean value indicating whether the role was successfully added. Returns false if the role already exists or if an error occurred.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="roleName"/> is null or empty.</exception>
    public static bool TryAddRole(ulong discordId, string roleName, string[]? applicableServers)
    {
        if (string.IsNullOrEmpty(roleName))
            throw new ArgumentNullException(nameof(roleName));

        log.Info($"Adding role &1{roleName}&r for ID &1{discordId}&r");

        if (Roles == null)
        {
            log.Warn("Role storage is not initialized!");
            return false;
        }

        if (Roles.TryGetStorageValue<RoleSyncInfo>(discordId.ToString(), out var syncInfo))
        {
            if (syncInfo.Value.GroupName == roleName && syncInfo.Value.ApplicableServers.SequenceEqual(applicableServers))
            {
                log.Warn($"Role &1{roleName}&r already exists for ID &1{discordId}&r");
                return false;
            }
            
            syncInfo.Value.RoleId = discordId;
            syncInfo.Value.GroupName = roleName;
            syncInfo.Value.ApplicableServers = applicableServers ?? [];

            syncInfo.IsDirty = true;
            return true;
        }

        var roleInfo = new RoleSyncInfo();

        roleInfo.RoleId = discordId;
        roleInfo.GroupName = roleName;
        roleInfo.ApplicableServers = applicableServers ?? [];

        Roles.AddStorageValue(discordId.ToString(), () => roleInfo);
        
        log.Info($"Added role &1{roleName}&r for ID &1{discordId}&r");
        return true;  
    }

    /// <summary>
    /// Retrieves a list of roles associated with the specified role IDs and user ID.
    /// </summary>
    /// <param name="serverAlias">The server alias to filter roles by.</param>
    /// <param name="roleIds">A list of role IDs to retrieve roles for. Cannot be null.</param>
    /// <param name="userId">The user ID whose roles should also be included in the result.</param>
    /// <returns>An array of role names associated with the specified role IDs and user ID.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="roleIds"/> parameter is null.</exception>
    public static string[] GetRoles(string serverAlias, List<ulong> roleIds, ulong userId)
    {
        if (roleIds == null)
            throw new ArgumentNullException(nameof(roleIds));

        var userRoles = new List<string>();

        foreach (var roleId in roleIds)
        {
            if (Roles.TryGetStorageValue<RoleSyncInfo>(roleId.ToString(), out var syncedRoles)
                && syncedRoles.Value != null 
                && !string.IsNullOrWhiteSpace(syncedRoles.Value.GroupName)
                && (syncedRoles.Value.ApplicableServers.Length == 0 || syncedRoles.Value.ApplicableServers.Contains(serverAlias)))
            {
                userRoles.AddUnique(syncedRoles.Value.GroupName);
            }
        }

        if (Roles.TryGetStorageValue<RoleSyncInfo>(userId.ToString(), out var localRoles)
            && !string.IsNullOrWhiteSpace(localRoles.Value.GroupName)
            && (localRoles.Value.ApplicableServers.Length == 0 || localRoles.Value.ApplicableServers.Contains(serverAlias)))
        {
            userRoles.AddUnique(localRoles.Value.GroupName);
        }
        
        return userRoles.ToArray();  
    }
    
    /// <summary>
    /// Retrieves a list of roles associated with a specific Discord user by synchronizing
    /// their roles with the locally stored role configurations.
    /// </summary>
    /// <param name="serverAlias">The alias of the server for which the roles are being retrieved.</param>
    /// <param name="discordId">The unique identifier of the Discord user whose roles are being retrieved.</param>
    /// <returns>An array of role names associated with the user, or an empty array if no roles are found.</returns>
    public static async Task<string[]> GetRoles(string serverAlias, ulong discordId)
    {
        if (Roles == null)
            return Array.Empty<string>();
        
        var discordRoles = await DiscordBot.TryGetRoleIds(0, discordId);

        if (discordRoles == null)
            return Array.Empty<string>();

        return GetRoles(serverAlias, discordRoles, discordId);
    }
    
    private static void StorageInit_Roles()
    {
        log = LogManager.GetSource("RoleSync", "Module");
        log.Info($"Storage loaded: {Roles.ValueCount} role(s)!");
    }
}