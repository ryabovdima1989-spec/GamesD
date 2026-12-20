using System;
using System.Collections.Generic;
using System.Linq;

namespace BoardGames.Games.Durak
{
    public enum Suit { Hearts, Diamonds, Clubs, Spades }
    public enum DurakMode { Podkidnoy, Perevodnoy }
    public enum DurakPhase { Dealing, Attack, Defense, ThrowIn, RoundEnd, GameOver }

    [Serializable]
    public struct Card
    {
        public Suit Suit;
        public int Rank;
    }

    public class DurakHostEngine
    {
        public DurakMode Mode { get; private set; }
        public DurakPhase Phase { get; private set; }
        public Suit TrumpSuit { get; private set; }
        public Card BottomTrumpCard { get; private set; }

        private readonly List<Card> _deck = new();
        private readonly List<List<Card>> _hands = new();
        private readonly List<Card> _attackCards = new();
        private readonly List<Card> _defenseCards = new();

        public int AttackerIndex { get; private set; }
        public int DefenderIndex { get; private set; }
        public int PlayerCount { get; private set; }

        public void StartNewGame(int playerCount, DurakMode mode)
        {
            PlayerCount = Math.Clamp(playerCount, 2, 6);
            Mode = mode;
            BuildAndShuffleDeck();
            _hands.Clear();
            for (int i = 0; i < PlayerCount; i++) _hands.Add(new List<Card>());
            for (int r = 0; r < 6; r++)
                for (int p = 0; p < PlayerCount; p++)
                    if (_deck.Count > 0) DrawCard(p);

            BottomTrumpCard = _deck.Count > 0 ? _deck[^1] : _hands[^1][^1];
            TrumpSuit = BottomTrumpCard.Suit;
            AttackerIndex = FindLowestTrumpPlayer();
            DefenderIndex = (AttackerIndex + 1) % PlayerCount;
            Phase = DurakPhase.Attack;
        }

        private void BuildAndShuffleDeck()
        {
            _deck.Clear();
            foreach (Suit suit in Enum.GetValues(typeof(Suit)))
                for (int rank = 6; rank <= 14; rank++)
                    _deck.Add(new Card { Suit = suit, Rank = rank });
            var rng = new Random();
            for (int i = _deck.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
            }
        }

        private void DrawCard(int playerIndex)
        {
            if (_deck.Count == 0) return;
            _hands[playerIndex].Add(_deck[0]);
            _deck.RemoveAt(0);
        }

        private int FindLowestTrumpPlayer()
        {
            int bestPlayer = 0, minRank = int.MaxValue;
            for (int p = 0; p < PlayerCount; p++)
                foreach (var c in _hands[p])
                    if (c.Suit == TrumpSuit && c.Rank < minRank)
                    { minRank = c.Rank; bestPlayer = p; }
            return bestPlayer;
        }

        public bool CanBeat(Card attack, Card defense) =>
            (defense.Suit == attack.Suit && defense.Rank > attack.Rank) ||
            (defense.Suit == TrumpSuit && attack.Suit != TrumpSuit);

        public bool CanTransfer(Card card)
        {
            if (Mode != DurakMode.Perevodnoy || _defenseCards.Count > 0) return false;
            if (_attackCards.Count == 0 || _attackCards.Any(c => c.Rank != card.Rank)) return false;
            int nextDefender = (DefenderIndex + 1) % PlayerCount;
            return _hands[nextDefender].Count >= _attackCards.Count + 1;
        }

        public Card[] GetPrivateHandForPlayer(int playerIndex) => _hands[playerIndex].ToArray();
        public int[] GetPublicCardCounts() => _hands.Select(h => h.Count).ToArray();
        public int DeckRemaining => _deck.Count;
    }
}
