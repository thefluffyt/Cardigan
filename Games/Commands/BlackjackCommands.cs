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
            ulong userID = ctx.User.Id;
            string username = ctx.User.Username;

            Game game = Bot.ActiveGames[ctx.Channel];

            await ctx.RespondAsync($"{username} has chosen to stand on {Game.HandTotal(game, userID)}");

            game.Next();
        }

        [Command("hit")]
        public async Task Hit(CommandContext ctx)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"{ctx.User.Username} you have hit here is your new hand:");
            //Display hand
            //Display whether they have bust

            await ctx.RespondAsync("");
        }
    }
}
