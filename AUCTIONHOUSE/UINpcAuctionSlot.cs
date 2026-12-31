using uMMORPG;
using UnityEngine;
using UnityEngine.UI;


public class UINpcAuctionSlot : MonoBehaviour
{
    [Header("Item")]
    public UIPlayerTradingSlot slot;
    public Text textItemName;
    public Image imageIcon;
    [Header("Item Price")]
    public Text textPrice;
    [Header("Owner")]
    public Text textOwner;
    public Text textOwnerValue;
    [Header("Buttons")]
    public Button buttonBuy;
    public Button buttonUnregister;
    public Button buttonGetMoney;
    public Button buttonFavorites;
    public Image background;
}