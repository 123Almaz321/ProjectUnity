using System.Collections;
using UnityEngine;

// One boxer. Put it on the player root (PlayerX / PlayerO).
// Moves freely around the ring (relative to the camera), always faces the opponent,
// can punch and hold block.
public class Fighter : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private string playerName = "X";
    [SerializeField] private int playerId = 1; // 1 = X, 2 = O

    [Header("Controls")]
    [SerializeField] private KeyCode upKey = KeyCode.W;
    [SerializeField] private KeyCode downKey = KeyCode.S;
    [SerializeField] private KeyCode leftKey = KeyCode.A;
    [SerializeField] private KeyCode rightKey = KeyCode.D;
    [SerializeField] private KeyCode punchKey = KeyCode.Space;
    [SerializeField] private KeyCode blockKey = KeyCode.LeftShift;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string idleState = "FightingIdle";
    [SerializeField] private string walkState = "Run";        // leave empty to use idle while moving
    [SerializeField] private string punchState = "Punching";
    [SerializeField] private string blockState = "Block";
    [SerializeField] private float crossFade = 0.1f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float turnSpeed = 15f;
    [SerializeField] private float minGap = 1f;               // fighters can't get closer than this

    [Header("Punch")]
    [SerializeField] private float punchRange = 1.6f;
    [SerializeField] private float punchHitDelay = 0.25f;     // when the fist connects in the animation
    [SerializeField] private float punchDuration = 0.6f;      // full punch length (cooldown)
    [SerializeField] private float punchDamage = 1f;
    [SerializeField] private float blockedDamage = 0.5f;

    [Header("Hit reaction")]
    [SerializeField] private float knockback = 0.4f;          // push distance on a clean hit
    [SerializeField] private float blockedKnockback = 0.2f;   // push distance on a blocked hit
    [SerializeField] private float hitStun = 0.3f;            // can't act after a clean hit

    public string PlayerName => playerName;
    public int PlayerId => playerId;
    public float Hp { get; private set; }
    public bool IsBlocking { get; private set; }

    private FightingGame _game;
    private Fighter _opponent;
    private Vector3 _arenaCenter;
    private Vector2 _arenaHalfSize;

    private bool _controlEnabled;
    private bool _punching;
    private bool _moving;
    private float _stunUntil;
    private Coroutine _punchRoutine;
    private string _currentState;

    // ===================== SETUP =====================

    public void Init(FightingGame game, Fighter opponent, float maxHp, Vector3 arenaCenter, Vector2 arenaHalfSize)
    {
        _game = game;
        _opponent = opponent;
        _arenaCenter = arenaCenter;
        _arenaHalfSize = arenaHalfSize;
        Hp = maxHp;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (animator != null)
            animator.applyRootMotion = false;

        FaceOpponent(true);
        Play(idleState, 0f, true);
    }

    public void SetControl(bool enabled)
    {
        _controlEnabled = enabled;
        if (!enabled)
        {
            IsBlocking = false;
            _moving = false;
        }
    }

    // ===================== UPDATE =====================

    private void Update()
    {
        if (_game == null)
            return;

        bool stunned = Time.time < _stunUntil;
        bool canAct = _controlEnabled && !stunned;

        // Block: hold the key (not while punching)
        IsBlocking = canAct && !_punching && Input.GetKey(blockKey);

        // Punch
        if (canAct && !_punching && !IsBlocking && Input.GetKeyDown(punchKey))
            _punchRoutine = StartCoroutine(PunchRoutine());

        // Movement (not while punching or blocking)
        Vector3 input = Vector3.zero;
        if (canAct && !_punching && !IsBlocking)
            input = ReadInput();

        _moving = input.sqrMagnitude > 0.01f;
        if (_moving)
            Move(input * moveSpeed * Time.deltaTime);

        FaceOpponent(false);
        UpdateAnimation();
    }

    // Camera-relative input: "up" = away from the camera
    private Vector3 ReadInput()
    {
        float h = (Input.GetKey(rightKey) ? 1f : 0f) - (Input.GetKey(leftKey) ? 1f : 0f);
        float v = (Input.GetKey(upKey) ? 1f : 0f) - (Input.GetKey(downKey) ? 1f : 0f);

        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 forward = cam != null ? cam.forward : Vector3.forward;
        Vector3 right = cam != null ? cam.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        return Vector3.ClampMagnitude(forward * v + right * h, 1f);
    }

    private void Move(Vector3 delta)
    {
        Vector3 newPos = transform.position + delta;

        // Keep a gap from the opponent (can't walk through them)
        Vector3 fromOpponent = newPos - _opponent.transform.position;
        fromOpponent.y = 0f;
        if (fromOpponent.magnitude < minGap)
        {
            if (fromOpponent.sqrMagnitude < 0.0001f)
                fromOpponent = -transform.forward;
            Vector3 pushed = _opponent.transform.position + fromOpponent.normalized * minGap;
            newPos.x = pushed.x;
            newPos.z = pushed.z;
        }

        // Stay inside the ring
        newPos.x = Mathf.Clamp(newPos.x, _arenaCenter.x - _arenaHalfSize.x, _arenaCenter.x + _arenaHalfSize.x);
        newPos.z = Mathf.Clamp(newPos.z, _arenaCenter.z - _arenaHalfSize.y, _arenaCenter.z + _arenaHalfSize.y);
        newPos.y = transform.position.y;

        transform.position = newPos;
    }

    private void FaceOpponent(bool instant)
    {
        Vector3 toOpponent = _opponent.transform.position - transform.position;
        toOpponent.y = 0f;
        if (toOpponent.sqrMagnitude < 0.001f)
            return;

        Quaternion target = Quaternion.LookRotation(toOpponent);
        transform.rotation = instant
            ? target
            : Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    // ===================== PUNCH =====================

    private IEnumerator PunchRoutine()
    {
        _punching = true;
        Play(punchState, 0.05f, true);

        yield return new WaitForSeconds(punchHitDelay);

        if (IsInRange())
            _opponent.TakeHit(this, punchDamage, blockedDamage);

        float rest = punchDuration - punchHitDelay;
        if (rest > 0f)
            yield return new WaitForSeconds(rest);

        _punching = false;
        _punchRoutine = null;
    }

    private bool IsInRange()
    {
        Vector3 diff = _opponent.transform.position - transform.position;
        diff.y = 0f;
        return diff.magnitude <= punchRange;
    }

    public void TakeHit(Fighter attacker, float damage, float damageWhenBlocked)
    {
        if (!_game.Playing)
            return;

        bool blocked = IsBlocking;
        Hp = Mathf.Max(0f, Hp - (blocked ? damageWhenBlocked : damage));

        // Push away from the attacker
        Vector3 pushDir = transform.position - attacker.transform.position;
        pushDir.y = 0f;
        pushDir.Normalize();
        Move(pushDir * (blocked ? blockedKnockback : knockback));

        // A clean hit interrupts the victim's punch and stuns them briefly
        if (!blocked)
        {
            if (_punchRoutine != null)
            {
                StopCoroutine(_punchRoutine);
                _punchRoutine = null;
            }
            _punching = false;
            _stunUntil = Time.time + hitStun;
        }

        _game.OnDamage(this);
    }

    // ===================== ANIMATION =====================

    private void UpdateAnimation()
    {
        if (_punching)
            return; // punch animation is already playing

        string target;
        if (IsBlocking)
            target = blockState;
        else if (_moving && !string.IsNullOrEmpty(walkState))
            target = walkState;
        else
            target = idleState;

        Play(target, crossFade);
    }

    private void Play(string state, float fade, bool force = false)
    {
        if (animator == null || string.IsNullOrEmpty(state))
            return;
        if (!force && state == _currentState)
            return;

        _currentState = state;
        animator.CrossFadeInFixedTime(state, fade, 0, 0f);
    }
}