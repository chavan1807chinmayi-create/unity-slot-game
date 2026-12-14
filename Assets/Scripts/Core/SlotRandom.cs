using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Weighted random symbol picker. Each reel is drawn independently.
    /// Uses System.Random with a unique seed per session. This is fine for a game,
    /// but a real-money product would need a certified server-side RNG.
    /// </summary>
    public class SlotRandom
    {
        private readonly Random random = new Random(Guid.NewGuid().GetHashCode());
        private readonly IReadOnlyList<SymbolData> symbols;
        private readonly int totalWeight;

        public SlotRandom(IReadOnlyList<SymbolData> symbols)
        {
            this.symbols = symbols;
            foreach (SymbolData symbol in symbols)
            {
                totalWeight += symbol.weight;
            }
        }

        /// <summary>Returns one symbol index for each reel.</summary>
        public int[] NextOutcome(int reelCount)
        {
            var outcome = new int[reelCount];
            for (int reel = 0; reel < reelCount; reel++)
            {
                outcome[reel] = NextSymbol();
            }
            return outcome;
        }

        // Example: weights 1,4 give a ticket from 0 to 4. Ticket 0 is symbol 0, tickets 1-4 are symbol 1.
        private int NextSymbol()
        {
            int ticket = random.Next(totalWeight);
            for (int i = 0; i < symbols.Count; i++)
            {
                ticket -= symbols[i].weight;
                if (ticket < 0)
                {
                    return i;
                }
            }
            return symbols.Count - 1;
        }
    }
}
