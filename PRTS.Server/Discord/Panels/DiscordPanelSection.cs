using Discord;

namespace PRTS.Discord.Panels;

public class DiscordPanelSection
{
    public volatile EmbedBuilder Page = new();

    public volatile ButtonBuilder Button = new();

    public volatile ComponentBuilderV2 Components = new();
}