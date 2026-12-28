namespace GermanWhist;

public sealed class MoveAdvisor
{
    public IReadOnlyList<MoveAdvice> RankMoves(GameState state, IReadOnlyCollection<Card> hand)
    {
        var legal = GameEngine.LegalMoves(state, hand);
        if (legal.Count == 0)
            return Array.Empty<MoveAdvice>();

        if (!state.DrawPhase)
            return RankPhaseTwo(state, legal);

        var ledSuit = state.Trick.Count > 0 ? state.Trick[0].Card.Suit : (Suit?)null;
        var advice = ledSuit is null
            ? RankPhaseOneLead(state, legal)
            : legal.Select(card => AdviceForCard(state, card, ledSuit)).ToList();

        return advice
            .OrderByDescending(a => a.Quality)
            .ThenBy(a => IsPreserveCard(state, a.Card) ? 1 : 0)
            .ThenBy(a => a.Card.Rank)
            .ToList();
    }

    private static IReadOnlyList<MoveAdvice> RankPhaseOneLead(GameState state, IReadOnlyList<Card> legal)
    {
        var prize = state.Stock.Count > 0 ? state.Stock[0] : null;
        if (prize is null)
            return legal.Select(card => AdviceForCard(state, card, null)).ToList();

        var valuablePrize = prize.Rank >= 11;
        var securingAce = legal.FirstOrDefault(card =>
            card.Suit == prize.Suit && card.Rank == 14);

        return legal.Select(card =>
        {
            if (valuablePrize && securingAce is not null &&
                card.Suit == securingAce.Suit && card.Rank == securingAce.Rank)
            {
                var trumpRisk = state.Trump is not null &&
                                state.Trump.Suit != prize.Suit;
                return new MoveAdvice(card, MoveQuality.Good,
                    trumpRisk
                        ? $"Leading {card} secures {prize} unless an opponent trumps with {state.Trump?.Symbol}, so assess that risk."
                        : $"Leading {card} is the secure option for {prize}; it can prevent an opponent from taking this valuable card unless trumps intervene.");
            }

            if (prize.Suit == card.Suit && card.Rank >= 11)
                return new MoveAdvice(card, MoveQuality.Neutral,
                    $"Leading {card} competes for {prize}, but may spend a valuable card.");

            if (card.Suit == state.Trump?.Suit || card.Rank >= 12)
                return new MoveAdvice(card, MoveQuality.Neutral,
                    $"Preserve {card} unless winning {prize} is important enough to justify spending it.");

            return new MoveAdvice(card, valuablePrize ? MoveQuality.Neutral : MoveQuality.Good,
                valuablePrize
                    ? $"Conserve with {card}; this low-cost lead is defensible, but may concede {prize}."
                    : $"Leading {card} is a low-cost conserve option.");
        }).ToList();
    }

    private static IReadOnlyList<MoveAdvice> RankPhaseTwo(GameState state, IReadOnlyList<Card> legal)
    {
        var ledSuit = state.Trick.Count > 0 ? state.Trick[0].Card.Suit : (Suit?)null;
        var tricksStillNeeded = Math.Max(0, 7 - state.HumanTricks);
        var lowestWinningCard = ledSuit is not null
            ? legal.Where(candidate => CanWin(state, candidate))
                .OrderBy(candidate => candidate.Rank)
                .ThenBy(candidate => candidate.Suit)
                .FirstOrDefault()
            : null;
        var advice = legal.Select(card =>
        {
            var canWin = ledSuit is not null && CanWin(state, card);
            if (ledSuit is null)
            {
                if (IsPreserveCard(state, card))
                    return new MoveAdvice(card, MoveQuality.Neutral,
                        $"{card} is a strong lead or may be useful for control; consider whether drawing out an opponent card is worthwhile.");

                return new MoveAdvice(card, MoveQuality.Good,
                    $"{card} is a low-cost lead that may help force out higher cards or lose a safe trick.");
            }

            if (canWin)
            {
                if (tricksStillNeeded > 0)
                {
                    if (lowestWinningCard is not null &&
                        card.Suit == lowestWinningCard.Suit &&
                        card.Rank == lowestWinningCard.Rank)
                        return new MoveAdvice(card, MoveQuality.Good,
                            $"{card} is the lowest card that can win while securing one of the {tricksStillNeeded} remaining tricks you need.");

                    return new MoveAdvice(card, MoveQuality.Neutral,
                        $"{card} can win, but {lowestWinningCard} is lower and better preserves this card for later.");
                }

                return new MoveAdvice(card, MoveQuality.Neutral,
                    $"{card} can win, but consider lead control and whether preserving stronger cards is better.");
            }

            if (IsPreserveCard(state, card))
                return new MoveAdvice(card, MoveQuality.Neutral,
                    $"{card} is strong enough to preserve unless giving up this trick gives you better control or a forcing opportunity.");

            return new MoveAdvice(card, MoveQuality.Good,
                $"{card} is a low-value sacrifice and may be useful for losing a trick deliberately or forcing out higher cards.");
        }).ToList();

        if (lowestWinningCard is not null)
        {
            return advice
                .OrderByDescending(a => a.Card.Suit == lowestWinningCard.Suit && a.Card.Rank == lowestWinningCard.Rank)
                .ThenByDescending(a => a.Quality)
                .ThenBy(a => a.Card.Rank)
                .ToList();
        }

        return advice
            .OrderByDescending(a => a.Quality)
            .ThenBy(a => IsPreserveCard(state, a.Card) ? 1 : 0)
            .ThenBy(a => a.Card.Rank)
            .ToList();
    }

    private static MoveAdvice AdviceForCard(GameState state, Card card, Suit? ledSuit)
    {
        if (ledSuit is null)
        {
            if (IsPreserveCard(state, card))
                return new MoveAdvice(card, MoveQuality.Neutral,
                    $"Preserve {card}; consider leading a lower-value card unless this trick is important.");

            return new MoveAdvice(card, MoveQuality.Good,
                $"Leading {card} is a low-cost option.");
        }

        if (CanWin(state, card))
            return new MoveAdvice(card, MoveQuality.Good,
                $"{card} can win; use the lowest necessary winner rather than a higher card.");

        if (card.Suit == ledSuit)
            return new MoveAdvice(card, MoveQuality.Neutral,
                $"{card} follows suit but cannot beat the current high card.");

        return new MoveAdvice(card, MoveQuality.Bad,
            $"Discarding {card} avoids spending a card that could be needed in phase 2.");
    }

    private static bool CanWin(GameState state, Card card)
    {
        if (state.Trick.Count == 0)
            return false;

        var ledSuit = state.Trick[0].Card.Suit;
        var trumpSuit = state.Trump?.Suit;
        var currentWinner = state.Trick
            .OrderByDescending(play => play.Card.Suit == trumpSuit ? 1 : play.Card.Suit == ledSuit ? 0 : -1)
            .ThenByDescending(play => play.Card.Suit == trumpSuit || play.Card.Suit == ledSuit ? play.Card.Rank : -1)
            .First().Card;

        if (card.Suit == trumpSuit)
            return currentWinner.Suit != trumpSuit || card.Rank > currentWinner.Rank;

        if (card.Suit != ledSuit)
            return false;

        return currentWinner.Suit != trumpSuit && card.Rank > currentWinner.Rank;
    }

    private static bool IsPreserveCard(GameState state, Card card)
        => card.Rank >= 12 || card.Suit == state.Trump?.Suit;
}
