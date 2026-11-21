using System.Collections.Concurrent;

using Discord;

namespace PRTS.Discord.Panels;

/// <summary>
/// Represents a Discord panel that manages and organizes individual sections.
/// Each section is identified by a button's custom ID and enables dynamic
/// interaction within a Discord bot interface.
/// </summary>
public class DiscordPanel : DiscordPanelSection
{
    public DiscordPanel()
    {
        Button = new();

        Button.WithLabel("Hlavní stránka");
        Button.WithStyle(ButtonStyle.Primary);
        
        Button.WithCustomId("PanelMain");
    }
    
    /// <summary>
    /// A thread-safe collection of sections associated with the Discord panel.
    /// Each section is represented by a key-value pair where the key is the custom ID of the button
    /// and the value is the corresponding <see cref="DiscordPanelSection"/>.
    /// </summary>
    public volatile ConcurrentDictionary<string, DiscordPanelSection> Sections = new();

    /// <summary>
    /// Adds the specified section to the current Discord panel's section collection.
    /// </summary>
    /// <param name="section">The <see cref="DiscordPanelSection"/> to be added. Must have a valid button with a custom ID.</param>
    /// <returns>The current instance of <see cref="DiscordPanel"/> to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="section"/> is null.</exception>
    /// <exception cref="Exception">Thrown if the <paramref name="section"/> does not have a button with a valid custom ID.</exception>
    public DiscordPanel WithSection(DiscordPanelSection section)
    {
        if (section == null)
            throw new ArgumentNullException(nameof(section));

        if (string.IsNullOrWhiteSpace(section.Button.CustomId))
            throw new Exception($"Section's button must have a valid custom ID!");

        var buttons = section.Components.Components.Where(x => x is ButtonBuilder).ToList();
        
        section.Components.Components.RemoveAll(x => x is ButtonBuilder);
        
        section.Components.Components.Add(Button);
        section.Components.Components.AddRange(buttons);
        
        Sections.TryAdd(section.Button.CustomId, section);
        return this;
    }
}