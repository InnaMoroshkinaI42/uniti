using System.Collections;
using UnityEngine;

namespace DiplomaVR
{
    /// <summary>
    /// Displays the local computer webcam on a Renderer. By default it updates
    /// the displayed still frame every few seconds to match the prototype brief.
    /// This is a local preview only, not a remote network video stream.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class WebCamTextureScreen : MonoBehaviour
    {
        [SerializeField] private int requestedWidth = 1280;
        [SerializeField] private int requestedHeight = 720;
        [SerializeField] private int requestedFps = 15;
        [SerializeField] private bool startOnPlay = true;
        [SerializeField] private bool periodicSnapshots = true;
        [SerializeField, Min(.25f)] private float updateEverySeconds = 3f;

        private WebCamTexture webcam;
        private Texture2D snapshot;
        private Renderer targetRenderer;
        private Coroutine snapshotRoutine;

        private void Awake() => targetRenderer = GetComponent<Renderer>();
        private void Start() { if (startOnPlay) StartCoroutine(StartCamera()); }
        public void StartPreview() { StartCoroutine(StartCamera()); }

        private IEnumerator StartCamera()
        {
            if (webcam != null && webcam.isPlaying) yield break;
            if (WebCamTexture.devices.Length == 0)
            {
                Debug.LogWarning("No webcam was detected on this computer.");
                yield break;
            }

            webcam = new WebCamTexture(WebCamTexture.devices[0].name, requestedWidth, requestedHeight, requestedFps);
            targetRenderer.material.mainTexture = webcam;
            webcam.Play();

            float timeout = 8f;
            while (timeout > 0 && webcam.width <= 16)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            if (webcam.width <= 16)
            {
                Debug.LogWarning("Webcam started but has not supplied frames yet.");
                yield break;
            }

            if (periodicSnapshots)
            {
                snapshot = new Texture2D(webcam.width, webcam.height, TextureFormat.RGBA32, false);
                targetRenderer.material.mainTexture = snapshot;
                if (snapshotRoutine != null) StopCoroutine(snapshotRoutine);
                snapshotRoutine = StartCoroutine(CaptureSnapshots());
            }
            else targetRenderer.material.mainTexture = webcam;
        }

        private IEnumerator CaptureSnapshots()
        {
            while (webcam != null && webcam.isPlaying)
            {
                yield return new WaitUntil(() => webcam == null || !webcam.isPlaying || webcam.didUpdateThisFrame);
                if (webcam == null || !webcam.isPlaying) yield break;
                snapshot.SetPixels32(webcam.GetPixels32());
                snapshot.Apply(false, false);
                yield return new WaitForSecondsRealtime(updateEverySeconds);
            }
        }

        public void StopPreview()
        {
            if (snapshotRoutine != null) StopCoroutine(snapshotRoutine);
            snapshotRoutine = null;
            if (webcam != null && webcam.isPlaying) webcam.Stop();
        }

        private void OnDestroy()
        {
            StopPreview();
            if (snapshot != null) Destroy(snapshot);
            if (webcam != null) Destroy(webcam);
        }
    }
}
