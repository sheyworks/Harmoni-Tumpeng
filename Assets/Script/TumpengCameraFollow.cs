using UnityEngine;

/// <summary>Follows the Tumpengs group anchor while preserving the camera depth and zoom.</summary>
[DefaultExecutionOrder(200)]
public sealed class TumpengCameraFollow : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;
    [SerializeField] private Vector2 offset;

    private const string TargetObjectName = "Tumpengs";
    private Transform target;
    private Vector3 smoothVelocity;
    private float cameraDepth;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AddToMainCameraAfterSceneLoad()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null && mainCamera.GetComponent<TumpengCameraFollow>() == null)
            mainCamera.gameObject.AddComponent<TumpengCameraFollow>();
    }

    private void Awake()
    {
        cameraDepth = transform.position.z;
        FindTarget();
    }

    private void LateUpdate()
    {
        if (target == null)
            FindTarget();

        if (target == null)
            return;

        Vector3 destination = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            cameraDepth);

        transform.position = Vector3.SmoothDamp(
            transform.position,
            destination,
            ref smoothVelocity,
            smoothTime);
    }

    private void FindTarget()
    {
        GameObject targetObject = GameObject.Find(TargetObjectName);
        target = targetObject != null ? targetObject.transform : null;
    }
}
