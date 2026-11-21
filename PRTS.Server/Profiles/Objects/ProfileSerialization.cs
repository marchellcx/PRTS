using NiveraAPI.IO.Serialization;
using NiveraAPI.Pooling;

using PRTS.Extensions;

namespace PRTS.Profiles.Objects;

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

        try { session.Id = reader.ReadString(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) ID!:\n{ex}"); }
        try { session.Started = reader.ReadDate(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Started!:\n{ex}"); }
        try { session.Ended = reader.ReadDate(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Ended!:\n{ex}"); }
        
        try { reader.ReadIntoConcurrentBag(session.Rewards); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Rewards!:\n{ex}"); }
            
        try { session.Server = reader.ReadString(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize session (Total={reader.Count}; Position={reader.Position}) Server!:\n{ex}"); }
        return session;
    }

    /// <summary>
    /// Serializes the provided session data into the given byte writer.
    /// </summary>
    /// <param name="writer">
    /// An instance of <c>ByteWriter</c> used to write the serialized session data.
    /// </param>
    /// <param name="session">
    /// The <c>ProfileSession</c> object containing the session data to be serialized.
    /// </param>
    /// <returns>
    /// The same <c>ProfileSession</c> object that was serialized.
    /// </returns>
    [Serializer]
    public static void SerializeSession(ByteWriter writer, ProfileSession session)
    {
        writer.WriteString(session.Id);
        writer.WriteDate(session.Started);
        writer.WriteDate(session.Ended);   
        writer.WriteConcurrentBag(session.Rewards);    
        writer.WriteString(session.Server);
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

        try { profile.Id = reader.ReadString(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile (Total={reader.Count}; Position={reader.Position}) ID!:\n{ex}"); return null; }
        try { profile.UserId = reader.ReadString(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id}&r (Total={reader.Count}; Position={reader.Position}) UserId!:\n{ex}"); return null; }
        try { profile.DiscordId = reader.ReadUInt64(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) DiscordId!:\n{ex}"); return null; }
        try { profile.CreatedAt = reader.ReadDate(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) CreatedAt!:\n{ex}"); return null; }
        try { profile.ModifiedAt = reader.ReadDate(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) ModifiedAt!:\n{ex}"); return null; }
        try { profile.LastLogin = reader.ReadDate(); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) LastLogin!:\n{ex}"); return null; }

        try { reader.ReadIntoConcurrentDictionary(profile.Sessions); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) Sessions!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.Nicknames); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) Nicknames!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.Addresses); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) Addresses!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.CustomData); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) CustomData!:\n{ex}"); return null; }
        try { reader.ReadIntoConcurrentDictionary(profile.PropertyValues); } catch (Exception ex) { Utils.Error("ProfileIO", $"Failed to deserialize profile &1{profile.Id} / {profile.UserId}&r (Total={reader.Count}; Position={reader.Position}) PropertyValues!:\n{ex}"); return null; }

        return profile;
    }

    /// <summary>
    /// Serializes the given profile into the provided byte writer.
    /// </summary>
    /// <param name="writer">
    /// An instance of <c>ByteWriter</c> where the profile data will be written.
    /// </param>
    /// <param name="profile">
    /// A <c>ProfileInfo</c> object that contains the data to be serialized.
    /// </param>
    /// <param name="includeProperties">
    /// A boolean value indicating whether to include the profile's properties in the serialization.
    /// </param>
    /// <param name="includeSessions">A boolean value indicating whether to include profile sessions.</param>
    public static void SerializeProfile(ByteWriter writer, ProfileInfo profile)
    {
        writer.WriteString(profile.Id);
        writer.WriteString(profile.UserId);
        writer.WriteUInt64(profile.DiscordId);

        writer.WriteDate(profile.CreatedAt);
        writer.WriteDate(profile.ModifiedAt);
        writer.WriteDate(profile.LastLogin);

        writer.WriteConcurrentDictionary(profile.Sessions);
        writer.WriteConcurrentDictionary(profile.Nicknames);
        writer.WriteConcurrentDictionary(profile.Addresses);
        writer.WriteConcurrentDictionary(profile.CustomData);

        foreach (var kvp in profile.Properties)
        {
            if (!profile.PropertyValues.ContainsKey(kvp.Key) || kvp.Value.isDirty)
            {
                try
                {
                    using (var propertyWriter = ObjectPool<ByteWriter>.Shared.Rent())
                    {
                        propertyWriter.WriteString(kvp.Value.GetType().AssemblyQualifiedName!);

                        kvp.Value.Write(propertyWriter);

                        profile.PropertyValues[kvp.Key] = propertyWriter.ToArray();
                    }
                }
                catch (Exception ex)
                {
                    Utils.Error("ProfileIO", $"Error while saving profile property &3{kvp.Key}&r:\n{ex}");

                    profile.PropertyValues.TryRemove(kvp.Key, out _);
                }
            }
        }

        writer.WriteConcurrentDictionary(profile.PropertyValues);
    }
}