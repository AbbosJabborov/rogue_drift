using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Art bible
    // Style: flat-shaded low-poly cars on a navy night parking lot; anything dangerous or valuable glows.
    // Palette: the fields below. Every colour in the game comes from here.
    // Mood: cold blue night under sodium lamps, slowly warming to an orange dawn as the run ends.
    public static class Palette
    {
        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static readonly Color Asphalt = H("#1E2233");
        public static readonly Color AsphaltLot = H("#262B3F");
        public static readonly Color LotLine = H("#C9C3A0");
        public static readonly Color Concrete = H("#6E7488");
        public static readonly Color ConcreteDark = H("#4A5063");
        public static readonly Color Hazard = H("#F2C14E");

        public static readonly Color Player = H("#2EC4F0");
        public static readonly Color PlayerTrim = H("#F2F4F8");
        public static readonly Color Chaser = H("#E8433A");
        public static readonly Color Van = H("#8E5BD9");
        public static readonly Color Interceptor = H("#F5A623");
        public static readonly Color Tire = H("#15161C");
        public static readonly Color Glass = H("#0E1424");
        public static readonly Color Headlight = H("#FFF4C2");
        public static readonly Color Taillight = H("#FF2B3A");

        public static readonly Color Barrel = H("#FF5A1F");
        public static readonly Color BarrelBand = H("#2B2B2B");
        public static readonly Color Cone = H("#FF7A00");
        public static readonly Color Scrap = H("#7CFF6B");
        public static readonly Color Wreck = H("#2A2420");
        public static readonly Color Fire = H("#FF8A2B");
        public static readonly Color Spark = H("#FFD36B");
        public static readonly Color Smoke = H("#3A3A44");
        public static readonly Color Oil = H("#07070C");
        public static readonly Color Mine = H("#C8FF3A");
        public static readonly Color Horn = H("#9BE7FF");

        public static readonly Color NightSky = H("#0B1030");
        public static readonly Color NightAmbient = H("#46588F");
        public static readonly Color NightSun = H("#6F86FF");
        public static readonly Color DawnSky = H("#F59B5A");
        public static readonly Color DawnAmbient = H("#B98A78");
        public static readonly Color DawnSun = H("#FFC48A");
        public static readonly Color DaySky = H("#8EC9F0");
        public static readonly Color DayAmbient = H("#A3B2CC");
        public static readonly Color DaySun = H("#FFF2DC");
        public static readonly Color LampLight = H("#FFB65C");

        public static readonly Color UiText = H("#F2F4F8");
        public static readonly Color UiDim = H("#9AA3C0");
        public static readonly Color UiPanel = new Color(0.04f, 0.05f, 0.1f, 0.88f);
        public static readonly Color UiCard = H("#1B2140");
        public static readonly Color UiBarBg = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color Hp = H("#FF4D5E");
        public static readonly Color Xp = Scrap;

        // Runtime material cache, one material per colour so the SRP batcher still works.
        static readonly Dictionary<(Color, bool), Material> cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cache.Clear();

        public static Material Mat(Color c, bool emissive = false)
        {
            if (cache.TryGetValue((c, emissive), out var m) && m) return m;
            var gm = GameManager.I;
            var src = emissive ? gm.litEmissiveMaterial : gm.litMaterial;
            m = new Material(src) { name = "rt_" + ColorUtility.ToHtmlStringRGB(c) + (emissive ? "_e" : "") };
            m.SetColor("_BaseColor", c);
            if (emissive) m.SetColor("_EmissionColor", c * 2.2f);
            cache[(c, emissive)] = m;
            return m;
        }
    }
}
