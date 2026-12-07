using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace VRGame.Fighting
{
    /// <summary>GAME10 씬에서 Host/Client 연결과 상태를 보여 주는 테스트용 GUI.</summary>
    public sealed class FighterDemoLauncher : MonoBehaviour
    {
        [SerializeField] private NetworkManager manager;
        [SerializeField] private UnityTransport transport;
        [SerializeField] private GameObject fighterPrefab;
        [SerializeField] private ushort port = 7777;
        [SerializeField] private string hostAddress = "127.0.0.1";

        private void Awake()
        {
            if (manager == null) manager = GetComponent<NetworkManager>();
            if (transport == null) transport = GetComponent<UnityTransport>();
            if (manager != null && fighterPrefab != null)
            {
                manager.NetworkConfig.PlayerPrefab = fighterPrefab;
                manager.AddNetworkPrefab(fighterPrefab);
            }
        }

        private void OnGUI()
        {
            if (manager == null || transport == null) return;
            GUILayout.BeginArea(new Rect(20f, 20f, 400f, 210f), GUI.skin.box);
            GUILayout.Label("VR FIGHTING TEST — GAME10");
            if (!manager.IsListening)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Host IP", GUILayout.Width(60f));
                hostAddress = GUILayout.TextField(hostAddress, GUILayout.Width(170f));
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("HOST"))
                {
                    transport.SetConnectionData(hostAddress, port, "0.0.0.0");
                    manager.StartHost();
                }
                if (GUILayout.Button("CLIENT"))
                {
                    transport.SetConnectionData(hostAddress, port);
                    manager.StartClient();
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label(manager.IsHost ? "HOST connected" : "CLIENT connected");
                GUILayout.Label("Desktop: J / K = punch, Space = high guard");
                GUILayout.Label("VR: move hands to punch or block");
                FighterHitboxSync[] fighters = FindObjectsByType<FighterHitboxSync>(FindObjectsSortMode.None);
                foreach (FighterHitboxSync fighter in fighters)
                {
                    if (!fighter.IsSpawned) continue;
                    GUILayout.Label($"Player {fighter.OwnerClientId}: HP {fighter.Health.Value:0}");
                }
            }
            GUILayout.EndArea();
        }
    }
}
