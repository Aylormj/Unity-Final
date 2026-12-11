using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;

/// <summary>
/// Attach to an empty GameObject in GameScene.
/// Also add a PhotonView component to the same GameObject in the Inspector.
/// Handles player spawning, fall recovery, and networked combat messages.
/// </summary>
public class GameSceneManager : MonoBehaviourPunCallbacks
{
    // ── Spawning ──────────────────────────────────────────────────────────────
    [Header("Spawning")]
    [SerializeField] private string playerPrefabName = "Player";
    [SerializeField] private Transform[] spawnPoints;

    // ── Fall Recovery ─────────────────────────────────────────────────────────
    [Header("Fall Recovery")]
    [SerializeField] private float fallThreshold = -10f;

    // ── Combat Message UI ─────────────────────────────────────────────────────
    [Header("Combat Messages")]
    [Tooltip("Parent panel that holds all message slots.")]
    [SerializeField] private GameObject messagePanel;

    [Tooltip("4 TMP_Text objects used as message slots (slot 0 = newest).")]
    [SerializeField] private TMP_Text[] messageSlots;

    [Tooltip("Seconds before a message fades out.")]
    [SerializeField] private float messageDuration = 4f;

    // ── Internal ──────────────────────────────────────────────────────────────
    private PhotonView pv;
    private GameObject localPlayer;
    private Vector3    spawnPosition;
    private Quaternion spawnRotation;

    private readonly List<string> messageHistory = new List<string>();
    private Coroutine fadeRoutine;

    // ─────────────────────────────────────────────────────────────────────────
    #region Unity Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        pv = GetComponent<PhotonView>();
        if (pv == null)
            Debug.LogError("GameSceneManager: No PhotonView found! Add one in the Inspector.");
    }

    private void Start()
    {
        ClearAllSlots();

        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("GameSceneManager: Not in a Photon room.");
            return;
        }

        SpawnLocalPlayer();
    }

    private void Update()
    {
        // Fall recovery — respawn if player drops below threshold
        if (localPlayer != null && localPlayer.transform.position.y < fallThreshold)
        {
            localPlayer.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            Rigidbody rb = localPlayer.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Spawning
    // ─────────────────────────────────────────────────────────────────────────

    private void SpawnLocalPlayer()
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform pt = spawnPoints[Random.Range(0, spawnPoints.Length)];
            spawnPosition = pt.position;
            spawnRotation = pt.rotation;
        }
        else
        {
            spawnPosition = Vector3.zero;
            spawnRotation = Quaternion.identity;
        }

        localPlayer = PhotonNetwork.Instantiate(playerPrefabName, spawnPosition, spawnRotation);
        Debug.Log($"Spawned: {localPlayer.name} at {spawnPosition}");
    }

    public override void OnJoinedRoom()
    {
        if (localPlayer == null) SpawnLocalPlayer();
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Combat Messaging — RPC (Lab Requirement)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Called by the victim's PlayerController when they take a hit.
    /// Sends the message to ALL clients via RPC on this PhotonView.
    /// </summary>
    public void SendCombatMessage(string attackerName, string victimName, int damage, bool isKill)
    {
        if (pv == null) return;
        pv.RPC(nameof(RpcShowCombatMessage), RpcTarget.All, attackerName, victimName, damage, isKill);
    }

    /// <summary>
    /// Runs on every client. Builds the message string and pushes it into
    /// the scrolling UI queue.
    /// </summary>
    [PunRPC]
    private void RpcShowCombatMessage(string attackerName, string victimName, int damage, bool isKill)
    {
        string verb = isKill
            ? "<color=#FF4444>eliminated</color>"
            : "<color=#FFAA00>hit</color>";

        string msg = $"<b>{attackerName}</b> {verb} <b>{victimName}</b> (-{damage} HP)";

        // Push newest to front; cap at slot count
        messageHistory.Insert(0, msg);
        if (messageHistory.Count > messageSlots.Length)
            messageHistory.RemoveAt(messageSlots.Length);

        RefreshMessageSlots();

        // Restart the auto-fade timer
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeOutMessages());
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Extra Feature — Scrolling Queue with Progressive Fade
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Writes messageHistory into the UI slots.
    /// Slot 0 = newest (fully opaque); older slots are progressively transparent.
    /// </summary>
    private void RefreshMessageSlots()
    {
        for (int i = 0; i < messageSlots.Length; i++)
        {
            if (i < messageHistory.Count)
            {
                messageSlots[i].gameObject.SetActive(true);
                messageSlots[i].text = messageHistory[i];

                float alpha = Mathf.Lerp(1f, 0.3f,
                    (float)i / Mathf.Max(messageSlots.Length - 1, 1));
                Color c = messageSlots[i].color;
                c.a = alpha;
                messageSlots[i].color = c;
            }
            else
            {
                messageSlots[i].gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Waits messageDuration, then trims the oldest message from the queue
    /// and refreshes. Repeats until empty.
    /// </summary>
    private IEnumerator FadeOutMessages()
    {
        yield return new WaitForSeconds(messageDuration);

        while (messageHistory.Count > 0)
        {
            messageHistory.RemoveAt(messageHistory.Count - 1);
            RefreshMessageSlots();

            if (messageHistory.Count > 0)
                yield return new WaitForSeconds(messageDuration * 0.5f);
        }

        fadeRoutine = null;
    }

    private void ClearAllSlots()
    {
        if (messageSlots == null) return;
        foreach (var slot in messageSlots)
            if (slot != null) slot.gameObject.SetActive(false);
    }

    #endregion
}
