using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using VRGame.GameHub;

namespace VRGame.Fighting
{
    /// <summary>
    /// 대전 테스트 씬 전용 입력. 헤드셋이 있으면 XR 머리/양손을 읽고,
    /// 없으면 J/K 주먹과 Space 가드로 두 클라이언트를 데스크톱에서 시험한다.
    /// 실게임 리그에서는 이 컴포넌트를 Auto Hand/XR 리그로 교체해도 전투 코드는 유지된다.
    /// </summary>
    public sealed class FighterDemoInput : NetworkBehaviour, IGameHubPointerRig
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private Camera ownerCamera;
        [SerializeField] private AudioListener ownerAudioListener;
        [SerializeField] private Renderer headVisual;

        private UnityEngine.XR.InputDevice hmd;
        private UnityEngine.XR.InputDevice leftDevice;
        private UnityEngine.XR.InputDevice rightDevice;
        private float leftPunchStart = -10f;
        private float rightPunchStart = -10f;

        // 홈 메뉴는 네트워크 소유자의 추적된 손만 사용한다.
        public bool IsMenuRigActive => IsSpawned && IsOwner;
        public Transform MenuLeftHand => leftHand;
        public Transform MenuRightHand => rightHand;

        public override void OnNetworkSpawn()
        {
            // 1v1 테스트의 고정 스폰: 모든 피어가 같은 OwnerClientId로 같은 위치를 계산한다.
            bool hostPlayer = OwnerClientId == NetworkManager.ServerClientId;
            transform.position = hostPlayer ? new Vector3(-0.8f, 0f, 0f) : new Vector3(0.8f, 0f, 0f);
            transform.rotation = Quaternion.Euler(0f, hostPlayer ? 90f : -90f, 0f);
            if (ownerCamera != null) ownerCamera.enabled = IsOwner;
            if (ownerCamera != null) ownerCamera.tag = IsOwner ? "MainCamera" : "Untagged";
            if (ownerAudioListener != null) ownerAudioListener.enabled = IsOwner;
            if (headVisual != null) headVisual.enabled = !IsOwner;
            hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            leftDevice = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            rightDevice = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            if (!hmd.isValid) hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!leftDevice.isValid) leftDevice = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (!rightDevice.isValid) rightDevice = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

            if (XRSettings.isDeviceActive && hmd.isValid && leftDevice.isValid && rightDevice.isValid)
            {
                ApplyTrackedPose(hmd, head);
                ApplyTrackedPose(leftDevice, leftHand);
                ApplyTrackedPose(rightDevice, rightHand);
                return;
            }

            // Editor + 별도 Windows 빌드 2개 인스턴스로도 충돌/네트워크를 검증할 수 있다.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.jKey.wasPressedThisFrame) leftPunchStart = Time.unscaledTime;
                if (keyboard.kKey.wasPressedThisFrame) rightPunchStart = Time.unscaledTime;
            }
            bool guard = keyboard != null && keyboard.spaceKey.isPressed;
            head.localPosition = new Vector3(0f, 1.65f, 0f);
            head.localRotation = Quaternion.identity;
            SetDesktopHand(leftHand, -0.32f, leftPunchStart, guard);
            SetDesktopHand(rightHand, 0.32f, rightPunchStart, guard);
        }

        private static void ApplyTrackedPose(UnityEngine.XR.InputDevice device, Transform part)
        {
            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 position))
                part.localPosition = position;
            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion rotation))
                part.localRotation = rotation;
        }

        private static void SetDesktopHand(Transform hand, float x, float punchStart, bool guard)
        {
            float elapsed = Time.unscaledTime - punchStart;
            bool punching = elapsed >= 0f && elapsed < 0.28f;
            float extension = punching
                ? Mathf.Sin(elapsed / 0.28f * Mathf.PI) * 0.92f : 0f;
            hand.localPosition = new Vector3(x, guard ? 1.55f : punching ? 1.25f : 0.78f,
                (guard ? 0.64f : punching ? 0.48f : 0.25f) + extension);
            hand.localRotation = Quaternion.identity;
        }
    }
}
