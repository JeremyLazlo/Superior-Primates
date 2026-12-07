using UnityEngine;

// swaps the 3D body for a flat sprite that always turns to face the camera
// Can put this on an enemy and then drag a sprite
// Optional back and side sprites: the picture changes depending on which way the enemy is facing compared to the camera
public class EnemySprite : MonoBehaviour
{
    public Sprite sprite;                 // the front picture, shown when the enemy is facing the camera (the only one needed to start)
    public Sprite backSprite;             // optional, shown when the enemy is facing away from the camera
    public Sprite shootingSprite;         // optional, shown for a moment each time a ranged enemy fires
    public float shootingSpriteTime = 0.4f; // how many seconds the shooting picture stays up
    public Sprite sideSprite;             // optional, shown from the sides, the other side uses this same picture flipped
    public bool sideSpriteFacesRight = false; // tick this if the side picture has the enemy looking to the right, leave it off if it looks to the left
    public float frontAngle = 50f;        // within this many degrees of facing the camera counts as front
    public float backAngle = 50f;         // within this many degrees of facing directly away counts as back
    public float height = 2f;             // how tall the enemy looks in the game, in Unity units
    public float heightOffset = 0f;       // raise (positive) or lower (negative) the sprite if it floats or sinks into the floor
    public Color tint = Color.white;      // darken this if the sprite looks too bright in a dark room
    public bool hideOriginalBody = true;  // turns off the old capsule or model, colliders and movement are not touched

    private Transform spriteObject;
    private SpriteRenderer spriteRenderer;
    private Sprite shownSprite;           // which picture is on screen right now
    private float feetY;                  // height of the ground under the enemy
    private float spriteScale;            // one scale for every picture, worked out from the front one so the size never jumps when they swap
    private Camera cam;
    private float shootingUntil = -1f;   // the shooting picture is shown until this time

    void Start()
    {
        if (sprite == null) return; // nothing assigned, old body stays visible

        if (hideOriginalBody)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r is MeshRenderer || r is SkinnedMeshRenderer) r.enabled = false;
            }
        }

        // find where the feet are so the sprite stands on the ground instead of floating at the enemy's center
        feetY = transform.position.y;
        Collider col = GetComponentInChildren<Collider>();
        if (col != null) feetY = col.bounds.min.y;

        GameObject visual = new GameObject("EnemySpriteVisual");
        spriteObject = visual.transform;
        spriteObject.SetParent(transform, true);

        spriteRenderer = visual.AddComponent<SpriteRenderer>();
        spriteRenderer.color = tint;

        // scale the sprite to the wanted height whatever its pixel size is, and keep it right even if the enemy object is scaled
        spriteScale = height / sprite.bounds.size.y;
        Vector3 parentScale = transform.lossyScale;
        spriteObject.localScale = new Vector3(spriteScale / parentScale.x, spriteScale / parentScale.y, spriteScale / parentScale.z);
        spriteObject.position = new Vector3(transform.position.x, feetY, transform.position.z);

        ShowSprite(sprite, false);
    }

    // turns the sprite toward the camera every frame, left and right only so it never tilts
    void LateUpdate()
    {
        if (spriteObject == null) return;

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 facing = cam.transform.forward;
        facing.y = 0f;

        if (facing.sqrMagnitude > 0.0001f)
        {
            spriteObject.rotation = Quaternion.LookRotation(facing);
        }

        UpdateSprite();
    }

    // picks front, back or side picture from the angle between where the enemy is facing and where the camera is
    void UpdateSprite()
    {
        // just fired, hold the shooting picture for a moment (the enemy is facing the player when it shoots)
        if (shootingSprite != null && Time.time < shootingUntil)
        {
            ShowSprite(shootingSprite, false);
            return;
        }

        if (backSprite == null && sideSprite == null) return; // only a front picture, nothing to swap

        Vector3 enemyForward = transform.forward;
        enemyForward.y = 0f;

        Vector3 toCamera = cam.transform.position - transform.position;
        toCamera.y = 0f;

        if (enemyForward.sqrMagnitude < 0.0001f || toCamera.sqrMagnitude < 0.0001f) return;

        float angle = Vector3.SignedAngle(enemyForward, toCamera, Vector3.up); // 0 = facing the camera, 180 = back to the camera
        float absAngle = Mathf.Abs(angle);
        Sprite back = backSprite != null ? backSprite : sprite; // no back picture yet, keep showing the front one

        if (absAngle <= frontAngle)
        {
            ShowSprite(sprite, false);
        }
        else if (absAngle >= 180f - backAngle)
        {
            ShowSprite(back, false);
        }
        else if (sideSprite != null)
        {
            // camera on the enemy's right means the enemy is facing toward the right side of the screen
            bool facesScreenRight = angle > 0f;
            ShowSprite(sideSprite, facesScreenRight != sideSpriteFacesRight);
        }
        else
        {
            ShowSprite(absAngle < 90f ? sprite : back, false); // no side picture, use whichever of front or back is closer
        }
    }

    // called by Enemy when a ranged enemy fires, does nothing if no shooting picture was assigned
    public void ShowShooting()
    {
        shootingUntil = Time.time + shootingSpriteTime;
    }

    // puts a picture on the sprite, only does work when something changed
    void ShowSprite(Sprite s, bool flip)
    {
        if (s == null || spriteRenderer == null) return;
        if (s == shownSprite && spriteRenderer.flipX == flip) return;

        shownSprite = s;
        spriteRenderer.sprite = s;
        spriteRenderer.flipX = flip;

        // lift the sprite so the bottom edge of the picture sits on the ground, this works for any pivot setting
        float pivotY = feetY - s.bounds.min.y * spriteScale + heightOffset;
        spriteObject.position = new Vector3(spriteObject.position.x, pivotY, spriteObject.position.z);
    }
}