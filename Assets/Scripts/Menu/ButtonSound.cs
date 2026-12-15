using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;

    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(PlayClick);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverClip != null && _button.interactable)
            AudioManager.PlayUI(hoverClip);
    }

    private void PlayClick()
    {
        if (clickClip != null)
            AudioManager.PlayUI(clickClip);
        else
            AudioManager.PlayClick();
    }
}