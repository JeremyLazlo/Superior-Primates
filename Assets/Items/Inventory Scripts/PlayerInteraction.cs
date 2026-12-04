
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private Key interactionKey = Key.E;
    [SerializeField] private TMP_Text promptText;

    [Header("Inventory")]
    [SerializeField] private InventoryController inventoryController;

    private WorldItemPickup currentPickup;

    // Search outward to either side if the spot in front is blocked or already occupied.
    private static readonly float[] DropAngles = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 135f, -135f, 180f };

    public bool TryGetDropPosition(out Vector3 position)
    {
        position = default;
        if (playerCamera == null)
            return false;

        Vector3 eye = playerCamera.transform.position;
        foreach (float angle in DropAngles)
        {
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            Vector3 origin = transform.position + direction * 1.5f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit floor, interactionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.7f)
                continue;

            Vector3 candidate = floor.point + Vector3.up * 0.36f;
            if (Vector3.Distance(eye, candidate) > interactionDistance ||
                Physics.Linecast(eye, candidate, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Physics.Linecast(transform.position, candidate, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                continue;

            // Ignore room triggers, but leave enough room to target each dropped item separately.
            bool blocked = false;
            foreach (Collider obstacle in Physics.OverlapSphere(candidate, 0.32f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (obstacle == floor.collider || obstacle.transform.IsChildOf(transform))
                    continue;
                if (!obstacle.isTrigger || obstacle.GetComponentInParent<WorldItemPickup>() != null)
                {
                    blocked = true;
                    break;
                }
            }

            if (!blocked)
            {
                position = candidate;
                return true;
            }
        }
        return false;
    }

    private void Start()
    {
        HidePrompt();
    }

    private void Update()
    {
        if (playerCamera == null || inventoryController == null)
        {
            HidePrompt();
            return;
        }

        // Do not interact while the game is paused.
        if (Time.timeScale == 0f)
        {
            HidePrompt();
            return;
        }

        if (Keyboard.current == null)
        {
            HidePrompt();
            return;
        }

        UpdateTarget();

        if (currentPickup != null &&
            Keyboard.current[interactionKey].wasPressedThisFrame)
        {
            currentPickup.TryPickup(inventoryController);
        }
    }

    private void UpdateTarget()
    {
        currentPickup = null;

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
        {
            currentPickup =
                hit.collider.GetComponentInParent<WorldItemPickup>();
        }

        if (currentPickup != null)
        {
            ShowPrompt(currentPickup);
        }
        else
        {
            HidePrompt();
        }
    }

    private void ShowPrompt(WorldItemPickup pickup)
    {
        if (promptText == null)
            return;

        string itemName = pickup.ItemDefinition != null ? pickup.ItemDefinition.itemName : "Item";
        promptText.text = pickup.PickupBlockedMessage ?? $"Press {interactionKey} to Pick Up {itemName}";
        promptText.gameObject.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptText != null)
        {
            promptText.gameObject.SetActive(false);
        }
    }
}
