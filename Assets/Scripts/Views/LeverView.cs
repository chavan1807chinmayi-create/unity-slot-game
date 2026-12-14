using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Views
{
    /// <summary>Plays the lever pull by swapping the two lever images.</summary>
    public class LeverView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Sprite upSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private float downTime = 0.3f;

        public void Pull()
        {
            StopAllCoroutines();
            StartCoroutine(PullRoutine());
        }

        private IEnumerator PullRoutine()
        {
            image.sprite = downSprite;
            yield return new WaitForSeconds(downTime);
            image.sprite = upSprite;
        }
    }
}
