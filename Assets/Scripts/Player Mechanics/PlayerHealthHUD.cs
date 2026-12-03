using UnityEngine;
using UnityEngine.UI;

// Extends the existing partial PlayerHealth class.
// Add this file to the project; do not attach it as a separate component.
public partial class PlayerHealth
{
    [Header("Health Display")]
    public Image healthFill;

    [Tooltip("Shield indicators from left to right. Empty slots show the gray HUD underneath.")]
    [SerializeField] private Image[] shieldSlots = new Image[MaxShields];

    private void RefreshShields()
    {
        for (int i = 0; i < shieldSlots.Length; i++)
        {
            if (shieldSlots[i] != null)
                shieldSlots[i].enabled = i < shields;
        }
    }

    void LateUpdate()
    {
        if (healthFill != null)
        {
            healthFill.fillAmount = maxHealth > 0
                ? Mathf.Clamp01((float)health / maxHealth)
                : 0f;
        }
    }
}
