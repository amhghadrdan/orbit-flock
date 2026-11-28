using UnityEngine;

namespace OrbitFlock
{
    [ExecuteInEditMode]
    [RequireComponent(typeof(Camera))]
    public sealed class SpaceBloom : MonoBehaviour
    {
        [SerializeField, Range(0.2f, 1.5f)] private float threshold = 0.86f;
        [SerializeField, Range(0.05f, 1f)] private float softKnee = 0.22f;
        [SerializeField, Range(0f, 3f)] private float intensity = 1.1f;

        private Material material;

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                Shader shader = FlightUi.Theme != null && FlightUi.Theme.BloomShader != null
                    ? FlightUi.Theme.BloomShader
                    : Shader.Find("Hidden/OrbitFlock/SpaceBloom");
                if (shader == null || !shader.isSupported)
                {
                    Graphics.Blit(source, destination);
                    return;
                }
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            material.SetFloat("_Threshold", threshold);
            material.SetFloat("_SoftKnee", softKnee);
            material.SetFloat("_Intensity", intensity);

            int w = Mathf.Max(1, source.width / 2);
            int h = Mathf.Max(1, source.height / 2);
            RenderTextureFormat format = source.format;

            RenderTexture prefiltered = RenderTexture.GetTemporary(w, h, 0, format);
            RenderTexture down1 = RenderTexture.GetTemporary(Mathf.Max(1, w / 2), Mathf.Max(1, h / 2), 0, format);
            RenderTexture down2 = RenderTexture.GetTemporary(Mathf.Max(1, w / 4), Mathf.Max(1, h / 4), 0, format);
            RenderTexture up1 = RenderTexture.GetTemporary(Mathf.Max(1, w / 2), Mathf.Max(1, h / 2), 0, format);
            RenderTexture up0 = RenderTexture.GetTemporary(w, h, 0, format);

            Graphics.Blit(source, prefiltered, material, 0);
            Graphics.Blit(prefiltered, down1, material, 1);
            Graphics.Blit(down1, down2, material, 1);
            Graphics.Blit(down2, up1, material, 2);
            Graphics.Blit(up1, up0, material, 2);

            material.SetTexture("_BloomTex", up0);
            Graphics.Blit(source, destination, material, 3);

            RenderTexture.ReleaseTemporary(prefiltered);
            RenderTexture.ReleaseTemporary(down1);
            RenderTexture.ReleaseTemporary(down2);
            RenderTexture.ReleaseTemporary(up1);
            RenderTexture.ReleaseTemporary(up0);
        }

        private void OnDestroy()
        {
            if (material != null)
                DestroyImmediate(material);
        }
    }
}
