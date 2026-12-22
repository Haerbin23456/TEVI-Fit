using System;
using System.Collections.Generic;
namespace TeviFitMod
{
    public struct Size
    {
        public int W, H;
        public Size(int w, int h)
        {
            W = w;
            H = h;
        }
        public string Key
        {
            get
            {
                return W + "x" + H;
            }
        }
        public bool Wide
        {
            get
            {
                return W * 9 == H * 16;
            }
        }
    }
    public class Choices
    {
        public List<Size> Values = new List<Size>();
        public Size Automatic;
        public int Max
        {
            get
            {
                return Values.Count;
            }
        }
        public int Index(string key)
        {
            for (int i = 0; i < Values.Count; i++)
                if (Values[i].Key == key)
                    return i + 1;
            return 0;
        }
        public Size At(int i)
        {
            return i > 0 && i <= Values.Count ? Values[i - 1] : Automatic;
        }
        public string Key(int i)
        {
            return i > 0 && i <= Values.Count ? Values[i - 1].Key : "Auto";
        }
        void Add(Size x, int w, int h, bool wide)
        {
            if (x.W < 640 || x.H < 360 || x.W > w || x.H > h || (wide && !x.Wide) || Index(x.Key) > 0)
                return;
            Values.Add(x);
        }
        public Choices(int width, int height, int limit, int mode, bool wide, Size[] modes)
        {
            int w = Math.Min(width, Math.Min(3840, limit)), h = Math.Min(height, Math.Min(2160, limit));
            if (mode == 2)
            {
                wide = true;
                w = Math.Min(w, Math.Max(640, width - 32));
                h = Math.Min(h, Math.Max(360, height - 96));
            }
            if (mode != 1)
            {
                int n = Math.Min(w / 16, h / 9);
                foreach (int u in new[] { 40, 50, 60, 64, 72, 80, 85, 90, 96, 100, 110, 120, 128, 144, 160, 180, 192, 200, 216, 240 })
                    Add(new Size(u * 16, u * 9), w, h, true);
                Add(new Size(16 * n, 9 * n), w, h, true);
                if (!wide)
                    Add(new Size(w, h), w, h, false);
                Automatic = wide || (width > w || height > h) ? new Size(16 * n, 9 * n) : new Size(w, h);
            }
            if (mode != 2)
                foreach (var x in modes)
                    Add(x, w, h, wide);
            Values.Sort(delegate (Size a, Size b)
            {
                int diff = a.W * a.H - b.W * b.H;
                return diff != 0 ? diff : a.W - b.W;
            });
            if (mode == 1 && Max > 0)
                Automatic = At(Max);
        }
    }
    public sealed class Draft
    {
        public string SavedResolution = "Auto", PendingResolution = "Auto";
        public bool SavedEffects = true, PendingEffects = true;
        public void Reset()
        {
            PendingResolution = SavedResolution;
            PendingEffects = SavedEffects;
        }
        public void Commit()
        {
            SavedResolution = PendingResolution;
            SavedEffects = PendingEffects;
        }
        public int Index(Choices c)
        {
            return c.Index(PendingResolution);
        }
        public void Pick(Choices c, int value)
        {
            PendingResolution = c.Key(value);
        }
    }
}
