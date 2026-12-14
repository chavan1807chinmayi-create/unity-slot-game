using System.Collections;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Views;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Game
{
    /// <summary>Connects the rules (SlotSession) with the screen (views) and player input.</summary>
    public class SlotMachineController : MonoBehaviour
    {
        [SerializeField] private SlotConfig config;
        [SerializeField] private ReelView[] reels;
        [SerializeField] private LeverView lever;
        [SerializeField] private HudView hud;
        [SerializeField] private SlotAudio slotAudio;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button leverButton;
        [SerializeField] private Button lowerBetButton;
        [SerializeField] private Button raiseBetButton;

        [Header("Popups")]
        [SerializeField] private GameObject restartPopup;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;
        [SerializeField] private GameObject paytablePopup;
        [SerializeField] private Button openPaytableButton;
        [SerializeField] private Button closePaytableButton;

        private SlotSession session;
        private SlotRandom slotRandom;
        private bool isSpinning;

        private bool IsPopupOpen => restartPopup.activeSelf || paytablePopup.activeSelf;

        private void Awake()
        {
            session = new SlotSession(config);
            slotRandom = new SlotRandom(config.symbols);

            spinButton.onClick.AddListener(Spin);
            leverButton.onClick.AddListener(Spin);
            lowerBetButton.onClick.AddListener(() => ChangeBet(-1));
            raiseBetButton.onClick.AddListener(() => ChangeBet(1));
            yesButton.onClick.AddListener(Restart);
            noButton.onClick.AddListener(() => restartPopup.SetActive(false));
            openPaytableButton.onClick.AddListener(() => paytablePopup.SetActive(true));
            closePaytableButton.onClick.AddListener(() => paytablePopup.SetActive(false));
        }

        private void Start()
        {
            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].Initialise(config.symbols, i);
            }
            restartPopup.SetActive(false);
            paytablePopup.SetActive(false);
            hud.ShowMessage("Press SPIN or pull the lever");
            hud.Refresh(session, isSpinning);
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                Spin();
            }
        }
#endif

        private void Spin()
        {
            if (isSpinning || IsPopupOpen)
            {
                return;
            }

            if (session.IsBankrupt)
            {
                restartPopup.SetActive(true);
                return;
            }

            if (!session.TryStartSpin())
            {
                hud.ShowMessage("Not enough credits. Lower your bet.");
                return;
            }

            StartCoroutine(SpinRoutine());
        }

        private IEnumerator SpinRoutine()
        {
            isSpinning = true;
            hud.ShowMessage("Spinning...");
            hud.Refresh(session, isSpinning);
            lever.Pull();
            slotAudio.PlaySpin();

            // The result is decided now. The animation only shows it, so timing cannot change it.
            int[] outcome = slotRandom.NextOutcome(reels.Length);

            int stoppedReels = 0;
            for (int i = 0; i < reels.Length; i++)
            {
                // Later reels turn more, so they stop one by one from left to right.
                StartCoroutine(reels[i].Spin(outcome[i], 4 + 2 * i, () =>
                {
                    stoppedReels++;
                    slotAudio.PlayStop();
                }));
            }
            yield return new WaitUntil(() => stoppedReels == reels.Length);

            SpinResult result = session.CompleteSpin(outcome);
            isSpinning = false;
            ShowResult(result);
            hud.Refresh(session, isSpinning);

            if (session.IsBankrupt)
            {
                yield return new WaitForSeconds(0.8f);
                restartPopup.SetActive(true);
            }
        }

        private void ShowResult(SpinResult result)
        {
            if (!result.IsWin)
            {
                hud.ShowMessage("No win. Try again!");
                return;
            }

            slotAudio.PlayWin();
            string message = result.JackpotPayout > 0
                ? $"JACKPOT! You win {result.TotalPayout}"
                : $"{result.WinningSymbol.name} line! You win {result.TotalPayout}";

            if (result.WinningSymbol.freeSpins > 0)
            {
                message += $"\n+{result.WinningSymbol.freeSpins} free spins";
            }
            hud.ShowMessage(message);
        }

        private void ChangeBet(int step)
        {
            session.ChangeBet(step);
            hud.Refresh(session, isSpinning);
        }

        private void Restart()
        {
            session.Reset();
            restartPopup.SetActive(false);
            hud.ShowMessage("New game. Good luck!");
            hud.Refresh(session, isSpinning);
        }
    }
}
