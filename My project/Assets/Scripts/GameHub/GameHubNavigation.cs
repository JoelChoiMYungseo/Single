using Autohand;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

namespace VRGame.GameHub
{
    /// <summary>게임별 XR 리그가 공통 홈 메뉴에 손 포즈를 제공하는 계약.</summary>
    public interface IGameHubPointerRig
    {
        bool IsMenuRigActive { get; }
        Transform MenuLeftHand { get; }
        Transform MenuRightHand { get; }
    }

    /// <summary>모든 게임 씬에서 B/ㅠ 또는 VR 메뉴 버튼으로 여는 홈 메뉴.</summary>
    public sealed class GameHubNavigation : MonoBehaviour
    {
        public const string HomeScenePath = "Assets/Scenes/START GameHub.unity";
        public static bool IsOpen { get; private set; }

        private Canvas canvas;
        private Camera viewCamera;
        private RectTransform continueButton;
        private RectTransform homeButton;
        private Image continueImage;
        private Image homeImage;
        private Font font;
        private AutoHandPlayer xrPlayer;
        private Transform leftHand;
        private Transform rightHand;
        private LineRenderer leftPointer;
        private LineRenderer rightPointer;
        private Material pointerMaterial;
        private bool previousLeftTrigger;
        private bool previousRightTrigger;
        private bool previousMenuButton;
        private bool previousPrimaryButton;
        private bool previousSecondaryButton;
        private int selected;
        private float nextCameraSearch;
        private float nextRigSearch;
        private bool returningHome;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            IsOpen = false;
            int index = SceneUtility.GetBuildIndexByScenePath(scene.path);
            if (index <= 0 || scene.path == HomeScenePath) return;
            new GameObject("GameHubNavigation").AddComponent<GameHubNavigation>();
        }

        private void Start() => TryCreateCanvas();

        private void OnDestroy()
        {
            IsOpen = false;
            if (pointerMaterial != null) Destroy(pointerMaterial);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            bool keyboardMenu = keyboard != null &&
                (keyboard.bKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
            bool menuButton = ReadButton(XRNode.LeftHand, UnityEngine.XR.CommonUsages.menuButton) ||
                              ReadButton(XRNode.RightHand, UnityEngine.XR.CommonUsages.menuButton);
            bool menuDown = menuButton && !previousMenuButton;
            previousMenuButton = menuButton;

            bool primary = ReadButton(XRNode.LeftHand, UnityEngine.XR.CommonUsages.primaryButton) ||
                           ReadButton(XRNode.RightHand, UnityEngine.XR.CommonUsages.primaryButton);
            bool secondary = ReadButton(XRNode.LeftHand, UnityEngine.XR.CommonUsages.secondaryButton) ||
                             ReadButton(XRNode.RightHand, UnityEngine.XR.CommonUsages.secondaryButton);
            bool primaryDown = primary && !previousPrimaryButton;
            bool secondaryDown = secondary && !previousSecondaryButton;
            previousPrimaryButton = primary;
            previousSecondaryButton = secondary;

            if (keyboardMenu || menuDown) SetOpen(!IsOpen);
            if (!IsOpen || returningHome) return;

            if (canvas == null && Time.unscaledTime >= nextCameraSearch)
            {
                nextCameraSearch = Time.unscaledTime + 0.5f;
                TryCreateCanvas();
            }

            if (keyboard != null)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                    Select(1 - selected);
                if (keyboard.hKey.wasPressedThisFrame) ReturnHome();
                else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                    ActivateSelected();
            }

            if (primaryDown) SetOpen(false);
            if (secondaryDown) ReturnHome();

            Mouse mouse = Mouse.current;
            if (mouse != null && viewCamera != null && canvas != null &&
                mouse.leftButton.wasPressedThisFrame)
            {
                Vector2 point = mouse.position.ReadValue();
                if (RectTransformUtility.RectangleContainsScreenPoint(continueButton, point, viewCamera)) SetOpen(false);
                else if (RectTransformUtility.RectangleContainsScreenPoint(homeButton, point, viewCamera)) ReturnHome();
            }
        }

        private void LateUpdate()
        {
            if (!IsOpen || returningHome || canvas == null)
            {
                ShowPointers(false);
                return;
            }

            // XRPlayer/Auto Hand가 이미 추적한 손 Transform을 사용한다.
            // 별도 XR 포즈를 손에 다시 쓰면 게임의 손과 메뉴 레이가 어긋난다.
            if (leftHand == null && rightHand == null)
            {
                if (Time.unscaledTime < nextRigSearch) return;
                nextRigSearch = Time.unscaledTime + 0.5f;
                xrPlayer = FindFirstObjectByType<AutoHandPlayer>();
                if (xrPlayer != null)
                {
                    leftHand = xrPlayer.handLeft != null ? xrPlayer.handLeft.transform : null;
                    rightHand = xrPlayer.handRight != null ? xrPlayer.handRight.transform : null;
                }
                else
                {
                    foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    {
                        if (behaviour is not IGameHubPointerRig rig || !rig.IsMenuRigActive) continue;
                        leftHand = rig.MenuLeftHand;
                        rightHand = rig.MenuRightHand;
                        break;
                    }
                }
                if (leftHand == null && rightHand == null) return;
                leftPointer = CreatePointer("LeftMenuPointer");
                rightPointer = CreatePointer("RightMenuPointer");
            }

            bool headsetActive = InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
            UpdateHandRay(leftHand, leftPointer, XRNode.LeftHand, headsetActive, ref previousLeftTrigger);
            if (IsOpen)
                UpdateHandRay(rightHand, rightPointer, XRNode.RightHand, headsetActive, ref previousRightTrigger);
        }

        private void UpdateHandRay(Transform hand, LineRenderer pointer, XRNode node, bool headsetActive,
            ref bool previousTrigger)
        {
            if (pointer == null) return;
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            if (!headsetActive || hand == null || !hand.gameObject.activeInHierarchy || !device.isValid)
            {
                pointer.enabled = false;
                previousTrigger = false;
                return;
            }

            Ray ray = new Ray(hand.position, hand.forward);
            int hovered = -1;
            float distance = 4f;
            if (HitOption(ray, continueButton, out float continueDistance) && continueDistance < distance)
            {
                distance = continueDistance;
                hovered = 0;
            }
            if (HitOption(ray, homeButton, out float homeDistance) && homeDistance < distance)
            {
                distance = homeDistance;
                hovered = 1;
            }
            if (hovered < 0 && new Plane(canvas.transform.forward, canvas.transform.position)
                    .Raycast(ray, out float panelDistance) && panelDistance > 0f && panelDistance < distance)
                distance = panelDistance;

            pointer.enabled = true;
            pointer.SetPosition(0, hand.position);
            pointer.SetPosition(1, ray.GetPoint(distance));
            if (hovered >= 0) Select(hovered);

            bool trigger = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool pressed) && pressed;
            if (trigger && !previousTrigger && hovered >= 0)
                ActivateSelected();
            previousTrigger = trigger;
        }

        private static bool HitOption(Ray ray, RectTransform rect, out float distance)
        {
            distance = 0f;
            if (rect == null || !new Plane(rect.forward, rect.position).Raycast(ray, out distance) || distance < 0f)
                return false;
            Vector3 local = rect.InverseTransformPoint(ray.GetPoint(distance));
            return rect.rect.Contains(new Vector2(local.x, local.y));
        }

        private LineRenderer CreatePointer(string name)
        {
            if (pointerMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) return null;
                pointerMaterial = new Material(shader);
                pointerMaterial.color = new Color(0.3f, 0.9f, 1f);
            }
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(transform, false);
            LineRenderer line = go.GetComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.01f;
            line.endWidth = 0.005f;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.sharedMaterial = pointerMaterial;
            line.enabled = false;
            return line;
        }

        private void ShowPointers(bool show)
        {
            if (leftPointer != null) leftPointer.enabled = show;
            if (rightPointer != null) rightPointer.enabled = show;
        }

        private static bool ReadButton(XRNode node, InputFeatureUsage<bool> feature)
        {
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && device.TryGetFeatureValue(feature, out bool pressed) && pressed;
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            if (open)
            {
                selected = 0;
                // 게임 플레이 중 잡고 있던 트리거가 메뉴 선택으로 이어지지 않게 한다.
                previousLeftTrigger = ReadButton(XRNode.LeftHand, UnityEngine.XR.CommonUsages.triggerButton);
                previousRightTrigger = ReadButton(XRNode.RightHand, UnityEngine.XR.CommonUsages.triggerButton);
                if (canvas == null) TryCreateCanvas();
                else PlaceInFront();
            }
            if (canvas != null) canvas.enabled = open;
            RefreshSelection();
        }

        private void Select(int index)
        {
            selected = index;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            if (continueImage != null)
                continueImage.color = selected == 0 ? new Color(0.16f, 0.58f, 0.72f) : new Color(0.12f, 0.22f, 0.32f);
            if (homeImage != null)
                homeImage.color = selected == 1 ? new Color(0.16f, 0.58f, 0.72f) : new Color(0.12f, 0.22f, 0.32f);
        }

        private void ActivateSelected()
        {
            if (selected == 0) SetOpen(false);
            else ReturnHome();
        }

        private void ReturnHome()
        {
            if (returningHome || SceneUtility.GetBuildIndexByScenePath(HomeScenePath) < 0) return;
            returningHome = true;
            IsOpen = false;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();
            SceneManager.LoadScene(HomeScenePath);
        }

        private void TryCreateCanvas()
        {
            if (xrPlayer == null) xrPlayer = FindFirstObjectByType<AutoHandPlayer>();
            viewCamera = xrPlayer != null ? xrPlayer.headCamera : null;
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null) viewCamera = FindFirstObjectByType<Camera>();
            if (viewCamera == null) return;
            font = Resources.Load<Font>("Fonts/NanumGothic-Regular");
            if (font == null)
            {
                Debug.LogError("[GameHubNavigation] 한글 폰트를 찾을 수 없습니다.", this);
                return;
            }

            var go = new GameObject("GameHomeMenu", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = viewCamera;
            canvas.sortingOrder = 200;
            rect.sizeDelta = new Vector2(1000f, 650f);
            rect.localScale = Vector3.one * 0.001f;
            PlaceInFront();

            RectTransform panel = MakeRect(rect, "Panel", new Vector2(1000f, 650f), Vector2.zero);
            Image background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.035f, 0.055f, 0.095f, 0.97f);
            background.raycastTarget = false;
            MakeText(panel, "Title", "게임 메뉴", new Vector2(0f, 245f), new Vector2(880f, 100f), 68);
            continueButton = MakeOption(panel, "Continue", "계속하기", new Vector2(0f, 80f), out continueImage);
            homeButton = MakeOption(panel, "Home", "홈으로 · 게임 선택", new Vector2(0f, -75f), out homeImage);
            MakeText(panel, "Help", "VR 메뉴 버튼: 열기/닫기  |  손으로 가리키고 트리거: 선택\nA/X: 계속  |  B/Y: 홈",
                new Vector2(0f, -245f), new Vector2(900f, 125f), 31);
            canvas.enabled = IsOpen;
            RefreshSelection();
        }

        private void PlaceInFront()
        {
            if (canvas == null || viewCamera == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            canvas.transform.SetPositionAndRotation(viewCamera.transform.position + forward * 1.5f,
                Quaternion.LookRotation(-forward, Vector3.up));
        }

        private RectTransform MakeOption(Transform parent, string name, string label, Vector2 position,
            out Image image)
        {
            RectTransform rect = MakeRect(parent, name, new Vector2(840f, 125f), position);
            image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            MakeText(rect, name + "Label", label, Vector2.zero, new Vector2(800f, 110f), 48);
            return rect;
        }

        private void MakeText(Transform parent, string name, string value, Vector2 position, Vector2 size, int sizePx)
        {
            RectTransform rect = MakeRect(parent, name, size, position);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = sizePx;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
        }

        private static RectTransform MakeRect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private void OnGUI()
        {
            if (!IsOpen || canvas != null) return;
            // GAME10의 HOST/CLIENT 선택 전에는 카메라가 없으므로 데스크톱 UI를 제공한다.
            if (font == null) font = Resources.Load<Font>("Fonts/NanumGothic-Regular");
            var boxStyle = new GUIStyle(GUI.skin.box) { font = font, fontSize = 21 };
            var buttonStyle = new GUIStyle(GUI.skin.button) { font = font, fontSize = 18 };
            GUI.Box(new Rect(20f, 245f, 390f, 145f), "게임 메뉴  (B/ㅠ·ESC)", boxStyle);
            if (GUI.Button(new Rect(35f, 280f, 170f, 45f), "계속하기", buttonStyle)) SetOpen(false);
            if (GUI.Button(new Rect(220f, 280f, 170f, 45f), "홈으로", buttonStyle)) ReturnHome();
        }
    }
}
