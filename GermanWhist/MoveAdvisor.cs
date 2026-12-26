namespace GermanWhist;

public sealed class MoveAdvisor
{
    public IReadOnlyList<MoveAdvice> RankMoves(GameState state, IReadOnlyCollection<Card> hand)
    {
        var legal = GameEngine.LegalMoves(state, hand);
        if (legal.Count == 0)
            return Array.Empty<MoveAdvice>();

        var ledSuit = state.Trick.Count > 0 ? state.Trick[0].Card.Suit : (Suit?)null;
        return legal
            .Select(card =>
            {
                var quality = MoveQuality.Neutral;
                var reason = ledSuit is null
                    ? "Leading conserves your options."
                    : $"Follow the led {ledSuit} suit.";

                if (ledSuit is not null && card.Suit == ledSuit)
                {
                    var maxLed = state.Trick.Count > 0
                        ? state.Trick.Max(p => p.Card.Suit == ledSuit ? p.Card.Rank : 0)
                        : 0;
                    if (card.Rank > maxLed)
                    {
                        quality = MoveQuality.Good;
                        reason = $"Your {card} can win this trick while following suit.";
                    }
                    else
                    {
                        reason = $"Your {card} follows suit but may not win.";
                    }
                }
                else if (ledSuit is not null && card.Suit == state.Trump?.Suit)
                {
                    quality = MoveQuality.Good;
                    reason = $"Trumping with {card} can win when you cannot follow suit.";
                }
                else if (ledSuit is not null)
                {
                    reason = $"Discarding {card} avoids spending a useful card.";
                }

                if (state.Trump is not null && card.Suit == state.Trump.Suit && card.Rank >= 12)
                {
                    quality = MoveQuality.Neutral;
                    reason = $"Preserve high trump {card} unless winning is strategically important.";
                }

                return new MoveAdvice(card, quality, reason);
            })
            .OrderByDescending(a => a.Quality)
            .ThenByDescending(a => a.Card.Rank)
            .ToList();
    }
}
