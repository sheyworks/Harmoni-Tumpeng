using UnityEngine;

/// <summary>
/// Attached to the EndingPoint trigger in the scene. Triggers a win in
/// <see cref="GameSessionManager"/> when the carrier group steps into it.
/// </summary>
public sealed class EndingPointTrigger : MonoBehaviour
{
    private GameSessionManager sessionManager;

    private void Start()
    {
        sessionManager = FindFirstObjectByType<GameSessionManager>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
            return;

        PlayersController carrier = other.GetComponentInParent<PlayersController>();
        if (carrier == null || !carrier.IsGameplayActive || carrier.IsFallen)
            return;

        if (sessionManager == null)
            sessionManager = FindFirstObjectByType<GameSessionManager>();

        if (sessionManager != null)
            sessionManager.TriggerWin();
    }
}
