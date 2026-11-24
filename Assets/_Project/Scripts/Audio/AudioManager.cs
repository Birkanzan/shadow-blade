using System.Collections;
using System.Collections.Generic;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Audio
{
    /// <summary>
    /// Sahneler arasında yaşayan tek ses yöneticisi: müzik (geçişli) ve efektler.
    /// Her sahnede bir kopyası olabilir; ilk açılan kalır, sonrakiler kendini siler.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private SoundLibrary library;
        [SerializeField, Min(1)] private int voices = 12;
        [SerializeField, Min(0f)] private float musicFadeTime = 0.8f;

        private static AudioManager instance;

        private readonly Dictionary<SfxId, SoundLibrary.Entry> map = new Dictionary<SfxId, SoundLibrary.Entry>();
        private readonly Dictionary<SfxId, float> lastPlayed = new Dictionary<SfxId, float>();
        private AudioSource music;
        private AudioSource[] pool;
        private int nextVoice;
        private float musicTrackVolume = 0.5f;
        private float musicFadeMultiplier = 1f;
        private Coroutine musicRoutine;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.ignoreListenerPause = true;

            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }

            if (library != null)
                foreach (var e in library.entries)
                    map[e.id] = e;

            GameSettings.Changed += ApplyMusicVolume;
        }

        private void OnDestroy()
        {
            if (instance != this)
                return;
            GameSettings.Changed -= ApplyMusicVolume;
            instance = null;
        }

        /// <summary>Efekt çalar. Yönetici yoksa sessizce hiçbir şey yapmaz.</summary>
        public static void Play(SfxId id, float volumeScale = 1f)
        {
            if (instance != null)
                instance.PlayInternal(id, volumeScale);
        }

        /// <summary>Müziği değiştirir; aynı parça zaten çalıyorsa dokunmaz.</summary>
        public static void PlayMusic(AudioClip clip, float volume)
        {
            if (instance != null)
                instance.PlayMusicInternal(clip, volume);
        }

        private void PlayInternal(SfxId id, float volumeScale)
        {
            if (!map.TryGetValue(id, out var entry) || entry.clips == null || entry.clips.Length == 0)
                return;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < entry.minInterval)
                return;
            lastPlayed[id] = now;

            AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
            AudioSource src = pool[nextVoice];
            nextVoice = (nextVoice + 1) % pool.Length;
            src.clip = clip;
            src.pitch = Random.Range(entry.pitch.x, entry.pitch.y);
            src.volume = entry.volume * volumeScale * GameSettings.SfxVolume;
            src.Play();
        }

        private void PlayMusicInternal(AudioClip clip, float volume)
        {
            if (clip == null || (music.clip == clip && music.isPlaying))
            {
                musicTrackVolume = volume;
                ApplyMusicVolume();
                return;
            }
            if (musicRoutine != null)
                StopCoroutine(musicRoutine);
            musicRoutine = StartCoroutine(SwitchMusic(clip, volume));
        }

        private IEnumerator SwitchMusic(AudioClip clip, float volume)
        {
            if (music.isPlaying)
            {
                for (float t = 0f; t < musicFadeTime; t += Time.unscaledDeltaTime)
                {
                    musicFadeMultiplier = 1f - t / musicFadeTime;
                    ApplyMusicVolume();
                    yield return null;
                }
            }

            music.clip = clip;
            musicTrackVolume = volume;
            music.Play();
            for (float t = 0f; t < musicFadeTime; t += Time.unscaledDeltaTime)
            {
                musicFadeMultiplier = t / musicFadeTime;
                ApplyMusicVolume();
                yield return null;
            }
            musicFadeMultiplier = 1f;
            ApplyMusicVolume();
            musicRoutine = null;
        }

        private void ApplyMusicVolume()
        {
            if (music != null)
                music.volume = musicTrackVolume * musicFadeMultiplier * GameSettings.MusicVolume;
        }
    }
}
