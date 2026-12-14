using UnityEngine;
using UnityEngine.Video;

namespace DiplomaVR
{
    /// <summary>Plays an equirectangular 360-degree video on the inside of a sphere.</summary>
    [RequireComponent(typeof(VideoPlayer))]
    public class Panorama360Player : MonoBehaviour
    {
        [SerializeField] private Renderer sphereRenderer;
        [SerializeField] private bool playOnStart;
        private VideoPlayer player;

        private void Awake()
        {
            player = GetComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = true;
            player.renderMode = VideoRenderMode.MaterialOverride;
            if (sphereRenderer != null)
            {
                player.targetMaterialRenderer = sphereRenderer;
                player.targetMaterialProperty = "_BaseMap";
            }
        }

        private void Start() { if (playOnStart && player.clip != null) player.Play(); }
        public void Play() { if (player.clip != null) player.Play(); }
        public void Pause() { if (player.isPlaying) player.Pause(); }
        public void SetClip(VideoClip clip) { player.clip = clip; }
    }
}
