using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public partial class PlayerHealth : MonoBehaviour
{
    public int maxHealth;
    private int health;

    private const int MaxShields = 3;

    [FormerlySerializedAs("maxArmor")]
    [SerializeField, Range(0, MaxShields)] private int startingShields;
    private int shields;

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

    public void DamagePlayer(int damage)
    {
        if (damage <= 0)
            return;

        // One slot absorbs the entire hit, regardless of its damage.
        if (shields > 0)
        {
            DifficultyManager.ReportPlayerDamaged(damage * 0.5f); // DIFFICULTY: a hit the shield absorbed still counts as half a hit, so the adaptive system knows the player is being hit
            shields--;
            RefreshShields();
            return;
        }

        DifficultyManager.ReportPlayerDamaged(Mathf.Min(health, damage));
        health -= damage;
        if (health <= 0)
        {
            Debug.Log("Player is dead!");
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.buildIndex);
        }
    }
}