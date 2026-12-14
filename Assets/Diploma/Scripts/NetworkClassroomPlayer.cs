using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiplomaVR
{
    /// <summary>
    /// Desktop placeholder player for validating Host/Client networking before
    /// replacing the camera with the project's XR Origin rig.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkClassroomPlayer : NetworkBehaviour
    {
        [SerializeField] private float moveSpeed = 3.0f;
        [SerializeField] private Camera localCamera;
        [SerializeField] private Renderer bodyRenderer;
        private AudioListener localAudioListener;

        public override void OnNetworkSpawn()
        {
            if (localCamera == null) localCamera = GetComponentInChildren<Camera>(true);
            if (localCamera != null)
            {
                localCamera.enabled = IsOwner;
                localAudioListener = localCamera.GetComponent<AudioListener>();
                if (localAudioListener != null) localAudioListener.enabled = IsOwner;
            }
            if (bodyRenderer != null) bodyRenderer.enabled = !IsOwner;
            if (IsOwner)
            {
                Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
                foreach (Camera sceneCamera in cameras)
                    if (sceneCamera != localCamera && sceneCamera.name == "EditorPreviewCamera") sceneCamera.enabled = false;
            }

            if (IsOwner)
            {
                int selected = PlayerPrefs.GetInt("DiplomaVR.SpawnIndex", 1);
                Transform spawn = ClassroomSpawnPoints.Get(selected);
                if (spawn != null) transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            }
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            Vector2 input = Vector2.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1;

            Vector3 direction = (transform.forward * input.y + transform.right * input.x).normalized;
            transform.position += direction * moveSpeed * Time.deltaTime;
        }
    }
}
