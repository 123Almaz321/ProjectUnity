using System.Collections;
using UnityEngine;
using TMPro;

public class TimingGame : MonoBehaviour
{
    [System.Serializable]
    private class TimingPlayer
    {
        public string name = "X";
        public int playerId = 1;
        public KeyCode key = KeyCode.Space;
        public Animator animator;
        public Transform buttonTop;
        public TMP_Text clockText;
        public TMP_Text resultText;

        [System.NonSerialized] public bool stopped;
        [System.NonSerialized] public bool pressedInTime;
        [System.NonSerialized] public float time;
        [System.NonSerialized] public int roundWins;
        [System.NonSerialized] public Vector3 buttonStartPos;
        [System.NonSerialized] public Coroutine pressRoutine;
    }

    [Header("Players")]
    [SerializeField] private TimingPlayer playerX = new TimingPlayer { name = "X", playerId = 1, key = KeyCode.Space };
    [SerializeField] private TimingPlayer playerO = new TimingPlayer { name = "O", playerId = 2, key = KeyCode.Return };

    [Header("Rules")]
    [SerializeField] private float minTarget = 1f;
    [SerializeField] private float maxTarget = 5f;
    [SerializeField] private int rounds = 2;
    [SerializeField] private int hiddenRounds = 1;
    [SerializeField] private bool tiebreakerTimerHidden = true;
    [SerializeField] private float maxWait = 8f;
    [SerializeField] private float revealDelay = 0.5f;
    [SerializeField] private string hiddenPlaceholder = "--:--";

    [Header("Cat animation")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string pushState = "ButtonPush";
    [SerializeField] private float pushDuration = 0.8f;
    [SerializeField] private float pushHitDelay = 0.2f;

    [Header("Button")]
    [SerializeField] private float buttonPressDepth = 0.05f;
    [SerializeField] private float buttonHoldTime = 0.15f;

    [Header("Sounds")]
    [SerializeField] private AudioClip pressClip;
    [SerializeField] private AudioClip revealClip;

    [Header("UI")]
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private TMP_Text scoreText;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color pressedColor = Color.yellow;
    [SerializeField] private Color winColor = Color.green;
    [SerializeField] private Color loseColor = new Color(1f, 0.4f, 0.4f);

    private float _startTime;
    private bool _accepting;
    private bool _hidden;

    private TimingPlayer[] Players => new[] { playerX, playerO };

    private void Start()
    {
        foreach (TimingPlayer p in Players)
        {
            if (p.buttonTop != null)
                p.buttonStartPos = p.buttonTop.localPosition;

            if (p.animator != null)
                p.animator.applyRootMotion = false;

            p.clockText.text = "";
            if (p.resultText != null) p.resultText.text = "";
        }

        targetText.text = "";
        infoText.text = "";
        UpdateScore();

        StartCoroutine(GameLoop());
    }

    private IEnumerator GameLoop()
    {
        for (int round = 1; round <= rounds; round++)
        {
            bool hidden = round <= hiddenRounds;
            yield return PlayRound("Round " + round, hidden);
        }

        int tiebreaker = 0;
        while (playerX.roundWins == playerO.roundWins)
        {
            tiebreaker++;
            infoText.text = playerX.roundWins + ":" + playerO.roundWins + " - Tiebreaker!";
            yield return new WaitForSeconds(1.5f);

            string title = tiebreaker == 1 ? "Tiebreaker" : "Tiebreaker " + tiebreaker;
            yield return PlayRound(title, tiebreakerTimerHidden);
        }

        TimingPlayer winner = playerX.roundWins > playerO.roundWins ? playerX : playerO;
        infoText.text = winner.name + " wins!";
        yield return new WaitForSeconds(2f);

        MiniGameBridge.Finish(winner.playerId);
    }

    private IEnumerator PlayRound(string title, bool hidden)
    {
        float target = Mathf.Round(Random.Range(minTarget, maxTarget) * 100f) / 100f;

        roundText.text = title + (hidden ? " - Timer is hidden" : " - Timer is shown");
        targetText.text = "Target: " + Format(target);

        foreach (TimingPlayer p in Players)
        {
            p.stopped = false;
            p.pressedInTime = false;
            p.time = 0f;
            p.clockText.text = "";
            p.clockText.color = normalColor;
            if (p.resultText != null) p.resultText.text = "";
        }

        infoText.text = "Get ready...";
        yield return new WaitForSeconds(Random.Range(1.5f, 2.5f));

        StartCoroutine(TextPop.Show(infoText, "Start!", 0.5f));
        _hidden = hidden;
        foreach (TimingPlayer p in Players)
            p.clockText.text = hidden ? hiddenPlaceholder : Format(0f);

        _startTime = Time.time;
        _accepting = true;

        while (!(playerX.stopped && playerO.stopped) && Time.time - _startTime < maxWait)
        {
            if (Time.time - _startTime > 0.8f && infoText.text == "Start!")
                infoText.text = "";
            yield return null;
        }

        _accepting = false;

        foreach (TimingPlayer p in Players)
        {
            if (!p.stopped)
            {
                p.stopped = true;
                p.time = maxWait;
            }
        }

        infoText.text = "";
        yield return new WaitForSeconds(revealDelay);

        float errorX = Mathf.Abs(playerX.time - target);
        float errorO = Mathf.Abs(playerO.time - target);

        ShowResult(playerX, target);
        ShowResult(playerO, target);
        AudioManager.Play(revealClip);

        if (Mathf.Approximately(errorX, errorO))
        {
            infoText.text = "Same time! No point";
        }
        else
        {
            TimingPlayer winner = errorX < errorO ? playerX : playerO;
            TimingPlayer loser = winner == playerX ? playerO : playerX;

            winner.roundWins++;
            winner.clockText.color = winColor;
            loser.clockText.color = loseColor;
            infoText.text = winner.name + " is closer!";
        }

        UpdateScore();
        yield return new WaitForSeconds(2.5f);
        infoText.text = "";
    }

    private void ShowResult(TimingPlayer p, float target)
    {
        if (!p.pressedInTime)
        {
            p.clockText.text = "Didn't press";
            if (p.resultText != null) p.resultText.text = "";
            return;
        }

        p.clockText.text = Format(p.time);

        if (p.resultText != null)
        {
            float diff = p.time - target;
            p.resultText.text = (diff >= 0 ? "+" : "-") + Mathf.Abs(diff).ToString("0.00") + " s";
        }
    }

    private void Update()
    {
        foreach (TimingPlayer p in Players)
        {
            if (Input.GetKeyDown(p.key))
                OnPress(p);

            if (_accepting && !_hidden && !p.stopped)
                p.clockText.text = Format(Time.time - _startTime);
        }
    }

    private void OnPress(TimingPlayer p)
    {
        if (p.pressRoutine != null)
            StopCoroutine(p.pressRoutine);
        p.pressRoutine = StartCoroutine(PressRoutine(p));

        if (!_accepting || p.stopped)
            return;

        p.stopped = true;
        p.pressedInTime = true;
        p.time = Mathf.Floor((Time.time - _startTime) * 100f) / 100f;

        p.clockText.text = _hidden ? hiddenPlaceholder : Format(p.time);
        p.clockText.color = pressedColor;
    }

    private IEnumerator PressRoutine(TimingPlayer p)
    {
        if (p.animator != null)
            p.animator.CrossFadeInFixedTime(pushState, 0.05f, 0, 0f);

        yield return new WaitForSeconds(pushHitDelay);

        if (p.buttonTop != null)
            p.buttonTop.localPosition = p.buttonStartPos + Vector3.down * buttonPressDepth;

        AudioManager.Play(pressClip);

        yield return new WaitForSeconds(buttonHoldTime);

        if (p.buttonTop != null)
            p.buttonTop.localPosition = p.buttonStartPos;

        float rest = pushDuration - pushHitDelay - buttonHoldTime;
        if (rest > 0f)
            yield return new WaitForSeconds(rest);

        if (p.animator != null)
            p.animator.CrossFadeInFixedTime(idleState, 0.15f);

        p.pressRoutine = null;
    }

    private string Format(float seconds)
    {
        int totalHundredths = Mathf.FloorToInt(seconds * 100f);
        int sec = totalHundredths / 100;
        int hundredths = totalHundredths % 100;
        return sec.ToString("00") + ":" + hundredths.ToString("00");
    }

    private void UpdateScore()
    {
        scoreText.text = playerX.name + ": " + playerX.roundWins + "   " + playerO.name + ": " + playerO.roundWins;
    }
}