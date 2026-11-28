using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Binds the music and SFX sliders in the settings panel to <see cref="AudioManager"/>.
/// The SFX slider plays a short preview clip once the user stops dragging.
/// </summary>
public sealed class AudioSettingsUI : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private AudioClip previewClip;

    private Coroutine previewRoutine;

    private void Start()
    {
        AudioManager manager = AudioManager.Instance;
        if (manager == null)
            return;

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(manager.MusicVolume);
            musicSlider.onValueChanged.AddListener(manager.SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(manager.SfxVolume);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }
    }

    private void OnDestroy()
    {
        AudioManager manager = AudioManager.Instance;
        if (manager == null)
            return;

        if (musicSlider != null)
            musicSlider.onValueChanged.RemoveListener(manager.SetMusicVolume);
        if (sfxSlider != null)
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
    }

    private void OnSfxChanged(float value)
    {
        AudioManager manager = AudioManager.Instance;
        if (manager == null)
            return;

        manager.SetSfxVolume(value);

        if (previewClip == null)
            return;

        if (previewRoutine != null)
            StopCoroutine(previewRoutine);
        previewRoutine = StartCoroutine(PreviewAfterDelay());
    }

    private IEnumerator PreviewAfterDelay()
    {
        yield return new WaitForSecondsRealtime(0.2f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(previewClip);

        previewRoutine = null;
    }
}
