using System.Collections.Generic;
using UnityEngine;

public sealed class GameAudio : MonoBehaviour
{
    private static GameAudio _instance;
    private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
    private AudioSource[] _voices;
    private int _next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (_instance == null) new GameObject("GameAudio").AddComponent<GameAudio>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        foreach (var clip in Resources.LoadAll<AudioClip>("Audio/Game"))
        {
            _clips[clip.name] = clip;
        }

        _voices = new AudioSource[20];
        for (int i = 0; i < _voices.Length; i++)
        {
            var voice = new GameObject("SFX_" + i);
            voice.transform.SetParent(transform);
            _voices[i] = voice.AddComponent<AudioSource>();
            _voices[i].playOnAwake = false;
            _voices[i].minDistance = 3f;
            _voices[i].maxDistance = 24f;
            _voices[i].rolloffMode = AudioRolloffMode.Linear;
        }
        PlayAmbience("city_rain", 0.12f);
        PlayAmbience("light_hum", 0.075f);
        var music = gameObject.AddComponent<DynamicCombatMusic>();
        music.Initialize(CreateMusic("menu_ambient"), CreateMusic("run_darksynth"));
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private AudioSource CreateMusic(string name)
    {
        var clip = Resources.Load<AudioClip>("Audio/Music/" + name);
        if (clip == null) return null;

        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.priority = 0;
        source.clip = clip;
        return source;
    }

    private void PlayAmbience(string name, float volume)
    {
        if (!_clips.TryGetValue(name, out AudioClip clip)) return;
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = volume;
        source.spatialBlend = 0;
        source.Play();
    }

    public static void Play(string name, Vector3 position, bool spatial = false, float volume = 1f, float pitch = 1f)
    {
        if (_instance == null) Boot();
        if (_instance == null || !_instance._clips.TryGetValue(name, out AudioClip clip)) return;
        AudioSource source = null;
        for (int i = 0; i < _instance._voices.Length; i++)
        {
            int index = (_instance._next + i) % _instance._voices.Length;
            if (_instance._voices[index].isPlaying) continue;
            source = _instance._voices[index];
            _instance._next = (index + 1) % _instance._voices.Length;
            break;
        }
        if (source == null) return;
        source.transform.position = position;
        source.spatialBlend = spatial ? 0.8f : 0f;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = Mathf.Clamp(pitch, 0.75f, 1.25f);
        source.clip = clip;
        source.Play();
    }
}
