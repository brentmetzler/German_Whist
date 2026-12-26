namespace GermanWhist;

public enum Suit { Clubs, Diamonds, Hearts, Spades }

public sealed record Card(Suit Suit, int Rank)
{
    public string RankText => Rank switch
    {
        14 => "A",
        13 => "K",
        12 => "Q",
        11 => "J",
        _ => Rank.ToString()
    };

    public string Symbol => Suit switch
    {
        Suit.Clubs => "♣",
        Suit.Diamonds => "♦",
        Suit.Hearts => "♥",
        Suit.Spades => "♠",
        _ => ""
    };

    public override string ToString() => $"{RankText}{Symbol}";
}

public sealed class TrickCard
{
    public required Card Card { get; init; }
    public required bool ByHuman { get; init; }
}

public sealed class GameState
{
    public List<Card> Human { get; } = new();
    public List<Card> Ai { get; } = new();
    public List<Card> Stock { get; } = new();
    public Card? Trump { get; set; }
    public List<TrickCard> Trick { get; } = new();
    public int HumanTricks { get; set; }
    public int AiTricks { get; set; }
    public int TricksPlayed { get; set; }
    public bool HumanToLead { get; set; } = true;
    public bool DrawPhase => TricksPlayed < 13;
}

public enum MoveQuality { Good, Neutral, Bad }

public sealed record MoveAdvice(Card Card, MoveQuality Quality, string Reason);
