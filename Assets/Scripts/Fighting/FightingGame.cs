using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FightingGame : MonoBehaviour
{
    [Header("Fighters")]
    [SerializeField] private Fighter fighterX;
    [SerializeField] private Fighter fighterO;

    [Header("Ring")]
    [SerializeField] private Transform ringCenter;
    [SerializeField] private Vector2 ringHalfSize = new Vector2(4f, 4f);

    [Header("Rules")]
    [SerializeField] private float maxHp = 6f;
    [SerializeField] private float matchTime = 60f;
    [SerializeField] private float endDelay = 3f;
    [SerializeField] private float countdownStep = 1f;

    [Header("Sounds")]
    [SerializeField] private AudioClip startBellClip;
    [SerializeField] private AudioClip endBellClip;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip blockClip;
    [SerializeField] private AudioClip fallClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private float winSoundDelay = 0.8f;

    [Header("UI")]
    [SerializeField] private Slider hpBarX;
    [SerializeField] private Slider hpBarO;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text infoText;

    public bool Playing { get; private set; }

    private float _timeLeft;
    private bool _suddenDeath;
    private bool _finished;

    private void Start()
    {
        Vector3 center = ringCenter != null
            ? ringCenter.position
            : (fighterX.transform.position + fighterO.transform.position) / 2f;

        fighterX.Init(this, fighterO, maxHp, center, ringHalfSize);
        fighterO.Init(this, fighterX, maxHp, center, ringHalfSize);

        SetupBar(hpBarX);
        SetupBar(hpBarO);

        _timeLeft = matchTime;
        UpdateUI();
        StartCoroutine(Intro());
    }

    private void SetupBar(Slider bar)
    {
        if (bar == null) return;
        bar.minValue = 0f;
        bar.maxValue = maxHp;
        bar.value = maxHp;
        bar.interactable = false;
    }

    private IEnumerator Intro()
    {
        SetControl(false);

        for (int i = 3; i > 0; i--)
            yield return TextPop.Show(infoText, i.ToString(), countdownStep);

        SetControl(true);
        Playing = true;
        AudioManager.Play(startBellClip);

        yield return TextPop.Show(infoText, "Fight!", 0.8f);
        if (infoText.text == "Fight!")
            infoText.text = "";
    }

    private void Update()
    {
        if (!Playing || _suddenDeath)
            return;

        _timeLeft -= Time.deltaTime;

        if (_timeLeft <= 0f)
        {
            _timeLeft = 0f;
            TimeUp();
        }

        UpdateUI();
    }

    private void TimeUp()
    {
        if (!Mathf.Approximately(fighterX.Hp, fighterO.Hp))
        {
            Fighter winner = fighterX.Hp > fighterO.Hp ? fighterX : fighterO;
            EndMatch(winner, "Time up!");
            return;
        }

        _suddenDeath = true;
        infoText.text = "Sudden death! Next hit wins";
        timerText.text = "0";
    }

    public void OnDamage(Fighter victim)
    {
        AudioManager.Play(victim.IsBlocking ? blockClip : hitClip);
        UpdateUI();

        if (!Playing)
            return;

        Fighter attacker = victim == fighterX ? fighterO : fighterX;

        if (victim.Hp <= 0f)
            EndMatch(attacker, "K.O.!");
        else if (_suddenDeath)
            EndMatch(attacker, "Sudden death!");
    }

    private void EndMatch(Fighter winner, string reason)
    {
        if (_finished) return;

        _finished = true;
        Playing = false;
        SetControl(false);

        Fighter loser = winner == fighterX ? fighterO : fighterX;
        loser.Fall();
        AudioManager.Play(endBellClip);
        AudioManager.Play(fallClip);

        infoText.text = reason + "\n" + winner.PlayerName + " wins!";
        StartCoroutine(FinishAfterDelay(winner.PlayerId));
    }

    private IEnumerator FinishAfterDelay(int winnerId)
    {
        yield return new WaitForSeconds(winSoundDelay);
        AudioManager.Play(winClip);

        yield return new WaitForSeconds(Mathf.Max(0f, endDelay - winSoundDelay));
        MiniGameBridge.Finish(winnerId);
    }

    private void SetControl(bool enabled)
    {
        fighterX.SetControl(enabled);
        fighterO.SetControl(enabled);
    }

    private void UpdateUI()
    {
        if (hpBarX != null) hpBarX.value = fighterX.Hp;
        if (hpBarO != null) hpBarO.value = fighterO.Hp;

        if (!_suddenDeath)
            timerText.text = Mathf.CeilToInt(_timeLeft).ToString();
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = ringCenter != null ? ringCenter.position : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, new Vector3(ringHalfSize.x * 2f, 0.1f, ringHalfSize.y * 2f));
    }
}