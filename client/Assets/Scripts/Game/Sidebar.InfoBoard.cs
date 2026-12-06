using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public System.Action OpenNews;
        public bool NewsShown;

        private void DrawInfoBoardPanel(WorldObject o, Vector2 mouse, Event e)
        {
            if (o.Info.Class == "InformationBoard")
            {
                if (InteractionPanel("Information Board", null, Grey, mouse, e, "Read") == 0 && OpenNews != null) OpenNews();
                return;
            }
            if (InteractionPanel("Shop", null, Grey, mouse, e, "Open") == 0) OpenShop("Deals");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
