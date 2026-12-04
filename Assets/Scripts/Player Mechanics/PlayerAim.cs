using UnityEngine;

public class PlayerAim : MonoBehaviour
{
    [SerializeField] private WeaponLoadout weaponLoadout;
    public Camera playerCamera;
    public MouseLook mouseLook;

    // FOV and sensitivity settings for aiming
    public float normalFOV = 60f;
    public float aimFOV = 45f;

    // Sensitivity settings for aiming
    public float normalSensitivity = 0.6f;
    public float aimSensitivity = 0.3f;

    public float zoomSpeed = 10f;

    void LateUpdate()
    {
        bool aiming = weaponLoadout.IsAiming;
        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView, aiming ? aimFOV : normalFOV, zoomSpeed * Time.deltaTime);
        mouseLook.sensitivity = aiming ? aimSensitivity : normalSensitivity;
    }
}
