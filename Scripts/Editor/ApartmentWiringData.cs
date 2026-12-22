using UnityEngine;
using Sleepwalk.Apartment;

namespace Sleepwalk.EditorTools
{
    /// <summary>
    /// Where each moving part of the apartment is (centre + size of its bounding box when closed), recorded from the original
    /// game by operating every drawer/door in the running game and watching what actually moved.
    /// All values are already in Unity coordinates. The setup tool uses this to find the right object in YOUR apartment model,
    /// even if it has no useful names.
    /// </summary>
    public static class ApartmentWiringData
    {
        public struct Part
        {
            public string label; public Vector3 center; public Vector3 size; public Vector3 extra;
            public Part(string label, Vector3 center, Vector3 size, Vector3 extra) { this.label = label; this.center = center; this.size = size; this.extra = extra; }
        }

        public struct DrawerPart
        {
            public AptFlag flag; public Part part; public Vector3 slide;
            public DrawerPart(AptFlag flag, Part part, Vector3 slide) { this.flag = flag; this.part = part; this.slide = slide; }
        }

        // extra = how far the drawer slides out (Unity world direction x distance)
        public static readonly DrawerPart[] Drawers =
        {
            new DrawerPart(AptFlag.DrawerNightstand, new Part("drawer_nightstand", new Vector3(-7.684f, 0.42f, 2.85f), new Vector3(0.473f, 0.24f, 0.44f), Vector3.zero), new Vector3(0.32f, 0f, 0f)),
            new DrawerPart(AptFlag.DrawerTvLeft, new Part("drawer_tv_left", new Vector3(-5.25f, 0.62f, 6.964f), new Vector3(1.14f, 0.62f, 0.593f), Vector3.zero), new Vector3(0f, 0f, -0.42f)),
            new DrawerPart(AptFlag.DrawerTvRight, new Part("drawer_tv_right", new Vector3(-3.95f, 0.62f, 6.964f), new Vector3(1.14f, 0.62f, 0.593f), Vector3.zero), new Vector3(0f, 0f, -0.42f)),
            new DrawerPart(AptFlag.DrawerKitchenLeft, new Part("drawer_kitchen_left", new Vector3(0.9f, 0.52f, 6.594f), new Vector3(0.88f, 0.68f, 0.653f), Vector3.zero), new Vector3(0f, 0f, -0.44f)),
            new DrawerPart(AptFlag.DrawerKitchenMid, new Part("drawer_kitchen_mid", new Vector3(1.9f, 0.52f, 6.594f), new Vector3(0.88f, 0.68f, 0.653f), Vector3.zero), new Vector3(0f, 0f, -0.44f)),
            new DrawerPart(AptFlag.DrawerKitchenRight, new Part("drawer_kitchen_right", new Vector3(2.9f, 0.52f, 6.594f), new Vector3(0.88f, 0.68f, 0.653f), Vector3.zero), new Vector3(0f, 0f, -0.44f)),
            new DrawerPart(AptFlag.DrawerBathLeft, new Part("drawer_bath_left", new Vector3(4.846f, 0.44f, 6.68f), new Vector3(0.573f, 0.62f, 0.64f), Vector3.zero), new Vector3(0.38f, 0f, 0f)),
            new DrawerPart(AptFlag.DrawerBathRight, new Part("drawer_bath_right", new Vector3(4.846f, 0.44f, 5.92f), new Vector3(0.573f, 0.62f, 0.64f), Vector3.zero), new Vector3(0.38f, 0f, 0f)),
        };

        // extra = the hinge point (where the door pivots)
        public static readonly Part FridgeDoor = new Part("fridge door", new Vector3(1.203f, 1.25f, 4.2f), new Vector3(0.165f, 2.34f, 1.02f), new Vector3(1.16f, 1.25f, 4.7f));
        public static readonly Part CeilingFan = new Part("ceiling fan blades", new Vector3(-4.5f, 3.34f, 0.5f), new Vector3(2.729f, 0.14f, 2.729f), new Vector3(-4.5f, 3.34f, 0.5f));
        public static readonly Part TvScreen = new Part("TV screen", new Vector3(-4.74f, 1.62f, 6.82f), new Vector3(1.16f, 0.74f, 0.0f), Vector3.zero);
        public static readonly Part KitchenEgg = new Part("kitchen egg", new Vector3(1.9f, 0.46f, 6.6f), new Vector3(0.37f, 0.454f, 0.411f), Vector3.zero);
    }
}
