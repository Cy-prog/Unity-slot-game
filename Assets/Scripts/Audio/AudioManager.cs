using UnityEngine;

namespace SlotGame.Audio
{
    /// <summary>
    /// Centralized audio controller for spin, reel tick, reel lock, and win fanfare SFX.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Audio Source")]
        [SerializeField] private AudioSource sfxSource;

        [Header("Sound Clips")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip spinStartClip;
        [SerializeField] private AudioClip reelTickClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winSmallClip;
        [SerializeField] private AudioClip winBigClip;
        [SerializeField] private AudioClip bonusTriggerClip;

        [Header("Volume Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 0.85f;

        private bool _isMuted;
        public bool IsMuted => _isMuted;

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = GetComponent<AudioSource>();
            }
        }

        public bool ToggleMute()
        {
            _isMuted = !_isMuted;
            if (sfxSource != null)
            {
                sfxSource.mute = _isMuted;
            }
            return _isMuted;
        }

        public void PlayButtonClick() => PlayOneShot(buttonClickClip, 0.7f);
        public void PlaySpinStart() => PlayOneShot(spinStartClip, 0.9f);
        public void PlayReelTick() => PlayOneShot(reelTickClip, 0.25f);
        public void PlayReelStop() => PlayOneShot(reelStopClip, 0.85f);
        public void PlayWinSmall() => PlayOneShot(winSmallClip, 0.95f);
        public void PlayWinBig() => PlayOneShot(winBigClip, 1.0f);
        public void PlayBonusTrigger() => PlayOneShot(bonusTriggerClip, 1.0f);

        private void PlayOneShot(AudioClip clip, float relativeVolume)
        {
            if (_isMuted || clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, masterVolume * relativeVolume);
        }
    }
}
