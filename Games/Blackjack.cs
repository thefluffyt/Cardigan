using DSharpPlus.Commands;
using System.Text;
using Microsoft.Extensions.Logging;
using Cardagin.Decks;

namespace Cardagin.Games
{
    public class Blackjack : Game
    {
        public Blackjack()
        {
            Name = "Blackjack";
            Description = "A classic casino card game where players try to get as close to 21 as possible without going over.";
            MinPlayers = 1;
            MaxPlayers = 7;
            CanHotJoin = true;
            GameDeck = new Decks.StandardDeck();
            GameType = GameType.BLACKJACK;
        }

        #region Overrides
        public override void Start(CommandContext ctx)
        {
            base.Start(ctx);
        }

        public async override Task Deal(CommandContext ctx)
        {
            ArgumentNullException.ThrowIfNull(Channel);
            ArgumentNullException.ThrowIfNull(GameDeck);
            ArgumentNullException.ThrowIfNull(DealerDeck);

            await base.Deal(ctx);

            foreach (KeyValuePair<ulong, Sessions.UserInfo> player in Players)
            {
                Sessions.UserInfo userInfo = player.Value;

                userInfo.Decks[Channel].AddCard(GameDeck.DrawCard());
                userInfo.Decks[Channel].AddCard(GameDeck.DrawCard());
            }

            DealerDeck.AddCard(GameDeck.DrawCard());
            DealerDeck.AddCard(GameDeck.DrawCard());

            await DealMessage(ctx);
            //TODO: Need to add victory message when a player gets blackjack off the bat and to exclude them from the turn round-robin
        }

        public async override Task End(CommandContext ctx)
        {
            await base.End(ctx);
        }

        #endregion

        #region Commands

        private async Task DealMessage(CommandContext ctx)
        {
            ArgumentNullException.ThrowIfNull(Channel);
            ArgumentNullException.ThrowIfNull(DealerDeck);

            StringBuilder sb = new();
            sb.AppendLine("Dealing cards...");
            foreach (ulong userID in PlayerList)
            {
                sb.AppendLine("\n" + HandMessage(userID));
            }

            sb.AppendLine($"\nDealer's visible card: {DealerDeck.Cards[0].GetShortCardName()}");

            sb.AppendLine($"\n<@{PlayerList[0]}> it is your turn; hit or stand.");

            await ctx.RespondAsync(sb.ToString());
        }

        public async Task Hit(CommandContext ctx)
        {
            StringBuilder sb = new();

            Players[ctx.User.Id].Decks[ctx.Channel].Cards.Add((StandardCard)GameDeck.DrawCard());

            sb.AppendLine($"{ctx.User.Username} you have hit.\n");

            sb.AppendLine(HandMessage(ctx.User.Id));

            bool busted = true;
            bool won = false;
            int[] vals = HandTotal(ctx.User.Id);

            for (int i = 0; i < vals.Length; i++)
            {
                if (vals[i] < 21)
                {
                    busted = false;
                } else if (vals[i] == 21) {
                    busted = false;
                    won = true;
                    sb.AppendLine("\nYou have hit 21, congrats!");
                    break;
                }
            }

            if (busted)
            {
                sb.AppendLine("\nYou have bust, you have lost this round.");
            }

            await ctx.RespondAsync(sb.ToString());

            if (busted || won)
            {
                Next();
            }
        }

        //TODO
        public async Task Split(CommandContext ctx)
        {
            await ctx.RespondAsync("This command has no functionaility at the moment please continue playing with /stand and /hit");
        }

        public async Task Stand(CommandContext ctx)
        {
            ulong userID = ctx.User.Id;
            string username = ctx.User.Username;

            Game game = Bot.ActiveGames[ctx.Channel];

            Bot.Logger.LogInformation(String.Join(", ", game.HandTotal(userID)));

           await ctx.RespondAsync($"{username} has chosen to stand on {String.Join(", ", game.HandTotal(userID))}");

            game.Next();
        }

        #endregion
    }
}
