using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Cooperative local movement for the two carriers holding a rigid bamboo tandu.
/// Both players and the bamboo poles stay locked together, while only the tumpeng
/// dish (<c>Tumpeng_0</c>) sways, wobbles, and topples when balance is lost.
/// </summary>
[DefaultExecutionOrder(100)]
public sealed class PlayersController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 4.5f;
    [SerializeField, Min(0f)] private float movementAcceleration = 32f;

    [Header("Balance & Tumpeng Wobble")]
    [SerializeField, Min(0f)] private float balanceBuildSpeed = 0.9f;
    [SerializeField, Min(0f)] private float balanceRecoverySpeed = 1.1f;
    [SerializeField, Min(0f)] private float maxTumpengSwayOffset = 0.95f;
    [SerializeField, Min(0f)] private float maxTumpengTiltAngle = 16f;
    [SerializeField, Min(0.1f)] private float fallDuration = 0.65f;
    [SerializeField, Min(0f)] private float fallDistance = 1.2f;

    private const string CarrierObjectName = "Tumpengs";
    private const string PlayerOneName = "p1-back_0";
    private const string PlayerTwoName = "p2-back_0";
    private const string TanduName = "tumpeng-tandu";
    private const string TumpengDishName = "Tumpeng_0";

    private Transform playerOne;
    private Transform playerTwo;
    private Transform tandu;
    private Transform tumpengDish;
    private Rigidbody2D carrierBody;
    private SpriteRenderer tumpengRenderer;

    private Vector3 carrierStartPosition;
    private Vector3 tumpengStartLocalPosition;
    private Vector3 tumpengStartLocalScale;
    private Quaternion tumpengStartLocalRotation;
    private Vector3 fallStartLocalPosition;
    private Vector3 fallStartLocalScale;
    private Quaternion fallStartLocalRotation;
    private int tumpengStartSortingOrder;

    private float fallTime;
    private float fallDirection = 1f;
    private float balanceValue;
    private bool isFallen;
    private bool isGameplayActive = true;
    private float sensitivityMultiplier = 1f;

    public event System.Action OnTumpengFallen;

    public float BalanceValue => balanceValue;
    public bool IsGameplayActive => isGameplayActive;
    public bool IsFallen => isFallen;
    public Transform PlayerOneTransform => playerOne;
    public Transform PlayerTwoTransform => playerTwo;

    /// <summary>
    /// Enables or pauses carrier movement and balance updates (for example during tutorial or countdown).
    /// </summary>
    public void SetGameplayActive(bool active)
    {
        isGameplayActive = active;

        if (!active && carrierBody != null)
        {
            carrierBody.linearVelocity = Vector2.zero;
            carrierBody.angularVelocity = 0f;
        }
    }

    public void SetSensitivityMultiplier(float multiplier)
    {
        sensitivityMultiplier = Mathf.Max(0.5f, multiplier);
    }

    public void ApplyBalanceImpulse(float delta)
    {
        if (isFallen || !isGameplayActive)
            return;

        balanceValue = Mathf.Clamp(balanceValue + delta * sensitivityMultiplier, -1f, 1f);
        UpdateTumpengWobble();

        if (Mathf.Abs(balanceValue) >= 1f)
            BeginFall(Vector2.left, Vector2.right);
    }

    public void StabilizeBalance(float recoveryAmount)
    {
        if (isFallen)
            return;

        balanceValue = Mathf.MoveTowards(balanceValue, 0f, Mathf.Abs(recoveryAmount));
        UpdateTumpengWobble();
    }

    public void ApplyStepBoost(int playerIndex, float boostSpeed)
    {
        if (isFallen || !isGameplayActive || carrierBody == null)
            return;

        carrierBody.AddForce(Vector2.up * boostSpeed, ForceMode2D.Impulse);
    }

    public void BumpPlayer(int targetPlayerIndex, Vector2 impulse)
    {
        if (isFallen || !isGameplayActive || carrierBody == null)
            return;

        carrierBody.AddForce(impulse * 0.5f, ForceMode2D.Impulse);
    }

    public void TriggerFatalFall()
    {
        if (isFallen)
            return;

        balanceValue = balanceValue >= 0f ? 1f : -1f;
        BeginFall(Vector2.left, Vector2.right);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AddToCarrierAfterSceneLoad()
    {
        GameObject carrier = GameObject.Find(CarrierObjectName);
        if (carrier == null)
            return;

        if (carrier.GetComponent<PlayersController>() == null)
            carrier.AddComponent<PlayersController>();
    }

    private void Start()
    {
        playerOne = transform.Find(PlayerOneName);
        playerTwo = transform.Find(PlayerTwoName);
        tandu = transform.Find(TanduName);
        tumpengDish = tandu != null ? tandu.Find(TumpengDishName) : transform.Find(TumpengDishName);

        if (playerOne == null || playerTwo == null || tandu == null || tumpengDish == null)
        {
            Debug.LogError("PlayersController needs p1-back_0, p2-back_0, tumpeng-tandu, and Tumpeng_0 under Tumpengs.");
            enabled = false;
            return;
        }

        carrierStartPosition = transform.position;
        tumpengStartLocalPosition = tumpengDish.localPosition;
        tumpengStartLocalScale = tumpengDish.localScale;
        tumpengStartLocalRotation = tumpengDish.localRotation;
        tumpengRenderer = tumpengDish.GetComponent<SpriteRenderer>();
        tumpengStartSortingOrder = tumpengRenderer != null ? tumpengRenderer.sortingOrder : 4;

        carrierBody = PrepareCarrierBody();
    }

    private void Update()
    {
        if (!isGameplayActive)
            return;

        if (isFallen)
        {
            AnimateFall();
            if (ResetPressed())
                ResetRound();
        }
        else
        {
            UpdateTumpengWobble();
            if (ResetPressed())
                ResetRound();
        }
    }

    private void FixedUpdate()
    {
        if (!isGameplayActive || carrierBody == null || isFallen)
            return;

        Vector2 inputOne = ReadPlayerOneInput();
        Vector2 inputTwo = ReadPlayerTwoInput();

        // Keep players and bamboo poles locked as one rigid unit; combined input drives movement.
        Vector2 combinedInput = (inputOne + inputTwo) * 0.5f;
        MoveCarrier(combinedInput);

        float disagreement = (inputOne - inputTwo).magnitude;
        if (disagreement > 0.01f)
        {
            float direction = GetBalanceDirection(inputOne, inputTwo);
            balanceValue = Mathf.Clamp(
                balanceValue + direction * disagreement * balanceBuildSpeed * sensitivityMultiplier * Time.fixedDeltaTime,
                -1f,
                1f);
        }
        else
        {
            balanceValue = Mathf.MoveTowards(
                balanceValue,
                0f,
                balanceRecoverySpeed * Time.fixedDeltaTime);
        }

        if (Mathf.Abs(balanceValue) >= 1f)
            BeginFall(inputOne, inputTwo);
    }

    private Rigidbody2D PrepareCarrierBody()
    {
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody2D>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.mass = 2f;
        body.gravityScale = 0f;
        body.linearDamping = 4f;
        body.angularDamping = 8f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (GetComponent<Collider2D>() == null)
        {
            BoxCollider2D triggerBox = gameObject.AddComponent<BoxCollider2D>();
            triggerBox.size = new Vector2(4f, 14f);
            triggerBox.offset = new Vector2(2.25f, 4.6f);
            triggerBox.isTrigger = true;
        }

        return body;
    }

    private void MoveCarrier(Vector2 input)
    {
        if (input.sqrMagnitude > 1f)
            input.Normalize();

        Vector2 targetVelocity = input * moveSpeed;
        carrierBody.AddForce((targetVelocity - carrierBody.linearVelocity) * movementAcceleration, ForceMode2D.Force);
    }

    private void UpdateTumpengWobble()
    {
        if (tumpengDish == null || isFallen)
            return;

        float absBalance = Mathf.Abs(balanceValue);
        float tremble = absBalance > 0.35f
            ? Mathf.Sin(Time.time * 18f) * 0.08f * absBalance
            : 0f;

        float swayX = balanceValue * maxTumpengSwayOffset + tremble;
        float swayY = -absBalance * 0.12f;
        tumpengDish.localPosition = tumpengStartLocalPosition + new Vector3(swayX, swayY, 0f);
        tumpengDish.localRotation = tumpengStartLocalRotation * Quaternion.Euler(0f, 0f, -balanceValue * maxTumpengTiltAngle + tremble * 18f);
    }

    private static float GetBalanceDirection(Vector2 inputOne, Vector2 inputTwo)
    {
        float oneStrength = inputOne.magnitude;
        float twoStrength = inputTwo.magnitude;
        if (oneStrength > twoStrength + 0.01f)
            return -1f;
        if (twoStrength > oneStrength + 0.01f)
            return 1f;

        float signedAngle = Vector2.SignedAngle(inputOne, inputTwo);
        if (Mathf.Abs(signedAngle) > 1f && Mathf.Abs(Mathf.Abs(signedAngle) - 180f) > 1f)
            return Mathf.Sign(signedAngle);

        float horizontalDifference = inputOne.x - inputTwo.x;
        if (Mathf.Abs(horizontalDifference) > 0.01f)
            return Mathf.Sign(horizontalDifference);

        return signedAngle >= 0f ? 1f : -1f;
    }

    private void BeginFall(Vector2 inputOne, Vector2 inputTwo)
    {
        isFallen = true;
        fallTime = 0f;
        fallDirection = balanceValue != 0f ? Mathf.Sign(balanceValue) : (Vector2.SignedAngle(inputOne, inputTwo) >= 0f ? 1f : -1f);

        if (carrierBody != null)
            carrierBody.linearVelocity = Vector2.zero;

        fallStartLocalPosition = tumpengDish.localPosition;
        fallStartLocalRotation = tumpengDish.localRotation;
        fallStartLocalScale = tumpengDish.localScale;

        if (tumpengRenderer != null)
            tumpengRenderer.sortingOrder = tumpengStartSortingOrder + 2;

        OnTumpengFallen?.Invoke();
    }

    private void AnimateFall()
    {
        if (tumpengDish == null || fallTime >= fallDuration)
            return;

        fallTime += Time.deltaTime;
        float progress = Mathf.Clamp01(fallTime / fallDuration);
        float eased = progress * progress * (3f - 2f * progress);
        tumpengDish.localPosition = fallStartLocalPosition + new Vector3(fallDirection * 0.65f * eased, -fallDistance * eased, 0f);
        tumpengDish.localRotation = fallStartLocalRotation * Quaternion.Euler(0f, 0f, -55f * fallDirection * eased);
        tumpengDish.localScale = Vector3.Lerp(fallStartLocalScale, fallStartLocalScale * 0.72f, eased);
    }

    private void ResetRound()
    {
        isFallen = false;
        balanceValue = 0f;
        fallTime = 0f;

        transform.position = carrierStartPosition;
        if (carrierBody != null)
        {
            carrierBody.linearVelocity = Vector2.zero;
            carrierBody.angularVelocity = 0f;
        }

        if (tumpengDish != null)
        {
            tumpengDish.localPosition = tumpengStartLocalPosition;
            tumpengDish.localRotation = tumpengStartLocalRotation;
            tumpengDish.localScale = tumpengStartLocalScale;
        }

        if (tumpengRenderer != null)
            tumpengRenderer.sortingOrder = tumpengStartSortingOrder;
    }

    private static bool ResetPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return;
#endif
    }

    private static Vector2 ReadPlayerOneInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        return new Vector2(
            (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
            (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
#else
        return new Vector2(
            (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
            (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
#endif
    }

    private static Vector2 ReadPlayerTwoInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        return new Vector2(
            (keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.leftArrowKey.isPressed ? 1f : 0f),
            (keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.downArrowKey.isPressed ? 1f : 0f));
#else
        return new Vector2(
            (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
            (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f));
#endif
    }
}
