using Unity.Netcode;
using UnityEngine;

namespace VRGame.Fighting
{
    public enum FighterZoneType { Head, Torso, LeftArm, RightArm, LeftFist, RightFist }

    /// <summary>각 전용 Trigger Collider에 붙는 얇은 전달자. 충돌 판정의 최종 결정은 서버가 한다.</summary>
    [DisallowMultipleComponent]
    public sealed class FighterZone : MonoBehaviour
    {
        public FighterZoneType Type { get; private set; }
        public FighterHitboxSync Fighter { get; private set; }

        public void Configure(FighterHitboxSync fighter, FighterZoneType type)
        {
            Fighter = fighter;
            Type = type;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Type != FighterZoneType.LeftFist && Type != FighterZoneType.RightFist) return;
            Fighter?.TryLocalPunch(Type == FighterZoneType.RightFist, other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (Type != FighterZoneType.LeftFist && Type != FighterZoneType.RightFist) return;
            Fighter?.TryLocalPunch(Type == FighterZoneType.RightFist, other);
        }
    }

    /// <summary>
    /// Owner는 HMD/손 위치만 20Hz로 전송한다. 서버는 연속 포즈의 차이로 속도를
    /// 다시 계산하고, 타격 RPC가 오면 상대의 Arm → Head → Torso 콜라이더 순서로
    /// 접촉을 검증한다. 네트워크로 체력이나 타격 결과를 클라이언트가 직접 정하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class FighterHitboxSync : NetworkBehaviour
    {
        [Header("Tracked XR parts")]
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [Tooltip("비소유자에서 꺼야 할 XR 추적/입력 Behaviour. Collider는 끄지 않는다.")]
        [SerializeField] private Behaviour[] ownerOnlyTracking;

        [Header("Dedicated trigger colliders")]
        [SerializeField] private Collider headHurtbox;
        [SerializeField] private Collider torsoHurtbox;
        [SerializeField] private Collider leftArmBlock;
        [SerializeField] private Collider rightArmBlock;
        [SerializeField] private Collider leftFist;
        [SerializeField] private Collider rightFist;

        [Header("Combat")]
        [Min(0.1f)] [SerializeField] private float minimumPunchSpeed = 1.6f;
        [Min(0.1f)] [SerializeField] private float maximumTrackedSpeed = 12f;
        [Min(0.01f)] [SerializeField] private float contactAllowance = 0.16f;
        [Min(0.05f)] [SerializeField] private float punchCooldown = 0.3f;
        [Min(0f)] [SerializeField] private float highDamage = 12f;
        [Min(0f)] [SerializeField] private float midDamage = 10f;
        [Min(1f)] [SerializeField] private float counterDamageMultiplier = 1.5f;
        [Min(0.5f)] [SerializeField] private float maxHandReachFromHead = 1.5f;

        [Header("Bandwidth")]
        [Range(10f, 30f)] [SerializeField] private float poseSendRate = 20f;
        [SerializeField] private HitstopManager hitstopManager;
        [SerializeField] private BlockStunHandler blockStun;
        [Header("Hitstop targets (exclude XR camera and tracking hands)")]
        [SerializeField] private Animator[] animatorsToFreeze;
        [SerializeField] private Rigidbody[] physicsBodiesToFreeze;

        public readonly NetworkVariable<float> Health = new NetworkVariable<float>(100f);
        public bool IsAttackingServer => IsServer && !IsHitstopped &&
            (serverLeftVelocity.sqrMagnitude >= minimumPunchSpeed * minimumPunchSpeed ||
             serverRightVelocity.sqrMagnitude >= minimumPunchSpeed * minimumPunchSpeed) &&
            (blockStun == null || !blockStun.IsStunned);
        public bool IsHitstopped => Time.unscaledTime < hitstopEndsAt;

        private Vector3 localLastLeft;
        private Vector3 localLastRight;
        private Vector3 localLeftVelocity;
        private Vector3 localRightVelocity;
        private Vector3 serverLeftVelocity;
        private Vector3 serverRightVelocity;
        private Vector3 serverLastHead;
        private Vector3 serverLastLeft;
        private Vector3 serverLastRight;
        private float serverLastPoseTime;
        private float nextPoseSendTime;
        private float[] nextPunchTime = new float[2];
        private float[] nextLocalPunchTime = new float[2];
        private float hitstopEndsAt;
        private bool poseReceived;
        private bool poseDirty;
        private bool freezeApplied;
        private float[] savedAnimatorSpeeds;
        private bool[] savedBodyKinematic;
        private Vector3[] savedLinearVelocities;
        private Vector3[] savedAngularVelocities;
        private Vector3 receivedHead, receivedLeft, receivedRight;
        private Quaternion receivedHeadRotation, receivedLeftRotation, receivedRightRotation;

        private void Awake()
        {
            if (blockStun == null) blockStun = GetComponent<BlockStunHandler>();
            if (hitstopManager == null) hitstopManager = FindFirstObjectByType<HitstopManager>();
            ConfigureZone(headHurtbox, FighterZoneType.Head);
            ConfigureZone(torsoHurtbox, FighterZoneType.Torso);
            ConfigureZone(leftArmBlock, FighterZoneType.LeftArm);
            ConfigureZone(rightArmBlock, FighterZoneType.RightArm);
            ConfigureZone(leftFist, FighterZoneType.LeftFist);
            ConfigureZone(rightFist, FighterZoneType.RightFist);
            savedAnimatorSpeeds = new float[animatorsToFreeze == null ? 0 : animatorsToFreeze.Length];
            savedBodyKinematic = new bool[physicsBodiesToFreeze == null ? 0 : physicsBodiesToFreeze.Length];
            savedLinearVelocities = new Vector3[savedBodyKinematic.Length];
            savedAngularVelocities = new Vector3[savedBodyKinematic.Length];
        }

        public override void OnNetworkSpawn()
        {
            if (ownerOnlyTracking != null)
                foreach (Behaviour behaviour in ownerOnlyTracking)
                    if (behaviour != null) behaviour.enabled = IsOwner;

            if (head == null || leftHand == null || rightHand == null)
            {
                Debug.LogError("[Fighter] Head/LeftHand/RightHand references are required.", this);
                enabled = false;
                return;
            }
            localLastLeft = leftHand.position;
            localLastRight = rightHand.position;
            if (IsServer)
            {
                serverLastHead = head.position;
                serverLastLeft = leftHand.position;
                serverLastRight = rightHand.position;
                serverLastPoseTime = Time.unscaledTime;
            }
        }

        private void ConfigureZone(Collider collider, FighterZoneType type)
        {
            if (collider == null) return;
            collider.isTrigger = true;
            FighterZone zone = collider.GetComponent<FighterZone>();
            if (zone == null) zone = collider.gameObject.AddComponent<FighterZone>();
            zone.Configure(this, type);
        }

        private void FixedUpdate()
        {
            if (!IsSpawned) return;
            ApplyHitstopState();

            if (IsOwner && !IsHitstopped)
            {
                float dt = Mathf.Max(Time.fixedUnscaledDeltaTime, 0.001f);
                localLeftVelocity = (leftHand.position - localLastLeft) / dt;
                localRightVelocity = (rightHand.position - localLastRight) / dt;
                localLastLeft = leftHand.position;
                localLastRight = rightHand.position;

                if (IsServer)
                {
                    serverLeftVelocity = Vector3.ClampMagnitude(localLeftVelocity, maximumTrackedSpeed);
                    serverRightVelocity = Vector3.ClampMagnitude(localRightVelocity, maximumTrackedSpeed);
                }

                if (Time.unscaledTime >= nextPoseSendTime)
                {
                    nextPoseSendTime = Time.unscaledTime + 1f / poseSendRate;
                    if (!IsServer)
                        SubmitPoseRpc(head.position, head.rotation, leftHand.position, leftHand.rotation,
                            rightHand.position, rightHand.rotation);
                    else
                        RelayPoseRpc(head.position, head.rotation, leftHand.position, leftHand.rotation,
                            rightHand.position, rightHand.rotation);
                }
            }

            // 네트워크 콜백에서 콜라이더 Transform을 이동하지 않고 물리 틱에 반영한다.
            if (!IsOwner && poseDirty && !IsHitstopped)
            {
                head.SetPositionAndRotation(receivedHead, receivedHeadRotation);
                leftHand.SetPositionAndRotation(receivedLeft, receivedLeftRotation);
                rightHand.SetPositionAndRotation(receivedRight, receivedRightRotation);
                poseDirty = false;
            }
        }

        private void ApplyHitstopState()
        {
            if (IsHitstopped == freezeApplied) return;
            freezeApplied = IsHitstopped;
            for (int i = 0; i < savedAnimatorSpeeds.Length; i++)
            {
                Animator animator = animatorsToFreeze[i];
                if (animator == null) continue;
                if (freezeApplied)
                {
                    savedAnimatorSpeeds[i] = animator.speed;
                    animator.speed = 0f;
                }
                else animator.speed = savedAnimatorSpeeds[i];
            }
            for (int i = 0; i < savedBodyKinematic.Length; i++)
            {
                Rigidbody body = physicsBodiesToFreeze[i];
                if (body == null) continue;
                if (freezeApplied)
                {
                    savedBodyKinematic[i] = body.isKinematic;
                    if (!body.isKinematic)
                    {
                        savedLinearVelocities[i] = body.linearVelocity;
                        savedAngularVelocities[i] = body.angularVelocity;
                    }
                    body.isKinematic = true;
                }
                else
                {
                    body.isKinematic = savedBodyKinematic[i];
                    if (!body.isKinematic)
                    {
                        body.linearVelocity = savedLinearVelocities[i];
                        body.angularVelocity = savedAngularVelocities[i];
                    }
                }
            }
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        private void SubmitPoseRpc(Vector3 headPos, Quaternion headRot, Vector3 leftPos, Quaternion leftRot,
            Vector3 rightPos, Quaternion rightRot, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !IsFinite(headPos) ||
                !IsFinite(leftPos) || !IsFinite(rightPos)) return;
            float now = Time.unscaledTime;
            float dt = Mathf.Max(now - serverLastPoseTime, 0.001f);

            // XR 손은 머리에서 일정 거리 안에 있어야 하고 한 패킷에서 텔레포트할 수 없다.
            if ((leftPos - headPos).sqrMagnitude > maxHandReachFromHead * maxHandReachFromHead ||
                (rightPos - headPos).sqrMagnitude > maxHandReachFromHead * maxHandReachFromHead) return;
            if (poseReceived)
            {
                float maxStep = maximumTrackedSpeed * dt + 0.15f;
                float maxStepSquared = maxStep * maxStep;
                if ((headPos - serverLastHead).sqrMagnitude > maxStepSquared ||
                    (leftPos - serverLastLeft).sqrMagnitude > maxStepSquared ||
                    (rightPos - serverLastRight).sqrMagnitude > maxStepSquared) return;
            }

            serverLeftVelocity = poseReceived
                ? Vector3.ClampMagnitude((leftPos - serverLastLeft) / dt, maximumTrackedSpeed)
                : Vector3.zero;
            serverRightVelocity = poseReceived
                ? Vector3.ClampMagnitude((rightPos - serverLastRight) / dt, maximumTrackedSpeed)
                : Vector3.zero;
            serverLastHead = headPos;
            serverLastLeft = leftPos;
            serverLastRight = rightPos;
            serverLastPoseTime = now;
            poseReceived = true;
            StorePose(headPos, headRot, leftPos, leftRot, rightPos, rightRot);
            RelayPoseRpc(headPos, headRot, leftPos, leftRot, rightPos, rightRot);
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
        private void RelayPoseRpc(Vector3 headPos, Quaternion headRot, Vector3 leftPos, Quaternion leftRot,
            Vector3 rightPos, Quaternion rightRot)
        {
            if (!IsOwner) StorePose(headPos, headRot, leftPos, leftRot, rightPos, rightRot);
        }

        private void StorePose(Vector3 headPos, Quaternion headRot, Vector3 leftPos, Quaternion leftRot,
            Vector3 rightPos, Quaternion rightRot)
        {
            receivedHead = headPos;
            receivedHeadRotation = headRot;
            receivedLeft = leftPos;
            receivedLeftRotation = leftRot;
            receivedRight = rightPos;
            receivedRightRotation = rightRot;
            poseDirty = true;
        }

        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) &&
            !float.IsInfinity(value.x) && !float.IsInfinity(value.y) && !float.IsInfinity(value.z);

        public void TryLocalPunch(bool right, Collider other)
        {
            if (!IsSpawned || !IsOwner || IsHitstopped || other == null ||
                (blockStun != null && blockStun.IsStunned)) return;
            FighterZone zone = other.GetComponent<FighterZone>();
            if (zone == null || zone.Fighter == null || zone.Fighter == this ||
                zone.Type == FighterZoneType.LeftFist || zone.Type == FighterZoneType.RightFist) return;

            float speed = (right ? localRightVelocity : localLeftVelocity).magnitude;
            if (speed < minimumPunchSpeed) return;
            int handIndex = right ? 1 : 0;
            if (Time.unscaledTime < nextLocalPunchTime[handIndex]) return;
            nextLocalPunchTime[handIndex] = Time.unscaledTime + punchCooldown;
            RequestPunchRpc(zone.Fighter.NetworkObjectId, right);
        }

        [Rpc(SendTo.Server)]
        private void RequestPunchRpc(ulong targetId, bool right, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsHitstopped ||
                (blockStun != null && blockStun.IsStunned)) return;
            int handIndex = right ? 1 : 0;
            if (Time.unscaledTime < nextPunchTime[handIndex]) return;
            Vector3 velocity = right ? serverRightVelocity : serverLeftVelocity;
            if (velocity.sqrMagnitude < minimumPunchSpeed * minimumPunchSpeed) return;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out NetworkObject targetObject)) return;
            FighterHitboxSync target = targetObject.GetComponent<FighterHitboxSync>();
            if (target == null || target == this || target.OwnerClientId == OwnerClientId || target.Health.Value <= 0f)
                return;

            Vector3 fistPosition = right ? serverLastRight : serverLastLeft;
            if (IsServer && IsOwner) fistPosition = right ? rightHand.position : leftHand.position;
            bool block = Touching(fistPosition, target.leftArmBlock) || Touching(fistPosition, target.rightArmBlock);
            bool high = !block && Touching(fistPosition, target.headHurtbox);
            bool mid = !block && !high && Touching(fistPosition, target.torsoHurtbox);
            if (!block && !high && !mid) return;

            nextPunchTime[handIndex] = Time.unscaledTime + punchCooldown;
            if (block)
            {
                target.blockStun?.ApplyBlockStunServer(fistPosition);
                return;
            }

            bool counter = target.IsAttackingServer;
            float damage = (high ? highDamage : midDamage) * (counter ? counterDamageMultiplier : 1f);
            target.Health.Value = Mathf.Max(0f, target.Health.Value - damage);
            if (hitstopManager != null && hitstopManager.IsSpawned)
                hitstopManager.PlayHitstopServer(this, target, fistPosition, counter);
        }

        private bool Touching(Vector3 fistPosition, Collider hurtbox)
        {
            if (hurtbox == null || !hurtbox.enabled) return false;
            return (hurtbox.ClosestPoint(fistPosition) - fistPosition).sqrMagnitude <=
                   contactAllowance * contactAllowance;
        }

        public void BeginHitstop(float seconds)
        {
            hitstopEndsAt = Mathf.Max(hitstopEndsAt, Time.unscaledTime + seconds);
            localLastLeft = leftHand.position;
            localLastRight = rightHand.position;
            serverLeftVelocity = Vector3.zero;
            serverRightVelocity = Vector3.zero;
        }

        private void OnValidate()
        {
            minimumPunchSpeed = Mathf.Max(0.1f, minimumPunchSpeed);
            maximumTrackedSpeed = Mathf.Max(minimumPunchSpeed, maximumTrackedSpeed);
            maxHandReachFromHead = Mathf.Max(0.5f, maxHandReachFromHead);
        }
    }
}
