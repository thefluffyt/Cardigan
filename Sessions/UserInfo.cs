using Cardagin.Decks;
using DSharpPlus.Commands;
using DSharpPlus.Entities;

namespace Cardagin.Sessions
{
    public class UserInfo
    {
        public DiscordUser User { get; set; }
        public Dictionary<DiscordChannel, Deck> Decks = [];

        public UserInfo(CommandContext ctx)
        {
            User = ctx.User;
            Decks.Add(ctx.Channel, new EmptyDeck());
        }
    }
}
