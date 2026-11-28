using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Coordinates session state: player scores, 5 failure bars, extra weight sensitivity,
/// session timer, Alun-Alun finish line, and Win/Lose result UI.
/// </summary>
public sealed class GameSessionManager : MonoBehaviour
{
    public const int MaxFailureBars = 5;

    [Header("Session Rules")]
    [SerializeField, Min(15f)] private float sessionDurationSeconds = 75f;
    [SerializeField] private float finishLineY = 38f;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("HUD References")]
    [SerializeField] private Text p1ScoreText;
    [SerializeField] private Text p2ScoreText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text progressText;
    [SerializeField] private Image[] failureBarImages;
    [SerializeField] private Color failureEmptyColor = new Color(0.22f, 0.16f, 0.14f, 0.85f);
    [SerializeField] private Color failureFilledColor = new Color(0.95f, 0.2f, 0.18f, 1f);

    [Header("Timeout Banner")]
    [SerializeField] private GameObject timeoutBanner;
    [SerializeField] private AudioClip timeoutClip;

    [Header("Result Panel")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Image p1ResultStatusImage;
    [SerializeField] private Image p2ResultStatusImage;
    [SerializeField] private Sprite winHeaderSprite;
    [SerializeField] private Sprite loseHeaderSprite;
    [SerializeField] private Text resultReasonText;
    [SerializeField] private Text resultScoresText;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button menuButton;

    private PlayersController playersController;
    private Transform tumpengGroup;
    private float startY;
    private float timeRemaining;
    private int p1Score;
    private int p2Score;
    private int failedBars;
    private float extraWeightMultiplier = 1f;
    private bool sessionEnded;

    public int P1Score => p1Score;
    public int P2Score => p2Score;
    public int FailedBars => failedBars;
    public bool IsSessionEnded => sessionEnded;
    public float TimeRemaining => timeRemaining;

    private void Awake()
    {
        timeRemaining = sessionDurationSeconds;

        if (resultPanel != null)
            resultPanel.SetActive(false);
        if (timeoutBanner != null)
            timeoutBanner.SetActive(false);

        if (replayButton != null)
            replayButton.onClick.AddListener(RestartScene);
        if (menuButton != null)
            menuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Start()
    {
        playersController = FindFirstObjectByType<PlayersController>();
        if (playersController != null)
        {
            playersController.OnTumpengFallen += HandleTumpengFallen;
            tumpengGroup = playersController.transform;
            startY = tumpengGroup.position.y;
        }
        else
        {
            GameObject group = GameObject.Find("Tumpengs");
            if (group != null)
            {
                tumpengGroup = group.transform;
                startY = tumpengGroup.position.y;
            }
        }

        EnsureFinishLineVisual();
        RefreshHud();
    }

    private void OnDestroy()
    {
        if (playersController != null)
            playersController.OnTumpengFallen -= HandleTumpengFallen;

        if (replayButton != null)
            replayButton.onClick.RemoveListener(RestartScene);
        if (menuButton != null)
            menuButton.onClick.RemoveListener(ReturnToMainMenu);
    }

    private void Update()
    {
        if (sessionEnded || playersController == null || !playersController.IsGameplayActive)
            return;

        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);

        if (tumpengGroup != null && tumpengGroup.position.y >= finishLineY)
        {
            TriggerWin();
            return;
        }

        if (timeRemaining <= 0f)
        {
            TriggerLose("Waktu habis sebelum mencapai Alun-Alun!", true);
            return;
        }

        RefreshHud();
    }

    public void AddPlayerScore(int playerIndex, int points)
    {
        if (sessionEnded || points == 0)
            return;

        if (playerIndex == 1)
            p1Score = Mathf.Max(0, p1Score + points);
        else
            p2Score = Mathf.Max(0, p2Score + points);

        RefreshHud();
    }

    public void StealScore(int attackerIndex, int amount)
    {
        if (sessionEnded || amount <= 0)
            return;

        if (attackerIndex == 1)
        {
            int stolen = Mathf.Min(p2Score, amount);
            p2Score -= stolen;
            p1Score += Mathf.Max(stolen, amount / 2);
        }
        else
        {
            int stolen = Mathf.Min(p1Score, amount);
            p1Score -= stolen;
            p2Score += Mathf.Max(stolen, amount / 2);
        }

        RefreshHud();
    }

    public void AddExtraWeight(float amount)
    {
        if (sessionEnded)
            return;

        extraWeightMultiplier = Mathf.Min(2.5f, extraWeightMultiplier + Mathf.Max(0f, amount));
        UpdateBalanceSensitivity();
    }

    public void RegisterFailure(string reason, bool isFatal = false)
    {
        if (sessionEnded)
            return;

        if (isFatal)
        {
            failedBars = MaxFailureBars;
            RefreshHud();
            if (playersController != null)
                playersController.TriggerFatalFall();
            TriggerLose(reason, false);
            return;
        }

        failedBars = Mathf.Min(MaxFailureBars, failedBars + 1);
        UpdateBalanceSensitivity();
        RefreshHud();

        if (failedBars >= MaxFailureBars)
        {
            if (playersController != null)
                playersController.TriggerFatalFall();
            TriggerLose(reason, false);
        }
    }

    private void UpdateBalanceSensitivity()
    {
        if (playersController == null)
            return;

        float failurePenalty = 1f + failedBars * 0.18f;
        playersController.SetSensitivityMultiplier(failurePenalty * extraWeightMultiplier);
    }

    private void HandleTumpengFallen()
    {
        if (!sessionEnded)
            TriggerLose("Keseimbangan hilang! Tumpeng roboh di jalan.", false);
    }

    public void TriggerWin()
    {
        if (sessionEnded)
            return;

        sessionEnded = true;
        if (playersController != null)
            playersController.SetGameplayActive(false);

        ShowResult(true, "Selamat! Tumpeng berhasil tiba di Alun-Alun.");
    }

    public void TriggerLose(string reason, bool isTimeout)
    {
        if (sessionEnded)
            return;

        sessionEnded = true;
        if (playersController != null)
            playersController.SetGameplayActive(false);

        if (isTimeout)
        {
            if (timeoutBanner != null)
                timeoutBanner.SetActive(true);
            if (timeoutClip != null && AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(timeoutClip);
        }

        ShowResult(false, reason);
    }

    private void ShowResult(bool won, string reason)
    {
        RefreshHud();

        if (resultPanel != null)
            resultPanel.SetActive(true);

        bool p1Won = won && p1Score >= p2Score;
        bool p2Won = won && p2Score >= p1Score;

        if (p1ResultStatusImage != null)
        {
            p1ResultStatusImage.sprite = p1Won ? winHeaderSprite : loseHeaderSprite;
            p1ResultStatusImage.preserveAspect = true;
        }

        if (p2ResultStatusImage != null)
        {
            p2ResultStatusImage.sprite = p2Won ? winHeaderSprite : loseHeaderSprite;
            p2ResultStatusImage.preserveAspect = true;
        }

        if (resultReasonText != null)
            resultReasonText.text = reason;

        if (resultScoresText != null)
            resultScoresText.text = $"P1 SKOR: {p1Score}   |   P2 SKOR: {p2Score}";
    }

    private void RefreshHud()
    {
        if (p1ScoreText != null)
            p1ScoreText.text = p1Score.ToString();
        if (p2ScoreText != null)
            p2ScoreText.text = p2Score.ToString();

        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(timeRemaining);
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        if (progressText != null && tumpengGroup != null)
        {
            float span = Mathf.Max(1f, finishLineY - startY);
            int pct = Mathf.Clamp(Mathf.RoundToInt((tumpengGroup.position.y - startY) / span * 100f), 0, 100);
            progressText.text = $"ALUN-ALUN {pct}%";
        }

        if (failureBarImages != null)
        {
            for (int i = 0; i < failureBarImages.Length; i++)
            {
                if (failureBarImages[i] != null)
                    failureBarImages[i].color = i < failedBars ? failureFilledColor : failureEmptyColor;
            }
        }
    }

    private void EnsureFinishLineVisual()
    {
        if (GameObject.Find("AlunAlunFinishLine") != null)
            return;

        Sprite square = RuntimeShapeSprite.CreateSolidSprite(8, 8);
        GameObject finishRoot = new GameObject("AlunAlunFinishLine");
        finishRoot.transform.position = new Vector3(1.9f, finishLineY, 0f);

        // Checkered-style gold/cream banner across the road
        GameObject band = new GameObject("FinishBanner");
        band.transform.SetParent(finishRoot.transform, false);
        band.transform.localScale = new Vector3(16f, 1.1f, 1f);
        SpriteRenderer bandRenderer = band.AddComponent<SpriteRenderer>();
        bandRenderer.sprite = square;
        bandRenderer.color = new Color(0.98f, 0.82f, 0.22f, 0.92f);
        bandRenderer.sortingOrder = 2;

        // Left & right pillars
        CreatePillar(finishRoot.transform, square, -7.8f, new Color(0.75f, 0.18f, 0.14f, 1f));
        CreatePillar(finishRoot.transform, square, 7.8f, new Color(0.16f, 0.45f, 0.85f, 1f));
    }

    private static void CreatePillar(Transform parent, Sprite sprite, float xOffset, Color color)
    {
        GameObject pillar = new GameObject("FinishPillar");
        pillar.transform.SetParent(parent, false);
        pillar.transform.localPosition = new Vector3(xOffset, 0f, 0f);
        pillar.transform.localScale = new Vector3(0.9f, 2.4f, 1f);
        SpriteRenderer sr = pillar.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 3;
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
