using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cinema.Editor
{
    /// <summary>
    /// Renders four fixed views of the greybox to Game/Logs/shots/.
    /// Batch: tools/unity.ps1 -Method Cinema.Editor.ScreenshotTool.Capture -Graphics
    /// </summary>
    public static class ScreenshotTool
    {
        private const int Width = 1280;
        private const int Height = 720;
        private static string Folder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "shots");

        public static void Capture()
        {
            EditorSceneManager.OpenScene(GreyboxProject.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);

            var holder = new GameObject("ScreenshotCamera");
            Camera camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.fieldOfView = 75f;

            // The very first render of a batch run shows uninitialised materials, so render one throwaway frame.
            Shoot(camera, "warmup", new Vector3(13f, 1.6f, 0.6f), new Vector3(22f, 1.3f, 12f));
            Shoot(camera, "foyer", new Vector3(13f, 1.6f, 0.6f), new Vector3(22f, 1.3f, 12f));
            Shoot(camera, "ticket-desk", new Vector3(8.5f, 1.6f, 4.5f), new Vector3(5f, 1.0f, 9f));
            Shoot(camera, "hall-from-back", new Vector3(28.5f, 1.6f, 17.4f), new Vector3(24f, -0.5f, 33f));
            camera.orthographic = true;
            camera.orthographicSize = 24f;
            Shoot(camera, "top-down", new Vector3(16f, 60f, 12f), new Vector3(16f, 0f, 12f), Vector3.forward);

            File.Delete(Path.Combine(Folder, "warmup.png"));
            Object.DestroyImmediate(holder);
            Debug.Log("[Cinema] Screenshots written to " + Path.GetFullPath(Folder));
        }

        private static void Shoot(Camera camera, string name, Vector3 position, Vector3 target, Vector3? up = null)
        {
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position, up ?? Vector3.up);

            var texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
            Object.DestroyImmediate(image);
            texture.Release();
            Object.DestroyImmediate(texture);
        }
    }
}
