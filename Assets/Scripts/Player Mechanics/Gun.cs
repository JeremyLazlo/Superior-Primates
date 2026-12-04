using System.Collections;
using UnityEngine;

[RequireComponent(typeof(GunAmmo))]
[DefaultExecutionOrder(100)]
public class Gun : MonoBehaviour
{
    public ItemDefinition weaponItem;
    public bool holdToFire = true;
    public float range = 20f;
    public float verticalRange = 5f;
    public float fireRate = 1f;
    public float damage = 2f;
    public AudioSource shotAudio;

    public LayerMask raycastLayerMask;
    public EnemyManager enemyManager;
    public Animator weaponAnimator;
    [Tooltip("Optional icon shown on the ammo HUD while this weapon is equipped.")]
    [SerializeField] private GameObject hudIcon;

    [Header("Shot Pattern")]
    public Camera playerCamera;
    public int bulletsPerShot = 6;

    [Range(0f, 30f)]
    public float spreadAngle = 5f;

    [Header("Bullet Trails")]
    public Transform muzzlePoint;
    [SerializeField] private SpriteMuzzle spriteMuzzle;
    public TrailRenderer bulletTrailPrefab;
    public float trailSpeed = 100f;

    [Header("Surface Hits")]
    [SerializeField] private GameObject wallImpactPrefab;

    private float nextTimeToFire;
    private BoxCollider gunTrigger;
    private bool equipped;
    private int pendingShots;

    public GunAmmo Ammo { get; private set; }

    private void Awake()
    {
        Ammo = GetComponent<GunAmmo>();
        SetEquipped(false);
    }

    void Start()
    {
        gunTrigger = GetComponent<BoxCollider>();
        if (gunTrigger != null)
        {
            gunTrigger.size = new Vector3(1, verticalRange, range);
            gunTrigger.center = new Vector3(0, 0, range * 0.5f);
        }
    }

    public void SetEquipped(bool value)
    {
        equipped = value;
        Ammo.SetShootingEnabled(value);
        if (weaponAnimator != null)
            weaponAnimator.gameObject.SetActive(value);
        if (hudIcon != null)
            hudIcon.SetActive(value);
    }

    public void TryFire()
    {
        if (!equipped || playerCamera == null || Time.time < nextTimeToFire || !Ammo.TryUseRound())
            return;

        nextTimeToFire = Time.time + fireRate;

        if (weaponAnimator != null)
            weaponAnimator.SetTrigger("Fire");

        if (shotAudio != null)
        {
            shotAudio.Stop();
            shotAudio.Play();
        }

        pendingShots++;
        if (Ammo.currentAmmo == 0)
            Ammo.TryStartReload();
    }

    // The camera zoom and animated HUD pose have both settled by this point.
    private void LateUpdate()
    {
        while (pendingShots > 0)
        {
            pendingShots--;
            TraceShot();
        }
    }

    private void TraceShot()
    {
        Transform aim = playerCamera.transform;
        float spreadRadius = Mathf.Tan(spreadAngle * Mathf.Deg2Rad);
        bool aiming = spriteMuzzle != null && weaponAnimator != null && weaponAnimator.GetBool("Aim");

        for (int i = 0; i < bulletsPerShot; i++)
        {
            Vector2 spread = Random.insideUnitCircle * spreadRadius;

            Vector3 direction = (
                aim.forward +
                aim.right * spread.x +
                aim.up * spread.y
            ).normalized;

            Vector3 endPoint = aim.position + direction * range;
            SurfaceHit surfaceHit = default;

            if (Physics.Raycast(
                aim.position,
                direction,
                out RaycastHit hit,
                range,
                raycastLayerMask,
                QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;

                Enemy enemy = hit.collider.GetComponentInParent<Enemy>();

                if (enemy != null)
                    enemy.TakeDamage(damage);
                else if (wallImpactPrefab != null && hit.collider.GetComponentInParent<WorldItemPickup>() == null)
                    surfaceHit = new SurfaceHit(hit);
            }

            if (bulletTrailPrefab != null)
            {
                Vector3 start = muzzlePoint != null ? muzzlePoint.position : aim.position;
                if (spriteMuzzle != null && spriteMuzzle.isActiveAndEnabled)
                    start = spriteMuzzle.GetTrailStart(playerCamera, aiming, endPoint);

                StartCoroutine(SpawnTrail(start, endPoint, surfaceHit));
            }
            else
                surfaceHit.Show(wallImpactPrefab);
        }
    }

    private IEnumerator SpawnTrail(Vector3 startPoint, Vector3 endPoint, SurfaceHit surfaceHit)
    {
        TrailRenderer trail = Instantiate(
            bulletTrailPrefab,
            startPoint,
            Quaternion.identity
        );

        trail.autodestruct = false;
        trail.Clear();
        trail.emitting = true;
        trail.AddPosition(startPoint);

        while (trail.transform.position != endPoint)
        {
            trail.transform.position = Vector3.MoveTowards(
                trail.transform.position,
                endPoint,
                Mathf.Max(trailSpeed, 1f) * Time.deltaTime
            );

            trail.AddPosition(trail.transform.position);
            if (trail.transform.position != endPoint)
                yield return null;
        }

        surfaceHit.Show(wallImpactPrefab);
        trail.emitting = false;
        Destroy(trail.gameObject, trail.time);
    }

    private readonly struct SurfaceHit
    {
        private readonly Transform surface;
        private readonly Vector3 localPoint;
        private readonly Vector3 localNormal;

        public SurfaceHit(RaycastHit hit)
        {
            surface = hit.collider.transform;
            localPoint = surface.InverseTransformPoint(hit.point);
            localNormal = surface.InverseTransformDirection(hit.normal);
        }

        public void Show(GameObject prefab)
        {
            if (surface == null)
                return;

            Vector3 normal = surface.TransformDirection(localNormal);
            Vector3 position = surface.TransformPoint(localPoint) + normal * 0.005f;
            GameObject impact = Instantiate(prefab, position, Quaternion.LookRotation(normal));
            impact.transform.SetParent(surface, true);
        }
    }

    private void OnDisable()
    {
        pendingShots = 0;
    }

    private void OnTriggerEnter(Collider other)
    {
        Enemy enemy = other.transform.GetComponent<Enemy>();

        if (enemy && enemyManager != null)
        {
            enemyManager.AddEnemy(enemy);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Enemy enemy = other.transform.GetComponent<Enemy>();

        if (enemy && enemyManager != null)
        {
            enemyManager.RemoveEnemy(enemy);
        }
    }
}
