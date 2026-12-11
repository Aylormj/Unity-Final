using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LobbySceneManager : MonoBehaviourPunCallbacks
{
    [Header("UI")]
    public TMP_InputField inputFieldPlayerName;
    public TMP_InputField inputFieldRoomName;
    public TMP_Text textStatus;
    public Button buttonCreateRoom;
    public Button buttonJoinRoom;

    [Header("Settings")]
    public string gameVersion = "1.0";
    public string roomSceneName = "RoomScene";
    public byte maxPlayersPerRoom = 4;

    private bool isReady = false;
    private bool isBusy = false;

    private void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.GameVersion = gameVersion;

        isReady = false;
        isBusy = false;

        SetButtonsInteractable(false);
        SetStatus("Connecting to Photon...");

        Debug.Log("Connecting to Photon...");
        PhotonNetwork.ConnectUsingSettings();
    }

    private void SetStatus(string message)
    {
        Debug.Log(message);

        if (textStatus != null)
            textStatus.text = message;
    }

    private void SetButtonsInteractable(bool value)
    {
        if (buttonCreateRoom != null)
            buttonCreateRoom.interactable = value;

        if (buttonJoinRoom != null)
            buttonJoinRoom.interactable = value;
    }

    private bool ValidateInputs(out string playerName, out string roomName)
    {
        playerName = "";
        roomName = "";

        if (inputFieldPlayerName == null || inputFieldRoomName == null)
        {
            Debug.LogError("Input fields are not assigned in the Inspector.");
            SetStatus("Input fields missing in Inspector.");
            return false;
        }

        playerName = inputFieldPlayerName.text.Trim();
        roomName = inputFieldRoomName.text.Trim();

        if (string.IsNullOrEmpty(playerName) || string.IsNullOrEmpty(roomName))
        {
            SetStatus("Enter player name and room name.");
            return false;
        }

        return true;
    }

    public override void OnConnectedToMaster()
    {
        SetStatus("Connected to Master. Joining Lobby...");
        Debug.Log("Cloud Region: " + PhotonNetwork.CloudRegion);

        PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedLobby()
    {
        isReady = true;
        isBusy = false;

        SetStatus("Lobby joined. Ready.");
        SetButtonsInteractable(true);
    }

    public void OnClickCreateRoom()
    {
        Debug.Log("Create Room button clicked.");

        if (!isReady)
        {
            SetStatus("Still connecting. Please wait.");
            return;
        }

        if (isBusy)
        {
            SetStatus("Please wait...");
            return;
        }

        if (!ValidateInputs(out string playerName, out string roomName))
            return;

        isBusy = true;
        SetButtonsInteractable(false);

        PhotonNetwork.NickName = playerName;

        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = maxPlayersPerRoom
        };

        SetStatus("Creating room: " + roomName);
        Debug.Log("Creating room: " + roomName);

        PhotonNetwork.CreateRoom(roomName, roomOptions);
    }

    public void OnClickJoinRoom()
    {
        Debug.Log("Join Room button clicked.");

        if (!isReady)
        {
            SetStatus("Still connecting. Please wait.");
            return;
        }

        if (isBusy)
        {
            SetStatus("Please wait...");
            return;
        }

        if (!ValidateInputs(out string playerName, out string roomName))
            return;

        isBusy = true;
        SetButtonsInteractable(false);

        PhotonNetwork.NickName = playerName;

        SetStatus("Joining room: " + roomName);
        Debug.Log("Attempting to join room: " + roomName);

        PhotonNetwork.JoinRoom(roomName);
    }

    public override void OnCreatedRoom()
    {
        Debug.Log("Room created successfully: " + PhotonNetwork.CurrentRoom.Name);
    }

    public override void OnJoinedRoom()
    {
        string roomName = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : "Unknown";
        SetStatus("Joined room: " + roomName);
        Debug.Log("Joined room successfully: " + roomName);

        PhotonNetwork.LoadLevel(roomSceneName);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        isBusy = false;
        SetButtonsInteractable(true);

        Debug.LogError("Create Room Failed (" + returnCode + "): " + message);
        SetStatus("Create failed: " + message);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        isBusy = false;
        SetButtonsInteractable(true);

        Debug.LogError("Join Room Failed (" + returnCode + "): " + message);
        SetStatus("Join failed: " + message);
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        isReady = false;
        isBusy = false;

        SetButtonsInteractable(false);

        Debug.LogError("Disconnected from Photon: " + cause);
        SetStatus("Disconnected: " + cause);
    }
}