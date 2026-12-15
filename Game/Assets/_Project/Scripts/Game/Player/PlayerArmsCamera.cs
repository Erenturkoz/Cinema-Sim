using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cinema.Game
{
    /// <summary>Separate world depth from hand depth, retaining normal depth tests between hands and held parts.</summary>
    [ExecuteAlways, DefaultExecutionOrder(100)]
    public class PlayerArmsCamera : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Camera armsCamera;
        public Camera WorldCamera => worldCamera;
        public Camera ArmsCamera => armsCamera;

        public void Configure(Camera world, Camera overlay)
        {
            worldCamera = world;
            armsCamera = overlay;
            var worldData = world.GetUniversalAdditionalCameraData();
            worldData.renderType = CameraRenderType.Base;
            var overlayData = overlay.GetUniversalAdditionalCameraData();
            overlayData.renderType = CameraRenderType.Overlay;
            // URP's clearDepth API is read-only. The builder serializes m_ClearDepth=true (also the URP default).
            // UI Toolkit is composited over the completed stack; do not add another listener or UI camera.
            overlayData.renderPostProcessing = false;
            if (!worldData.cameraStack.Contains(overlay)) worldData.cameraStack.Add(overlay);
            Synchronize();
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += BeforeCamera;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= BeforeCamera;
        private void LateUpdate() => Synchronize();
        private void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            // Catches changes after LateUpdate, including ticket-view moves and screenshot target aspect changes.
            if (camera == worldCamera) Synchronize();
        }

        public void Synchronize()
        {
            if (worldCamera == null || armsCamera == null) return;
            const int armsMask = 1 << GameLayers.PlayerArmsIndex;
            worldCamera.cullingMask &= ~armsMask;
            armsCamera.CopyFrom(worldCamera);
            armsCamera.cullingMask = GetComponent<PlayerArms>()?.HiddenForTicket == true ? 0 : armsMask;
            armsCamera.clearFlags = CameraClearFlags.Depth;
            armsCamera.enabled = worldCamera.enabled;
            armsCamera.transform.SetPositionAndRotation(worldCamera.transform.position, worldCamera.transform.rotation);
            armsCamera.projectionMatrix = worldCamera.projectionMatrix;
        }
    }
}
