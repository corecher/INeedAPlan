using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP; // 중요
using Unity.Networking.Transport.Relay; // 중요
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }
    private Lobby _currentLobby;
    private const string RelayJoinCodeKey = "RelayJoinCode";

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    async void Start()
    {
        await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public async Task CreateRoom(string roomName, int maxPlayers = 4)
    {
        try
        {
            // 1. Relay 할당
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxPlayers);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            // 2. Lobby 생성
            CreateLobbyOptions options = new CreateLobbyOptions
            {
                Data = new Dictionary<string, DataObject> {
                    { RelayJoinCodeKey, new DataObject(DataObject.VisibilityOptions.Member, joinCode) }
                }
            };
            _currentLobby = await LobbyService.Instance.CreateLobbyAsync(roomName, maxPlayers, options);

            // 3. [해결 지점] UnityTransport를 직접 가져와서 데이터를 셋팅합니다.
            // 인자 개수 오류를 피하기 위해 가장 표준적인 생성 방식을 사용합니다.
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            
            // 최신 SDK 기준: Allocation 객체를 이용해 서버 데이터를 설정
            transport.SetRelayServerData(
                allocation.RelayServer.IpV4,
                (ushort)allocation.RelayServer.Port,
                allocation.AllocationIdBytes,
                allocation.Key,
                allocation.ConnectionData
            );

            NetworkManager.Singleton.StartHost();
            InvokeRepeating(nameof(HandleLobbyHeartbeat), 15f, 15f);
            Debug.Log($"방 생성 성공! 코드: {joinCode}");
        }
        catch (System.Exception e) { Debug.LogError($"CreateRoom Error: {e.Message}"); }
    }

    public async Task JoinRoomByLobbyId(string lobbyId)
    {
        try
        {
            _currentLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
            string joinCode = _currentLobby.Data[RelayJoinCodeKey].Value;

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            // [해결 지점] Client용 데이터 셋팅
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(
                joinAllocation.RelayServer.IpV4,
                (ushort)joinAllocation.RelayServer.Port,
                joinAllocation.AllocationIdBytes,
                joinAllocation.Key,
                joinAllocation.ConnectionData,
                joinAllocation.HostConnectionData
            );

            NetworkManager.Singleton.StartClient();
        }
        catch (System.Exception e) { Debug.LogError($"JoinRoom Error: {e.Message}"); }
    }

    private async void HandleLobbyHeartbeat()
    {
        if (_currentLobby != null && NetworkManager.Singleton.IsHost)
        {
            await LobbyService.Instance.SendHeartbeatPingAsync(_currentLobby.Id);
        }
    }
}
