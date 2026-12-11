using UnityEngine;
using Photon.Pun;

public class PlayerController : MonoBehaviourPun
{
    public float moveSpeed = 5f;

    public GameObject bulletPrefab;
    public Transform firePoint;
    public float bulletSpeed = 10f;
    public float fireCooldown = 0.3f;
    public float rotationSpeed = 15f;

    private Rigidbody rb;
    private Camera mainCam;
    private Vector3 movement;
    private float nextFireTime;

    private PlayerHealth playerHealth;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerHealth = GetComponentInChildren<PlayerHealth>();
        mainCam = Camera.main;

        if (playerHealth == null)
            Debug.LogError("PlayerController: PlayerHealth component not found on " + gameObject.name);

        if (photonView.IsMine)
        {
            CameraFollow cam = Camera.main.GetComponent<CameraFollow>();
            if (cam != null)
                cam.target = transform;
        }
    }

    void Update()
    {
        if (!photonView.IsMine) return;
        if (playerHealth != null && playerHealth.IsDead) return;

        // --- Camera-relative WASD ---
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        // Flatten camera axes to the ground plane
        Vector3 camForward = mainCam.transform.forward;
        Vector3 camRight   = mainCam.transform.right;
        camForward.y = 0f;
        camRight.y   = 0f;
        camForward.Normalize();
        camRight.Normalize();

        movement = (camForward * moveZ + camRight * moveX).normalized;

        // --- Rotate player to face camera forward direction ---
        RotateTowardCamera(camForward);

        // --- Shoot ---
        if (Input.GetKey(KeyCode.Space) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireCooldown;
            FireBullet();
        }
    }

    // Smoothly rotates the player to face the camera's forward direction
    void RotateTowardCamera(Vector3 camForward)
    {
        if (camForward == Vector3.zero) return;

        Quaternion targetRot = Quaternion.LookRotation(camForward);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
    }

    void FixedUpdate()
    {
        if (!photonView.IsMine) return;
        if (playerHealth != null && playerHealth.IsDead) return;
        if (rb == null) return;

        rb.linearVelocity = new Vector3(
            movement.x * moveSpeed,
            rb.linearVelocity.y,
            movement.z * moveSpeed
        );
    }

    void FireBullet()
    {
        if (bulletPrefab == null || firePoint == null) return;

        // Raycast from camera center to find the aim point
        Ray ray = mainCam.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f));
        Vector3 targetPoint;

        if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            targetPoint = hit.point;
        else
            targetPoint = ray.GetPoint(200f);

        // Aim the bullet toward that point from the fire point
        Vector3 shootDir = (targetPoint - firePoint.position).normalized;
        Quaternion shootRot = Quaternion.LookRotation(shootDir);

        GameObject bullet = PhotonNetwork.Instantiate(
            bulletPrefab.name,
            firePoint.position,
            shootRot
        );

        Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
        if (bulletRb != null)
            bulletRb.linearVelocity = shootDir * bulletSpeed;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!photonView.IsMine) return;
        if (playerHealth == null) return;
        if (playerHealth.IsDead) return;
        if (!collision.gameObject.CompareTag("Bullet")) return;

        PhotonView bulletView = collision.gameObject.GetComponent<PhotonView>();
        if (bulletView != null && bulletView.Owner == photonView.Owner) return;

        string attackerName = bulletView != null && bulletView.Owner != null
            ? bulletView.Owner.NickName
            : "Unknown";
        string victimName = photonView.Owner != null
            ? photonView.Owner.NickName
            : gameObject.name;

        Bullet bullet = collision.gameObject.GetComponent<Bullet>();
        int damage = bullet != null ? bullet.damage : 1;
        playerHealth.TakeDamage(damage);

        if (bulletView != null && bulletView.IsMine)
            PhotonNetwork.Destroy(collision.gameObject);

        bool isKill = playerHealth.IsDead;

        GameSceneManager gsm = FindObjectOfType<GameSceneManager>();
        if (gsm != null)
            gsm.SendCombatMessage(attackerName, victimName, damage, isKill);

        if (isKill)
            PhotonNetwork.Destroy(gameObject);
    }
}
