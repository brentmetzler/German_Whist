namespace GermanWhist;

public sealed class GameEngine
{
    private readonly Random _random;

    public GameEngine(int? seed = null) => _random = seed is null ? Random.Shared : new Random(seed.Value);

    public GameState NewGame()
    {
        var deck = Enum.GetValues<Suit>()
            .SelectMany(suit => Enumerable.Range(2, 13).Select(rank => new Card(suit, rank)))
            .OrderBy(_ => _random.Next())
            .ToList();

        var state = new GameState();
        state.Human.AddRange(deck.Take(13));
        state.Ai.AddRange(deck.Skip(13).Take(13));
        state.Stock.AddRange(deck.Skip(26));
        state.Trump = state.Stock[0];
        Sort(state.Human);
        Sort(state.Ai);
        return state;
    }

    public static void Sort(List<Card> hand) => hand.Sort((a, b) =>
    {
        var suit = a.Suit.CompareTo(b.Suit);
        return suit != 0 ? suit : a.Rank.CompareTo(b.Rank);
    });

    public static IReadOnlyList<Card> LegalMoves(GameState state, IReadOnlyCollection<Card> hand)
    {
        if (state.Trick.Count == 0)
            return hand.ToList();

        var ledSuit = state.Trick[0].Card.Suit;
        var following = hand.Where(card => card.Suit == ledSuit).ToList();
        return following.Count > 0 ? following : hand.ToList();
    }

    public static bool CanPlay(GameState state, IReadOnlyCollection<Card> hand, Card card)
        => LegalMoves(state, hand).Any(c => c.Suit == card.Suit && c.Rank == card.Rank);

    public static bool ResolveTrick(GameState state, out bool humanWon)
    {
        var ledSuit = state.Trick[0].Card.Suit;
        var winner = state.Trick
            .OrderByDescending(play =>
                play.Card.Suit == state.Trump?.Suit ? 1 : play.Card.Suit == ledSuit ? 0 : -1)
            .ThenByDescending(play => play.Card.Suit == state.Trump?.Suit ||
                                      play.Card.Suit == ledSuit ? play.Card.Rank : -1)
            .First();
        humanWon = winner.ByHuman;

        var shouldDraw = state.TricksPlayed < 13;
        if (!shouldDraw)
        {
            if (humanWon)
                state.HumanTricks++;
            else
                state.AiTricks++;
        }
        state.TricksPlayed++;
        state.HumanToLead = humanWon;

        if (shouldDraw)
        {
            if (state.Stock.Count > 0)
            {
                var winnerHand = humanWon ? state.Human : state.Ai;
                winnerHand.Add(state.Stock[0]);
                state.Stock.RemoveAt(0);
            }
            if (state.Stock.Count > 0)
            {
                var loserHand = humanWon ? state.Ai : state.Human;
                loserHand.Add(state.Stock[0]);
                state.Stock.RemoveAt(0);
            }
            Sort(state.Human);
            Sort(state.Ai);
        }

        state.Trick.Clear();
        return humanWon;
    }

    public static Card ChooseAiCard(GameState state)
    {
        var legal = LegalMoves(state, state.Ai);
        if (legal.Count == 1)
            return legal[0];

        if (state.Trump is not null)
        {
            var ledSuit = state.Trick.Count > 0 ? state.Trick[0].Card.Suit : (Suit?)null;
            if (ledSuit is not null)
            {
                var winning = legal.Where(card => card.Suit == state.Trump.Suit ||
                    card.Suit == ledSuit && card.Rank >
                    state.Trick.Where(p => p.Card.Suit == ledSuit).Max(p => p.Card.Rank)).ToList();
                if (winning.Count > 0)
                    return winning.MinBy(card => card.Rank)!;
            }
        }

        if (state.Trick.Count == 0)
            return legal.MinBy(card => card.Rank)!;

        return legal.MinBy(card => card.Rank)!;
    }
}
