using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

namespace VRGame.GameHub
{
    /// <summary>시작 씬의 월드 스페이스 버튼에서 각 프로토타입 씬으로 이동한다.</summary>
    public sealed class GameHubMenu : MonoBehaviour
    {
        [SerializeField] private Button[] gameButtons;
        [SerializeField] private string[] scenePaths;
        [SerializeField] private Text statusText;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private bool useTrackedRig;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private Renderer leftHandVisual;
        [SerializeField] private Renderer rightHandVisual;
        [SerializeField] private LineRenderer leftPointer;
        [SerializeField] private LineRenderer rightPointer;
        [Min(0.02f)] [SerializeField] private float touchDepth = 0.12f;
        [Min(0.5f)] [SerializeField] private float pointerRange = 4f;

        private int selectedIndex;
        private int buttonCount;
        private Camera menuCamera;
        private UnityEngine.XR.InputDevice leftDevice;
        private UnityEngine.XR.InputDevice rightDevice;
        private bool previousLeftTrigger;
        private bool previousRightTrigger;
        private bool launching;
        private Vector2 lastMousePosition;
        private bool hasMousePosition;
        private bool menuAnchoredForVr;
        private int validHeadFrames;
        private float leftPoseLastSeen;
        private float rightPoseLastSeen;
        private bool leftPoseReceived;
        private bool rightPoseReceived;

        private void Awake()
        {
            buttonCount = Mathf.Min(gameButtons == null ? 0 : gameButtons.Length,
                scenePaths == null ? 0 : scenePaths.Length);
            menuCamera = playerCamera != null ? playerCamera : Camera.main;
            for (int i = 0; i < buttonCount; i++)
            {
                if (gameButtons[i] != null)
                    gameButtons[i].interactable = SceneUtility.GetBuildIndexByScenePath(scenePaths[i]) >= 0;
            }
            if (leftPointer != null) leftPointer.enabled = false;
            if (rightPointer != null) rightPointer.enabled = false;
            if (leftHandVisual != null) leftHandVisual.enabled = false;
            if (rightHandVisual != null) rightHandVisual.enabled = false;
        }

        private void Start()
        {
            SelectFirstAvailable();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                    MoveSelection(1);
                else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                    MoveSelection(-1);
                else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                    Launch(selectedIndex);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && menuCamera != null)
            {
                Vector2 position = mouse.position.ReadValue();
                int hovered = FindMouseButton(position);
                if (hovered >= 0)
                {
                    if (!hasMousePosition || position != lastMousePosition) Select(hovered);
                    if (mouse.leftButton.wasPressedThisFrame) Launch(hovered);
                }
                lastMousePosition = position;
                hasMousePosition = true;
            }

            UpdateSelectionVisual();
        }

        private void LateUpdate()
        {
            // 헤드셋의 첫 안정적인 포즈를 기준으로 월드에 한 번만 배치한다.
            // 이후 HMD가 움직여도 메뉴 Transform은 다시 변경하지 않는다.
            AnchorMenuOnce();
            UpdateHand(leftHand, leftHandVisual, leftPointer, XRNode.LeftHand,
                ref leftDevice, ref previousLeftTrigger, ref leftPoseReceived, ref leftPoseLastSeen);
            UpdateHand(rightHand, rightHandVisual, rightPointer, XRNode.RightHand,
                ref rightDevice, ref previousRightTrigger, ref rightPoseReceived, ref rightPoseLastSeen);
        }

        private void AnchorMenuOnce()
        {
            if (menuAnchoredForVr || menuCamera == null) return;
            UnityEngine.XR.InputDevice headDevice = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!headDevice.isValid ||
                !headDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out _) ||
                !headDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out _))
            {
                validHeadFrames = 0;
                return;
            }
            if (++validHeadFrames < 2) return;
            Vector3 forward = Vector3.ProjectOnPlane(menuCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            transform.SetPositionAndRotation(menuCamera.transform.position + forward * 2f,
                Quaternion.LookRotation(-forward, Vector3.up));
            menuAnchoredForVr = true;
        }

        private int FindMouseButton(Vector2 screenPosition)
        {
            for (int i = 0; i < buttonCount; i++)
                if (IsAvailable(i) && RectTransformUtility.RectangleContainsScreenPoint(
                        gameButtons[i].transform as RectTransform, screenPosition, menuCamera)) return i;
            return -1;
        }

        private void UpdateHand(Transform hand, Renderer visual, LineRenderer pointer, XRNode node,
            ref UnityEngine.XR.InputDevice device, ref bool previousTrigger,
            ref bool poseReceived, ref float poseLastSeen)
        {
            if (!device.isValid) device = InputDevices.GetDeviceAtXRNode(node);
            if (hand == null)
            {
                if (pointer != null) pointer.enabled = false;
                if (visual != null) visual.enabled = false;
                return;
            }

            // 손과 레이에 같은 추적 포즈를 쓴다. 잠깐의 포즈 누락은 마지막 포즈를
            // 0.35초 유지해 선이 매 프레임 깜빡이는 현상을 막는다.
            Vector3 position = default;
            Quaternion rotation = default;
            bool hasPose = device.isValid &&
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out position) &&
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out rotation);
            if (hasPose)
            {
                // XRPlayer의 손은 Auto Hand가 이미 추적한다. 두 번째 추적기가 위치를
                // 덮어쓰면 레이가 고정되거나 손과 어긋난다.
                if (!useTrackedRig) hand.SetLocalPositionAndRotation(position, rotation);
                poseReceived = true;
                poseLastSeen = Time.unscaledTime;
            }
            bool showPointer = useTrackedRig
                ? hand.gameObject.activeInHierarchy &&
                  (XRSettings.isDeviceActive || InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid)
                : poseReceived && Time.unscaledTime - poseLastSeen <= 0.35f;
            if (visual != null) visual.enabled = showPointer;
            if (!showPointer)
            {
                if (pointer != null) pointer.enabled = false;
                previousTrigger = false;
                return;
            }

            int hovered = -1;
            float nearest = pointerRange;
            Ray ray = new Ray(hand.position, hand.forward);
            for (int i = 0; i < buttonCount; i++)
            {
                if (!IsAvailable(i)) continue;
                RectTransform rect = gameButtons[i].transform as RectTransform;
                Plane plane = new Plane(rect.forward, rect.position);
                if (!plane.Raycast(ray, out float distance) || distance < 0f || distance >= nearest) continue;
                Vector3 local = rect.InverseTransformPoint(ray.GetPoint(distance));
                if (!rect.rect.Contains(new Vector2(local.x, local.y))) continue;
                hovered = i;
                nearest = distance;
            }

            if (hovered < 0 && new Plane(transform.forward, transform.position).Raycast(ray, out float panelDistance) &&
                panelDistance > 0f && panelDistance < nearest)
                nearest = panelDistance;

            if (pointer != null)
            {
                pointer.enabled = true;
                pointer.SetPosition(0, hand.position);
                pointer.SetPosition(1, ray.GetPoint(nearest));
            }
            if (hovered >= 0) Select(hovered);

            bool pressed = device.isValid &&
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool trigger) && trigger;
            if (pressed && !previousTrigger && hovered >= 0)
            {
                SendHaptic(device);
                Launch(hovered);
            }
            previousTrigger = pressed;

            // 가까이 다가간 손으로 직접 눌러도 선택할 수 있다.
            if (pressed) return;
            for (int i = 0; i < buttonCount; i++)
            {
                if (!IsAvailable(i)) continue;
                RectTransform rect = gameButtons[i].transform as RectTransform;
                float depth = Mathf.Abs(Vector3.Dot(hand.position - rect.position, rect.forward));
                Vector3 local = rect.InverseTransformPoint(hand.position);
                if (depth > touchDepth || !rect.rect.Contains(new Vector2(local.x, local.y))) continue;
                SendHaptic(device);
                Launch(i);
                return;
            }
        }

        private static void SendHaptic(UnityEngine.XR.InputDevice device)
        {
            if (device.TryGetHapticCapabilities(out HapticCapabilities caps) && caps.supportsImpulse)
                device.SendHapticImpulse(0, 0.35f, 0.06f);
        }

        private void SelectFirstAvailable()
        {
            for (int i = 0; i < buttonCount; i++)
                if (IsAvailable(i))
                {
                    Select(i);
                    return;
                }
        }

        private void MoveSelection(int step)
        {
            if (buttonCount == 0) return;
            for (int offset = 1; offset <= buttonCount; offset++)
            {
                int index = (selectedIndex + step * offset + buttonCount * 2) % buttonCount;
                if (!IsAvailable(index)) continue;
                Select(index);
                return;
            }
        }

        private bool IsAvailable(int index) => index >= 0 && index < buttonCount &&
            gameButtons[index] != null && gameButtons[index].interactable;

        private void Select(int index) => selectedIndex = index;

        private void UpdateSelectionVisual()
        {
            for (int i = 0; i < buttonCount; i++)
            {
                if (gameButtons[i] == null) continue;
                Image image = gameButtons[i].targetGraphic as Image;
                if (image != null)
                    image.color = IsAvailable(i)
                        ? i == selectedIndex ? new Color(0.22f, 0.55f, 0.72f) : new Color(0.13f, 0.2f, 0.32f)
                        : new Color(0.12f, 0.13f, 0.17f);
            }
        }

        private void Launch(int index)
        {
            if (launching || index < 0 || index >= buttonCount) return;
            if (!IsAvailable(index))
            {
                if (statusText != null) statusText.text = "This scene has not been built yet.";
                return;
            }
            launching = true;
            SceneManager.LoadScene(scenePaths[index]);
        }
    }
}
