using LabExtended.Core;

using NiveraAPI.IO.Serialization;

using PRTS.Client.Profiles.Sessions;
using PRTS.Extensions;

namespace PRTS.Client.Profiles.Objects;

/// <summary>
/// Provides methods for serializing and deserializing profile data.
/// </summary>
public static class ProfileSerialization
{
    /// <summary>
    /// Deserializes a session from the provided byte reader.
    /// </summary>
    /// <param name="reader">
    /// An instance of <c>ByteReader</c> containing the serialized session data.
    /// </param>
    /// <returns>
    /// A <c>ProfileSession</c> object populated with the deserialized session data.
    /// </returns>
    [Serializer]
    public static ProfileSession DeserializeSession(ByteReader reader)
    {
        var session = new ProfileSession();

        try { session.Id = reader.ReadString(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) ID!:\n{ex}"); }
        try { session.Started = reader.ReadDate(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Started!:\n{ex}"); }
        try { session.Ended = reader.ReadDate(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Ended!:\n{ex}"); }

        try { reader.ReadIntoConcurrentBag(session.Rewards); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Rewards!:\n{ex}"); }

        try { session.Server = reader.ReadString(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Server!:\n{ex}"); }
        return session;
    }

    /// <summary>
    /// Deserializes a profile from the provided byte reader.
    /// </summary>
    /// <param name="reader">
    /// An instance of <c>ByteReader</c> containing the serialized profile data.
    /// </param>
    /// <returns>
    /// A <c>ProfileInfo</c> object populated with the deserialized data.
    /// </returns>
    public static ProfileInfo? DeserializeProfile(ByteReader reader)
    {
        var profile = new ProfileInfo();

        try { profile.Id = reader.ReadString(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile (Total={reader.Count}; Position={reader.Position}) ID!:\n{ex}"); return null; }
        try { profile.UserId = reader.ReadString(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id}&r (Total={reader.Count}; Position={reader.Position}) UserId!:\n{ex}"); return null; }
        try { profile.DiscordId = reader.ReadUInt64(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) DiscordId!:\n{ex}"); return null; }
        try { profile.CreatedAt = reader.ReadDate(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) CreatedAt!:\n{ex}"); return null; }
        try { profile.ModifiedAt = reader.ReadDate(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) ModifiedAt!:\n{ex}"); return null; }
        try { profile.LastLogin = reader.ReadDate(); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) LastLogin!:\n{ex}"); return null; }

        try { reader.ReadIntoConcurrentDictionary(profile.Sessions); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) Sessions!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.Nicknames); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) Nicknames!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.Addresses); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) Addresses!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.CustomData); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) CustomData!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.PropertyValues); } catch (Exception ex) { ApiLog.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) PropertyValues!:\n{ex}"); return null; }

        return profile;
    }
}