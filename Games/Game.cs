using DSharpPlus.Entities;
using DSharpPlus.Commands;
using Cardagin.Decks;
using Microsoft.Extensions.Logging;
using System.Collections.Immutable;
using System.Text;

namespace Cardagin.Games
{
    public abstract class Game
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int MaxPlayers { get; set; }
        public int MinPlayers { get; set; }
        public bool CanHotJoin { get; set; }
        public bool InProgress { get; set; } = false;
        public int CurrentPlayer = 0;
        public ulong[] PlayerList { get; set; } = [];
        public GameType GameType { get; set; }
        public GameState GameState { get; set; } = GameState.INIT;
        public Dictionary<ulong, Sessions.UserInfo> Players { get; set; } = [];
        public Decks.Deck GameDeck { get; set; } = new EmptyDeck();
        public Decks.Deck DealerDeck { get; set; } = new EmptyDeck();
        public DiscordChannel? Channel { get; set; }
        
        #region Commands
        public virtual void Start(CommandContext ctx)
        {
            DiscordChannel channel = ctx.Channel;
            Bot.Logger.LogDebug($"{Name} started in {channel.Id}");
            Channel = channel;
            Bot.ActiveGames.Add(channel, this);
        }

        public async virtual Task End(CommandContext ctx)
        {
            ArgumentNullException.ThrowIfNull(Channel);

            InProgress = false;
            Bot.ActiveGames.Remove(Channel);
            Bot.Logger.LogDebug($"{Name} ended in {Channel.Id}");

            await ctx.RespondAsync($"The current game of {Name} has been ended.");
        }

        public async virtual Task Join(CommandContext ctx, bool autoJoin = false)
        {
            Game game = Bot.ActiveGames[ctx.Channel];
            if (Players.Count >= MaxPlayers)
            {
                await ctx.RespondAsync($"Sorry {ctx.User.Mention}, the game is already full.");
                return;
            }

            if (Players.ContainsKey(ctx.User.Id))
            {
                await ctx.RespondAsync($"{ctx.User.Mention}, you have already joined the game.");
                return;
            }

            Players.Add(ctx.User.Id, new Sessions.UserInfo(ctx));
            Bot.Logger.LogInformation($"{ctx.User.Id} joined {Name} in {ctx.Channel}");
            if (autoJoin)
            {
                await ctx.FollowupAsync($"{ctx.User.Mention} has joined the game! {MaxPlayers - Players.Count} slot{(MaxPlayers - Players.Count == 1 ? "" : "s")} left. {(MaxPlayers - Players.Count <= 0 ? " The game is now full no more players can join!" : "")} {(Players.Count - MinPlayers >= 0 ? "The game has the minimum required players and can now begin!" : "")}");
            } else {
                await ctx.RespondAsync($"{ctx.User.Mention} has joined the game! {MaxPlayers - Players.Count} slot{(MaxPlayers - Players.Count == 1 ? "" : "s")} left. {(MaxPlayers - Players.Count <= 0 ? " The game is now full no more players can join!" : "")} {(Players.Count - MinPlayers >= 0 ? "The game has the minimum required players and can now begin!" : "")}");
            }
        }

        public async virtual Task Leave(CommandContext ctx)
        {
            Game game = Bot.ActiveGames[ctx.Channel];
            Bot.Logger.LogDebug($"{ctx.User.Id} left {Name} in {ctx.Channel}");
            if (Players.ContainsKey(ctx.User.Id))
            {
                Players.Remove(ctx.User.Id);
                Bot.Logger.LogInformation($"{ctx.User.Id} left {Name} in {ctx.Channel}");
                await ctx.RespondAsync($"{ctx.User.Mention} has left the game. {Players.Count} player{(Players.Count == 1 ? "" : "s")} remaining.");
                return;
            }

            await ctx.RespondAsync($"{ctx.User.Mention}, you are not part of the current game.");
        }

        public async virtual Task Deal(CommandContext ctx)
        {
            InProgress = true;
            if (Bot.ActiveGames[ctx.Channel].Players.Count < Bot.ActiveGames[ctx.Channel].MinPlayers)
            {
                Bot.Logger.LogWarning($"Too few players for {Name} in {ctx.Channel.Id} to deal");
                await ctx.RespondAsync("Cannot deal cards as there are not enough players in the game.");
                return;
            }
            else if (Bot.ActiveGames[ctx.Channel].Players.Count > Bot.ActiveGames[ctx.Channel].MaxPlayers)
            {
                Bot.Logger.LogWarning($"Too many players for {Name} in {ctx.Channel.Id} to deal");
                await ctx.RespondAsync("Cannot deal cards as there are too many players in the game.");
                return;
            }

            GameDeck.Shuffle();

            PlayerList = [.. Players.Keys.Shuffle()];

            Bot.Logger.LogInformation($"Initial cards dealt for {Name} in {ctx.Channel.Id}");
        }

        public async virtual Task ShowHand(CommandContext ctx, bool hidden)
        {
            var response = hidden ? new DiscordInteractionResponseBuilder().AsEphemeral() : new DiscordInteractionResponseBuilder();

            if (Bot.ActiveGames.TryGetValue(ctx.Channel, out Game? game))
            {
                if (game.GameType != GameType.EMPTY && game != null)
                {
                    await ctx.RespondAsync(HandMessage(ctx.User.Id));
                } else {
                    await ctx.RespondAsync($"There is no card game being played in {ctx.Channel}");
                    return;
                }
            } else {
                response.WithContent($"There is no game in {ctx.Channel}");
                await ctx.RespondAsync(response);
                return;
            }
        }
        #endregion

        #region State Machine
        public virtual void Next()
        {
            CurrentPlayer++;
            if (CurrentPlayer == PlayerList.Length)
            {
                CurrentPlayer -= PlayerList.Length;
                NewRoundStarted();
            }
        }

        public virtual void NewRoundStarted() { }

        #endregion

        #region Hand
        public int[] HandTotal(ulong userID)
        {
            ArgumentNullException.ThrowIfNull(Channel);
            HashSet<int> total = [0];

            Deck hand = Players[userID].Decks[Channel];
            
            foreach (Card card in hand.Cards)
            {
                HashSet<int> cVal = [.. card.GetCardValue(this)];
                HashSet<int> nTotal = [];
                foreach (int tot in total)
                {
                    foreach (int val in cVal)
                    {
                        nTotal.Add(tot + val);
                    }
                }

                total = nTotal;
            }

            int[] res = [.. total];
            res.Sort();
            return res;
        }

        public string HandMessage(ulong userID)
        {
            ArgumentNullException.ThrowIfNull(Channel);

            StringBuilder sb = new ();

            string[] handShorts = new string[Players[userID].Decks[Channel].Cards.Count];
            for (int i = 0; i < handShorts.Length; i++)
            {
                handShorts[i] = Players[userID].Decks[Channel].Cards[i].GetShortCardName();
            }

            sb.AppendLine($"**{Players[userID].User.Username}'s** hand ({String.Join(", ", HandTotal(userID))}): ");

            sb.AppendJoin(", ", handShorts);

            return sb.ToString();
        }
        #endregion

        #region Game Checks
        public static bool IsInGame(CommandContext ctx) 
        {
            if (Bot.ActiveGames.ContainsKey(ctx.Channel))
            {
                if (Bot.ActiveGames[ctx.Channel].Players.ContainsKey(ctx.User.Id))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsInGame(CommandContext ctx, GameType type)
        {
            if (Bot.ActiveGames.ContainsKey(ctx.Channel))
            {
                if (Bot.ActiveGames[ctx.Channel].GameType == type)
                {
                    if (Bot.ActiveGames[ctx.Channel].Players.ContainsKey(ctx.User.Id))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
        #endregion
    }

    public class EmptyGame : Game
    {
        public EmptyGame()
        {
            Name = "Empty Game";
            Description = "This is a placeholder game with no functionality.";
            GameType = GameType.EMPTY;
        }
    }

    public enum GameType
    { 
        EMPTY = -1,
        BLACKJACK,
        POKER
    }

    public enum GameState
    {
        INIT,
        ACTIVE,
        ENDING
    }
}
