using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasScaler))]
public class UIScale : MonoBehaviour
{
    private CanvasScaler _scaler;
    private Vector2 _baseResolution;

    private void Awake()
    {
        _scaler = GetComponent<CanvasScaler>();
        _baseResolution = _scaler.referenceResolution;
    }

    private void OnEnable()
    {
        GameSettings.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Apply;
    }

    private void Apply()
    {
        _scaler.referenceResolution = _baseResolution / GameSettings.TextScale;
    }
}