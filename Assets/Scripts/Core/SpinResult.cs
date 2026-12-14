namespace SlotGame.Core
{
    /// <summary>What the player got from one spin.</summary>
    public readonly struct SpinResult
    {
        public readonly SymbolData WinningSymbol;
        public readonly int LinePayout;
        public readonly int JackpotPayout;

        public SpinResult(SymbolData winningSymbol, int linePayout, int jackpotPayout)
        {
            WinningSymbol = winningSymbol;
            LinePayout = linePayout;
            JackpotPayout = jackpotPayout;
        }

        public bool IsWin => WinningSymbol != null;
        public int TotalPayout => LinePayout + JackpotPayout;
    }
}
