using DSharpPlus.Commands;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cardagin.Games.Commands
{
    [Command("bj")]
    public class BlackjackCommands
    {
        [Command("stand")]
        public async Task Stand(CommandContext ctx)
        {
            if (Game.IsInGame(ctx, GameType.BLACKJACK))
            {
                Blackjack game = (Blackjack)Bot.ActiveGames[ctx.Channel];

                await game.Stand(ctx);
            }
        }

        [Command("hit")]
        public async Task Hit(CommandContext ctx)
        {
            if (Game.IsInGame(ctx, GameType.BLACKJACK))
            {
                Blackjack game = (Blackjack)Bot.ActiveGames[ctx.Channel];

                await game.Hit(ctx);
            }
        }
        /* TODO: REWRITE CODE SO THAT SPLIT WORKS
         * Requires player to have multiple decks and for hit and stand (and split if they draw another double) to work through them sequentially
        [Command("split")]
        public async Task Split(CommandContext ctx)
        {
            if (Game.IsInGame(ctx, GameType.BLACKJACK))
            {
                Blackjack game = (Blackjack)Bot.ActiveGames[ctx.Channel];

                await game.Split(ctx);
            }
        }*/
    }
}
