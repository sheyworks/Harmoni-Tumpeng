using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Dynamic Rhythm Track synchronized with <see cref="AudioSettings.dspTime"/>.
/// Blue P1 notes travel from the left edge and Red P2 notes travel from the right edge
/// toward the center target, with changing tempo/flow sections.
/// </summary>
public sealed class RhythmTrackController : MonoBehaviour
{
    private sealed class ActiveNote
    {
        public int PlayerIndex;
        public double TargetDspTime;
        public double TravelDuration;
        public RectTransform Rect;
        public Image Image;
        public bool Resolved;
    }

    [Header("Track UI")]
    [SerializeField] private RectTransform trackRect;
    [SerializeField] private RectTransform targetRect;
    [SerializeField] private Sprite p1NoteSprite;
    [SerializeField] private Sprite p2NoteSprite;
    [SerializeField] private Vector2 noteSize = new Vector2(44f, 44f);

    [Header("Judgement VFX")]
    [SerializeField] private Image judgementImage;
    [SerializeField] private Sprite perfectSprite;
    [SerializeField] private Sprite goodSprite;
    [SerializeField] private Sprite badSprite;
    [SerializeField] private AudioClip perfectClip;
    [SerializeField] private AudioClip goodClip;
    [SerializeField] private AudioClip badClip;

    [Header("Timing & Flow")]
    [SerializeField, Min(0.3f)] private float baseBeatInterval = 1.05f;
    [SerializeField, Min(0.6f)] private float baseTravelDuration = 2.0f;
    [SerializeField] private float perfectWindowPixels = 44f;
    [SerializeField] private float goodWindowPixels = 92f;
    [SerializeField] private float stepForwardBoost = 0.45f;

    private readonly List<ActiveNote> activeNotes = new List<ActiveNote>();
    private PlayersController playersController;
    private GameSessionManager sessionManager;

    private double nextBeatDspTime;
    private int beatIndex;
    private float judgementTimer;
    private bool wasGameplayActive;

    private void Awake()
    {
        if (judgementImage != null)
            judgementImage.enabled = false;
    }

    private void Start()
    {
        playersController = FindFirstObjectByType<PlayersController>();
        sessionManager = FindFirstObjectByType<GameSessionManager>();
    }

    private void Update()
    {
        if (playersController == null || !playersController.IsGameplayActive)
        {
            wasGameplayActive = false;
            return;
        }

        if (sessionManager != null && sessionManager.IsSessionEnded)
            return;

        double dspNow = AudioSettings.dspTime;
        if (!wasGameplayActive)
        {
            wasGameplayActive = true;
            nextBeatDspTime = dspNow + 0.6;
        }

        float flowMultiplier = GetDynamicFlowMultiplier(dspNow);
        double travelDuration = baseTravelDuration / flowMultiplier;
        double beatInterval = baseBeatInterval / flowMultiplier;

        // Spawn notes ahead of time so they arrive at the center target on the beat.
        while (nextBeatDspTime - travelDuration <= dspNow + 0.05)
        {
            int playerIndex = (beatIndex % 2 == 0) ? 1 : 2;
            SpawnNote(playerIndex, nextBeatDspTime, travelDuration);
            beatIndex++;
            nextBeatDspTime += beatInterval;
        }

        bool p1Pressed = ReadPlayerOneStepPressed();
        bool p2Pressed = ReadPlayerTwoStepPressed();

        if (p1Pressed)
            TryHitClosestNote(1, dspNow);
        if (p2Pressed)
            TryHitClosestNote(2, dspNow);

        UpdateNotes(dspNow);
        UpdateJudgementVfx();
    }

    private float GetDynamicFlowMultiplier(double dspTime)
    {
        // Alternates between steady, fast, and slow sections every ~10 seconds.
        int phase = Mathf.FloorToInt((float)(dspTime / 10.0)) % 4;
        return phase switch
        {
            1 => 1.35f,
            2 => 0.85f,
            3 => 1.5f,
            _ => 1.0f
        };
    }

    private void SpawnNote(int playerIndex, double targetDspTime, double travelDuration)
    {
        if (trackRect == null)
            return;

        GameObject noteObj = new GameObject(playerIndex == 1 ? "P1Note" : "P2Note", typeof(RectTransform), typeof(Image));
        noteObj.transform.SetParent(trackRect, false);

        RectTransform rect = noteObj.GetComponent<RectTransform>();
        rect.sizeDelta = noteSize;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image img = noteObj.GetComponent<Image>();
        img.sprite = playerIndex == 1 ? p1NoteSprite : p2NoteSprite;
        img.color = img.sprite != null
            ? Color.white
            : (playerIndex == 1 ? new Color(0.2f, 0.55f, 1f, 1f) : new Color(0.95f, 0.25f, 0.25f, 1f));
        img.preserveAspect = true;
        img.raycastTarget = false;

        if (targetRect != null)
            noteObj.transform.SetSiblingIndex(targetRect.GetSiblingIndex());

        activeNotes.Add(new ActiveNote
        {
            PlayerIndex = playerIndex,
            TargetDspTime = targetDspTime,
            TravelDuration = travelDuration,
            Rect = rect,
            Image = img,
            Resolved = false
        });
    }

    private void UpdateNotes(double dspNow)
    {
        float halfWidth = trackRect != null ? trackRect.rect.width * 0.5f - noteSize.x * 0.5f : 360f;

        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            ActiveNote note = activeNotes[i];
            if (note.Resolved || note.Rect == null)
            {
                if (note.Rect != null)
                    Destroy(note.Rect.gameObject);
                activeNotes.RemoveAt(i);
                continue;
            }

            double timeRemaining = note.TargetDspTime - dspNow;
            float normalized = (float)(1.0 - timeRemaining / note.TravelDuration);
            float startX = note.PlayerIndex == 1 ? -halfWidth : halfWidth;
            float xPos = Mathf.LerpUnclamped(startX, 0f, normalized);
            note.Rect.anchoredPosition = new Vector2(xPos, 0f);

            // Missed if it passed beyond the good window past the center target.
            if (normalized > 1f && Mathf.Abs(xPos) > goodWindowPixels)
            {
                note.Resolved = true;
                HandleMiss(note.PlayerIndex);
                Destroy(note.Rect.gameObject);
                activeNotes.RemoveAt(i);
            }
        }
    }

    private void TryHitClosestNote(int playerIndex, double dspNow)
    {
        float halfWidth = trackRect != null ? trackRect.rect.width * 0.5f - noteSize.x * 0.5f : 360f;
        ActiveNote bestNote = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < activeNotes.Count; i++)
        {
            ActiveNote note = activeNotes[i];
            if (note.Resolved || note.PlayerIndex != playerIndex)
                continue;

            float dist = Mathf.Abs(note.Rect.anchoredPosition.x);
            if (dist <= goodWindowPixels && dist < bestDistance)
            {
                bestDistance = dist;
                bestNote = note;
            }
        }

        if (bestNote == null)
            return;

        bestNote.Resolved = true;
        bool isPerfect = bestDistance <= perfectWindowPixels;
        ShowJudgement(isPerfect ? perfectSprite : goodSprite, isPerfect ? perfectClip : goodClip);

        if (sessionManager != null)
            sessionManager.AddPlayerScore(playerIndex, isPerfect ? 100 : 50);

        if (playersController != null)
            playersController.ApplyStepBoost(playerIndex, isPerfect ? stepForwardBoost : stepForwardBoost * 0.5f);
    }

    private void HandleMiss(int playerIndex)
    {
        ShowJudgement(badSprite, badClip);

        if (playersController != null)
            playersController.ApplyBalanceImpulse(playerIndex == 1 ? -0.14f : 0.14f);

        if (sessionManager != null)
            sessionManager.RegisterFailure($"Player {playerIndex} melewatkan not ritme!", false);
    }

    private void ShowJudgement(Sprite sprite, AudioClip clip)
    {
        if (judgementImage != null)
        {
            judgementImage.sprite = sprite;
            judgementImage.enabled = sprite != null;
            judgementImage.preserveAspect = true;
            judgementImage.rectTransform.localScale = new Vector3(1.15f, 1.15f, 1f);
            judgementTimer = 0.45f;
        }

        if (clip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(clip, 0.85f);
    }

    private void UpdateJudgementVfx()
    {
        if (judgementImage == null || !judgementImage.enabled)
            return;

        judgementTimer -= Time.deltaTime;
        judgementImage.rectTransform.localScale = Vector3.Lerp(
            judgementImage.rectTransform.localScale,
            Vector3.one,
            Time.deltaTime * 10f);

        if (judgementTimer <= 0f)
            judgementImage.enabled = false;
    }

    private static bool ReadPlayerOneStepPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.wKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D);
#endif
    }

    private static bool ReadPlayerTwoStepPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow);
#endif
    }
}
