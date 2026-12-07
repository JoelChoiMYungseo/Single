using UnityEngine;
using UnityEngine.AI;
using VRGame.Combat;

namespace VRGame.Squishy
{
    public enum SquishyState { Idle, Combat }

    /// <summary>
    /// 던져진 캐릭터의 전투 상태와 볼 당기기 버프를 관리한다.
    /// 적 탐색과 경로 갱신은 간격을 두고 수행해 Quest에서 매 프레임 검색을 피한다.
    /// Enemy 태그는 적의 피격 Collider가 있는 오브젝트에 설정한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(NavMeshAgent))]
    public sealed class SquishyAI : MonoBehaviour
    {
        [Header("Targeting")]
        [SerializeField] private string enemyTag = "Enemy";
        [SerializeField] private LayerMask enemyLayers = ~0;
        [Min(0.1f)] [SerializeField] private float detectionRadius = 20f;
        [Min(0.05f)] [SerializeField] private float targetRefreshSeconds = 0.5f;
        [Min(0.05f)] [SerializeField] private float pathRefreshSeconds = 0.25f;
        [Min(0.1f)] [SerializeField] private float navMeshSnapRadius = 1f;

        [Header("Combat")]
        [Min(0.01f)] [SerializeField] private float baseMoveSpeed = 2f;
        [Min(0f)] [SerializeField] private float baseDamage = 5f;
        [Min(0.05f)] [SerializeField] private float hitIntervalSeconds = 0.5f;

        [Header("Cheek Buff")]
        [Min(0.1f)] [SerializeField] private float buffDurationSeconds = 5f;
        [Min(1f)] [SerializeField] private float buffSpeedMultiplier = 2f;
        [Min(1f)] [SerializeField] private float buffDamageMultiplier = 2f;

        private readonly Collider[] nearbyEnemies = new Collider[32];
        private Rigidbody body;
        private NavMeshAgent agent;
        private Transform target;
        private float nextTargetRefresh;
        private float nextPathRefresh;
        private float nextHitTime;
        private float buffEndsAt;
        private SquishyState? requestedState;

        public SquishyState State { get; private set; } = SquishyState.Idle;
        public bool IsBuffed => Time.time < buffEndsAt;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            agent = GetComponent<NavMeshAgent>();
            agent.enabled = false;
            body.isKinematic = false;
            body.useGravity = true;
        }

        /// <summary>볼 당기기 성공 시 호출한다. 다시 당기면 5초 타이머가 갱신된다.</summary>
        public void ApplyCheekBuff()
        {
            buffEndsAt = Time.time + buffDurationSeconds;
            if (agent.enabled) agent.speed = baseMoveSpeed * buffSpeedMultiplier;
        }

        /// <summary>몸통을 잡았을 때 전투를 중단한다. 물리 상태 변경은 FixedUpdate에서 처리한다.</summary>
        public void SetIdle() => requestedState = SquishyState.Idle;

        /// <summary>유효한 투척 후 Battlefield에 착지했을 때 호출한다.</summary>
        public void SetCombat() => requestedState = SquishyState.Combat;

        private void FixedUpdate()
        {
            if (!requestedState.HasValue) return;
            SquishyState next = requestedState.Value;
            requestedState = null;

            if (next == SquishyState.Idle)
            {
                agent.enabled = false;
                body.isKinematic = false;
                body.useGravity = true;
                target = null;
                State = SquishyState.Idle;
                return;
            }

            // 착지 지점이 베이크된 NavMesh 근처여야 NavMeshAgent가 정상 작동한다.
            if (!NavMesh.SamplePosition(body.position, out NavMeshHit hit, navMeshSnapRadius, NavMesh.AllAreas))
            {
                Debug.LogWarning("[SquishyAI] 착지 지점 주변에 NavMesh가 없어 전투를 시작할 수 없습니다.", this);
                State = SquishyState.Idle;
                return;
            }

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
            body.position = hit.position;
            agent.enabled = true;
            agent.Warp(hit.position);
            agent.speed = baseMoveSpeed * (IsBuffed ? buffSpeedMultiplier : 1f);
            nextTargetRefresh = 0f;
            nextPathRefresh = 0f;
            State = SquishyState.Combat;
        }

        private void Update()
        {
            if (State != SquishyState.Combat || !agent.enabled || !agent.isOnNavMesh) return;

            agent.speed = baseMoveSpeed * (IsBuffed ? buffSpeedMultiplier : 1f);

            if (Time.time >= nextTargetRefresh)
            {
                nextTargetRefresh = Time.time + targetRefreshSeconds;
                FindNearestEnemy();
            }

            if (target != null && Time.time >= nextPathRefresh)
            {
                nextPathRefresh = Time.time + pathRefreshSeconds;
                agent.SetDestination(target.position);
            }
        }

        private void FindNearestEnemy()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, detectionRadius,
                nearbyEnemies, enemyLayers, QueryTriggerInteraction.Collide);
            float bestDistanceSquared = float.PositiveInfinity;
            Transform nearest = null;

            for (int i = 0; i < count; i++)
            {
                Collider candidate = nearbyEnemies[i];
                if (candidate == null || !candidate.CompareTag(enemyTag)) continue;
                float distanceSquared = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distanceSquared >= bestDistanceSquared) continue;
                bestDistanceSquared = distanceSquared;
                nearest = candidate.transform;
            }

            target = nearest;
            if (target == null && agent.hasPath) agent.ResetPath();
        }

        private void OnCollisionStay(Collision collision)
        {
            TryDamage(collision.collider);
        }

        private void OnTriggerStay(Collider other)
        {
            TryDamage(other);
        }

        private void TryDamage(Collider other)
        {
            if (State != SquishyState.Combat || other == null ||
                Time.time < nextHitTime || !other.CompareTag(enemyTag)) return;

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable == null) return;

            damageable.TakeDamage(baseDamage * (IsBuffed ? buffDamageMultiplier : 1f));
            nextHitTime = Time.time + hitIntervalSeconds;
        }

        private void OnValidate()
        {
            detectionRadius = Mathf.Max(0.1f, detectionRadius);
            targetRefreshSeconds = Mathf.Max(0.05f, targetRefreshSeconds);
            pathRefreshSeconds = Mathf.Max(0.05f, pathRefreshSeconds);
            navMeshSnapRadius = Mathf.Max(0.1f, navMeshSnapRadius);
            baseMoveSpeed = Mathf.Max(0.01f, baseMoveSpeed);
            baseDamage = Mathf.Max(0f, baseDamage);
            hitIntervalSeconds = Mathf.Max(0.05f, hitIntervalSeconds);
            buffDurationSeconds = Mathf.Max(0.1f, buffDurationSeconds);
            buffSpeedMultiplier = Mathf.Max(1f, buffSpeedMultiplier);
            buffDamageMultiplier = Mathf.Max(1f, buffDamageMultiplier);
        }
    }
}
