using System;
using System.Collections.Generic;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// The muster of a siege as plain rules: the player pays Honeydew to put a unit card in the queue,
    /// each card takes its ants out of the brood, a queued card can be sent back for a full refund, and
    /// Charge empties the queue onto the road. Plain C#, so EditMode tests cover every rule; the
    /// director moves the Honeydew through the wallet.
    /// </summary>
    public sealed class SiegeMuster
    {
        /// <summary>What a unit card costs: Honeydew to muster it and ants out of the brood.</summary>
        public readonly struct Card
        {
            public readonly int Cost;
            public readonly int Brood;

            public Card(int cost, int brood)
            {
                Cost = Math.Max(0, cost);
                Brood = Math.Max(1, brood);
            }
        }

        public enum Verdict
        {
            Ready,
            NoSuchCard,
            QueueFull,
            NoBrood,
            TooDear,
        }

        private readonly List<Card> _cards = new List<Card>();
        private readonly List<int> _queue = new List<int>();

        public SiegeMuster(IEnumerable<Card> cards, int brood, int queueCap)
        {
            if (cards != null)
            {
                _cards.AddRange(cards);
            }

            BroodLeft = Math.Max(0, brood);
            BroodTotal = BroodLeft;
            QueueCap = Math.Max(1, queueCap);
        }

        /// <summary>Ants that can still be mustered (ants in the queue are already taken out).</summary>
        public int BroodLeft { get; private set; }

        /// <summary>The brood the siege started with.</summary>
        public int BroodTotal { get; }

        public int QueueCap { get; }

        /// <summary>The queued cards, in the order they will leave, as indices into the card list.</summary>
        public IReadOnlyList<int> Queue => _queue;

        public IReadOnlyList<Card> Cards => _cards;

        public bool QueueFull => _queue.Count >= QueueCap;

        /// <summary>Ants (not cards) waiting in the queue.</summary>
        public int QueuedAnts
        {
            get
            {
                int ants = 0;
                for (int i = 0; i < _queue.Count; i++)
                {
                    ants += _cards[_queue[i]].Brood;
                }

                return ants;
            }
        }

        /// <summary>Ants sent down the road so far.</summary>
        public int AntsSent { get; private set; }

        /// <summary>
        /// True when the brood cannot pay for even the cheapest card: with nothing queued and no ant
        /// alive, the siege is lost.
        /// </summary>
        public bool BroodSpent
        {
            get
            {
                for (int i = 0; i < _cards.Count; i++)
                {
                    if (_cards[i].Brood <= BroodLeft)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Whether card <paramref name="card"/> can be mustered with <paramref name="honeydew"/> in the wallet.</summary>
        public Verdict Check(int card, int honeydew)
        {
            if (card < 0 || card >= _cards.Count)
            {
                return Verdict.NoSuchCard;
            }

            if (QueueFull)
            {
                return Verdict.QueueFull;
            }

            if (_cards[card].Brood > BroodLeft)
            {
                return Verdict.NoBrood;
            }

            return _cards[card].Cost > honeydew ? Verdict.TooDear : Verdict.Ready;
        }

        /// <summary>Musters card <paramref name="card"/>: takes its price from <paramref name="honeydew"/> and its ants from the brood.</summary>
        public Verdict Add(int card, ref int honeydew)
        {
            Verdict verdict = Check(card, honeydew);
            if (verdict != Verdict.Ready)
            {
                return verdict;
            }

            honeydew -= _cards[card].Cost;
            BroodLeft -= _cards[card].Brood;
            _queue.Add(card);
            return Verdict.Ready;
        }

        /// <summary>Sends the card at <paramref name="queueIndex"/> back: its full price and its ants return. False for a bad index.</summary>
        public bool Remove(int queueIndex, ref int honeydew)
        {
            if (queueIndex < 0 || queueIndex >= _queue.Count)
            {
                return false;
            }

            Card card = _cards[_queue[queueIndex]];
            _queue.RemoveAt(queueIndex);
            honeydew += card.Cost;
            BroodLeft += card.Brood;
            return true;
        }

        /// <summary>Empties the queue into <paramref name="released"/> (card indices, in order) and counts the ants as sent. Returns how many cards left.</summary>
        public int Charge(List<int> released)
        {
            int count = _queue.Count;
            for (int i = 0; i < count; i++)
            {
                AntsSent += _cards[_queue[i]].Brood;
                released?.Add(_queue[i]);
            }

            _queue.Clear();
            return count;
        }
    }
}
