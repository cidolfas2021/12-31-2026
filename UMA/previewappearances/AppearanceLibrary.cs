using UnityEngine;

namespace uMMORPG
{
    [CreateAssetMenu(menuName = "Game/Appearance Library")]
    public class AppearanceLibrary : ScriptableObject
    {
        [Header("Armor & Clothing")]
        public ScriptableItemAndAmount[] helmetAppearances;
        public ScriptableItemAndAmount[] maskAppearances;
        public ScriptableItemAndAmount[] shoulderAppearances;
        public ScriptableItemAndAmount[] chestAppearances;
        public ScriptableItemAndAmount[] capesAppearances;
        public ScriptableItemAndAmount[] beltsAppearances;
        public ScriptableItemAndAmount[] legsAppearances;
        public ScriptableItemAndAmount[] bootsAppearances;
        public ScriptableItemAndAmount[] glovesAppearances;

        [Header("Weapons")]
        public WeaponAppearanceGroup[] mainhandGroups;
        public WeaponAppearanceGroup[] offhandGroups;
        MyEquipmentPreviewer previewer;
        
    }


}