using UnityEngine;

public class ARSelectionManager : MonoBehaviour
{
    [SerializeField] private Camera arCamera;
    [SerializeField] private float rayDistanceFromCamera = 10.0f;
    [SerializeField] private ARSelectableMenu selectedMenu;
    [SerializeField] private UISfxConfig menuSounds;
    [SerializeField] private UnityEngine.Audio.AudioMixerGroup uiMixer;
    private AudioSource hoverSource;

    private void Start()
    {
        if (!arCamera) arCamera = Camera.main;
        if (menuSounds && menuSounds.hoverSound)
        {
            hoverSource = gameObject.AddComponent<AudioSource>();
            hoverSource.playOnAwake = false;
            hoverSource.spatialBlend = 0f;
            hoverSource.outputAudioMixerGroup = uiMixer;
        }
    }

    private void Update()
    {
        if (!arCamera || !arCamera.isActiveAndEnabled) return;
        var ray = new Ray(arCamera.transform.position, arCamera.transform.forward);
        var menu = Physics.Raycast(ray, out var hit, rayDistanceFromCamera)
            ? hit.transform.GetComponent<ARSelectableMenu>()
            : null;
        if (menu == selectedMenu) return;

        if (selectedMenu) selectedMenu.ToggleCanvas(false);
        selectedMenu = menu;
        if (!selectedMenu) return;
        selectedMenu.ToggleCanvas(true);
        if (hoverSource && hoverSource.isActiveAndEnabled)
            hoverSource.PlayOneShot(menuSounds.hoverSound);
    }
}
