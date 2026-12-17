using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class Ball : MonoBehaviour
{
    public enum BallState { Free, Held, Flying }

    [Header("Pickup")]
    [SerializeField] private float pickupRadius = 1.1f;
    [SerializeField] private float maxPickupHeight = 2.3f;
    [SerializeField] private float pickupBlockTime = 0.4f;
    [SerializeField] private float fallResetHeight = -3f;

    [Header("Dribble")]
    [SerializeField] private float idleDribbleRate = 1.8f;
    [SerializeField] private float runDribbleRate = 3.2f;
    [SerializeField] private float runSpeedForMaxRate = 5f;
    [SerializeField] private float raiseSpeed = 8f;
    [SerializeField] private float spinSpeed = 360f;

    [Header("Sounds")]
    [SerializeField] private AudioClip dribbleClip;
    [SerializeField] private float dribbleVolume = 0.6f;

    public BallState State { get; private set; } = BallState.Free;
    public PlayerController Holder { get; private set; }
    public PlayerController LastShooter { get; private set; }
    public bool PassedUpThroughHoop { get; private set; }
    public Rigidbody Rb { get; private set; }

    private Collider _collider;
    private BasketballCourt _court;
    private float _pickupBlockedUntil;
    private float _radius;

    private float _dribblePhase;
    private float _holdBlend;
    private int _lastBounce;

    private void Awake()
    {
        Rb = GetComponent<Rigidbody>();
        _collider = GetComponent<Collider>();

        SphereCollider sphere = GetComponent<SphereCollider>();
        _radius = sphere.radius * transform.lossyScale.x;
    }

    public void Init(BasketballCourt court)
    {
        _court = court;
    }

    private void Update()
    {
        if (_court == null || State == BallState.Held)
            return;

        if (transform.position.y < fallResetHeight)
        {
            _court.ResetBall();
            return;
        }

        if (Time.time < _pickupBlockedUntil || transform.position.y > maxPickupHeight)
            return;

        foreach (PlayerController player in _court.Players)
        {
            if (!player.CanPickUp) continue;

            Vector3 diff = player.transform.position - transform.position;
            diff.y = 0f;

            if (diff.magnitude < pickupRadius)
            {
                player.GiveBall(this);
                break;
            }
        }
    }

    private void LateUpdate()
    {
        if (State != BallState.Held || Holder == null)
            return;

        float speed = Holder.HorizontalSpeed;
        float rate = Mathf.Lerp(idleDribbleRate, runDribbleRate, Mathf.Clamp01(speed / runSpeedForMaxRate));
        _dribblePhase += rate * Time.deltaTime;

        Vector3 hand = Holder.DribblePoint.position;
        float floorY = Holder.FloorY + _radius;

        float height01 = Mathf.Abs(Mathf.Cos(_dribblePhase * Mathf.PI));
        Vector3 dribblePosition = new Vector3(hand.x, Mathf.Lerp(floorY, hand.y, height01), hand.z);

        float targetBlend = Holder.IsCharging ? 1f : 0f;
        _holdBlend = Mathf.MoveTowards(_holdBlend, targetBlend, raiseSpeed * Time.deltaTime);

        transform.position = Vector3.Lerp(dribblePosition, Holder.HoldPoint.position, _holdBlend);

        if (_holdBlend < 0.5f)
        {
            transform.Rotate(Holder.transform.right, spinSpeed * rate / 2f * Time.deltaTime, Space.World);

            int bounce = Mathf.FloorToInt(_dribblePhase + 0.5f);
            if (bounce != _lastBounce)
            {
                _lastBounce = bounce;
                AudioManager.Play(dribbleClip, dribbleVolume);
            }
        }
    }

    public void MarkPassedUpThroughHoop()
    {
        PassedUpThroughHoop = true;
    }

    public void Attach(PlayerController holder)
    {
        PassedUpThroughHoop = false;
        Holder = holder;
        State = BallState.Held;
        Rb.isKinematic = true;
        _collider.enabled = false;

        _dribblePhase = 0f;
        _holdBlend = 0f;
        _lastBounce = 0;
        transform.position = holder.DribblePoint.position;
    }

    public void Launch(Vector3 velocity, PlayerController shooter)
    {
        PassedUpThroughHoop = false;
        Holder = null;
        LastShooter = shooter;
        State = BallState.Flying;

        transform.position = shooter.HoldPoint.position;
        Rb.position = shooter.HoldPoint.position;

        _collider.enabled = true;
        Rb.isKinematic = false;
        Rb.linearVelocity = velocity;
        Rb.angularVelocity = Vector3.zero;

        _pickupBlockedUntil = Time.time + pickupBlockTime;
        StartCoroutine(IgnoreShooterBriefly(shooter.Col));
    }

    public void ResetTo(Vector3 position)
    {
        PassedUpThroughHoop = false;
        StopAllCoroutines();
        Holder = null;
        LastShooter = null;
        State = BallState.Free;

        _collider.enabled = true;
        Rb.isKinematic = false;
        Rb.linearVelocity = Vector3.zero;
        Rb.angularVelocity = Vector3.zero;
        Rb.position = position;
        transform.position = position;

        _pickupBlockedUntil = 0f;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (State == BallState.Flying)
            State = BallState.Free;
    }

    private IEnumerator IgnoreShooterBriefly(Collider shooterCollider)
    {
        Physics.IgnoreCollision(_collider, shooterCollider, true);
        yield return new WaitForSeconds(0.3f);
        Physics.IgnoreCollision(_collider, shooterCollider, false);
    }
}