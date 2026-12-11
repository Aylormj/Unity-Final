using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RoomSceneManager : MonoBehaviourPunCallbacks
{
    public TMP_Text textRoomName;
    public TMP_Text textPlayerList;
    public Button buttonStartRoom;

    private void Start()
    {
        if (PhotonNetwork.CurrentRoom != null)
        {
            textRoomName.text = "Current Room: " + PhotonNetwork.CurrentRoom.Name;
            UpdatePlayerList();
        }
        else
        {
            textRoomName.text = "No Room";
        }

        buttonStartRoom.interactable = PhotonNetwork.IsMasterClient;
    }

    void UpdatePlayerList()
    {
        if (PhotonNetwork.CurrentRoom == null)
        {
            textPlayerList.text = "No players in room.";
            return;
        }

        textPlayerList.text = "";

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (player.IsMasterClient)
            {
                textPlayerList.text += player.NickName + " (Host)\n";
            }
            else
            {
                textPlayerList.text += player.NickName + "\n";
            }
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        UpdatePlayerList();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        UpdatePlayerList();
    }

    public void OnClickLeaveRoom()
    {
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            Debug.LogWarning("Not currently in a room.");
        }
    }

    public void OnClickStartGame()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel("GameScene");
        }
    }

    public override void OnLeftRoom()
    {
        PhotonNetwork.LoadLevel("LobbyScene");
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        buttonStartRoom.interactable = PhotonNetwork.IsMasterClient;
        UpdatePlayerList();
    }
}