using UnityEngine;

public class SceneMusic : MonoBehaviour
{
    [SerializeField] private AudioClip music;

    private bool _pushed;

    private void Start()
    {
        AudioManager.PushMusic(music);
        _pushed = true;
    }

    private void OnDestroy()
    {
        if (_pushed)
            AudioManager.PopMusic(music);
    }
}