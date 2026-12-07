using Autohand;
using UnityEngine;

namespace VRGame.Squishy
{
    /// <summary>
    /// 몸통 Grabbable의 릴리스 속도를 기억하고 전장에 착지하면 전투를 시작한다.
    /// 속도 판정은 착지 속도가 아니라 손에서 놓인 직후의 속도로 한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Grabbable), typeof(Rigidbody))]
    [DefaultExecutionOrder(-110)] // Auto Hand Grabbable.Awake(-100)보다 먼저 볼 콜라이더 자동 등록을 끈다.
    public sealed class YeetDeployment : MonoBehaviour
    {
        [SerializeField] private SquishyAI squishy;
        [SerializeField] private LayerMask battlefieldLayers;
        [Min(0f)] [SerializeField] private float throwVelocityThreshold = 1.5f;
        [Min(0.1f)] [SerializeField] private float landingWindowSeconds = 3f;

        private Grabbable bodyGrab;
        private Rigidbody body;
        private bool awaitingLanding;
        private float landingDeadline;

        private void Awake()
        {
            bodyGrab = GetComponent<Grabbable>();
            body = GetComponent<Rigidbody>();
            if (squishy == null) squishy = GetComponent<SquishyAI>();
            if (battlefieldLayers.value == 0)
            {
                int battlefieldLayer = LayerMask.NameToLayer("Battlefield");
                if (battlefieldLayer >= 0)
                    battlefieldLayers = 1 << battlefieldLayer;
                else
                    Debug.LogError("[YeetDeployment] Battlefield 레이어가 없습니다. 착지 판정을 할 수 없습니다.", this);
            }
            // 볼은 별도 Grabbable이다. 몸통 Grabbable이 자식 볼 콜라이더까지
            // 자기 잡기 대상으로 등록하면 볼을 집을 때 몸통이 통째로 들린다.
            bodyGrab.makeChildrenGrabbable = false;
        }

        private void OnEnable()
        {
            bodyGrab.OnGrabEvent -= HandleGrab;
            bodyGrab.OnGrabEvent += HandleGrab;
            bodyGrab.OnReleaseEvent -= HandleRelease;
            bodyGrab.OnReleaseEvent += HandleRelease;
        }

        private void OnDisable()
        {
            bodyGrab.OnGrabEvent -= HandleGrab;
            bodyGrab.OnReleaseEvent -= HandleRelease;
            awaitingLanding = false;
        }

        private void HandleGrab(Hand hand, Grabbable grabbed)
        {
            if (grabbed != bodyGrab) return;
            awaitingLanding = false;
            if (squishy != null) squishy.SetIdle();
        }

        private void HandleRelease(Hand hand, Grabbable grabbed)
        {
            if (grabbed != bodyGrab) return;
            // Auto Hand는 OnReleaseEvent를 호출하기 전에 Rigidbody에 던지기 속도를 적용한다.
            awaitingLanding = !bodyGrab.wasForceReleased &&
                              body.linearVelocity.sqrMagnitude >= throwVelocityThreshold * throwVelocityThreshold;
            landingDeadline = Time.time + landingWindowSeconds;
        }

        private void FixedUpdate()
        {
            if (awaitingLanding && Time.time > landingDeadline)
                awaitingLanding = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!awaitingLanding || collision.collider == null) return;
            int layerBit = 1 << collision.collider.gameObject.layer;
            if ((battlefieldLayers.value & layerBit) == 0) return;

            awaitingLanding = false;
            if (squishy != null) squishy.SetCombat();
        }

        private void OnValidate()
        {
            throwVelocityThreshold = Mathf.Max(0f, throwVelocityThreshold);
            landingWindowSeconds = Mathf.Max(0.1f, landingWindowSeconds);
        }
    }
}
