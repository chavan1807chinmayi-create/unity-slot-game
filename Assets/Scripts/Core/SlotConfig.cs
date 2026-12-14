using System;
using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>One symbol that can appear on a reel.</summary>
    [Serializable]
    public class SymbolData
    {
        public string name;
        public Sprite sprite;

        [Tooltip("Higher weight means the symbol appears more often.")]
        [Min(1)] public int weight = 1;

        [Tooltip("Win = bet x this value, when every reel shows this symbol.")]
        [Min(0)] public int payoutMultiplier;

        [Tooltip("Free spins given by a winning line of this symbol.")]
        [Min(0)] public int freeSpins;

        [Tooltip("A winning line of this symbol at the highest bet also pays the jackpot.")]
        public bool triggersJackpot;
    }

    /// <summary>All game balancing values, editable in the Inspector without touching code.</summary>
    [CreateAssetMenu(menuName = "Slot Game/Slot Config")]
    public class SlotConfig : ScriptableObject
    {
        public SymbolData[] symbols;
        [Tooltip("Allowed bets, lowest first.")]
        public int[] betOptions = { 10, 50, 100 };
        [Min(0)] public int startingBalance = 1000;
        [Min(0)] public int jackpotStartValue = 500;
        [Tooltip("Percent of every paid bet that is added to the jackpot.")]
        [Range(0, 100)] public int jackpotContributionPercent = 5;
    }
}
