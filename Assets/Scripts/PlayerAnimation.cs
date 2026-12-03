using UnityEngine;
public class PlayerAnimation : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Animator animator;          
    [SerializeField] private PlayerController player;   

    [Header("Имена состояний в Animator Controller")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string idleBallState = "IdleBall";
    [SerializeField] private string runState = "Run";
    [SerializeField] private string throwState = "Throw";

    [Header("Настройки")]
    [SerializeField] private float runThreshold = 0.3f;
    [SerializeField] private float crossFade = 0.15f;     
    [SerializeField] private float throwLockTime = 0.6f; 
    [SerializeField] private float runAnimSpeedAtMax = 1.3f; 
    [SerializeField] private float maxRunSpeed = 6f;

    private string _currentState;
    private float _throwUntil;

    private void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerController>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        animator.applyRootMotion = false; 
    }

    private void Start()
    {
        Play(idleState, 0f);
    }

    public void PlayThrow()
    {
        _throwUntil = Time.time + throwLockTime;
        Play(throwState, 0.05f, force: true);
    }

    private void Update()
    {
        if (Time.time < _throwUntil)
        {
            animator.speed = 1f;
            return;
        }

        float speed = player.HorizontalSpeed;
        bool running = speed > runThreshold;

        string target;
        if (running)
            target = runState;
        else if (player.HasBall)
            target = idleBallState;
        else
            target = idleState;

        animator.speed = running
            ? Mathf.Lerp(1f, runAnimSpeedAtMax, Mathf.Clamp01(speed / maxRunSpeed))
            : 1f;

        Play(target, crossFade);
    }

    private void Play(string state, float fade, bool force = false)
    {
        if (!force && state == _currentState)
            return;

        _currentState = state;
        animator.CrossFadeInFixedTime(state, fade);
    }
}