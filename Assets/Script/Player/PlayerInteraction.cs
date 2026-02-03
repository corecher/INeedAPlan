using UnityEngine;
using System.Collections;
using Unity.Netcode; // Netcode 필수

public class PlayerInteraction : NetworkBehaviour
{
    [Header("설정")]
    public Transform holdPoint;
    public float throwForce = 15f;
    [SerializeField] private float downSpeed = 3f;
    [SerializeField] private Collider playerCollider;

    private GameObject heldItem;
    private GameObject nearbyItem;
    private PlayerMove playerMove;

    private void Start()
    {
        playerMove = GetComponent<PlayerMove>();
        if (playerCollider == null) playerCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        // 1. 내가 조작하는 로컬 플레이어인지 확인
        if (!IsOwner) return;

        // 마우스 왼쪽 클릭: 집기 또는 내려놓기
        if (Input.GetMouseButtonDown(0))
        {
            if (heldItem == null)
            {
                if (nearbyItem != null)
                {
                    var networkObj = nearbyItem.GetComponent<NetworkObject>();
                    if (networkObj != null)
                    {
                        // 서버에 집기 요청 (아이템의 ID 전달)
                        RequestPickUpServerRpc(networkObj.NetworkObjectId);
                    }
                }
            }
            else
            {
                // 서버에 그냥 내려놓기 요청 (isThrow = false)
                RequestDropServerRpc(false);
            }
        }

        // 마우스 오른쪽 클릭: 던지기
        if (Input.GetMouseButtonDown(1) && heldItem != null)
        {
            // 서버에 던지기 요청 (isThrow = true)
            RequestDropServerRpc(true);
        }
    }

    // --- 서버 RPC: 실제 데이터와 권한 처리는 서버에서 수행 ---

    [ServerRpc]
    private void RequestPickUpServerRpc(ulong networkObjectId)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(networkObjectId, out var networkObject))
        {
            // 2. 서버에서 부모 설정 (자동으로 모든 클라이언트에 동기화됨)
            // holdPoint가 서버에서도 참조 가능해야 함
            networkObject.TrySetParent(holdPoint, false);

            // 모든 클라이언트에게 물리/위치 처리를 위한 RPC 호출
            PerformPickUpClientRpc(networkObjectId);
        }
    }

    [ServerRpc]
    private void RequestDropServerRpc(bool isThrow)
    {
        if (heldItem == null) return;

        var networkObject = heldItem.GetComponent<NetworkObject>();
    
        // 부모를 null로 설정하여 자식 관계 해제
        // 월드 위치를 유지(true)해야 던지는 힘(AddForce)이 올바른 방향으로 전달됩니다.
        if (networkObject != null)
        {
            networkObject.TrySetParent((Transform)null, true);
        }

        // 모든 클라이언트에게 물리 효과(isKinematic 해제 등)를 적용하라고 명령
        PerformDropClientRpc(isThrow);
    }

    // --- 클라이언트 RPC: 시각적인 효과 및 물리 엔진 동기화 ---

    [ClientRpc]
    private void PerformPickUpClientRpc(ulong networkObjectId)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(networkObjectId, out var networkObject))
        {
            heldItem = networkObject.gameObject;
            Rigidbody rb = heldItem.GetComponent<Rigidbody>();

            // 물리 엔진 일시 정지
            rb.isKinematic = true;

            // NetworkTransform 간섭 방지
            if (heldItem.TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var nt))
            {
                nt.enabled = false;
            }

            // 위치 초기화 (부모인 holdPoint로 붙음)
            heldItem.transform.localPosition = Vector3.zero;
            heldItem.transform.localRotation = Quaternion.identity;

            playerMove.moveSpeed -= downSpeed;
            playerCollider.excludeLayers = LayerMask.GetMask("Item");
        }
    }

    [ClientRpc]
    private void PerformDropClientRpc(bool isThrow)
    {
        if (heldItem == null) return;

        Rigidbody rb = heldItem.GetComponent<Rigidbody>();
        rb.isKinematic = false;

        if (heldItem.TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var nt))
        {
            nt.enabled = true;
        }

        playerCollider.excludeLayers = 0;

        if (isThrow)
        {
            rb.AddForce(transform.forward * throwForce, ForceMode.Impulse);
            StartCoroutine(IgnoreCollisionTemp(heldItem));
        }

        heldItem = null;
        playerMove.moveSpeed += downSpeed;
    }

    // --- 충돌 및 범위 감지 ---

    private void OnTriggerEnter(Collider other)
    {
        if (IsOwner && other.CompareTag("Item")) 
        {
            Debug.Log("Item");
            nearbyItem = other.gameObject;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsOwner && other.CompareTag("Item")) nearbyItem = null;
    }

    private IEnumerator IgnoreCollisionTemp(GameObject item)
    {
        Collider itemCollider = item.GetComponent<Collider>();
        if (itemCollider != null)
        {
            Physics.IgnoreCollision(playerCollider, itemCollider, true);
            yield return new WaitForSeconds(0.3f);
            if (itemCollider != null)
                Physics.IgnoreCollision(playerCollider, itemCollider, false);
        }
    }
    // --- 충돌 판정 (아이템에 맞았을 때) ---
    private void OnCollisionEnter(Collision collision)
    {
        // 중요: 물리 판정 및 상태 변화는 서버에서만 주도합니다.
        if (!IsServer) return;

        // 1. 부딪힌 물체가 "Item" 태그를 가졌는지 확인
        if (collision.gameObject.CompareTag("Item"))
        {
            Rigidbody itemRb = collision.gameObject.GetComponent<Rigidbody>();

            // 2. 아이템이 일정 속도 이상으로 날아오고 있을 때만 (바닥에 굴러다니는 거 방지)
            if (itemRb != null && itemRb.linearVelocity.magnitude > 5f)
            {
                // 3. 이 스크립트가 붙은 플레이어가 넘어지도록 처리
                // (서버가 소유자에게 넘어짐 명령을 보냄)
                NotifyKnockDownClientRpc();
            }
        }
    }

    [ClientRpc]
    private void NotifyKnockDownClientRpc()
    {
        // 이 RPC는 모든 클라이언트에서 실행되지만, 
        // 실제 '넘어지는 동작'은 그 캐릭터의 주인(Owner)만 수행합니다.
        if (IsOwner)
        {
            playerMove.GetKnockedDown(2f); // 2초간 넘어짐
        }
    }
}

