using System.Collections;
using UnityEngine;
using TMPro;

public class TextPop : MonoBehaviour
{
    [SerializeField] private float startScale = 3f;

    public float StartScale => startScale;

    public static IEnumerator Show(TMP_Text text, string value, float duration)
    {
        TextPop settings = text.GetComponent<TextPop>();
        float start = settings != null ? settings.StartScale : 3f;
        Transform target = text.transform;

        text.text = value;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - (1f - p) * (1f - p);
            target.localScale = Vector3.one * Mathf.Lerp(start, 1f, eased);
            yield return null;
        }

        target.localScale = Vector3.one;
    }
}