using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BasketballCourt : MonoBehaviour
{
    [Header("Objects")]
    [SerializeField] private PlayerController[] players;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Ball ball;
    [SerializeField] private Transform ballSpawn;
    [SerializeField] private Transform hoopTarget;

    [Header("Rules")]
    [SerializeField] private int pointsToWin = 3;
    [SerializeField] private float matchTime = 60f;
    [SerializeField] private float pauseAfterScore = 1.5f;
    [SerializeField] private float countdownStep = 1f;

    [Header("Shot arc")]
    [SerializeField] private float arcHeight = 1.2f;
    [SerializeField] private float arcHeightPerMeter = 0.15f;

    [Header("Ball reset")]
    [SerializeField] private KeyCode resetKey = KeyCode.R;
    [SerializeField] private Transform courtCenter;
    [SerializeField] private Vector2 courtHalfSize = new Vector2(6f, 10f);
    [SerializeField] private float outOfBoundsResetTime = 2f;
    [SerializeField] private float idleHintDelay = 4f;

    [Header("UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text infoText;

    [Header("Sounds")]
    [SerializeField] private AudioClip scoreClip;

    [Header("Ball possession UI")]
    [SerializeField] private TMP_Text possessionText;
    [SerializeField] private Image possessionImage;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color colorX = new Color(0.25f, 0.5f, 1f);
    [SerializeField] private Color colorO = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private Color colorFree = Color.white;

    public PlayerController[] Players => players;
    public Transform HoopTarget => hoopTarget;

    private readonly int[] _score = new int[3];
    private float _timeLeft;
    private bool _playing;
    private bool _goldenPoint;
    private bool _finished;
    private int _lastPossession = -1;
    private float _freeBallTime;
    private float _outOfBoundsTime;
    private bool _showingResetHint;

    private void Start()
    {
        foreach (PlayerController p in players)
            p.Init(this);
        ball.Init(this);

        _timeLeft = matchTime;
        UpdateUI();
        UpdatePossession(true);
        StartCoroutine(Kickoff());
    }

    private void Update()
    {
        UpdatePossession(false);
        UpdateBallReset();

        if (!_playing || _goldenPoint)
            return;

        _timeLeft -= Time.deltaTime;

        if (_timeLeft <= 0f)
        {
            _timeLeft = 0f;

            if (_score[1] != _score[2])
            {
                EndMatch(_score[1] > _score[2] ? 1 : 2);
            }
            else
            {
                _goldenPoint = true;
                infoText.text = "Golden ball! Next basket wins";
            }
        }

        UpdateUI();
    }

    private IEnumerator Kickoff()
    {
        SetControl(false);
        ResetPositions();

        for (int i = 3; i > 0; i--)
            yield return TextPop.Show(infoText, i.ToString(), countdownStep);

        SetControl(true);
        _playing = true;

        yield return TextPop.Show(infoText, "GO!", 0.6f);
        if (infoText.text == "GO!")
            infoText.text = _goldenPoint ? "Golden ball!" : "";
    }

    private void ResetPositions()
    {
        for (int i = 0; i < players.Length; i++)
            players[i].ResetTo(spawnPoints[i]);

        ResetBall();
    }

    private void UpdateBallReset()
    {
        if (!_playing)
        {
            HideResetHint();
            return;
        }

        if (Input.GetKeyDown(resetKey))
        {
            ResetBall();
            return;
        }

        if (ball.Holder != null)
        {
            _freeBallTime = 0f;
            _outOfBoundsTime = 0f;
            HideResetHint();
            return;
        }

        _freeBallTime += Time.deltaTime;

        if (!IsInsideCourt(ball.transform.position))
        {
            _outOfBoundsTime += Time.deltaTime;

            if (_outOfBoundsTime >= outOfBoundsResetTime)
            {
                ResetBall();
                return;
            }

            int secondsLeft = Mathf.CeilToInt(outOfBoundsResetTime - _outOfBoundsTime);
            ShowResetHint("Ball out!\n<size=60%>Reset in " + secondsLeft + "</size>");
            return;
        }

        _outOfBoundsTime = 0f;

        if (_freeBallTime >= idleHintDelay)
            ShowResetHint("Press " + resetKey + " to reset the ball");
        else
            HideResetHint();
    }

    private bool IsInsideCourt(Vector3 position)
    {
        Vector3 center = courtCenter != null ? courtCenter.position : ballSpawn.position;
        return Mathf.Abs(position.x - center.x) <= courtHalfSize.x
            && Mathf.Abs(position.z - center.z) <= courtHalfSize.y;
    }

    private void ShowResetHint(string message)
    {
        if (!_showingResetHint && !string.IsNullOrEmpty(infoText.text))
            return;

        _showingResetHint = true;
        infoText.text = message;
    }

    private void HideResetHint()
    {
        if (!_showingResetHint)
            return;

        _showingResetHint = false;
        infoText.text = "";
    }

    public void ResetBall()
    {
        _freeBallTime = 0f;
        _outOfBoundsTime = 0f;
        HideResetHint();
        if (ball.Holder != null)
            ball.Holder.TakeBall();

        ball.ResetTo(ballSpawn.position);
    }

    private void SetControl(bool enabled)
    {
        foreach (PlayerController p in players)
            p.SetControl(enabled);
    }

    public void OnScored()
    {
        if (!_playing || _finished || ball.LastShooter == null)
            return;

        HideResetHint();
        int scorer = ball.LastShooter.PlayerId;
        _score[scorer]++;
        AudioManager.Play(scoreClip);
        _playing = false;
        UpdateUI();

        StartCoroutine(AfterScore(scorer));
    }

    private IEnumerator AfterScore(int scorer)
    {
        SetControl(false);
        infoText.text = Name(scorer) + " scores!";
        yield return new WaitForSeconds(pauseAfterScore);

        if (_score[scorer] >= pointsToWin || _goldenPoint)
            EndMatch(scorer);
        else
            StartCoroutine(Kickoff());
    }

    private void EndMatch(int winner)
    {
        if (_finished) return;

        _finished = true;
        _playing = false;
        SetControl(false);
        infoText.text = Name(winner) + " wins!";
        StartCoroutine(FinishAfterDelay(winner));
    }

    private IEnumerator FinishAfterDelay(int winner)
    {
        yield return new WaitForSeconds(2f);
        MiniGameBridge.Finish(winner);
    }

    public Vector3 CalculateShotVelocity(Vector3 start, float multiplier)
    {
        Vector3 target = hoopTarget.position;
        Vector3 flatDir = new Vector3(target.x - start.x, 0f, target.z - start.z);
        float distance = flatDir.magnitude;
        flatDir = distance > 0.001f ? flatDir / distance : Vector3.forward;

        float g = -Physics.gravity.y;
        float apexY = Mathf.Max(start.y, target.y) + arcHeight + arcHeightPerMeter * distance;

        float verticalSpeed = Mathf.Sqrt(2f * g * (apexY - start.y));
        float timeUp = verticalSpeed / g;
        float timeDown = Mathf.Sqrt(2f * (apexY - target.y) / g);
        float horizontalSpeed = distance / (timeUp + timeDown);

        return (flatDir * horizontalSpeed + Vector3.up * verticalSpeed) * multiplier;
    }

    private void UpdatePossession(bool force)
    {
        int holder = ball.Holder != null ? ball.Holder.PlayerId : 0;
        if (!force && holder == _lastPossession)
            return;

        _lastPossession = holder;

        Color color = holder == 1 ? colorX : holder == 2 ? colorO : colorFree;
        string label = holder == 0 ? "-" : Name(holder);

        if (possessionText != null)
        {
            possessionText.text = "Ball: " + label;
            possessionText.color = textColor;
        }

        if (possessionImage != null)
            possessionImage.color = color;
    }

    private void UpdateUI()
    {
        scoreText.text = "X: " + _score[1] + "   O: " + _score[2];
        timerText.text = _goldenPoint ? "∞" : Mathf.CeilToInt(_timeLeft).ToString();
    }

    private string Name(int player) => player == 1 ? "X" : "O";

    private void OnDrawGizmosSelected()
    {
        Transform centerSource = courtCenter != null ? courtCenter : ballSpawn;
        if (centerSource == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(centerSource.position, new Vector3(courtHalfSize.x * 2f, 0.1f, courtHalfSize.y * 2f));
    }
}