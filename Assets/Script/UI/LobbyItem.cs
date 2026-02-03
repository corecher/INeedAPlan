using TMPro;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.UI;

public class LobbyItem : MonoBehaviour
{
    [Header("UI Components")]
    public TextMeshProUGUI roomNameText;
    public TextMeshProUGUI playerCountText;
    public Button joinButton;

    private string _lobbyId;

    // 데이터를 받아서 UI를 갱신하는 함수
    public void Setup(Lobby lobby)
    {
        _lobbyId = lobby.Id;
        roomNameText.text = lobby.Name;
        playerCountText.text = $"{lobby.Players.Count} / {lobby.MaxPlayers}";

        // 버튼 클릭 시 RoomManager의 참가 함수 호출
        joinButton.onClick.AddListener(() => {
            // 버튼 중복 클릭 방지
            joinButton.interactable = false; 
            RoomManager.Instance.JoinRoomByLobbyId(_lobbyId);
        });
    }
}