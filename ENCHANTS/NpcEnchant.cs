using UnityEngine;
namespace uMMORPG
{
    public class NpcEnchant : NpcOffer
    {
        public override bool HasOffer(Player player) => true;

        public override string GetOfferName() => "Enchant Weapon";

        public override void OnSelect(Player player)
        {
            UINpcEnchantDialogue.singleton.panel.SetActive(true);
            UIInventory.singleton.panel.SetActive(true); // show inventory for selection
            UINpcDialogue.singleton.panel.SetActive(false);
        }
    }
}