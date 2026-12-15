using System;
using System.Collections.Generic;
using UnityEngine;

public static class GameSettings
{
    private const string MusicVolumeKey = "MusicVolume";
    private const string MusicEnabledKey = "MusicEnabled";
    private const string SfxVolumeKey = "SfxVolume";
    private const string SfxEnabledKey = "SfxEnabled";
    private const string UiSoundsEnabledKey = "UiSoundsEnabled";
    private const string TextScaleKey = "TextScale";
    private const string FullscreenKey = "Fullscreen";
    private const string WidthKey = "ResolutionWidth";
    private const string HeightKey = "ResolutionHeight";

    public const float MinTextScale = 0.8f;
    public const float MaxTextScale = 1.4f;

    public static float MusicVolume { get; private set; } = 0.6f;
    public static bool MusicEnabled { get; private set; } = true;
    public static float SfxVolume { get; private set; } = 1f;
    public static bool SfxEnabled { get; private set; } = true;
    public static bool UiSoundsEnabled { get; private set; } = true;
    public static float TextScale { get; private set; } = 1f;
    public static bool Fullscreen { get; private set; } = true;
    public static Vector2Int Resolution { get; private set; }

    public static float EffectiveMusicVolume => MusicEnabled ? MusicVolume : 0f;
    public static float EffectiveSfxVolume => SfxEnabled ? SfxVolume : 0f;

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 0.6f);
        MusicEnabled = PlayerPrefs.GetInt(MusicEnabledKey, 1) == 1;
        SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
        SfxEnabled = PlayerPrefs.GetInt(SfxEnabledKey, 1) == 1;
        UiSoundsEnabled = PlayerPrefs.GetInt(UiSoundsEnabledKey, 1) == 1;
        TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(TextScaleKey, 1f), MinTextScale, MaxTextScale);
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
        Resolution = new Vector2Int(
            PlayerPrefs.GetInt(WidthKey, Screen.currentResolution.width),
            PlayerPrefs.GetInt(HeightKey, Screen.currentResolution.height));

        ApplyScreen();
    }

    public static void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
        SaveAndNotify();
    }

    public static void SetMusicEnabled(bool value)
    {
        MusicEnabled = value;
        PlayerPrefs.SetInt(MusicEnabledKey, value ? 1 : 0);
        SaveAndNotify();
    }

    public static void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
        SaveAndNotify();
    }

    public static void SetSfxEnabled(bool value)
    {
        SfxEnabled = value;
        PlayerPrefs.SetInt(SfxEnabledKey, value ? 1 : 0);
        SaveAndNotify();
    }

    public static void SetUiSoundsEnabled(bool value)
    {
        UiSoundsEnabled = value;
        PlayerPrefs.SetInt(UiSoundsEnabledKey, value ? 1 : 0);
        SaveAndNotify();
    }

    public static void SetTextScale(float value)
    {
        TextScale = Mathf.Clamp(value, MinTextScale, MaxTextScale);
        PlayerPrefs.SetFloat(TextScaleKey, TextScale);
        SaveAndNotify();
    }

    public static void SetFullscreen(bool value)
    {
        Fullscreen = value;
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        ApplyScreen();
        SaveAndNotify();
    }

    public static void SetResolution(Vector2Int value)
    {
        Resolution = value;
        PlayerPrefs.SetInt(WidthKey, value.x);
        PlayerPrefs.SetInt(HeightKey, value.y);
        ApplyScreen();
        SaveAndNotify();
    }

    public static List<Vector2Int> GetResolutions()
    {
        List<Vector2Int> result = new List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(r.width, r.height);
            if (!result.Contains(size))
                result.Add(size);
        }

        result.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return result;
    }

    private static void ApplyScreen()
    {
        FullScreenMode mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        if (Resolution.x > 0 && Resolution.y > 0)
            Screen.SetResolution(Resolution.x, Resolution.y, mode);
        else
            Screen.fullScreenMode = mode;
    }

    private static void SaveAndNotify()
    {
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}