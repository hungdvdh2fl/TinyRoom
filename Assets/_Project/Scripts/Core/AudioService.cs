using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyRoom.Core
{
    public enum SfxType
    {
        None = 0,
        LevelWin = 6,
        ButtonClick = 7,
        LevelFail = 8,
        LevelLose = 11,
        LevelEndWinRewardShimmer = 15,
        ItemTapBasket = 30,
        ItemTapTray = 31,
        ItemLandBasket = 32,
        ItemLandTray = 33,
        Deny = 34,
        TapMiss = 35,
        BasketComplete = 36,
        BasketLeave = 37,
        BasketAppear = 38,
        Unlock = 39,
        TrayWarning = 40,
        ItemsFlyOut = 41,
        BoosterWandStart = 44,
        BoosterWandSwoosh = 45,
        BoosterWandHit = 46
    }

    [Serializable]
    public class SfxEntry
    {
        public SfxType Type;
        public AudioClip[] Clips;
        public float Volume = 1f;
        public Vector2 PitchDeviation;
    }

    public class AudioService : MonoBehaviour
    {
        private const int SourceCount = 10;

        [SerializeField] private SfxEntry[] _entries;
        [SerializeField] private AudioClip _music;
        [SerializeField] private float _musicVolume = 0.6f;

        private static AudioService _instance;

        private readonly Dictionary<SfxType, SfxEntry> _map = new Dictionary<SfxType, SfxEntry>();
        private readonly Dictionary<SfxType, float> _lastPlayed = new Dictionary<SfxType, float>();
        private AudioSource[] _sources;
        private AudioSource _musicSource;
        private int _nextSource;

        public static AudioService Instance => _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (_entries != null)
            {
                foreach (SfxEntry entry in _entries)
                {
                    if (entry != null && entry.Clips != null && entry.Clips.Length > 0)
                    {
                        _map[entry.Type] = entry;
                    }
                }
            }
            _sources = new AudioSource[SourceCount];
            for (int i = 0; i < SourceCount; i++)
            {
                _sources[i] = gameObject.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
            }
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public static void Play(SfxType type, float minInterval = 0f, float volumeScale = 1f)
        {
            if (_instance != null)
            {
                _instance.PlaySound(type, minInterval, volumeScale);
            }
        }

        public void PlaySound(SfxType type, float minInterval, float volumeScale)
        {
            if (!_map.TryGetValue(type, out SfxEntry entry))
            {
                return;
            }
            float now = Time.unscaledTime;
            if (minInterval > 0f && _lastPlayed.TryGetValue(type, out float last) && now - last < minInterval)
            {
                return;
            }
            _lastPlayed[type] = now;
            AudioSource source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % _sources.Length;
            source.clip = entry.Clips[UnityEngine.Random.Range(0, entry.Clips.Length)];
            source.volume = entry.Volume * volumeScale;
            source.pitch = 1f + UnityEngine.Random.Range(entry.PitchDeviation.x, entry.PitchDeviation.y);
            source.Play();
        }

        public void PlayMusic()
        {
            if (_music == null || _musicSource.isPlaying)
            {
                return;
            }
            _musicSource.clip = _music;
            _musicSource.volume = _musicVolume;
            _musicSource.Play();
        }
    }
}
