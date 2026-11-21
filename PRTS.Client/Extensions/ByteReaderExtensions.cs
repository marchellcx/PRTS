using System.Collections.Concurrent;

using LabExtended.Core;

using NiveraAPI.IO.Serialization;

namespace PRTS.Extensions;

/// <summary>
/// Provides extension methods for reading data using a ByteReader.
/// </summary>
public static class ByteReaderExtensions
{
    /// <summary>
    /// Reads a collection of items from the specified ByteReader and returns them as a ConcurrentBag.
    /// </summary>
    /// <typeparam name="T">The type of items to read.</typeparam>
    /// <param name="reader">The ByteReader instance to read data from.</param>
    /// <param name="target">The ConcurrentBag to populate with the read items.</param>
    public static void ReadIntoConcurrentBag<T>(this ByteReader reader, ConcurrentBag<T> target)
    {
        var count = reader.ReadInt32();

        for (var x = 0; x < count; x++)
        {
            var item = reader.Read<T>();

            target.Add(item);
        }
    }

    /// <summary>
    /// Reads key-value pairs from the specified ByteReader and adds them to the provided ConcurrentDictionary.
    /// </summary>
    /// <param name="reader">The ByteReader instance to read data from.</param>
    /// <param name="target">The ConcurrentDictionary to populate with the read key-value pairs.</param>
    /// <typeparam name="TKey">The type of the keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of the values in the dictionary.</typeparam>
    public static void ReadIntoConcurrentDictionary<TKey, TValue>(this ByteReader reader,
        ConcurrentDictionary<TKey, TValue> target)
    {
        target.Clear();
        
        var count = reader.ReadInt32();

        for (var x = 0; x < count; x++)
        {
            try
            {
                var key = reader.Read<TKey>();
                var value = reader.Read<TValue>();

                if (key == null)
                {
                    ApiLog.Warn($"Encountered a null key at index {x}/{count}");
                    continue;
                }

                target.TryAdd(key, value!);
            }
            catch (Exception ex)
            {
                ApiLog.Error($"Failed to read key-value pair at index {x}/{count}:\n{ex}");
            }
        }
    }
}