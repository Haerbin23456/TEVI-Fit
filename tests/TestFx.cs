using System;
using UnityEngine;
namespace UnityEngine
{
    public class Object
    {
        public string name; public static void Destroy(Object o)
        {
        }
    }
    public class Texture : Object
    {
        public int width, height;
    }
    public class RenderTexture : Texture
    {
        public static RenderTexture active; public FilterMode filterMode; public TextureWrapMode wrapMode;
        public RenderTexture(int w, int h, int d)
        {
            width = w;
            height = h;
        }
        public static RenderTexture GetTemporary(int w, int h, int d, RenderTextureFormat f)
        {
            return new RenderTexture(w, h, d);
        }
        public static void ReleaseTemporary(RenderTexture t)
        {
        }
        public bool Create()
        {
            return true;
        }
        public void Release()
        {
        }
    }
    public enum TextureWrapMode
    {
        Clamp
    }
    public enum FilterMode
    {
        Bilinear
    }
    public enum RenderTextureFormat
    {
        Default
    }
    public class Graphics
    {
        public static int passes; public static void Blit(Texture t, RenderTexture d, Material m = null)
        {
            passes++;
        }
    }
    public class Shader : Object
    {
    }
    public class Material : Object
    {
        public float value; public Shader shader; public float GetFloat(string k)
        {
            return value;
        }
        public void SetFloat(string k, float v)
        {
            value = v;
        }
    }
    public class Resources
    {
        public static Object[] list; public static Object[] FindObjectsOfTypeAll(Type t)
        {
            return list;
        }
    }
    public class Camera
    {
        public RenderTexture targetTexture;
        public UnityStandardAssets.ImageEffects.BlurOptimized blur = new UnityStandardAssets.ImageEffects.BlurOptimized();
        public object GetComponent(Type t)
        {
            return blur;
        }
        public Action render; public void Render()
        {
            render();
        }
    }
    public struct Resolution
    {
        public int width, height;
    }
    public enum FullScreenMode
    {
        ExclusiveFullScreen, FullScreenWindow
    }
    public static class Screen
    {
        public static Resolution currentResolution; public static int width, height; public static FullScreenMode fullScreenMode; public static void SetResolution(int w, int h, FullScreenMode m)
        {
            width = w;
            height = h;
            fullScreenMode = m;
        }
    }
    public static class SystemInfo
    {
        public static int maxTextureSize = 16384;
    }
    public static class Debug
    {
        public static void Log(string s)
        {
        }
    }
    public struct Vector3
    {
    }
    public struct Vector2
    {
        public float x, y;
    }
    public class RectTransformUtility
    {
        public static Vector2 WorldToScreenPoint(Camera c, Vector3 v)
        {
            return new Vector2();
        }
    }
    public class RectTransform
    {
        public void GetWorldCorners(Vector3[] a)
        {
        }
    }
    public enum RenderMode
    {
        ScreenSpaceOverlay
    }
    public class Canvas
    {
        public Canvas rootCanvas; public Camera worldCamera; public RenderMode renderMode;
    }
    public class Sprite
    {
        public Texture rect; public RenderTexture texture;
    }
    public static class Mathf
    {
        public static int RoundToInt(float a)
        {
            return (int)a;
        }
        public static float Abs(float a)
        {
            return Math.Abs(a);
        }
    }
    namespace UI
    {
        public class Image : Object
        {
            public bool isActiveAndEnabled; public Sprite sprite; public Canvas canvas; public RectTransform rectTransform;
        }
    }
}
namespace UnityStandardAssets.ImageEffects
{
    public class BlurOptimized
    {
        public bool isActiveAndEnabled = true; public int downsample = 1, blurIterations = 2; public float blurSize = 3;
    }
}
class TestFx
{
    static int count; static void Eq(bool b)
    {
        count++;
        if (!b)
            throw new Exception("fail " + count);
    }
    static void Main()
    {
        var s = new int[51];
        s[21] = 1;
        s[22] = 10;
        s[24] = 10;
        Screen.currentResolution = new Resolution { width = 3200, height = 2000 };
        var mat = new Material { name = "Save Menu Blur", shader = new Shader { name = "Gema/MaskedUIBlur" }, value = 10 };
        var unrelated = new Material { name = "Other", shader = mat.shader, value = 1 };
        Resources.list = new Material[] { mat, unrelated };
        var rt = new RenderTexture(3200, 1800, 24);
        var c = new Camera { targetTexture = rt };
        c.render = () => { Eq(c.blur.downsample == 2 && c.blur.blurSize > 8 && c.blur.blurSize < 8.2f); };
        for (int i = 0; i < 50; i++)
        {
            TeviFit.Prepare(s);
            TeviFit.Tick();
            TeviFit.Observe(rt);
            Eq(mat.value == 25 && unrelated.value == 1);
            TeviFit.Render(c);
            Eq(c.blur.blurSize == 3 && c.blur.downsample == 1);
            TeviFit.Schedule();
            TeviFit.Tick();
            TeviFit.Observe(rt);
            Eq(mat.value == 25);
        }
        c.render = () => { throw new InvalidOperationException(); };
        try
        {
            TeviFit.Render(c);
        }
        catch (InvalidOperationException) { }
        Eq(c.blur.blurSize == 3 && c.blur.downsample == 1);
        var mask = new RenderTexture(1920, 1080, 24);
        TeviFit.Shield(ref mask, rt);
        Eq(mask.width == 3200 && mask.height == 1800);
        TeviFit.FirstShield(mask, new RenderTexture(640, 360, 0), mat);
        Eq(Graphics.passes == 2);
        var fade = new Material { shader = mat.shader };
        TeviFit.Fade(fade, "_Size", 4);
        Eq(fade.value == 10);
        s[24] = 25;
        TeviFit.Prepare(s);
        TeviFit.Tick();
        TeviFit.Observe(rt);
        Eq(mat.value == 10);
        c.render = () => Eq(c.blur.blurSize == 3);
        TeviFit.Render(c);
        TeviFit.Fade(fade, "_Size", 4);
        Eq(fade.value == 4);
        Console.WriteLine("Mock FX PASS " + count);
    }
}
