using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro를 쓴다면

public class LobbyUI : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField roomNameInput; // 방 이름 입력칸
    public Button createButton;
    public Button refreshButton; // (나중에 목록 갱신용)

    private void Start()
    {
        // 버튼에 기능 연결
        createButton.onClick.AddListener(() => {
            string name = roomNameInput.text;
            if (string.IsNullOrEmpty(name)) name = "New Room"; // 이름 없으면 기본값
            
            // RoomManager의 방 만들기 함수 호출
            RoomManager.Instance.CreateRoom(name, 4); 
        });
    }
}
