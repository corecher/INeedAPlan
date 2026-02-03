using UnityEngine;
using System.Collections;
using Unity.Netcode; // 반드시 추가

public class PlayerMove : NetworkBehaviour // NetworkBehaviour로 변경
{
    [Header("이동 설정")]
    public float moveSpeed = 8f;
    
    [Header("회전 설정")]
    public float rotationSpeed = 10f; 

    private bool isKnockedDown = false;

    private void Update()
    { 
        // 1. 내가 이 캐릭터의 주인(Owner)일 때만 이동 로직 실행
        if (!IsOwner) return;

        if (!isKnockedDown) TransformMove();
        if(transform.position.y<-10) EscapeMap();
    }

    public void GetKnockedDown(float duration)
    {
        // 서버나 소유자만 상태를 변경하도록 설계 (여기서는 간단히 소유자 기준)
        if (!isKnockedDown && IsOwner)
        {
            StartCoroutine(KnockDownRoutine(duration));
        }
    }

    private IEnumerator KnockDownRoutine(float duration)
    {
        isKnockedDown = true;
        float originalSpeed = moveSpeed;
        moveSpeed = 0;

        // 시각적 효과 (90도 회전)
        transform.Rotate(Vector3.right, 90f); 

        yield return new WaitForSeconds(duration);

        // 다시 일어남 (기본 회전값으로 복구)
        transform.rotation = Quaternion.identity;
        moveSpeed = originalSpeed;
        isKnockedDown = false;
    }

    private void TransformMove()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        Vector3 moveDirection = new Vector3(moveX, 0, moveZ);

        if (moveDirection.magnitude > 1f)
        {
            moveDirection = moveDirection.normalized;
        }

        transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);
        RotationMove(moveDirection);
    }
    private void EscapeMap()
    {
        transform.position = new Vector3(0,5,0);
    }

    void RotationMove(Vector3 moveDirection)
    {
        if (moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}
