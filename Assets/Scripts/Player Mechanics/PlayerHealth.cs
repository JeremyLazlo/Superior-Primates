using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public partial class PlayerHealth : MonoBehaviour
{
    public int maxHealth;
    private int health;

    private const int MaxShields = 3;

    [FormerlySerializedAs("maxArmor")]
    [SerializeField, Range(0, MaxShields)] private int startingShields;
    private int shields;

    [Header("Sounds")]
    [SerializeField] private AudioClip hurtSound;       // sound: played when the player loses health
    [SerializeField] private AudioClip shieldHitSound;  // sound: played when a shield absorbs the hit, falls back to the hurt sound if empty
    [SerializeField, Range(0f, 1f)] private float hurtVolume = 1f;

    public bool ShieldsFull => shields >= MaxShields;

    private void Awake()
    {
        health = maxHealth;
        shields = Mathf.Clamp(startingShields, 0, MaxShields);
        RefreshShields();
    }

    private void Update()
    {
        // Test a hit during gameplay.
        if (Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.rightShiftKey.wasPressedThisFrame)
            DamagePlayer(30);
    }

    public bool RestoreShields(int amount)
    {
        if (amount <= 0 || ShieldsFull)
            return false;

        shields += Mathf.Min(amount, MaxShields - shields);
        RefreshShields();
        return true;
    }

    // sound: plays at the player so it is always heard no matter where the camera is
    private void PlayHitSound(AudioClip clip)
    {
        if (clip == null)
            clip = hurtSound;

        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, transform.position, hurtVolume);
    }

    public void DamagePlayer(int damage)
    {
        if (damage <= 0 || health <= 0)
            return;

        // One slot absorbs the entire hit, regardless of its damage.
        if (shields > 0)
        {
            DifficultyManager.ReportPlayerDamaged(damage * 0.5f); // DIFFICULTY: a hit the shield absorbed still counts as half a hit, so the adaptive system knows the player is being hit
            PlayHitSound(shieldHitSound); // sound: shield absorbed the hit
            shields--;
            RefreshShields();
            return;
        }

        DifficultyManager.ReportPlayerDamaged(Mathf.Min(health, damage));
        PlayHitSound(hurtSound); // sound: player lost health
        health = Mathf.Max(0, health - damage);
        if (health == 0 && !DialoguePopup.TryShowDeath(PlayAgain))
            PlayAgain(); // A level without the popup can still be retried.
    }

    private void PlayAgain()
    {
        PauseMenu.ReloadLevel(gameObject.scene.buildIndex);
    }
}
