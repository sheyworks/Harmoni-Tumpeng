using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Wires the main menu buttons at runtime and handles scene navigation.
/// The Canvas hierarchy owns the presentation; this component only reacts to clicks.
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Panels")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Audio")]
    [SerializeField] private AudioClip mainMenuMusicClip;

    private void Start()
    {
        if (mainMenuMusicClip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlayMusic(mainMenuMusicClip);
    }

    private void Awake()
    {
        Wire("StartButton", StartGame);
        Wire("SettingsButton", OpenSettings);
        Wire("QuitButton", QuitGame);

        // The settings panel starts inactive, so its backdrop button cannot be found
        // with GameObject.Find; search the inactive hierarchy instead.
        if (settingsPanel != null)
        {
            foreach (Button button in settingsPanel.GetComponentsInChildren<Button>(true))
            {
                if (button.name == "SettingsBackdrop")
                    button.onClick.AddListener(CloseSettings);
            }
        }
    }

    private void Update()
    {
        if (settingsPanel != null && settingsPanel.activeSelf && EscapePressed())
            CloseSettings();
    }

    private static void Wire(string objectName, UnityAction action)
    {
        GameObject target = GameObject.Find(objectName);
        if (target == null)
            return;

        Button button = target.GetComponent<Button>();
        if (button == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
