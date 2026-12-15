using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public event Action<int, int> OnMarkPlaced;

    private enum State
    {
        Loading,
        Ready,
        MiniGame,
        Placing,
        GameOver
    }

    [Header("Mini-games")]
    [SerializeField] private string[] miniGameScenes;
    [SerializeField] private string[] miniGameHints;

    [Header("Sounds")]
    [SerializeField] private AudioClip placeClip;
    [SerializeField] private AudioClip winClip;

    [Header("References")]
    [SerializeField] private GameObject boardRoot;
    [SerializeField] private GameObject readyPanel;
    [SerializeField] private TMP_Text readyText;

    [Header("Ready screen")]
    [SerializeField] private float goDuration = 1f;
    [SerializeField] private Color readyColor = Color.white;
    [SerializeField] private Color goColor = Color.green;
    [SerializeField] private float readyFontSize = 60f;
    [SerializeField] private float goFontSize = 120f;

    private int[] _board = new int[9];
    private State _state;
    private int _placingPlayer;
    private string _currentScene;

    private readonly List<int> _gameBag = new List<int>();
    private int _lastGameIndex = -1;

    public bool GameOver => _state == State.GameOver;
    public bool CanPlace => _state == State.Placing;
    public int PlacingPlayer => _placingPlayer;
    public Transform BoardRootTransform => boardRoot != null ? boardRoot.transform : null;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable() => MiniGameBridge.OnFinished += HandleMiniGameFinished;
    private void OnDisable() => MiniGameBridge.OnFinished -= HandleMiniGameFinished;

    private IEnumerator Start()
    {
        yield return null;

        if (SaveSystem.TryLoad(_board, out int placingPlayer))
        {
            for (int i = 0; i < _board.Length; i++)
            {
                if (_board[i] != 0)
                    OnMarkPlaced?.Invoke(i, _board[i]);
            }

            if (placingPlayer != 0)
            {
                _placingPlayer = placingPlayer;
                _state = State.Placing;
                readyPanel.SetActive(false);
                yield break;
            }
        }
        else
        {
            System.Array.Clear(_board, 0, _board.Length);
        }

        ShowReady();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Space))
            return;

        if (_state == State.Ready)
        {
            _state = State.MiniGame;
            StartCoroutine(GoAndLoad());
        }
        else if (_state == State.GameOver)
        {
            SaveSystem.Clear();
            SceneManager.LoadScene(gameObject.scene.name);
        }
    }

    private void ShowReady()
    {
        if (miniGameScenes == null || miniGameScenes.Length == 0)
        {
            Debug.LogError("GameManager: no scenes in Mini Game Scenes");
            return;
        }

        int gameIndex = NextGameIndex();
        _currentScene = miniGameScenes[gameIndex];

        string hint = (miniGameHints != null && gameIndex < miniGameHints.Length
                       && !string.IsNullOrEmpty(miniGameHints[gameIndex]))
            ? miniGameHints[gameIndex]
            : _currentScene;

        SetPanelText(hint + "\n\nReady? Press SPACE to start", readyColor, readyFontSize);
        _state = State.Ready;
    }

    private int NextGameIndex()
    {
        int count = miniGameScenes.Length;
        if (count == 1)
            return 0;

        if (_gameBag.Count == 0)
        {
            for (int i = 0; i < count; i++)
                _gameBag.Add(i);

            for (int i = count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (_gameBag[i], _gameBag[j]) = (_gameBag[j], _gameBag[i]);
            }

            if (_gameBag[0] == _lastGameIndex)
                (_gameBag[0], _gameBag[count - 1]) = (_gameBag[count - 1], _gameBag[0]);
        }

        int index = _gameBag[0];
        _gameBag.RemoveAt(0);
        _lastGameIndex = index;
        return index;
    }

    private void SetPanelText(string text, Color color, float size)
    {
        readyText.text = text;
        readyText.color = color;
        readyText.fontSize = size;
        readyPanel.SetActive(true);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private IEnumerator GoAndLoad()
    {
        SetPanelText("GO!", goColor, goFontSize);
        yield return TextPop.Show(readyText, "GO!", goDuration);

        readyPanel.SetActive(false);
        yield return LoadMiniGame();
    }

    private IEnumerator LoadMiniGame()
    {
        if (boardRoot != null)
            boardRoot.SetActive(false);

        yield return SceneManager.LoadSceneAsync(_currentScene, LoadSceneMode.Additive);
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(_currentScene));
    }

    private void HandleMiniGameFinished(int winner)
    {
        if (_state != State.MiniGame)
            return;

        StartCoroutine(ReturnToBoard(winner));
    }

    private IEnumerator ReturnToBoard(int winner)
    {
        SceneManager.SetActiveScene(gameObject.scene);
        yield return SceneManager.UnloadSceneAsync(_currentScene);

        if (boardRoot != null)
            boardRoot.SetActive(true);

        readyPanel.SetActive(false);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        _placingPlayer = winner;
        _state = State.Placing;
        SaveSystem.Save(_board, _placingPlayer);
    }

    public void PlaceMark(int index)
    {
        if (_state != State.Placing || _board[index] != 0)
            return;

        int player = _placingPlayer;
        _board[index] = player;
        OnMarkPlaced?.Invoke(index, player);
        AudioManager.Play(placeClip);

        if (CheckWin(player))
        {
            _state = State.GameOver;
            AudioManager.Play(winClip);
            SaveSystem.Clear();
            SetPanelText(PlayerName(player) + " wins!\n\n<size=60%>Press SPACE to restart</size>",
                         goColor, goFontSize);
            return;
        }

        if (CheckDraw())
        {
            _state = State.GameOver;
            SaveSystem.Clear();
            SetPanelText("Draw!\n\n<size=60%>Press SPACE to restart</size>",
                         readyColor, goFontSize);
            return;
        }

        SaveSystem.Save(_board, 0);
        ShowReady();
    }

    private string PlayerName(int player) => player == 1 ? "X" : "O";

    private bool CheckWin(int player)
    {
        int[,] combinations =
        {
            {0, 1, 2}, {3, 4, 5}, {6, 7, 8},
            {0, 3, 6}, {1, 4, 7}, {2, 5, 8},
            {0, 4, 8}, {2, 4, 6}
        };

        for (int i = 0; i < 8; i++)
        {
            if (_board[combinations[i, 0]] == player &&
                _board[combinations[i, 1]] == player &&
                _board[combinations[i, 2]] == player)
                return true;
        }
        return false;
    }

    private bool CheckDraw()
    {
        foreach (int cell in _board)
            if (cell == 0) return false;
        return true;
    }
}