using UnityEngine;
public static partial class TeviFit
{
    public static float MaskBase(string name)
    {
        if (name == "UI Chapter Blur Background")
            return 2.125f;
        if (name == "Title Blur Blur")
            return 3f;
        if (name == "Save Menu Blur")
            return 10f;
        return 0f;
    }
#if GAME
    static bool dirty, edited;
    static Material[] tracked = new Material[0];
    static float[] applied = new float[0];
    public static void Schedule()
    {
        dirty = true;
    }
    static void Masks()
    {
        if (!Glass || !dirty)
            return;
        dirty = false;
        try
        {
            for (int j = 0; j < tracked.Length; j++)
            {
                var prev = tracked[j];
                if (prev != null && prev.shader != null && prev.shader.name == "Gema/MaskedUIBlur" &&
                   prev.GetFloat("_Size") == applied[j])
                {
                    float reset = MaskBase(prev.name);
                    if (reset > 0)
                        prev.SetFloat("_Size", reset);
                }
            }
            tracked = new Material[0];
            applied = new float[0];
            edited = false;
            if (!ShouldCompensate())
                return;
            var all = Resources.FindObjectsOfTypeAll(typeof(Material));
            var picked = new Material[3];
            var sizes = new float[3];
            tracked = picked;
            applied = sizes;
            int i = 0;
            foreach (var obj in all)
            {
                var mat = obj as Material;
                if (mat == null || mat.shader == null || mat.shader.name != "Gema/MaskedUIBlur")
                    continue;
                float basis = MaskBase(mat.name);
                if (basis <= 0 || mat.GetFloat("_Size") != basis)
                    continue;
                picked[i] = mat;
                sizes[i] = basis * Height() / 720f;
                mat.SetFloat("_Size", sizes[i]);
                edited = true;
                Debug.Log("[TEVI Fit] " + mat.name + " " + basis + " -> " + sizes[i]);
                if (++i >= 3)
                    break;
            }
        }
        catch (System.Exception) { Debug.Log("[TEVI Fit] skipped UI material scan"); }
    }
#endif

}
