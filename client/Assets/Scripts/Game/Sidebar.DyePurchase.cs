using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool dyeConfirm;
        private bool dyeBuying;
        private bool dyeBoughtOpen;

        private bool DyeDialogOpen { get { return dyeConfirm || dyeBuying || dyeBoughtOpen; } }

        private void CloseDyeDialog()
        {
            if (dyeBuying) return;
            dyeConfirm = dyeBoughtOpen = false;
        }

        private void DrawDyePurchase(WorldObject me, Event e)
        {
            if (!DyeDialogOpen) return;
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            if (dyeBoughtOpen) { if (PurchaseSuccessBox("Customize Character")) dyeBoughtOpen = false; return; }

            bool closed;
            var box = ConfirmPurchaseFrame(!dyeBuying, out closed);
            if (closed) { dyeConfirm = false; return; }
            PurchaseQuestion(box);
            var oldSp = CharAnim.PortraitFor(sheets, data, me.Info, Stat(me, StatsType.Skin), Stat(me, StatsType.Texture1), Stat(me, StatsType.Texture2));
            int worn = Stat(me, StatsType.ArcaneStyle);
            var newSp = CharAnim.PortraitFor(sheets, data, me.Info, Stat(me, StatsType.Skin), ChosenTex(me, true), ChosenTex(me, false));
            PurchasePictures(box, r => StylePicture(r, oldSp, worn > 0 ? data.ArcaneStyles.Find(worn) : null, Color.white, false),
                r => StylePicture(r, newSp, ChosenStyleInfo(me), Color.white, false), DyeBuyNames(me));

            int gold = DyesToPay(false), fame = DyesToPay(true);
            bool afford = Stat(me, StatsType.Credits) >= gold && Stat(me, StatsType.CurrentFame) >= fame;
            bool hit = PurchasePriceButton(PurchasePrice(box, gold, fame), gold, fame, !dyeBuying && afford);
            if (hit && !dyeBuying)
            {
                dyeBuying = true;
                SendDyes(DyeRules.PayEach);
            }
            if (dyeBuying) PurchaseSendingFrame(box);
        }

        private string DyeBuyNames(WorldObject me)
        {
            var names = DyesToBuy(me).Select(DyeShortName).ToList();
            var st = StyleToBuy();
            if (st != null) names.Insert(0, st.Name);
            return string.Join(", ", names.ToArray());
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
