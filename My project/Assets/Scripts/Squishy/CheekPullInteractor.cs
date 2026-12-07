using Autohand;
using UnityEngine;

namespace VRGame.Squishy
{
    /// <summary>
    /// 볼 전용 Grabbable에 붙인다. 볼과 몸통은 서로 다른 Grabbable이어야 한다.
    /// 손이 볼을 잡은 동안 손과 머리 사이의 거리를 블렌드셰이프 가중치로 바꾼다.
    /// 볼 프록시의 물리 구성은 프리팹에서 담당하고, 이 컴포넌트는 캐릭터 몸체에 힘을 가하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Grabbable), typeof(Rigidbody))]
    public sealed class CheekPullInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform head;
        [SerializeField] private SkinnedMeshRenderer faceRenderer;
        [SerializeField] private int cheekBlendShapeIndex = 0;
        [SerializeField] private SquishyAI squishy;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapClip;

        [Header("Pull")]
        [Min(0.01f)] [SerializeField] private float maxCheekStretch = 0.18f;
        [Min(0f)] [SerializeField] private float minimumBuffPull = 0.04f;
        [Range(0f, 100f)] [SerializeField] private float maxBlendShapeWeight = 100f;
        [Min(0f)] [SerializeField] private float snapBackSpeed = 600f;

        private Grabbable cheekGrab;
        private Rigidbody cheekBody;
        private Hand holdingHand;
        private float restingDistance;
        private float currentWeight;
        private float strongestPull;
        private bool blendShapeValid;

        private void Awake()
        {
            cheekGrab = GetComponent<Grabbable>();
            cheekBody = GetComponent<Rigidbody>();
            cheekGrab.grabPoseType = HandGrabPoseType.Pinch;
            cheekGrab.singleHandOnly = true;
            // 볼 프록시는 손에 잡히지만 캐릭터에서 떨어져 날아가면 안 된다.
            // 손의 XR 추적 목표(follow)를 읽어 당긴 거리를 계산한다.
            cheekBody.isKinematic = true;
            cheekBody.useGravity = false;
            if (squishy == null) squishy = GetComponentInParent<SquishyAI>();

            blendShapeValid = faceRenderer != null && faceRenderer.sharedMesh != null &&
                              cheekBlendShapeIndex >= 0 &&
                              cheekBlendShapeIndex < faceRenderer.sharedMesh.blendShapeCount;
            if (!blendShapeValid)
                Debug.LogError("[CheekPull] 유효한 얼굴 SkinnedMeshRenderer와 블렌드셰이프 인덱스가 필요합니다.", this);
        }

        private void OnEnable()
        {
            cheekGrab.OnGrabEvent -= HandleGrab;
            cheekGrab.OnGrabEvent += HandleGrab;
            cheekGrab.OnReleaseEvent -= HandleRelease;
            cheekGrab.OnReleaseEvent += HandleRelease;
        }

        private void OnDisable()
        {
            cheekGrab.OnGrabEvent -= HandleGrab;
            cheekGrab.OnReleaseEvent -= HandleRelease;
            holdingHand = null;
            currentWeight = 0f;
            if (blendShapeValid) faceRenderer.SetBlendShapeWeight(cheekBlendShapeIndex, 0f);
        }

        private void HandleGrab(Hand hand, Grabbable grabbed)
        {
            if (grabbed != cheekGrab || head == null || hand == null) return;
            holdingHand = hand;
            // 잡은 순간의 거리에서부터 늘어남을 측정해 캐릭터 크기 차이를 흡수한다.
            restingDistance = Vector3.Distance(HandPosition(hand), head.position);
            strongestPull = 0f;
        }

        private void HandleRelease(Hand hand, Grabbable grabbed)
        {
            if (grabbed != cheekGrab || hand != holdingHand) return;
            holdingHand = null;

            if (strongestPull >= minimumBuffPull && squishy != null)
                squishy.ApplyCheekBuff();

            if (audioSource != null && snapClip != null)
                audioSource.PlayOneShot(snapClip);
        }

        private void Update()
        {
            if (!blendShapeValid) return;

            if (holdingHand != null && head != null)
            {
                float distance = Vector3.Distance(HandPosition(holdingHand), head.position);
                float pull = Mathf.Clamp(distance - restingDistance, 0f, maxCheekStretch);
                strongestPull = Mathf.Max(strongestPull, pull);
                currentWeight = maxBlendShapeWeight * pull / maxCheekStretch;
            }
            else
            {
                // 시각적 복귀만 처리한다. 물리 속도나 힘은 Update에서 건드리지 않는다.
                currentWeight = Mathf.MoveTowards(currentWeight, 0f, snapBackSpeed * Time.deltaTime);
            }

            faceRenderer.SetBlendShapeWeight(cheekBlendShapeIndex, currentWeight);
        }

        private static Vector3 HandPosition(Hand hand)
        {
            return hand.follow != null ? hand.follow.position : hand.transform.position;
        }

        private void OnValidate()
        {
            maxCheekStretch = Mathf.Max(0.01f, maxCheekStretch);
            minimumBuffPull = Mathf.Clamp(minimumBuffPull, 0f, maxCheekStretch);
            snapBackSpeed = Mathf.Max(0f, snapBackSpeed);
        }
    }
}
