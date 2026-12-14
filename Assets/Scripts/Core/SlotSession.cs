namespace SlotGame.Core
{
    /// <summary>
    /// Game rules and player state: balance, bet, free spins and jackpot.
    /// It knows nothing about the screen, so rules can change without touching the UI.
    /// </summary>
    public class SlotSession
    {
        private readonly SlotConfig config;
        private int betIndex;
        private int jackpotHundredths; // Stored x100 so small contributions are not lost to rounding.
        private bool spinInProgress;

        public SlotSession(SlotConfig config)
        {
            this.config = config;
            Reset();
        }

        public int Balance { get; private set; }
        public int FreeSpins { get; private set; }
        public int Bet => config.betOptions[betIndex];
        public int Jackpot => jackpotHundredths / 100;
        public bool IsMaxBet => betIndex == config.betOptions.Length - 1;

        // The bet is locked during free spins, so they use the bet that won them.
        public bool CanLowerBet => !spinInProgress && FreeSpins == 0 && betIndex > 0;
        public bool CanRaiseBet => !spinInProgress && FreeSpins == 0 && !IsMaxBet;
        public bool CanAffordSpin => FreeSpins > 0 || Balance >= Bet;
        public bool IsBankrupt => FreeSpins == 0 && Balance < config.betOptions[0];

        public void Reset()
        {
            Balance = config.startingBalance;
            FreeSpins = 0;
            betIndex = 0;
            jackpotHundredths = config.jackpotStartValue * 100;
            spinInProgress = false;
        }

        public void ChangeBet(int step)
        {
            if ((step < 0 && CanLowerBet) || (step > 0 && CanRaiseBet))
            {
                betIndex += step > 0 ? 1 : -1;
            }
        }

        /// <summary>Takes the payment for a spin. Returns false if a spin cannot start.</summary>
        public bool TryStartSpin()
        {
            if (spinInProgress || !CanAffordSpin)
            {
                return false;
            }

            if (FreeSpins > 0)
            {
                FreeSpins--;
            }
            else
            {
                Balance -= Bet;
                jackpotHundredths += Bet * config.jackpotContributionPercent;
            }

            spinInProgress = true;
            return true;
        }

        /// <summary>Pays out for the symbols shown on the middle line.</summary>
        public SpinResult CompleteSpin(int[] outcome)
        {
            spinInProgress = false;

            // Win rule: every reel shows the same symbol.
            foreach (int symbolIndex in outcome)
            {
                if (symbolIndex != outcome[0])
                {
                    return new SpinResult(null, 0, 0);
                }
            }

            SymbolData symbol = config.symbols[outcome[0]];
            int linePayout = Bet * symbol.payoutMultiplier;
            int jackpotPayout = 0;

            if (symbol.triggersJackpot && IsMaxBet)
            {
                jackpotPayout = Jackpot;
                jackpotHundredths = config.jackpotStartValue * 100;
            }

            Balance += linePayout + jackpotPayout;
            FreeSpins += symbol.freeSpins;
            return new SpinResult(symbol, linePayout, jackpotPayout);
        }
    }
}
