using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Handles Sudden QTE / Critical Beat prompts, Senggolan (P1: F, P2: K),
/// and roadside food/saweran pickups (high score reward + heavier balance risk).
/// </summary>
public sealed class QteAndCompetitiveController : MonoBehaviour
{
    private sealed class RoadsidePickup
    {
        public GameObject Root;
        public int Points;
        public float WeightPenalty;
    }

    [Header("QTE UI")]
    [SerializeField] private GameObject qtePanel;
    [SerializeField] private Text qtePromptText;
    [SerializeField] private Text qteWarningText;
    [SerializeField] private Image qteTimerFill;

    [Header("Competitive Badges")]
    [SerializeField] private Text p1SenggolanStatusText;
    [SerializeField] private Text p2SenggolanStatusText;

    [Header("SFX")]
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip failClip;

    [Header("Tuning")]
    [SerializeField] private float qteIntervalMin = 9f;
    [SerializeField] private float qteIntervalMax = 14f;
    [SerializeField] private float qteDuration = 2.6f;
    [SerializeField, Range(0f, 1f)] private float criticalBeatChance = 0.35f;
    [SerializeField] private float senggolanCooldown = 3.5f;
    [SerializeField] private int senggolanStealPoints = 75;
    [SerializeField] private int pickupCountAlongRoad = 8;

    private readonly List<RoadsidePickup> pickups = new List<RoadsidePickup>();
    private PlayersController playersController;
    private GameSessionManager sessionManager;

    private float nextQteTimer;
    private bool qteActive;
    private int qteTargetPlayer;
    private bool qteIsCritical;
    private float qteRemaining;
    private float p1SenggolanTimer;
    private float p2SenggolanTimer;

    private void Awake()
    {
        if (qtePanel != null)
            qtePanel.SetActive(false);

        nextQteTimer = Random.Range(qteIntervalMin, qteIntervalMax);
    }

    private void Start()
    {
        playersController = FindFirstObjectByType<PlayersController>();
        sessionManager = FindFirstObjectByType<GameSessionManager>();
        SpawnRoadsidePickups();
    }

    private void Update()
    {
        if (playersController == null || !playersController.IsGameplayActive)
            return;

        if (sessionManager != null && sessionManager.IsSessionEnded)
            return;

        UpdateQte();
        UpdateSenggolan();
        UpdatePickups();
    }

    private void UpdateQte()
    {
        if (!qteActive)
        {
            nextQteTimer -= Time.deltaTime;
            if (nextQteTimer <= 0f)
                TriggerQte();
            return;
        }

        qteRemaining -= Time.deltaTime;
        if (qteTimerFill != null)
            qteTimerFill.fillAmount = Mathf.Clamp01(qteRemaining / qteDuration);

        bool pressed = qteTargetPlayer == 1 ? SpacePressed() : KeyEPressed();
        if (pressed)
        {
            ResolveQte(true);
            return;
        }

        if (qteRemaining <= 0f)
            ResolveQte(false);
    }

    private void TriggerQte()
    {
        qteActive = true;
        qteTargetPlayer = Random.value < 0.5f ? 1 : 2;
        qteIsCritical = Random.value < criticalBeatChance;
        qteRemaining = qteDuration;

        if (qtePanel != null)
            qtePanel.SetActive(true);

        if (qtePromptText != null)
        {
            string keyLabel = qteTargetPlayer == 1 ? "SPASI" : "E";
            qtePromptText.text = $"QTE P{qteTargetPlayer}! TEKAN [{keyLabel}]";
        }

        if (qteWarningText != null)
        {
            qteWarningText.text = qteIsCritical
                ? "CRITICAL BEAT! 1 KESALAHAN FATAL = TUMPENG ROBOH"
                : "TEKAN CEPAT UNTUK MENSTABILKAN PIKULAN!";
            qteWarningText.color = qteIsCritical ? new Color(1f, 0.35f, 0.3f, 1f) : Color.white;
        }

        if (qteTimerFill != null)
            qteTimerFill.fillAmount = 1f;
    }

    private void ResolveQte(bool success)
    {
        qteActive = false;
        nextQteTimer = Random.Range(qteIntervalMin, qteIntervalMax);

        if (qtePanel != null)
            qtePanel.SetActive(false);

        if (success)
        {
            if (playersController != null)
                playersController.StabilizeBalance(0.35f);
            if (sessionManager != null)
                sessionManager.AddPlayerScore(qteTargetPlayer, 150);
            if (successClip != null && AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(successClip);
        }
        else
        {
            if (failClip != null && AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(failClip);

            if (sessionManager != null)
            {
                string msg = qteIsCritical
                    ? "Gagal di Critical Beat! 1 Kesalahan Fatal = Tumpeng Roboh."
                    : $"Player {qteTargetPlayer} gagal menyelesaikan QTE!";
                sessionManager.RegisterFailure(msg, qteIsCritical);
            }
        }
    }

    private void UpdateSenggolan()
    {
        p1SenggolanTimer = Mathf.Max(0f, p1SenggolanTimer - Time.deltaTime);
        p2SenggolanTimer = Mathf.Max(0f, p2SenggolanTimer - Time.deltaTime);

        if (p1SenggolanTimer <= 0f && KeyFPressed())
        {
            p1SenggolanTimer = senggolanCooldown;
            PerformSenggolan(1);
        }

        if (p2SenggolanTimer <= 0f && KeyKPressed())
        {
            p2SenggolanTimer = senggolanCooldown;
            PerformSenggolan(2);
        }

        if (p1SenggolanStatusText != null)
            p1SenggolanStatusText.text = p1SenggolanTimer > 0f ? $"SENGGOLAN ({p1SenggolanTimer:0.0}s)" : "SENGGOLAN";
        if (p2SenggolanStatusText != null)
            p2SenggolanStatusText.text = p2SenggolanTimer > 0f ? $"SENGGOLAN ({p2SenggolanTimer:0.0}s)" : "SENGGOLAN";
    }

    private void PerformSenggolan(int attackerIndex)
    {
        int targetIndex = attackerIndex == 1 ? 2 : 1;
        if (sessionManager != null)
            sessionManager.StealScore(attackerIndex, senggolanStealPoints);

        if (playersController != null)
        {
            Vector2 bumpDir = attackerIndex == 1 ? Vector2.right * 1.4f : Vector2.left * 1.4f;
            playersController.BumpPlayer(targetIndex, bumpDir);
            playersController.ApplyBalanceImpulse(attackerIndex == 1 ? 0.16f : -0.16f);
        }

        if (successClip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(successClip, 0.7f);
    }

    private void SpawnRoadsidePickups()
    {
        Sprite circle = RuntimeShapeSprite.CreateCircleSprite(64);
        float startY = -24f;
        float stepY = 7.2f;

        for (int i = 0; i < pickupCountAlongRoad; i++)
        {
            float sideX = (i % 2 == 0) ? -2.2f : 6.0f;
            float posY = startY + i * stepY;

            GameObject obj = new GameObject($"SaweranPickup_{i}");
            obj.transform.position = new Vector3(sideX, posY, 0f);
            obj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = (i % 2 == 0) ? new Color(1f, 0.84f, 0.2f, 1f) : new Color(0.45f, 0.92f, 0.45f, 1f);
            sr.sortingOrder = 4;

            pickups.Add(new RoadsidePickup
            {
                Root = obj,
                Points = 150,
                WeightPenalty = 0.16f
            });
        }
    }

    private void UpdatePickups()
    {
        if (playersController == null)
            return;

        Transform p1 = playersController.PlayerOneTransform;
        Transform p2 = playersController.PlayerTwoTransform;
        const float collectRadius = 1.65f;

        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            RoadsidePickup pickup = pickups[i];
            if (pickup.Root == null)
            {
                pickups.RemoveAt(i);
                continue;
            }

            Vector3 pos = pickup.Root.transform.position;
            int collector = 0;

            if (p1 != null && Vector2.Distance(p1.position, pos) <= collectRadius)
                collector = 1;
            else if (p2 != null && Vector2.Distance(p2.position, pos) <= collectRadius)
                collector = 2;

            if (collector > 0)
            {
                if (sessionManager != null)
                {
                    sessionManager.AddPlayerScore(collector, pickup.Points);
                    sessionManager.AddExtraWeight(pickup.WeightPenalty);
                }

                if (successClip != null && AudioManager.Instance != null)
                    AudioManager.Instance.PlaySfx(successClip, 0.8f);

                Destroy(pickup.Root);
                pickups.RemoveAt(i);
            }
        }
    }

    private static bool SpacePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private static bool KeyEPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    private static bool KeyFPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F);
#endif
    }

    private static bool KeyKPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.K);
#endif
    }
}
