using Unity.Netcode;
using UnityEngine;

namespace VRGame.Fighting
{
    /// <summary>
    /// 서버가 확정한 타격만 모든 플레이어에게 전달한다. Time.timeScale은 건드리지 않는다.
    /// 전역 시간을 멈추면 Netcode와 XR 추적까지 멈춰 멀미/연결 문제를 만들 수 있기 때문이다.
    /// 대신 양쪽 Fighter의 공격·애니메이션·지정 Rigidbody만 실시간 기준으로 잠시 동결한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class HitstopManager : NetworkBehaviour
    {
        [Min(0.01f)] [SerializeField] private float normalHitstopSeconds = 0.09f;
        [Min(0.01f)] [SerializeField] private float counterHitstopSeconds = 0.38f;
        [Min(0.1f)] [SerializeField] private float counterSpriteSeconds = 0.65f;
        [Min(0.1f)] [SerializeField] private float counterSpriteWorldWidth = 1.8f;

        private GameObject counterObject;
        private SpriteRenderer counterRenderer;
        private Sprite generatedSprite;
        private Texture2D generatedTexture;
        private float counterVisibleUntil;
        private Camera viewCamera;

        private void Awake()
        {
            // 카메라를 머리에 붙인 VR 환경에서는 이 표시가 3D 공간의 간판처럼 보인다.
            generatedTexture = BuildCounterTexture();
            generatedSprite = Sprite.Create(generatedTexture,
                new Rect(0, 0, generatedTexture.width, generatedTexture.height),
                new Vector2(0.5f, 0.5f), generatedTexture.width / counterSpriteWorldWidth);
            counterObject = new GameObject("CounterSprite", typeof(SpriteRenderer));
            counterRenderer = counterObject.GetComponent<SpriteRenderer>();
            counterRenderer.sprite = generatedSprite;
            counterRenderer.sortingOrder = 100;
            counterObject.SetActive(false);
        }

        /// <summary>FighterHitboxSync의 서버 판정 이후에만 호출한다.</summary>
        public void PlayHitstopServer(FighterHitboxSync attacker, FighterHitboxSync defender,
            Vector3 impactPoint, bool counter)
        {
            if (!IsServer || attacker == null || defender == null) return;
            float duration = counter ? counterHitstopSeconds : normalHitstopSeconds;
            PresentHitstopRpc(attacker.NetworkObjectId, defender.NetworkObjectId,
                impactPoint, duration, counter);
        }

        [Rpc(SendTo.Everyone)]
        private void PresentHitstopRpc(ulong attackerId, ulong defenderId, Vector3 point,
            float duration, bool counter)
        {
            if (NetworkManager != null && NetworkManager.SpawnManager != null)
            {
                if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(attackerId, out NetworkObject attacker))
                    attacker.GetComponent<FighterHitboxSync>()?.BeginHitstop(duration);
                if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(defenderId, out NetworkObject defender))
                    defender.GetComponent<FighterHitboxSync>()?.BeginHitstop(duration);
            }

            if (!counter) return;
            counterObject.transform.position = point + Vector3.up * 0.45f;
            counterObject.SetActive(true);
            counterVisibleUntil = Time.unscaledTime + counterSpriteSeconds;
        }

        private void Update()
        {
            if (counterObject == null || !counterObject.activeSelf) return;
            if (Time.unscaledTime >= counterVisibleUntil)
            {
                counterObject.SetActive(false);
                return;
            }

            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null)
            {
                Vector3 towardsViewer = viewCamera.transform.position - counterObject.transform.position;
                if (towardsViewer.sqrMagnitude > 0.001f)
                    counterObject.transform.rotation = Quaternion.LookRotation(towardsViewer, Vector3.up);
            }
        }

        public override void OnDestroy()
        {
            if (counterObject != null) Destroy(counterObject);
            if (generatedSprite != null) Destroy(generatedSprite);
            if (generatedTexture != null) Destroy(generatedTexture);
            base.OnDestroy();
        }

        // 외부 이미지/폰트 의존성 없이 Quest에서 한 번만 만드는 5x7 픽셀 문자 스프라이트.
        private static Texture2D BuildCounterTexture()
        {
            const string word = "COUNTER";
            const int glyphWidth = 5;
            const int glyphHeight = 7;
            const int scale = 6;
            int width = word.Length * (glyphWidth + 1) * scale;
            int height = (glyphHeight + 2) * scale;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var pixels = new Color32[width * height];
            Color32 transparent = new Color32(0, 0, 0, 0);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = transparent;

            for (int letter = 0; letter < word.Length; letter++)
            {
                string[] rows = Glyph(word[letter]);
                for (int y = 0; y < glyphHeight; y++)
                    for (int x = 0; x < glyphWidth; x++)
                    {
                        if (rows[glyphHeight - 1 - y][x] != '1') continue;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int px = (letter * (glyphWidth + 1) + x) * scale + sx;
                                int py = (y + 1) * scale + sy;
                                pixels[py * width + px] = new Color32(255, 218, 55, 255);
                            }
                    }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static string[] Glyph(char c)
        {
            switch (c)
            {
                case 'C': return new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" };
                case 'O': return new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" };
                case 'U': return new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" };
                case 'N': return new[] { "10001", "11001", "10101", "10101", "10011", "10001", "10001" };
                case 'T': return new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" };
                case 'E': return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" };
                case 'R': return new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" };
                default: return new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" };
            }
        }
    }
}
