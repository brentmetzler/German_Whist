# German Whist

German Whist is a standalone .NET MAUI Windows application for playing German Whist against a computer opponent. The interface presents the AI at the top, the stock deck and face-up prize on the left of the shared trick area in the middle, and the human hand at the bottom.

The app includes:

- A shuffled 52-card deal
- A trump card
- AI and human trick play
- Stock/draw behavior during the first stage of the match
- A Hint button
- Move-review coaching after human moves
- A movable coaching panel that remains within the application window
- Card and suit symbols for the human and trick displays

## Requirements

- Windows
- .NET 11 SDK
- The .NET MAUI Windows workload

Check the workloads with:

```powershell
dotnet workload list
```

The project is configured for `net11.0-windows10.0.19041.0`.

## Build and run

From the project folder:

```powershell
cd d:\Projects\German_Whist\GermanWhist
dotnet restore
dotnet build -f net11.0-windows10.0.19041.0
dotnet run -f net11.0-windows10.0.19041.0 --no-build
```

The Debug executable is produced under:

```text
bin\Debug\net11.0-windows10.0.19041.0\win-x64\GermanWhist.exe
```

Run the executable with the rest of its output folder intact. MAUI/WinUI runtime dependencies are stored alongside it.

## Technical overview

### Project and UI

The application uses a XAML/C# .NET MAUI project.

- `GermanWhist.csproj` defines the Windows target framework and MAUI/WinUI dependencies.
- `MauiProgram.cs` creates the MAUI application host and registers fonts.
- `App.xaml`/`App.xaml.cs` initialize application resources and create the application window.
- `AppShell.xaml` provides Shell navigation and hosts `MainPage`.
- `MainPage.xaml` defines the AI area, stock deck and face-up prize, central shared discard tray, human hand area, controls, and movable coaching overlay.
- `MainPage.xaml.cs` coordinates game state, UI updates, human input, AI turns, coaching, and window-size changes.

The table is built with MAUI `Grid`, `Border`, `HorizontalStackLayout`, `VerticalStackLayout`, `ScrollView`, `Button`, and `Label` controls. The coaching panel is hosted in an `AbsoluteLayout` overlay and uses a `PanGestureRecognizer` so it can be dragged.

Window resize handling uses the table/overlay dimensions to clamp the coaching panel coordinates. Its horizontal and vertical positions are limited so the panel cannot move beyond the available view.

### Domain models

`GameModels.cs` contains the core types:

- `Suit`: clubs, diamonds, hearts, and spades
- `Card`: suit and rank, with display text and suit symbols
- `TrickCard`: a card plus whether it was played by the human
- `GameState`: both hands, stock, trump, current trick, trick counts, and match phase
- `MoveQuality`: Good, Neutral, or Bad coaching classifications
- `MoveAdvice`: a candidate card, quality, and explanation

The card representation uses ranks 2 through 14, where 14 is Ace.

### Game engine

`GameEngine.cs` is responsible for:

- Building and shuffling a 52-card deck
- Dealing 13 cards to the human and 13 to the AI
- Establishing the stock/trump state
- Sorting hands
- Calculating legal moves
- Resolating trick winners
- Counting tricks
- Moving cards from the stock
- Choosing an AI card

At the start of a new game, the deck is shuffled and split:

1. Human: 13 cards
2. AI: 13 cards
3. Remaining cards: stock

The app uses the first stock card as the displayed trump. The stock is used during the implementation's first-stage draw phase.

### Legal play

`LegalMoves` applies the follow-suit rule:

- If a trick is empty, either player may lead any card.
- If a suit was led and the player has that suit, a card of the led suit must be played.
- If the player cannot follow suit, any remaining card may be played.

The app does not implement a separate “must trump” rule when void; German/English Whist commonly allows a discard when a player cannot follow suit.

### Trick resolution

When a trick is resolved, the engine currently prioritizes:

1. A trump card over a non-trump card
2. Otherwise, a card of the led suit
3. The higher rank within the winning category

The trick winner receives the trick count. The implementation tracks whether the human led the next trick. During the first 13 resolved tricks, winner/loser stock draws are performed and hands are resorted. Later tricks are played from the accumulated hands.

### AI

The AI is intentionally lightweight. `ChooseAiCard`:

- Returns the only legal card if it has no choice
- When responding to a led suit and trump is available, considers trump or cards that can beat the led suit
- Otherwise selects the lowest-rank legal card

This is a playable opponent, not an exhaustive perfect-play/minimax engine.

### Advice and coaching

`MoveAdvisor.cs` ranks currently legal human moves with heuristic explanations:

- Following suit
- Potentially winning the trick
- Trumping when unable to follow
- Discarding an apparently less useful card
- Preserving high trump

The hint is the highest-ranked advisor result. After a human move, the app compares the played card with the advisor's recommended card and displays a Good, Neutral, or Poor Move Review panel.

The advisor is heuristic rather than guaranteed perfect play. Hidden opponent cards and stock information can make exact “best move” analysis difficult. The text should therefore be read as teaching guidance, not an exhaustive minimax result.

## German Whist gameplay tutorial

### Objective

German Whist is a trick-taking card game for two players. The goal is to win more tricks than the opponent. A full match in this app progresses through the stock/draw stage and a final stage in which the remaining cards are played.

### Card ranks

Lowest to highest:

```text
2, 3, 4, 5, 6, 7, 8, 9, 10, J, Q, K, A
```

In this app, Ace is 14 and 2 is the lowest rank.

### Trump

One suit is exposed as trump. Trump cards outrank cards from the other suits. A trump can therefore beat a higher card of the suit led, subject to the follow-suit rule.

If you cannot follow the suit led, you may play any legal card; in this implementation that includes trump or a discard.

### Start of a match

At deal time:

- You receive 13 cards.
- The AI receives 13 cards.
- The remaining cards are the stock.
- The top/exposed stock card is displayed as trump.

### Stock/draw stage

During the first stage of the app's match, tricks are played and stock cards are dealt after each trick. The trick winner receives the face-up stock card; the loser receives the next stock card face down. Phase 1 tricks are not counted toward the match score.

### Playing a trick

1. The player who leads chooses a card.
2. The responding player must follow suit if possible.
3. If the responder is void in the led suit, they may play a legal card.
4. The highest trump, or otherwise the highest card of the led suit, wins.
5. The winner records the trick and leads the next one where applicable.

The shared discard tray shows the two cards of the current trick: the first card played by either player is placed on the left and the second card is placed on the right. The human chooses responses from the bottom hand when the AI leads.

### Responding to a lead

Ask three questions:

1. Can I follow the suit?
2. Can I beat the cards already played?
3. Is winning this trick worth spending a high card or trump?

Useful basics:

- Follow suit when required.
- Beat the current high card when that winning card is useful and expendable.
- Do not automatically spend high trump; trump is often most valuable when an opponent cannot safely answer or when stock/phase information makes a trump win valuable.
- Use a discard to shed a weak or inconvenient card when you are void.
- Consider which suits are becoming long or short: voiding a suit can create future discard opportunities.

### Hints

Press **Hint** to have the app rank the currently legal moves. The hint may be based on:

- Whether the move follows suit
- Whether it can win
- Trump preservation
- Whether you can discard safely

It is teaching guidance rather than a claim of guaranteed perfect play.

### Move review

After every human move, a movable review panel appears. It explains:

- The card you played
- Whether the advisor considered it good/best or less useful
- The best card suggested for the scenario
- A short reason

Drag the top/blank area of the card by touching or holding it and moving; the coaching panel includes a PanGestureRecognizer and stays clamped inside the application view. Press **Continue** to dismiss it.

### Controls

- **Human cards:** click a card in the bottom hand to play it.
- **Hint:** shows the app's suggested legal move.
- **New game:** deals a fresh randomized game.
- **Move review:** drag it to another in-view position and press Continue.

## German Whist strategy tips

### Count the tricks

Know how many tricks you and the AI have won. During the stock phase, a trick can be especially valuable because of the cards the winner and loser receive.

### Phase 2: play out the hand

Phase 2 is about reaching at least 7 of 13 tricks. Count reliable winners, consider who controls the lead, and decide whether forcing an opponent's high card or deliberately losing a trick creates a better opportunity later. Low trumps can be especially valuable because trump wins tricks that might otherwise require a much higher card.

The move advisor uses Phase 2-specific guidance: secure necessary tricks with the lowest usable winner, preserve valuable cards for control or future tricks, and consider low cards for deliberate sacrifices or forcing opportunities.

### Preserve useful trump

High trump is powerful but can be vulnerable to later trumping or lost opportunities. Consider whether winning now is worth it.

### Watch for voids

If you have no cards left in a suit, you may discard or trump. Creating a void can help if you hold trump or want to discard inconvenient cards later.

### Lead to establish control

Leading strong suits can force the opponent to spend cards, but leading from a weak suit may give the opponent control. The advisor may recommend a conservative lead.

### Manage the stock

Cards drawn after tricks can change the shape of both hands. Track the visible trump and stock count; avoid assuming the face-down stock state is fully known.

## Current implementation boundaries

- The AI and advisor are heuristic, not perfect-search or minimax players.
- Hidden cards are not modeled with a complete probabilistic opponent-card solver.
- The stock/trump representation is implemented by the app's game engine and may differ from detailed tournament-rule variants.
- The README describes the application's implemented flow rather than every possible regional German Whist rule convention.

## Repository layout

```text
GermanWhist/
├── GermanWhist.csproj
├── MauiProgram.cs
├── App.xaml / App.xaml.cs
├── AppShell.xaml
├── MainPage.xaml
├── MainPage.xaml.cs
├── GameModels.cs
├── GameEngine.cs
├── MoveAdvisor.cs
├── Platforms/
└── Resources/
```
