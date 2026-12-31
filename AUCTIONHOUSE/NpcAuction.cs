using UnityEngine;
namespace uMMORPG
{
    public class NpcAuction : NpcOffer
    {


        public override bool HasOffer(Player player) => player.bs;

        public override string GetOfferName() => "Auction";

        public override void OnSelect(Player player)
        {
            UINpcAuctionDialogue.singleton.panel.SetActive(true);
            UIInventory.singleton.panel.SetActive(true); // better feedback
            UINpcDialogue.singleton.panel.SetActive(false);
        }
    }
}