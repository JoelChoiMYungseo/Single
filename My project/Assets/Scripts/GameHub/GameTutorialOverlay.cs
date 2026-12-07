using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

namespace VRGame.GameHub
{
    /// <summary>게임 씬을 메뉴에서 열거나 에디터에서 직접 Play해도 조작 안내를 보여준다.</summary>
    public sealed class GameTutorialOverlay : MonoBehaviour
    {
        private const float VisibleSeconds = 25f;
        private readonly Color panelColor = new Color(0.035f, 0.055f, 0.095f, 0.96f);

        private string title;
        private string instructions;
        private Canvas canvas;
        private Camera viewCamera;
        private Font koreanFont;
        private bool visible;
        private bool previousLeftButton;
        private bool previousRightButton;
        private float hideAt;
        private float nextCameraSearch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            // Enter Play Mode의 Domain Reload가 꺼져 있어도 이벤트를 중복 등록하지 않는다.
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!TryGetTutorial(scene.name, out string heading, out string body)) return;
            var tutorial = new GameObject("GameTutorial").AddComponent<GameTutorialOverlay>();
            tutorial.title = heading;
            tutorial.instructions = body;
            tutorial.visible = true;
            tutorial.hideAt = Time.unscaledTime + VisibleSeconds;
        }

        private void Start() => TryCreateCanvas();

        private void Update()
        {
            bool homeMenuOpen = GameHubNavigation.IsOpen;
            bool keyboardToggle = Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
            bool left = ReadPrimary(XRNode.LeftHand);
            bool right = ReadPrimary(XRNode.RightHand);
            bool vrToggle = (left && !previousLeftButton) || (right && !previousRightButton);
            previousLeftButton = left;
            previousRightButton = right;

            if (!homeMenuOpen && (keyboardToggle || vrToggle))
            {
                visible = !visible;
                if (visible)
                {
                    hideAt = Time.unscaledTime + VisibleSeconds;
                    if (canvas == null) TryCreateCanvas();
                    else PlaceInFront();
                }
                if (canvas != null) canvas.enabled = visible;
            }
            else if (visible && Time.unscaledTime >= hideAt)
            {
                visible = false;
                if (canvas != null) canvas.enabled = false;
            }

            // GAME10은 HOST가 만들어지기 전에는 카메라가 없다. 연결 후 찾는다.
            if (visible && canvas == null && Time.unscaledTime >= nextCameraSearch)
            {
                nextCameraSearch = Time.unscaledTime + 0.5f;
                TryCreateCanvas();
            }
            if (canvas != null && canvas.enabled != (visible && !homeMenuOpen))
                canvas.enabled = visible && !homeMenuOpen;
        }

        private static bool ReadPrimary(XRNode node)
        {
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid &&
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool pressed) && pressed;
        }

        private void TryCreateCanvas()
        {
            viewCamera = Camera.main;
            if (viewCamera == null) viewCamera = FindFirstObjectByType<Camera>();
            if (viewCamera == null) return;

            koreanFont = Resources.Load<Font>("Fonts/NanumGothic-Regular");
            if (koreanFont == null)
            {
                Debug.LogError("[Tutorial] 한글 폰트 Resources/Fonts/NanumGothic-Regular가 없습니다.", this);
                return;
            }

            var canvasObject = new GameObject("TutorialCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            var rect = canvasObject.GetComponent<RectTransform>();
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = viewCamera;
            canvas.sortingOrder = 100;
            rect.sizeDelta = new Vector2(1200f, 760f);
            rect.localScale = Vector3.one * 0.001f;
            PlaceInFront();

            var panel = MakeRect(rect, "TutorialPanel", new Vector2(1200f, 760f), Vector2.zero);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = panelColor;
            background.raycastTarget = false;
            MakeText(panel, "TutorialTitle", title, new Vector2(0f, 290f),
                new Vector2(1060f, 100f), 58, new Color(0.48f, 0.88f, 1f));
            MakeText(panel, "TutorialBody", instructions, new Vector2(0f, -15f),
                new Vector2(1060f, 475f), 43, Color.white);
            MakeText(panel, "TutorialHelp", "T / A·X: 닫기·다시 보기    |    25초 후 자동 닫힘",
                new Vector2(0f, -330f), new Vector2(1060f, 65f), 29,
                new Color(0.67f, 0.78f, 0.87f));
            canvas.enabled = visible && !GameHubNavigation.IsOpen;
        }

        private void PlaceInFront()
        {
            if (canvas == null || viewCamera == null) return;
            // 시작 위치에만 배치한다. HMD를 움직여도 안내판은 월드에 남는다.
            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            canvas.transform.SetPositionAndRotation(viewCamera.transform.position + forward * 1.8f,
                Quaternion.LookRotation(-forward, Vector3.up));
        }

        private static RectTransform MakeRect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = child.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private void MakeText(Transform parent, string name, string content, Vector2 position,
            Vector2 size, int fontSize, Color color)
        {
            RectTransform rect = MakeRect(parent, name, size, position);
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = koreanFont;
            label.text = content;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
        }

        private void OnGUI()
        {
            // GAME10은 HOST 이전에 카메라가 없어 데스크톱 GUI로 먼저 안내한다.
            if (!visible || GameHubNavigation.IsOpen || canvas != null || !string.Equals(SceneManager.GetActiveScene().name,
                    "GAME10 fighter", System.StringComparison.Ordinal)) return;
            if (koreanFont == null) koreanFont = Resources.Load<Font>("Fonts/NanumGothic-Regular");
            var style = new GUIStyle(GUI.skin.box)
            {
                font = koreanFont,
                fontSize = 20,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            style.normal.textColor = Color.white;
            GUI.Box(new Rect(440f, 20f, 550f, 215f), title + "\n\n" + instructions +
                "\n\nT: 닫기·다시 보기", style);
        }

        private static bool TryGetTutorial(string sceneName, out string heading, out string body)
        {
            heading = null;
            body = null;
            switch (sceneName)
            {
                case "Game1 tang":
                    heading = "01  SURVIVOR  |  생존하기";
                    body = "팔을 저어 이동하고 몰려오는 적을 피하세요.\n공격은 자동으로 나갑니다. 경험치를 모아 강화하세요.\n체력이 다하면 R키 또는 VR 기본 버튼으로 다시 시작합니다.";
                    break;
                case "Game2 samu":
                    heading = "02  SAMURAI  |  베고 올라가기";
                    body = "카타나를 잡고 대나무와 적을 베세요.\n칼끝을 지형에 강하게 짚으면 몸이 위로 튑니다.\n아래에서 올라오는 위험을 피해 높은 곳으로 가세요. R키로 재시작.";
                    break;
                case "GAME3 tower":
                    heading = "03  TOWER  |  무너지는 탑";
                    body = "양손 그립 또는 트리거로 블록을 잡고 올라가세요.\n블록은 흔들리고 떨어집니다. 손을 놓으면 추락할 수 있습니다.\n더 높이 올라가 기록을 세우세요. R키로 재시작.";
                    break;
                case "GAME4 Mag":
                    heading = "04  MAGNETIC  |  자력 이동";
                    body = "양손으로 금속 표면을 겨누고 트리거를 당기세요.\n인력·척력으로 몸이 이동합니다. 빠른 충돌에는 잠시 스턴됩니다.\n가벼운 금속 물체는 몸 쪽으로 날아올 수 있습니다. R키로 재시작.";
                    break;
                case "GAME5 eho":
                    heading = "05  ECHO  |  소리와 탈출";
                    body = "주변을 탐색해 탈출 지점에 도착하세요.\n마이크에 소리를 내면 적이 그 소리를 따라옵니다.\n위험할 때는 조용히 이동하세요. R키로 재시작.";
                    break;
                case "GAME6 hose":
                    heading = "06  HOSE CLEANER  |  청소하기";
                    body = "호스를 손으로 잡고 스퀴즈 입력으로 물을 뿌리세요.\n반동으로 몸이 밀립니다. 아래로 겨누면 떠오를 수 있습니다.\n오염 몬스터를 씻어내세요. R키로 재시작.";
                    break;
                case "GAME7 plunger":
                    heading = "07  PLUNGER  |  붙이고 발사";
                    body = "손의 플런저를 벽이나 몬스터 얼굴에 겨누세요.\n트리거로 흡착하고 몸을 뒤로 빼 장력을 만드세요.\n트리거를 놓으면 고정점 쪽으로 발사됩니다.";
                    break;
                case "GAME8 cart":
                    heading = "08  CART  |  내리막 카트";
                    body = "카트에 탄 채 조향 막대를 손으로 잡으세요.\n막대 끝을 지면에 대고 좌우로 밀어 방향을 바꿉니다.\n속도가 붙은 상태로 정면 충돌하면 카트에서 튕겨 나옵니다.";
                    break;
                case "GAME9 squishy":
                    heading = "09  SQUISHY  |  볼 당기고 던지기";
                    body = "작은 캐릭터의 볼을 집어 당겼다가 놓으세요.\n잠시 이동·공격이 강해집니다. 몸통을 잡아 전장으로 던지세요.\n전장에 착지하면 스스로 적을 찾아 공격합니다.";
                    break;
                case "GAME10 fighter":
                    heading = "10  FIGHTING  |  1대1 대전";
                    body = "한 창에서 HOST, 다른 창에서 CLIENT를 누르세요.\nVR 손을 빠르게 움직여 공격하고 팔로 머리·몸통을 막으세요.\n데스크톱: J/K 공격, Space 방어. 공격 중 맞으면 COUNTER.";
                    break;
            }
            return heading != null;
        }
    }
}
