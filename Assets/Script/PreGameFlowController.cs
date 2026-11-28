using System.Collections;
using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Manages the pre-game Tutorial panel and Ready-Set-Go countdown sequence
/// before enabling carrier movement in <see cref="PlayersController"/>.
/// </summary>
public sealed class PreGameFlowController : MonoBehaviour
{
    [Header("Tutorial UI")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Button startButton;

    [Header("Countdown UI")]
    [SerializeField] private GameObject countdownPanel;
    [SerializeField] private Image countdownImage;
    [SerializeField] private Sprite readySprite;
    [SerializeField] private Sprite setSprite;
    [SerializeField] private Sprite goSprite;

    [Header("Countdown Audio")]
    [SerializeField] private AudioClip readyClip;
    [SerializeField] private AudioClip setClip;
    [SerializeField] private AudioClip goClip;

    [Header("Timing")]
    [SerializeField, Min(0.2f)] private float stepDuration = 0.9f;
    [SerializeField, Min(0.2f)] private float goDuration = 0.65f;
    [SerializeField, Min(0.05f)] private float popDuration = 0.22f;

    private PlayersController playersController;
    private Coroutine flowRoutine;
    private bool tutorialActive;

    private void Awake()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(OnStartTutorialClicked);
            startButton.onClick.AddListener(OnStartTutorialClicked);
        }

        if (countdownPanel != null)
            countdownPanel.SetActive(false);
    }

    private void Start()
    {
        playersController = FindFirstObjectByType<PlayersController>();
        if (playersController != null)
            playersController.SetGameplayActive(false);

        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
            tutorialActive = true;
        }
        else
        {
            BeginCountdown();
        }
    }

    private void Update()
    {
        if (tutorialActive && ConfirmPressed())
            OnStartTutorialClicked();
    }

    private void OnDestroy()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(OnStartTutorialClicked);
    }

    /// <summary>
    /// Dismisses the tutorial panel and begins the Ready-Set-Go countdown.
    /// </summary>
    public void OnStartTutorialClicked()
    {
        if (!tutorialActive)
            return;

        tutorialActive = false;
        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        BeginCountdown();
    }

    private void BeginCountdown()
    {
        if (flowRoutine != null)
            StopCoroutine(flowRoutine);

        flowRoutine = StartCoroutine(RunCountdownRoutine());
    }

    private IEnumerator RunCountdownRoutine()
    {
        if (countdownPanel != null)
            countdownPanel.SetActive(true);

        yield return ShowCountdownStep(readySprite, readyClip, stepDuration);
        yield return ShowCountdownStep(setSprite, setClip, stepDuration);

        // Unlock player movement as soon as GO!! appears so input feels responsive.
        if (playersController == null)
            playersController = FindFirstObjectByType<PlayersController>();

        if (playersController != null)
            playersController.SetGameplayActive(true);

        yield return ShowCountdownStep(goSprite, goClip, goDuration);

        if (countdownPanel != null)
            countdownPanel.SetActive(false);

        flowRoutine = null;
    }

    private IEnumerator ShowCountdownStep(Sprite sprite, AudioClip clip, float duration)
    {
        if (countdownImage != null)
        {
            countdownImage.sprite = sprite;
            countdownImage.enabled = sprite != null;
            countdownImage.preserveAspect = true;
        }

        if (clip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(clip);

        RectTransform rect = countdownImage != null ? countdownImage.rectTransform : null;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (rect != null)
            {
                float popT = Mathf.Clamp01(elapsed / popDuration);
                float eased = 1f - Mathf.Pow(1f - popT, 3f);
                float scale = Mathf.Lerp(0.65f, 1f, eased);
                rect.localScale = new Vector3(scale, scale, 1f);
            }

            yield return null;
        }

        if (rect != null)
            rect.localScale = Vector3.one;
    }

    private static bool ConfirmPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
    }
}
