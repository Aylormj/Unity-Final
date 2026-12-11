using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class PlayerHealth : MonoBehaviourPunCallbacks
{
    // ── Inspector ────────────────────────────────────────────────────────────
    [Header("Health Settings")]
    public int maxHp = 3;

    [Header("World Space Health Bar")]
    public GameObject healthBarRoot;  // World Space Canvas child
    public Image fillImage;           // Green fill image
    public TMP_Text hpLabel;          // "2 / 3" text

    [Header("Damage Overlay (local player only)")]
    public Image damageOverlay;       // Full-screen red image, starts transparent

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip hurtClip;

    // ── Private ──────────────────────────────────────────────────────────────
    private const string HP_KEY = "hp";
    private int currentHp;
    public bool IsDead => currentHp <= 0;

    private Color barNormal = Color.green;
    private Color barDamage = Color.red;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────

    private void Start()
    {
        if (photonView.IsMine)
        {
            currentHp = maxHp;
            PublishHp();
        }

        // Show health bar above remote players only
        if (healthBarRoot != null)
            healthBarRoot.SetActive(!photonView.IsMine);

        // Overlay starts invisible
        if (damageOverlay != null)
        {
            Color c = damageOverlay.color;
            c.a = 0f;
            damageOverlay.color = c;
            damageOverlay.gameObject.SetActive(photonView.IsMine);
        }

        RefreshUI();
    }

    private void LateUpdate()
    {
        // Billboard: health bar always faces the camera
        if (healthBarRoot == null || !healthBarRoot.activeSelf || Camera.main == null) return;

        healthBarRoot.transform.LookAt(
            healthBarRoot.transform.position + Camera.main.transform.rotation * Vector3.forward,
            Camera.main.transform.rotation * Vector3.up
        );
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Call this from player.cs when a bullet hits. Owner only.</summary>
    public void TakeDamage(int amount)
    {
        if (!photonView.IsMine || IsDead) return;

        currentHp = Mathf.Max(0, currentHp - amount);
        PublishHp();

        // Local-only feedback
        if (audioSource != null && hurtClip != null)
            audioSource.PlayOneShot(hurtClip);

        if (damageOverlay != null)
            StartCoroutine(FlashOverlay());
    }

    // ── Photon Networking ─────────────────────────────────────────────────────

    /// <summary>Push HP to all clients via CustomProperties.</summary>
    private void PublishHp()
    {
        ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
        {
            { HP_KEY, currentHp }
        };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    /// <summary>Fires on ALL clients when any player's properties change.</summary>
    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        // Only react to updates for the player this component belongs to
        if (targetPlayer != photonView.Owner) return;
        if (!changedProps.ContainsKey(HP_KEY)) return;

        int newHp = (int)changedProps[HP_KEY];
        bool tookDamage = newHp < currentHp;
        currentHp = newHp;

        RefreshUI();

        // Flash the bar on ALL clients so everyone sees the hit
        if (tookDamage && fillImage != null)
            StartCoroutine(FlashBar());
    }

    // ── UI ────────────────────────────────────────────────────────────────────

    private void RefreshUI()
    {
        if (fillImage != null)
            fillImage.fillAmount = maxHp > 0 ? (float)currentHp / maxHp : 0f;

        if (hpLabel != null)
            hpLabel.text = currentHp + " / " + maxHp;
    }

    // ── Extra Features ────────────────────────────────────────────────────────

    /// <summary>Extra feature 1: bar flashes red briefly — visible to all clients.</summary>
    private IEnumerator FlashBar()
    {
        fillImage.color = barDamage;
        yield return new WaitForSeconds(0.2f);
        fillImage.color = barNormal;
    }

    /// <summary>Extra feature 2: full-screen red fade — local player only.</summary>
    private IEnumerator FlashOverlay()
    {
        Color c = damageOverlay.color;

        // Fade in
        c.a = 0.45f;
        damageOverlay.color = c;

        // Fade out
        float duration = 0.5f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(0.45f, 0f, elapsed / duration);
            damageOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        damageOverlay.color = c;
    }
}