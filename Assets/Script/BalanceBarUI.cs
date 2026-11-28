using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Updates references assigned on a scene Canvas. This component never creates
/// or lays out UI objects; the Canvas hierarchy owns the presentation.
/// </summary>
public sealed class BalanceBarUI : MonoBehaviour
{
    [Header("Canvas references")]
    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform marker;
    [SerializeField] private Image markerImage;
    [SerializeField] private Text statusText;

    private PlayersController controller;

    private void Awake()
    {
        if (markerImage == null && marker != null)
            markerImage = marker.GetComponent<Image>();
    }

    private void Update()
    {
        if (controller == null)
            controller = FindFirstObjectByType<PlayersController>();

        if (controller == null || track == null || marker == null)
            return;

        float value = Mathf.Clamp(controller.BalanceValue, -1f, 1f);
        float travel = Mathf.Max(0f, track.rect.width * 0.5f - marker.rect.width * 0.5f);
        marker.anchoredPosition = new Vector2(value * travel, marker.anchoredPosition.y);

        if (markerImage != null)
        {
            markerImage.color = Color.Lerp(
                new Color(0.42f, 0.95f, 0.62f),
                new Color(1f, 0.25f, 0.22f),
                Mathf.Abs(value));
        }

        if (statusText != null)
        {
            int risk = Mathf.RoundToInt(Mathf.Abs(value) * 100f);
            statusText.text = risk < 25 ? "STABIL" : risk < 70 ? $"GOYANG  {risk}%" : $"BAHAYA  {risk}%";
            statusText.color = risk < 70 ? Color.white : new Color(1f, 0.55f, 0.35f);
        }
    }
}
