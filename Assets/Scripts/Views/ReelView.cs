using System;
using System.Collections;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Views
{
    /// <summary>
    /// Shows one reel. The reel is an endless loop of symbols. "position" says which symbol
    /// is on the middle line, and the fraction part is how far it has scrolled.
    /// </summary>
    public class ReelView : MonoBehaviour
    {
        [SerializeField] private Image[] cells;           // Ordered bottom to top.
        [SerializeField] private float cellHeight = 100f;

        [Header("Spin feel")]
        [SerializeField] private float speed = 18f;       // Symbols per second.
        [SerializeField] private float accelerateTime = 0.2f;
        [SerializeField] private float decelerateTime = 0.5f;
        [SerializeField] private float windUp = 0.3f;     // Small pull back before spinning.
        [SerializeField] private float overshoot = 0.2f;  // Goes a little past, then settles.
        [SerializeField] private float settleTime = 0.15f;

        private SymbolData[] symbols;
        private float position;

        public void Initialise(SymbolData[] symbolSet, int startSymbol)
        {
            symbols = symbolSet;
            position = startSymbol;
            Redraw();
        }

        /// <summary>Spins for at least "loops" full turns and stops on the target symbol.</summary>
        public IEnumerator Spin(int targetSymbol, int loops, Action onStopped)
        {
            int start = Mathf.RoundToInt(position);
            int stepsToTarget = Wrap(targetSymbol - start);
            int end = start + loops * symbols.Length + stepsToTarget;

            // 1. Wind up.
            yield return Move(start, start - windUp, 0.12f, Mathf.SmoothStep);

            // 2. Accelerate, cruise, decelerate. The speed never jumps between phases.
            float from = start - windUp;
            float to = end + overshoot;
            float rampDistance = speed * (accelerateTime + decelerateTime) / 2f;
            float cruiseTime = Mathf.Max(0f, (to - from - rampDistance) / speed);
            float totalTime = accelerateTime + cruiseTime + decelerateTime;

            for (float time = 0f; time < totalTime; time += Time.deltaTime)
            {
                position = from + DistanceAt(time, cruiseTime);
                Redraw();
                yield return null;
            }

            // 3. Settle back onto the exact symbol.
            yield return Move(to, end, settleTime, Mathf.SmoothStep);

            position = Wrap(end); // Keep the number small over many spins.
            Redraw();
            onStopped?.Invoke();
        }

        // Distance travelled after "time" seconds (physics: constant acceleration).
        private float DistanceAt(float time, float cruiseTime)
        {
            if (time < accelerateTime)
            {
                return speed * time * time / (2f * accelerateTime);
            }

            float distance = speed * accelerateTime / 2f;
            time -= accelerateTime;
            if (time < cruiseTime)
            {
                return distance + speed * time;
            }

            distance += speed * cruiseTime;
            time = Mathf.Min(time - cruiseTime, decelerateTime);
            return distance + speed * time - speed * time * time / (2f * decelerateTime);
        }

        private IEnumerator Move(float from, float to, float duration, Func<float, float, float, float> ease)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                position = ease(from, to, time / duration);
                Redraw();
                yield return null;
            }
            position = to;
            Redraw();
        }

        // Places the few visible cells; we reuse them instead of creating a long strip.
        private void Redraw()
        {
            int baseIndex = Mathf.FloorToInt(position);
            float fraction = position - baseIndex;
            int middle = cells.Length / 2;

            for (int i = 0; i < cells.Length; i++)
            {
                int offset = i - middle;
                cells[i].sprite = symbols[Wrap(baseIndex + offset)].sprite;
                cells[i].rectTransform.anchoredPosition = new Vector2(0f, (offset - fraction) * cellHeight);
            }
        }

        // Like %, but never negative.
        private int Wrap(int index)
        {
            return (index % symbols.Length + symbols.Length) % symbols.Length;
        }
    }
}
