using UnityEngine;
public static partial class TeviFit
{
#if GAME
    public static void FirstShield(Texture input, RenderTexture dst, Material mat)
    {
        if (!ShouldCompensate() || input.height <= 720 || dst.width != 640 || dst.height != 360)
        {
            Graphics.Blit(input, dst, mat);
            return;
        }
        RenderTexture prior = RenderTexture.active;
        RenderTexture low = RenderTexture.GetTemporary(1280, 720, 0, RenderTextureFormat.Default);
        try
        {
            low.filterMode = FilterMode.Bilinear;
            low.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(input, low);
            Graphics.Blit(low, dst, mat);
        }
        finally { RenderTexture.active = prior; RenderTexture.ReleaseTemporary(low); }
    }
    static bool blurLogged, shieldLogged, fadeLogged;
    public static void Render(Camera camera)
    {
        if (!ShouldCompensate() || camera.targetTexture == null || camera.targetTexture.height <= 720)
        {
            camera.Render();
            return;
        }
        var blur = camera.GetComponent(typeof(UnityStandardAssets.ImageEffects.BlurOptimized)) as UnityStandardAssets.ImageEffects.BlurOptimized;
        if (blur == null || !blur.isActiveAndEnabled || blur.downsample != 1 || blur.blurIterations != 2)
        {
            camera.Render();
            return;
        }
        float saved = blur.blurSize;
        int oldDown = blur.downsample;
        int down = Down(camera.targetTexture.height);
        float ratio = (camera.targetTexture.height >> down) / 360f;
        try
        {
            blur.downsample = down;
            blur.blurSize = Kernel(saved, ratio) * (1 << (down - 1));
            if (!blurLogged && saved >= 2.95f)
            {
                Debug.Log("[TEVI Fit] pause blur " + saved + " -> " + blur.blurSize + " ratio=" + ratio);
                blurLogged = true;
            }
            camera.Render();
        }
        finally { blur.blurSize = saved; blur.downsample = oldDown; }
    }
    public static void Fade(Material material, string key, float value)
    {
        if (ShouldCompensate() && key == "_Size" && material.shader != null && material.shader.name == "Gema/MaskedUIBlur")
        {
            value *= Height() / 720f;
            if (!fadeLogged)
            {
                Debug.Log("[TEVI Fit] masked fade scale=" + (Height() / 720f));
                fadeLogged = true;
            }
        }
        material.SetFloat(key, value);
    }
    public static void Shield(ref RenderTexture mask, RenderTexture source)
    {
        if (!ShouldCompensate() || mask == null || source == null || source.width < 1280 || source.height < 720)
            return;
        if (source.width != mask.width || source.height != mask.height)
        {
            if (RenderTexture.active == mask)
                return;
            var next = new RenderTexture(source.width, source.height, 24);
            next.wrapMode = TextureWrapMode.Clamp;
            if (!next.Create())
            {
                UnityEngine.Object.Destroy(next);
                return;
            }
            var old = mask;
            mask = next;
            old.Release();
            UnityEngine.Object.Destroy(old);
        }
        if (!shieldLogged)
        {
            Debug.Log("[TEVI Fit] shield mask=" + mask.width + "x" + mask.height + " blur=640x360");
            shieldLogged = true;
        }
    }
    public static int ShieldW(Texture t)
    {
        return BlurDim(t.width, 1280);
    }
    public static int ShieldH(Texture t)
    {
        return BlurDim(t.height, 720);
    }
#endif

}
