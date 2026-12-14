using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Views
{
    /// <summary>Balance, bet, jackpot and message texts.</summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] private Text balanceText;
        [SerializeField] private Text betText;
        [SerializeField] private Text jackpotText;
        [SerializeField] private Text freeSpinsText;
        [SerializeField] private Text messageText;
        [SerializeField] private Button spinButton;
        [SerializeField] private Button lowerBetButton;
        [SerializeField] private Button raiseBetButton;

        public void Refresh(SlotSession session, bool isSpinning)
        {
            balanceText.text = $"CREDITS\n{session.Balance}";
            betText.text = $"BET\n{session.Bet}";
            jackpotText.text = $"JACKPOT\n{session.Jackpot}";
            freeSpinsText.text = $"FREE SPINS\n{session.FreeSpins}";
            spinButton.interactable = !isSpinning;
            lowerBetButton.interactable = session.CanLowerBet;
            raiseBetButton.interactable = session.CanRaiseBet;
        }

        public void ShowMessage(string message)
        {
            messageText.text = message;
        }
    }
}
