using Unity.Netcode;
using UnityEngine;

namespace VRGame.Fighting
{
    /// <summary>
    /// 서버가 Arm 접촉을 확인했을 때 방어자에게 짧은 공격 불가 시간을 준다.
    /// 사운드와 파티클은 모든 클라이언트가 같은 RPC 결과를 받아 로컬에서 재생한다.
    /// 방어 성공 이펙트는 게임 상태가 아니므로 지속적인 NetworkVariable 동기화가 필요 없다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class BlockStunHandler : NetworkBehaviour
    {
        [Min(0.05f)] [SerializeField] private float blockStunSeconds = 0.5f;
        [SerializeField] private AudioSource blockAudioSource;
        [SerializeField] private AudioClip blockClip;
        [SerializeField] private ParticleSystem blockParticles;

        private float stunnedUntil;
        public bool IsStunned => Time.unscaledTime < stunnedUntil;

        /// <summary>호스트/서버의 확정된 Arm 판정에서만 호출한다.</summary>
        public void ApplyBlockStunServer(Vector3 contactPoint)
        {
            if (!IsServer) return;
            // RPC가 호스트에서도 즉시 실행되므로 같은 경로로 서버 상태를 갱신한다.
            PresentBlockRpc(contactPoint, blockStunSeconds);
        }

        [Rpc(SendTo.Everyone)]
        private void PresentBlockRpc(Vector3 contactPoint, float duration)
        {
            stunnedUntil = Mathf.Max(stunnedUntil, Time.unscaledTime + duration);
            if (blockAudioSource != null && blockClip != null)
                blockAudioSource.PlayOneShot(blockClip);

            if (blockParticles != null)
            {
                blockParticles.transform.position = contactPoint;
                blockParticles.Play(true);
            }
        }
    }
}
