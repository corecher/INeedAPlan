using System.Collections.Generic;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.UI;

public class LobbyListUI : MonoBehaviour
{
    [Header("UI References")]
    public Transform contentParent; // ScrollView의 Content 오브젝트
    public GameObject lobbyItemPrefab; // 위에서 만든 LobbyItem 프리팹
    public Button refreshButton;

    private void Start()
    {
        refreshButton.onClick.AddListener(RefreshLobbyList);
    }

    public async void RefreshLobbyList()
    {
        try
        {
            // 1. 쿼리 옵션 설정 (자리가 남은 방만 보기 등)
            QueryLobbiesOptions options = new QueryLobbiesOptions
            {
                Count = 20, // 가져올 최대 방 개수
                Filters = new List<QueryFilter>
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT), // 빈 자리가 0보다 큰 방만
                    new QueryFilter(QueryFilter.FieldOptions.IsLocked, "0", QueryFilter.OpOptions.EQ) // 잠기지 않은 방만
                }
            };

            // 2. 서버 요청
            QueryResponse response = await LobbyService.Instance.QueryLobbiesAsync(options);

            // 3. 기존 목록 삭제 (초기화)
            foreach (Transform child in contentParent)
            {
                Destroy(child.gameObject);
            }

            // 4. 새로운 목록 생성
            foreach (Lobby lobby in response.Results)
            {
                GameObject newItem = Instantiate(lobbyItemPrefab, contentParent);
                LobbyItem itemScript = newItem.GetComponent<LobbyItem>();
                itemScript.Setup(lobby);
            }
            
            Debug.Log($"방 목록 갱신 완료: {response.Results.Count}개 발견");
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"방 목록 불러오기 실패: {e.Message}");
        }
    }
}
