using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioClip defaultClick;
    [SerializeField] private float musicFadeTime = 0.4f;

    private AudioSource _musicSource;
    private AudioSource _sfxSource;
    private AudioSource _uiSource;
    private readonly List<AudioClip> _musicStack = new List<AudioClip>();
    private float _fade = 1f;
    private Coroutine _switchRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        _musicSource = gameObject.AddComponent<AudioSource>();
        _musicSource.loop = true;
        _musicSource.playOnAwake = false;

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;

        _uiSource = gameObject.AddComponent<AudioSource>();
        _uiSource.playOnAwake = false;

        ApplyVolumes();
        GameSettings.Changed += ApplyVolumes;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            GameSettings.Changed -= ApplyVolumes;
    }

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (Instance == null || clip == null || !GameSettings.SfxEnabled)
            return;

        Instance._sfxSource.PlayOneShot(clip, volume);
    }

    public static void PlayUI(AudioClip clip)
    {
        if (Instance == null || clip == null || !GameSettings.UiSoundsEnabled)
            return;

        Instance._uiSource.PlayOneShot(clip);
    }

    public static void PlayClick()
    {
        if (Instance != null)
            PlayUI(Instance.defaultClick);
    }

    public static void PushMusic(AudioClip clip)
    {
        if (Instance == null || clip == null)
            return;

        Instance._musicStack.Add(clip);
        Instance.SwitchTo(clip);
    }

    public static void PopMusic(AudioClip clip)
    {
        if (Instance == null || clip == null)
            return;

        List<AudioClip> stack = Instance._musicStack;
        int index = stack.LastIndexOf(clip);
        if (index < 0)
            return;

        bool wasPlaying = index == stack.Count - 1;
        stack.RemoveAt(index);

        if (wasPlaying)
            Instance.SwitchTo(stack.Count > 0 ? stack[stack.Count - 1] : null);
    }

    private void SwitchTo(AudioClip clip)
    {
        if (_musicSource.clip == clip && _musicSource.isPlaying)
            return;

        if (_switchRoutine != null)
            StopCoroutine(_switchRoutine);

        _switchRoutine = StartCoroutine(SwitchRoutine(clip));
    }

    private IEnumerator SwitchRoutine(AudioClip clip)
    {
        if (_musicSource.isPlaying)
            yield return Fade(_fade, 0f);

        _musicSource.Stop();
        _musicSource.clip = clip;

        if (clip != null)
        {
            _musicSource.Play();
            yield return Fade(0f, 1f);
        }

        _switchRoutine = null;
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < musicFadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            _fade = Mathf.Lerp(from, to, elapsed / musicFadeTime);
            ApplyVolumes();
            yield return null;
        }

        _fade = to;
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        _musicSource.volume = GameSettings.EffectiveMusicVolume * _fade;
        _sfxSource.volume = GameSettings.EffectiveSfxVolume;
    }
}