using System.Collections;
using UnityEngine;

[RequireComponent(typeof(GunAmmo))]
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
    public TrailRenderer bulletTrailPrefab;
    public float trailSpeed = 100f;

    private float nextTimeToFire;
    private BoxCollider gunTrigger;
    private bool equipped;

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

        Transform aim = playerCamera.transform;

        Vector3 trailStart = muzzlePoint != null
            ? muzzlePoint.position
            : aim.position;

        float spreadRadius =
            Mathf.Tan(spreadAngle * Mathf.Deg2Rad);

        for (int i = 0; i < bulletsPerShot; i++)
        {
            Vector2 spread = Random.insideUnitCircle * spreadRadius;

            Vector3 direction = (
                aim.forward +
                aim.right * spread.x +
                aim.up * spread.y
            ).normalized;

            Vector3 endPoint = aim.position + direction * range;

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
            }

            if (bulletTrailPrefab != null)
                StartCoroutine(SpawnTrail(trailStart, endPoint));
        }

        if (Ammo.currentAmmo == 0)
            Ammo.TryStartReload();
    }

    IEnumerator SpawnTrail(Vector3 startPoint, Vector3 endPoint)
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

        while (Vector3.Distance(
            trail.transform.position, endPoint) > 0.001f)
        {
            trail.transform.position = Vector3.MoveTowards(
                trail.transform.position,
                endPoint,
                Mathf.Max(trailSpeed, 1f) * Time.deltaTime
            );

            trail.AddPosition(trail.transform.position);
            yield return null;
        }

        trail.emitting = false;
        Destroy(trail.gameObject, trail.time);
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
