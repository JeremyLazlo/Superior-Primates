using UnityEngine;

public class ShotgunAnimationAudio : MonoBehaviour
{
    public AudioSource rackAudio;
    [SerializeField] private GunAmmo ammo;

    // The view receives animation events. The inventory and HUD belong to GunAmmo.
    public void PlayShellLoadSound() => ammo.PlayReloadSound();
    public void LoadShell() => ammo.LoadShell();
    
    //play rack sound
    public void PlayRackSound()
    {
        rackAudio.Stop();
        rackAudio.Play();
    }
}
