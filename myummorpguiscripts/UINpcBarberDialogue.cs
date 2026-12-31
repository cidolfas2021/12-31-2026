using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UMA;
using UMA.CharacterSystem;
using Mirror;
using GameZero;

namespace uMMORPG
{
    public class UINpcBarberDialogue : MonoBehaviour
    {
        public static UINpcBarberDialogue Instance { get; private set; }
        [Header("Render Output")]
        public RenderTexture renderTexture;
        public RawImage image;
        [Header("UMA Races")]
        public string dcaRaceMale = "Glad Male";

        [SerializeField] public DynamicCharacterAvatar DCA;

        [Header("Style Database")]
        public BarberStyleDatabase styleDatabase;

        [Header("UI References")]
        public GameObject panel;
        public Button closeButton;
        public Button saveButton;
        public Button resetButton;

        public Button nextHairButton;
        public Button prevHairButton;
        public Button nextBeardButton;
        public Button prevBeardButton;
        public Button nextEyebrowButton;
        public Button prevEyebrowButton;
        public Button nextTattooButton;
        public Button prevTattooButton;

        public TMP_Text hairIndexText;
        public TMP_Text beardIndexText;
        public TMP_Text eyebrowIndexText;
        public TMP_Text tattooIndexText;

        public battlescripts bs;
        public Player player;

        private bool canRenderAvatar = false;
        public static BarberStyleDatabase BarberStyleDatabase { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this.gameObject);
                return;
            }
            Instance = this;

            // Load the database from Resources
            BarberStyleDatabase = Resources.Load<BarberStyleDatabase>("scriptables/BarberStyleDatabase");
            if (BarberStyleDatabase == null)
                Debug.LogError("Failed to load BarberStyleDatabase from Resources!");
        }

        void Start()
        {
            panel.SetActive(false);

            closeButton.onClick.AddListener(() => panel.SetActive(false));
            saveButton.onClick.AddListener(SaveAppearance);
            resetButton.onClick.AddListener(ResetBarber);

            nextHairButton.onClick.AddListener(() => ChangeStyle("Hair", 1));
            prevHairButton.onClick.AddListener(() => ChangeStyle("Hair", -1));

            nextBeardButton.onClick.AddListener(() => ChangeStyle("Beard", 1));
            prevBeardButton.onClick.AddListener(() => ChangeStyle("Beard", -1));

            nextEyebrowButton.onClick.AddListener(() => ChangeStyle("Eyebrow", 1));
            prevEyebrowButton.onClick.AddListener(() => ChangeStyle("Eyebrow", -1));

            nextTattooButton.onClick.AddListener(() => ChangeStyle("Tattoo", 1));
            prevTattooButton.onClick.AddListener(() => ChangeStyle("Tattoo", -1));
        }

        void Update()
        {
            if (player == null || player != Player.localPlayer)
            {
                player = Player.localPlayer;
                if (player != null)
                {
                    DCA = player.GetComponentInChildren<DynamicCharacterAvatar>();
                    bs = player.GetComponentInChildren<battlescripts>();
                }
            }

            if (player == null) return;

            if (Input.GetKeyDown(KeyCode.U) && !UIUtils.AnyInputActive())
                panel.SetActive(!panel.activeSelf);
        }

        void ChangeStyle(string type, int delta)
        {
            if (player == null || bs == null) return;

            switch (type)
            {
                case "Hair":
                    bs.hairIndex = WrapIndex(bs.hairIndex + delta, styleDatabase.maleHairStyles.Count);
                    break;
                case "Beard":
                    bs.beardIndex = WrapIndex(bs.beardIndex + delta, styleDatabase.maleBeardStyles.Count);
                    break;
                case "Eyebrow":
                    bs.eyebrowIndex = WrapIndex(bs.eyebrowIndex + delta, styleDatabase.maleEyebrowStyles.Count);
                    break;
                case "Tattoo":
                    bs.tattooIndex = WrapIndex(bs.tattooIndex + delta, styleDatabase.maleTattooStyles.Count);
                    break;
            }

            UpdateUIIndices();
            UpdateUMAStyles();
        }

        int WrapIndex(int value, int max)
        {
            if (max <= 0) return 0;
            value = value % max;
            if (value < 0) value += max;
            return value;
        }

        void UpdateUIIndices()
        {
            hairIndexText.text = (bs.hairIndex + 1).ToString();
            beardIndexText.text = (bs.beardIndex + 1).ToString();
            eyebrowIndexText.text = (bs.eyebrowIndex + 1).ToString();
            tattooIndexText.text = (bs.tattooIndex + 1).ToString();
        }

        public void ChangeColor(UmaColorTypes type, Color newColor)
        {
            if (DCA == null || bs == null) return;

            string colorHex = ColorUtility.ToHtmlStringRGBA(newColor);

            switch (type)
            {
                case UmaColorTypes.Skin:
                    bs.skinColor = colorHex;
                    break;
                case UmaColorTypes.Hair:
                    bs.hairColor = colorHex;
                    break;
                case UmaColorTypes.Eyes:
                    bs.eyeColor = colorHex;
                    break;
            }

            ApplyColor(type); // new helper
        }
        private void ApplyColor(UmaColorTypes type)
        {
            if (DCA == null || bs == null) return;

            switch (type)
            {
                case UmaColorTypes.Skin:
                    if (ColorUtility.TryParseHtmlString("#" + bs.skinColor, out Color skinColor))
                        DCA.SetColor("Skin", skinColor);
                    break;
                case UmaColorTypes.Hair:
                    if (ColorUtility.TryParseHtmlString("#" + bs.hairColor, out Color hairColor))
                        DCA.SetColor("Hair", hairColor);
                    break;
                case UmaColorTypes.Eyes:
                    if (ColorUtility.TryParseHtmlString("#" + bs.eyeColor, out Color eyeColor))
                        DCA.SetColor("Eyes", eyeColor);
                    break;
            }

            DCA.UpdateColors(true);
        }

        void UpdateUMAStyles()
        {
            string[] slots = { "Hair", "Beard", "Eyebrow", "Tattoo" };
            foreach (var slot in slots)
                DCA.ClearSlot(slot);

            if (bs.hairIndex >= 0 && bs.hairIndex < styleDatabase.maleHairStyles.Count)
                DCA.SetSlot(styleDatabase.maleHairStyles[bs.hairIndex]);

            if (bs.beardIndex >= 0 && bs.beardIndex < styleDatabase.maleBeardStyles.Count)
                DCA.SetSlot(styleDatabase.maleBeardStyles[bs.beardIndex]);

            if (bs.eyebrowIndex >= 0 && bs.eyebrowIndex < styleDatabase.maleEyebrowStyles.Count)
                DCA.SetSlot(styleDatabase.maleEyebrowStyles[bs.eyebrowIndex]);

            if (bs.tattooIndex >= 0 && bs.tattooIndex < styleDatabase.maleTattooStyles.Count)
                DCA.SetSlot(styleDatabase.maleTattooStyles[bs.tattooIndex]);

            DCA.BuildCharacter();
        }

        public void ResetBarber()
        {
            bs.hairIndex = bs.beardIndex = bs.eyebrowIndex = bs.tattooIndex = 0;
            bs.hairColor = bs.skinColor = bs.eyeColor = "#FFFFFFFF";
            UpdateUIIndices();
            UpdateUMAStyles();
            DCA.UpdateColors(true);
        }

        public void SaveAppearance()
        {
            StartCoroutine(SaveAppearanceCoroutine());
        }

        public IEnumerator SaveAppearanceCoroutine()
        {
            if (DCA == null) yield break;

            yield return null;

            string compressedAvatarDef;
            try
            {
                var avatarDef = DCA.GetAvatarDefinition(false, false);
                string avatarJson = JsonUtility.ToJson(avatarDef);
                compressedAvatarDef = CompressionUtils.CompressToBase64(avatarJson);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Error compressing AvatarDefinition: " + e);
                yield break;
            }

            if (bs.isLocalPlayer)
            {
                bs.CmdSaveUMAAppearanceToServer(
                    compressedAvatarDef,
                    bs.hairIndex,
                    bs.beardIndex,
                    bs.eyebrowIndex,
                    bs.tattooIndex,
                    bs.hairColor,
                    bs.eyeColor,
                    bs.skinColor
                );
            }

            DCA.BuildCharacter(true);
        }

        public void Show() => panel.SetActive(true);
    }
}
