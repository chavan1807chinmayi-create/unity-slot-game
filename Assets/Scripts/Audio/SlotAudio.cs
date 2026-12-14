using UnityEngine;

namespace SlotGame.Audio
{
    /// <summary>Makes simple beep sounds in code, so the project needs no audio files.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class SlotAudio : MonoBehaviour
    {
        private const int SampleRate = 44100;

        private AudioSource source;
        private AudioClip spinClip;
        private AudioClip stopClip;
        private AudioClip winClip;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            spinClip = CreateTones("Spin", 0.06f, 300f, 400f, 500f);
            stopClip = CreateTones("Stop", 0.07f, 180f);
            winClip = CreateTones("Win", 0.12f, 523f, 659f, 784f, 1047f);
        }

        public void PlaySpin() => source.PlayOneShot(spinClip);
        public void PlayStop() => source.PlayOneShot(stopClip);
        public void PlayWin() => source.PlayOneShot(winClip);

        // Each frequency becomes one short note that fades out.
        private static AudioClip CreateTones(string clipName, float noteLength, params float[] frequencies)
        {
            int noteSamples = Mathf.RoundToInt(noteLength * SampleRate);
            var samples = new float[noteSamples * frequencies.Length];

            for (int i = 0; i < samples.Length; i++)
            {
                float frequency = frequencies[i / noteSamples];
                float fade = 1f - (float)(i % noteSamples) / noteSamples;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / SampleRate) * fade * 0.3f;
            }

            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
