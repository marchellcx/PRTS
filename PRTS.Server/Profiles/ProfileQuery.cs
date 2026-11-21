using System.Net;
using System.Text.RegularExpressions;

using Discord;
using Discord.WebSocket;

using NiveraAPI.IO.Storage;

using PRTS.Discord;
using PRTS.Profiles.Objects;

namespace PRTS.Profiles;

/// <summary>
/// Provides methods for creating and managing modals related to profile selection
/// and querying operations in a system that utilizes Discord interactions.
/// </summary>
public static class ProfileQuery
{
    /// <summary>
    /// Creates a selection modal that allows the user to choose from a list of profiles.
    /// Populates the modal with profile options based on provided profile data, which includes
    /// user identification and additional metadata for selection display.
    /// </summary>
    /// <param name="profiles">
    /// A list of StorageValue objects containing ProfileInfo instances to be included in the selection modal.
    /// Each profile is used to generate an option in the selection dropdown menu based on its user and discord identifiers.
    /// </param>
    /// <returns>
    /// A Modal object configured with a select menu for profile selection, including metadata for each profile.
    /// </returns>
    public static Modal CreateSelectionModal(List<StorageValue<ProfileInfo>> profiles)
    {
        var list = new SelectMenuBuilder();
        var first = true;

        list.WithCustomId("ProfileList");
        
        list.WithMaxValues(1);
        list.WithMinValues(1);
        
        foreach (var profile in profiles)
        {
            if (!string.IsNullOrWhiteSpace(profile.Value.UserId))
            {
                list.AddOption(profile.Value.Id, $"{profile.Value.UserId} ({profile.Value.GetNickname()})", profile.Value.Id, null, first);
            }
            else if (profile.Value.DiscordId != 0)
            {
                list.AddOption(profile.Value.Id, $"{profile.Value.UserId} ({profile.Value.DiscordId})", profile.Value.Id, null, first);
            }

            first = false;
        }

        var builder = new ModalBuilder();
        
        builder.AddSelectMenu("Vyber profil", list);

        builder.WithCustomId("ProfileSelection");
        builder.WithTitle("Výběr profilu");

        return builder.Build();
    }

    /// <summary>
    /// Creates a query modal that allows the user to input various filters for searching profiles.
    /// Includes fields for profile ID, Steam ID, Discord ID, nickname (with regex support), and IP address.
    /// </summary>
    /// <returns>
    /// A Modal object configured with multiple text input fields for filtering profiles by different criteria.
    /// </returns>
    public static Modal CreateQueryModal()
    {
        var builder = new ModalBuilder();
        
        builder.AddTextInput("ID", "ProfileId", placeholder: "Zadej ID profilu ..", description: "Zadej ID profilu, který chceš vyhledat.", required: false);
        builder.AddTextInput("Steam ID", "UserId", placeholder: "Zadej Steam ID hráče ..", description: "Zadej ID hráče, který chceš vyhledat.", required: false);
        builder.AddTextInput("Discord ID", "DiscordId", placeholder: "Zadej Discord ID hráče ..", description: "Zadej Discord ID hráče, který chceš vyhledat.", required: false);
        builder.AddTextInput("Nickname", "Nickname", placeholder: "Zadej Nickname hráče ..", description: "Zadej Nickname hráče, který chceš vyhledat (toto pole podporuje regex).", required: false);
        builder.AddTextInput("IP", "Ip", placeholder: "Zadej IP adresu hráče ..", description: "Zadej IP adresu hráče, který chceš vyhledat.", required: false);

        builder.WithCustomId("ProfileQuery");
        builder.WithTitle("Vyhledávání profilu");
        
        return builder.Build();
    }

    /// <summary>
    /// Selects a profile from a list of provided profiles based on user interaction with a Discord modal.
    /// Evaluates the user's selection from the modal's response and matches it against the provided profiles.
    /// Returns the first profile that matches the user's selection or null if no valid selection is made.
    /// </summary>
    /// <param name="profiles">
    /// A list of StorageValue objects containing ProfileInfo instances to evaluate. Each profile corresponds to an available option for user selection.
    /// </param>
    /// <param name="response">
    /// The SocketModal representing the interactive response from the user. This contains the selection made by the user.
    /// </param>
    /// <returns>
    /// The selected StorageValue containing ProfileInfo if a valid match is found; otherwise, returns null.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the profiles list is null, indicating that the selection process cannot proceed.
    /// </exception>
    public static StorageValue<ProfileInfo>? SelectProfile(List<StorageValue<ProfileInfo>> profiles, SocketModal response)
    {
        if (profiles == null)
            throw new ArgumentNullException(nameof(profiles), "Profiles list cannot be null.");

        if (profiles.Count < 1)
            return null;

        if (profiles.Count == 1)
            return profiles[0];

        if (!response.TryGetComponent("ProfileList", out var profileListComponent))
            return null;

        var selectedProfiles = profiles.Where(p => profileListComponent.Values.Contains(p.Value.Id));
        return selectedProfiles.FirstOrDefault();
    }

    /// <summary>
    /// Processes the response from a modal and extracts multiple matching profiles based on components provided in the modal.
    /// Filters the profiles by comparing the input values from the modal components (such as ProfileId, UserId, DiscordId, Nickname, and IP)
    /// against stored profile data.
    /// </summary>
    /// <param name="response">
    /// An instance of SocketModal containing the response data submitted by the user. The response
    /// includes components that define criteria to filter the profiles, such as identifiers, nickname, or IP address.
    /// </param>
    /// <returns>
    /// A list of StorageValue objects containing ProfileInfo instances that match the filtering criteria
    /// extracted from the modal response, or an empty list if no profiles match.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the provided response is null.
    /// </exception>
    public static List<StorageValue<ProfileInfo>?> HandleModalResponseMultiple(SocketModal response)
    {
        if (response == null)
            throw new ArgumentNullException(nameof(response));

        string? ip = null;
        string? userId = null;
        string? profileId = null;
        string? nickname = null;

        ulong discordId = 0;

        if (response.TryGetComponent("ProfileId", out var profileIdComponent) && !string.IsNullOrWhiteSpace(profileIdComponent.Value))
            profileId = profileIdComponent.Value;
        
        if (response.TryGetComponent("UserId", out var userIdComponent) && !string.IsNullOrWhiteSpace(userIdComponent.Value))
            userId = userIdComponent.Value;
        
        if (response.TryGetComponent("DiscordId", out var discordIdComponent) && !string.IsNullOrWhiteSpace(discordIdComponent.Value) && ulong.TryParse(discordIdComponent.Value, out var parsedDiscordId))
            discordId = parsedDiscordId;
        
        if (response.TryGetComponent("Nickname", out var nicknameComponent) && !string.IsNullOrWhiteSpace(nicknameComponent.Value))
            nickname = nicknameComponent.Value;
        
        if (response.TryGetComponent("Ip", out var ipComponent) && !string.IsNullOrWhiteSpace(ipComponent.Value) && IPAddress.TryParse(ipComponent.Value, out _))
            ip = ipComponent.Value;

        if (ip == null && userId == null && profileId == null && nickname == null && discordId == 0)
            return new();

        return ProfileManager.Profiles.Values.Where(kvp =>
        {
            if (kvp.Value is not StorageValue<ProfileInfo> storageValue)
                return false;

            if (profileId != null && profileId == storageValue.Value.Id)
                return true;

            if (userId != null && userId == storageValue.Value.UserId)
                return true;

            if (nickname != null && storageValue.Value.Nicknames.Any(nickKvp => string.Equals(nickKvp.Key, nickname, StringComparison.InvariantCultureIgnoreCase) || Regex.IsMatch(nickKvp.Key, nickname)))
                return true;

            if (ip != null && storageValue.Value.Addresses.ContainsKey(ip))
                return true;

            return false;
        }).Select(kvp => kvp.Value as StorageValue<ProfileInfo>)
            .ToList();
    }

    /// <summary>
    /// Evaluates a modal response to identify a single profile that matches the criteria
    /// provided through the modal's input components. If no valid criteria are specified,
    /// the method returns null.
    /// </summary>
    /// <param name="response">
    /// The SocketModal response containing input components and values used to identify a
    /// specific profile.
    /// </param>
    /// <returns>
    /// A StorageValue object containing the ProfileInfo that matches the input criteria,
    /// or null if no matching profile is found.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the response parameter is null.
    /// </exception>
    public static StorageValue<ProfileInfo>? HandleModalResponseSingle(SocketModal response)
    {
        if (response == null)
            throw new ArgumentNullException(nameof(response));

        string? ip = null;
        string? userId = null;
        string? profileId = null;
        string? nickname = null;

        ulong discordId = 0;

        if (response.TryGetComponent("ProfileId", out var profileIdComponent) && !string.IsNullOrWhiteSpace(profileIdComponent.Value))
            profileId = profileIdComponent.Value;
        
        if (response.TryGetComponent("UserId", out var userIdComponent) && !string.IsNullOrWhiteSpace(userIdComponent.Value))
            userId = userIdComponent.Value;
        
        if (response.TryGetComponent("DiscordId", out var discordIdComponent) && !string.IsNullOrWhiteSpace(discordIdComponent.Value) && ulong.TryParse(discordIdComponent.Value, out var parsedDiscordId))
            discordId = parsedDiscordId;
        
        if (response.TryGetComponent("Nickname", out var nicknameComponent) && !string.IsNullOrWhiteSpace(nicknameComponent.Value))
            nickname = nicknameComponent.Value;
        
        if (response.TryGetComponent("Ip", out var ipComponent) && !string.IsNullOrWhiteSpace(ipComponent.Value) && IPAddress.TryParse(ipComponent.Value, out _))
            ip = ipComponent.Value;

        if (ip == null && userId == null && profileId == null && nickname == null && discordId == 0)
            return null;

        return ProfileManager.Profiles.Values.FirstOrDefault(kvp =>
        {
            if (kvp.Value is not StorageValue<ProfileInfo> storageValue)
                return false;

            if (profileId != null && profileId == storageValue.Value.Id)
                return true;

            if (userId != null && userId == storageValue.Value.UserId)
                return true;

            if (nickname != null && storageValue.Value.Nicknames.Any(nickKvp => string.Equals(nickKvp.Key, nickname, StringComparison.InvariantCultureIgnoreCase) || Regex.IsMatch(nickKvp.Key, nickname)))
                return true;

            if (ip != null && storageValue.Value.Addresses.ContainsKey(ip))
                return true;

            return false;
        }).Value as StorageValue<ProfileInfo>;
    }
}