namespace GermanWhist;

public partial class MainPage : ContentPage
{
    private readonly GameEngine _engine = new();
    private readonly MoveAdvisor _advisor = new();
    private GameState _state = new();
    private TaskCompletionSource<bool>? _coachCompletion;
    private double _coachX = 24;
    private double _coachY = 24;
    private double _coachStartX;
    private double _coachStartY;
    private bool _coachPositioned;

    public MainPage()
    {
        InitializeComponent();
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnCoachPan;
        CoachPanel.GestureRecognizers.Add(pan);
        TableGrid.SizeChanged += (_, _) => KeepCoachInView();
        Overlay.SizeChanged += (_, _) => KeepCoachInView();
        OnNewGame(this, EventArgs.Empty);
    }

    private async void OnNewGame(object? sender, EventArgs e)
    {
        _state = _engine.NewGame();
        UpdateUi();
        await EnsureTurnAsync();
    }

    private async void OnHint(object? sender, EventArgs e)
    {
        var advice = _advisor.RankMoves(_state, _state.Human).FirstOrDefault();
        if (advice is null)
        {
            await DisplayAlertAsync("Hint", "There is no legal card to suggest.", "OK");
            return;
        }

        await DisplayAlertAsync("Hint", $"{advice.Card}: {advice.Reason}", "OK");
    }

    private async void OnHumanCard(Card card)
    {
        if (!GameEngine.CanPlay(_state, _state.Human, card))
            return;

        var adviceBeforeMove = _advisor.RankMoves(_state, _state.Human);
        var humanLed = _state.Trick.Count == 0;

        _state.Human.RemoveAll(c => c.Suit == card.Suit && c.Rank == card.Rank);
        _state.Trick.Add(new TrickCard { Card = card, ByHuman = true });

        if (humanLed)
        {
            var aiCard = GameEngine.ChooseAiCard(_state);
            _state.Ai.RemoveAll(c => c.Suit == aiCard.Suit && c.Rank == aiCard.Rank);
            _state.Trick.Add(new TrickCard { Card = aiCard, ByHuman = false });
        }

        UpdateUi();
        await CoachHumanMoveAsync(card, adviceBeforeMove);
        GameEngine.ResolveTrick(_state, out _);
        UpdateUi();

        if (_state.TricksPlayed >= 26)
        {
            await DisplayAlertAsync("Game over",
                $"You won {_state.HumanTricks} tricks. AI won {_state.AiTricks}.",
                "OK");
            return;
        }

        await EnsureTurnAsync();
    }

    private async Task CoachHumanMoveAsync(Card card, IReadOnlyList<MoveAdvice> advice)
    {
        var best = advice.FirstOrDefault();
        var chosen = advice.FirstOrDefault(a => a.Card.Suit == card.Suit && a.Card.Rank == card.Rank);
        var chosenIsBest = best is not null &&
                           chosen is not null &&
                           chosen.Card.Suit == best.Card.Suit &&
                           chosen.Card.Rank == best.Card.Rank;
        var good = chosenIsBest || chosen?.Quality == MoveQuality.Good;

        var title = good ? "Good move" : chosen?.Quality == MoveQuality.Bad ? "Poor move" : "Move review";
        var bestText = best is null ? "No alternative" : $"{best.Card}: {best.Reason}";
        var result = chosenIsBest
            ? "That was the best move in this scenario."
            : $"The best move was {bestText}";

        if (_state.DrawPhase)
        {
            var prize = _state.Stock.Count > 0 ? _state.Stock[0] : null;
            var humanLed = _state.Trick.Count > 1 && _state.Trick[0].ByHuman;
            if (humanLed && prize is not null)
            {
                var response = _state.Trick[1].Card;
                var securingAce = advice.FirstOrDefault(a =>
                    a.Card.Suit == prize.Suit && a.Card.Rank == 14);
                var aceAvailable = securingAce is not null;
                var trumpRisk = _state.Trump is not null && _state.Trump.Suit != prize.Suit;
                var prizeContext = $"Face-up prize: {prize}.";
                var leadContext = $"You led {card}; AI responded {response}.";
                var aceContext = aceAvailable
                    ? $" You also held {securingAce!.Card}."
                    : "";
                var tradeContext = aceAvailable
                    ? $" Leading {securingAce!.Card} could secure the prize unless an opponent could trump."
                    : "";
                var trumpContext = trumpRisk
                    ? $" {_state.Trump?.Symbol} is trump, so an opponent void in the led suit could still beat it."
                    : "";

                CoachTitle.Text = $"Phase 1 · {title}";
                CoachText.Text =
                    $"{prizeContext} {leadContext}{aceContext}{tradeContext}{trumpContext} " +
                    $"The recommended {(chosenIsBest ? "move" : "alternative")} was {bestText}. " +
                    "Conserve, compete, or secure are all possible strategies depending on the prize and the card cost.";
            }
            else
            {
                CoachTitle.Text = title;
                CoachText.Text = $"You played {card}. {result}";
            }
        }
        else
        {
            var projectedWin = DoesHumanWinCurrentTrick();
            var needed = Math.Max(0, 7 - (_state.HumanTricks + (projectedWin ? 1 : 0)));
            CoachTitle.Text = $"Phase 2 · {title}";
            var recommendation = chosenIsBest
                ? "This was the strongest recommended move."
                : $"Consider {best?.Card}, based on {Shorten(best?.Reason)}";
            CoachText.Text =
                $"You played {card}. {recommendation} " +
                $"This trick {(projectedWin ? "is" : "is not")} projected to count for you. " +
                $"Phase 2 target: {needed} more win{(needed == 1 ? "" : "s")} needed.";
        }
        Overlay.IsVisible = true;
        CoachPanel.IsVisible = true;
        SetCoachPosition();

        _coachCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await _coachCompletion.Task;
    }

    private bool DoesHumanWinCurrentTrick()
    {
        if (_state.Trick.Count < 2)
            return false;

        var ledSuit = _state.Trick[0].Card.Suit;
        var trumpSuit = _state.Trump?.Suit;
        var winner = _state.Trick
            .OrderByDescending(play => play.Card.Suit == trumpSuit ? 1 : play.Card.Suit == ledSuit ? 0 : -1)
            .ThenByDescending(play => play.Card.Suit == trumpSuit || play.Card.Suit == ledSuit ? play.Card.Rank : -1)
            .First();
        return winner.ByHuman;
    }

    private static string Shorten(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "the current situation.";

        const int maxLength = 120;
        return text.Length <= maxLength ? text : $"{text[..maxLength].TrimEnd()}...";
    }

    private void OnCoachContinue(object? sender, EventArgs e)
    {
        CoachPanel.IsVisible = false;
        Overlay.IsVisible = false;
        _coachCompletion?.TrySetResult(true);
    }

    private void OnCoachPan(object? sender, PanUpdatedEventArgs args)
    {
        if (args.StatusType == GestureStatus.Started)
        {
            _coachStartX = _coachX;
            _coachStartY = _coachY;
        }
        else if (args.StatusType == GestureStatus.Running)
        {
            var viewWidth = Overlay.Width > 0 ? Overlay.Width : TableGrid.Width;
            var viewHeight = Overlay.Height > 0 ? Overlay.Height : TableGrid.Height;
            var maxX = Math.Max(0, viewWidth - CoachPanel.WidthRequest);
            var maxY = Math.Max(0, viewHeight - CoachPanel.HeightRequest);
            _coachX = Math.Clamp(_coachStartX + args.TotalX, 0, maxX);
            _coachY = Math.Clamp(_coachStartY + args.TotalY, 0, maxY);
            SetCoachPosition();
        }
    }

    private void SetCoachPosition()
    {
        AbsoluteLayout.SetLayoutBounds(CoachPanel, new Rect(_coachX, _coachY, CoachPanel.WidthRequest, CoachPanel.HeightRequest));
    }

    private void KeepCoachInView()
    {
        var viewWidth = Overlay.Width > 0 ? Overlay.Width : TableGrid.Width;
        var viewHeight = Overlay.Height > 0 ? Overlay.Height : TableGrid.Height;
        if (viewWidth <= 0 || viewHeight <= 0)
            return;

        if (!_coachPositioned)
        {
            _coachX = Math.Max(24, viewWidth - CoachPanel.WidthRequest - 24);
            _coachY = 72;
            _coachPositioned = true;
        }

        var maxX = Math.Max(0, viewWidth - CoachPanel.WidthRequest);
        var maxY = Math.Max(0, viewHeight - CoachPanel.HeightRequest);
        _coachX = Math.Clamp(_coachX, 0, maxX);
        _coachY = Math.Clamp(_coachY, 0, maxY);
        SetCoachPosition();
    }

    private async Task EnsureTurnAsync()
    {
        if (_state.TricksPlayed >= 26)
            return;

        if (_state.Trick.Count == 0 && !_state.HumanToLead)
        {
            var aiCard = GameEngine.ChooseAiCard(_state);
            _state.Ai.RemoveAll(c => c.Suit == aiCard.Suit && c.Rank == aiCard.Rank);
            _state.Trick.Add(new TrickCard { Card = aiCard, ByHuman = false });
            StatusLabel.Text = "AI led. Choose a card.";
            UpdateUi();
        }
        else
        {
            StatusLabel.Text = _state.Trick.Count == 0 ? "Your lead." : "Choose a response.";
            UpdateUi();
        }
    }

    private void UpdateUi()
    {
        TrumpSuitLabel.Text = _state.Trump?.Symbol ?? "";
        AiTableInfo.Text = _state.DrawPhase
            ? $"AI {_state.Ai.Count} cards"
            : $"AI {_state.Ai.Count} cards | {_state.AiTricks} tricks";
        HumanTableInfo.Text = _state.DrawPhase
            ? $"You {_state.Human.Count} cards"
            : $"You {_state.Human.Count} cards | {_state.HumanTricks} tricks";
        TablePhaseInfo.Text = _state.DrawPhase ? "Phase 1" : "Phase 2";
        DeckCountLabel.Text = Math.Max(0, _state.Stock.Count - 1).ToString();

        if (_state.Stock.Count > 0)
        {
            var prize = _state.Stock[0];
            PrizeCardLabel.Text = prize.ToString();
            PrizeCardLabel.TextColor = prize.Suit is Suit.Hearts or Suit.Diamonds ? Colors.Red : Colors.Black;
            PrizeCardLabel.BackgroundColor = Colors.White;
        }
        else
        {
            PrizeCardLabel.Text = "";
            PrizeCardLabel.BackgroundColor = Colors.Transparent;
        }

        AiCards.Clear();
        for (var i = 0; i < _state.Ai.Count; i++)
            AiCards.Add(new Border
            {
                WidthRequest = 42,
                HeightRequest = 58,
                BackgroundColor = Colors.Navy,
                Stroke = Colors.White,
                Content = new Label { Text = "GW", TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center }
            });

        HumanCards.Clear();
        foreach (var card in _state.Human)
        {
            var button = new Button
            {
                Text = card.ToString(),
                TextColor = card.Suit is Suit.Hearts or Suit.Diamonds ? Colors.DarkRed : Colors.Black,
                BackgroundColor = Colors.White,
                WidthRequest = 62,
                HeightRequest = 88,
                FontSize = 20,
                Margin = new Thickness(2)
            };
            button.Clicked += (_, _) => OnHumanCard(card);
            HumanCards.Add(button);
        }

        TrickCards.Clear();
        for (var i = 0; i < _state.Trick.Count; i++)
        {
            var play = _state.Trick[i];
            var card = play.Card;
            var label = new Label
            {
                Text = card.ToString(),
                TextColor = card.Suit is Suit.Hearts or Suit.Diamonds ? Colors.Red : Colors.Black,
                BackgroundColor = Colors.White,
                WidthRequest = 76,
                HeightRequest = 108,
                FontSize = 24,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };
            Grid.SetColumn(label, i);
            TrickCards.Add(label);
        }
    }
}
