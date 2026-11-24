using UnityEngine;

namespace ShadowBlade.Audio
{
    /// <summary>Sahne açıldığında çalınacak müziği AudioManager'a bildirir.</summary>
    public sealed class SceneMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        /// <summary>Bölüm kurucu, sahne başlamadan çalınacak parçayı değiştirebilir.</summary>
        public void SetClip(AudioClip newClip, float newVolume)
        {
            if (newClip != null)
                clip = newClip;
            volume = newVolume;
        }

        private void Start()
        {
            AudioManager.PlayMusic(clip, volume);
        }
    }
}
