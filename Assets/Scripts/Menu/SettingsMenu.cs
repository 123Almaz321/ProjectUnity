using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsMenu : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Toggle sfxToggle;
    [SerializeField] private Toggle uiSoundsToggle;
    [SerializeField] private AudioClip sfxPreview;
    [SerializeField] private float previewInterval = 0.15f;

    [Header("Text")]
    [SerializeField] private Slider textScaleSlider;


    private List<Vector2Int> _resolutions;
    private float _nextPreviewTime;

    private void Awake()
    {
        musicSlider.onValueChanged.AddListener(GameSettings.SetMusicVolume);
        musicToggle.onValueChanged.AddListener(OnMusicToggled);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        sfxToggle.onValueChanged.AddListener(OnSfxToggled);
        uiSoundsToggle.onValueChanged.AddListener(OnUiSoundsToggled);

        textScaleSlider.minValue = GameSettings.MinTextScale;
        textScaleSlider.maxValue = GameSettings.MaxTextScale;
        textScaleSlider.onValueChanged.AddListener(GameSettings.SetTextScale);

       
    }

    private void OnEnable()
    {
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        musicToggle.SetIsOnWithoutNotify(GameSettings.MusicEnabled);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        sfxToggle.SetIsOnWithoutNotify(GameSettings.SfxEnabled);
        uiSoundsToggle.SetIsOnWithoutNotify(GameSettings.UiSoundsEnabled);
        textScaleSlider.SetValueWithoutNotify(GameSettings.TextScale);

        musicSlider.interactable = GameSettings.MusicEnabled;
        sfxSlider.interactable = GameSettings.SfxEnabled;

    }

    private void OnMusicToggled(bool value)
    {
        GameSettings.SetMusicEnabled(value);
        musicSlider.interactable = value;
    }

    private void OnSfxToggled(bool value)
    {
        GameSettings.SetSfxEnabled(value);
        sfxSlider.interactable = value;
        if (value)
            AudioManager.Play(sfxPreview);
    }

    private void OnUiSoundsToggled(bool value)
    {
        GameSettings.SetUiSoundsEnabled(value);
        if (value)
            AudioManager.PlayClick();
    }

    private void OnSfxChanged(float value)
    {
        GameSettings.SetSfxVolume(value);

        if (Time.unscaledTime >= _nextPreviewTime)
        {
            AudioManager.Play(sfxPreview);
            _nextPreviewTime = Time.unscaledTime + previewInterval;
        }
    }

    private void FillResolutions()
    {
        _resolutions = GameSettings.GetResolutions();

        List<string> options = new List<string>();
        int selected = _resolutions.Count - 1;

        for (int i = 0; i < _resolutions.Count; i++)
        {
            options.Add(_resolutions[i].x + " x " + _resolutions[i].y);
            if (_resolutions[i] == GameSettings.Resolution)
                selected = i;
        }

    }

    private void OnResolutionChanged(int index)
    {
        if (index >= 0 && index < _resolutions.Count)
            GameSettings.SetResolution(_resolutions[index]);
    }
}