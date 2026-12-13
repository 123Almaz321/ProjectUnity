using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Fighter : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private string playerName = "X";
    [SerializeField] private int playerId = 1;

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
    [SerializeField] private string walkState = "Run";
    [SerializeField] private string punchState = "Punching";
    [SerializeField] private string blockState = "Block";
    [SerializeField] private string fallState = "FallingDown";
    [SerializeField] private float crossFade = 0.1f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float turnSpeed = 15f;
    [SerializeField] private float minGap = 1f;

    [Header("Punch")]
    [SerializeField] private float punchRange = 1.6f;
    [SerializeField] private float punchHitDelay = 0.25f;
    [SerializeField] private float punchDuration = 0.6f;
    [SerializeField] private float punchDamage = 1f;
    [SerializeField] private float blockedDamage = 0.5f;

    [Header("Block")]
    [SerializeField] private float blockMaxTime = 1.5f;
    [SerializeField] private float blockCooldown = 1f;
    [SerializeField] private float blockRegenTime = 1f;
    [SerializeField] private Slider blockBar;

    [Header("Effects")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private GameObject blockEffectPrefab;
    [SerializeField] private Vector3 effectOffset = new Vector3(0f, 0.3f, 0f);
    [SerializeField] private float effectLifetime = 1.5f;

    [Header("Hit reaction")]
    [SerializeField] private float knockback = 0.4f;
    [SerializeField] private float blockedKnockback = 0.2f;
    [SerializeField] private float hitStun = 0.3f;

    public string PlayerName => playerName;
    public int PlayerId => playerId;
    public float Hp { get; private set; }
    public bool IsBlocking { get; private set; }

    private FightingGame _game;
    private Fighter _opponent;
    private Vector3 _arenaCenter;
    private Vector2 _arenaHalfSize;

    private bool _controlEnabled;
    private bool _down;
    private bool _punching;
    private bool _moving;
    private float _stunUntil;
    private Coroutine _punchRoutine;
    private string _currentState;

    private float _blockEnergy = 1f;
    private bool _blockOnCooldown;
    private float _cooldownStart;
    private float _cooldownFrom;
    private bool _waitForBlockRelease;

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

        if (blockBar != null)
        {
            blockBar.minValue = 0f;
            blockBar.maxValue = 1f;
            blockBar.value = 1f;
            blockBar.interactable = false;
        }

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

    private void Update()
    {
        if (_game == null || _down)
            return;

        bool stunned = Time.time < _stunUntil;
        bool canAct = _controlEnabled && !stunned;

        UpdateBlock(canAct);

        if (canAct && !_punching && !IsBlocking && Input.GetKeyDown(punchKey))
            _punchRoutine = StartCoroutine(PunchRoutine());

        Vector3 input = Vector3.zero;
        if (canAct && !_punching && !IsBlocking)
            input = ReadInput();

        _moving = input.sqrMagnitude > 0.01f;
        if (_moving)
            Move(input * moveSpeed * Time.deltaTime);

        FaceOpponent(false);
        UpdateAnimation();
    }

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

    private void UpdateBlock(bool canAct)
    {
        bool keyHeld = Input.GetKey(blockKey);
        if (!keyHeld)
            _waitForBlockRelease = false;

        bool wantsBlock = canAct && !_punching && keyHeld
            && !_blockOnCooldown && !_waitForBlockRelease && _blockEnergy > 0f;

        if (wantsBlock)
        {
            _blockEnergy -= Time.deltaTime / blockMaxTime;
            if (_blockEnergy <= 0f)
            {
                _blockEnergy = 0f;
                wantsBlock = false;
                _waitForBlockRelease = true;
                StartBlockCooldown();
            }
        }
        else if (_blockOnCooldown)
        {
            float t = (Time.time - _cooldownStart) / blockCooldown;
            _blockEnergy = Mathf.Lerp(_cooldownFrom, 1f, t);
            if (t >= 1f)
            {
                _blockEnergy = 1f;
                _blockOnCooldown = false;
            }
        }
        else
        {
            _blockEnergy = Mathf.Min(1f, _blockEnergy + Time.deltaTime / blockRegenTime);
        }

        IsBlocking = wantsBlock;

        if (blockBar != null)
            blockBar.value = _blockEnergy;
    }

    private void StartBlockCooldown()
    {
        _blockOnCooldown = true;
        _cooldownStart = Time.time;
        _cooldownFrom = _blockEnergy;
    }

    private void Move(Vector3 delta)
    {
        Vector3 newPos = transform.position + delta;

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

        SpawnEffect(blocked ? blockEffectPrefab : hitEffectPrefab);

        Vector3 pushDir = transform.position - attacker.transform.position;
        pushDir.y = 0f;
        pushDir.Normalize();
        Move(pushDir * (blocked ? blockedKnockback : knockback));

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

    public void Fall()
    {
        if (_down)
            return;

        _down = true;
        SetControl(false);

        if (_punchRoutine != null)
        {
            StopCoroutine(_punchRoutine);
            _punchRoutine = null;
        }
        _punching = false;
        IsBlocking = false;

        Play(fallState, 0.1f, true);
    }

    private void SpawnEffect(GameObject prefab)
    {
        if (prefab == null)
            return;

        GameObject effect = Instantiate(prefab, HeadPosition() + effectOffset, Quaternion.identity);
        Destroy(effect, effectLifetime);
    }

    private Vector3 HeadPosition()
    {
        if (animator != null && animator.isHuman)
        {
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null)
                return head.position;
        }

        return transform.position + Vector3.up * 1.5f;
    }

    private void UpdateAnimation()
    {
        if (_punching)
            return;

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