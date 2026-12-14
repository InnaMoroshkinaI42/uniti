using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace DiplomaVR
{
    /// <summary>Simple in-game Host/Client panel for LAN testing.</summary>
    public class NetworkConnectionPanel : MonoBehaviour
    {
        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private UnityTransport transport;
        [SerializeField] private ushort port = 7777;
        private string hostAddress = "127.0.0.1";
        private int spawnIndex;
        private string status = "Not connected";

        private void Awake()
        {
            if (networkManager == null) networkManager = FindFirstObjectByType<NetworkManager>();
            if (transport == null) transport = FindFirstObjectByType<UnityTransport>();
            spawnIndex = PlayerPrefs.GetInt("DiplomaVR.SpawnIndex", 1);
        }

        private void OnGUI()
        {
            const int width = 300;
            GUILayout.BeginArea(new Rect(12, 12, width, 310), GUI.skin.box);
            GUILayout.Label("VR Classroom — LAN test");
            GUILayout.Label("Status: " + status);
            GUILayout.Space(6);
            GUILayout.Label("Host IP (on client computer):");
            hostAddress = GUILayout.TextField(hostAddress);
            GUILayout.Label("Spawn point: " + (spawnIndex + 1));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous") && !IsRunning()) ChangeSpawn(-1);
            if (GUILayout.Button("Next") && !IsRunning()) ChangeSpawn(1);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            if (!IsRunning())
            {
                if (GUILayout.Button("Start Host")) StartHost();
                if (GUILayout.Button("Join as Client")) StartClient();
            }
            else if (GUILayout.Button("Disconnect"))
            {
                networkManager.Shutdown();
                status = "Disconnected";
            }
            GUILayout.Label("Desktop test movement: WASD / arrow keys");
            GUILayout.Label("For two PCs, enter the Host PC's LAN IPv4 address on the Client.");
            GUILayout.EndArea();
        }

        private bool IsRunning() => networkManager != null && networkManager.IsListening;

        private void ChangeSpawn(int delta)
        {
            ClassroomSpawnPoint[] points = FindObjectsByType<ClassroomSpawnPoint>(FindObjectsSortMode.None);
            if (points.Length == 0) return;
            spawnIndex = (spawnIndex + delta + points.Length) % points.Length;
            PlayerPrefs.SetInt("DiplomaVR.SpawnIndex", spawnIndex);
            PlayerPrefs.Save();
        }

        private void StartHost()
        {
            if (!ValidateSetup()) return;
            transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            status = networkManager.StartHost() ? "Host started" : "Host start failed — see Console";
        }

        private void StartClient()
        {
            if (!ValidateSetup()) return;
            transport.SetConnectionData(hostAddress.Trim(), port);
            status = networkManager.StartClient() ? "Connecting to " + hostAddress : "Client start failed — see Console";
        }

        private bool ValidateSetup()
        {
            if (networkManager == null || transport == null)
            {
                status = "NetworkManager or UnityTransport is missing";
                Debug.LogError(status);
                return false;
            }
            return true;
        }
    }
}
