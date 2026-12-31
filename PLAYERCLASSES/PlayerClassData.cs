using uMMORPG;
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Player Class", menuName = "Game/Player Class")]
public class PlayerClassData : ScriptableObject
{
    [Header("Basic Info")]
    public PlayerClass classType;
    public string className = "Gladiator";
    [TextArea(3, 6)]
    public string description = "";
    public string lore = "";
    public Sprite classIcon;
    public Color classColor = Color.red;

    [Header("Weapon Restrictions")]
    [Tooltip("Leave empty to allow all weapons")]
    public List<ScriptableItem.WeaponType> allowedWeapons = new();

    [Header("Starting Skills (Level 1)")]
    public List<ScriptableSkill> startingSkills = new List<ScriptableSkill>();

    [Header("Starting Stats")]
    public int baseHealth = 100;
    public int baseMana = 50;
    public int baseStrength = 10;
    public int baseIntelligence = 5;
    public int baseDexterity = 5;

    [Header("Stat Growth Per Level")]
    public float healthPerLevel = 20f;
    public float manaPerLevel = 5f;
    public float strengthPerLevel = 2f;
    public float intelligencePerLevel = 0.5f;
    public float dexterityPerLevel = 1f;
    [Header("Armor Restrictions")]
    [Tooltip("Leave empty to allow all armor")]
    public List<ScriptableItem.ArmorType> allowedArmors = new();
    [System.Serializable]
    public class ClassSkillEntry
    {
        public ScriptableSkill skill;
        public int requiredLevel = 1;
    }

    [Header("Class Skills (Unlocked by Level)")]
    public List<ClassSkillEntry> classSkills = new();

    [Header("Visual Customization (Optional)")]
    public GameObject classSpecificModel;
    public RuntimeAnimatorController classAnimator;

    // -------------------------
    // Helper Methods
    // -------------------------

    /// <summary>
    /// Check if this class can use a given weapon type.
    /// </summary>
    /// 
    /// 
    /// 

#if UNITY_EDITOR
    private void OnValidate()
    {
        SetDefaultArmorForClass();
    }
#endif
    public bool CanEquipArmor(EquipmentItem item)
    {
        if (item == null || item.armorType == ScriptableItem.ArmorType.None)
            return true;

        if (allowedArmors == null || allowedArmors.Count == 0)
            return true;

        return allowedArmors.Contains(item.armorType);
    }
    public void SetDefaultArmorForClass()
    {
        allowedArmors.Clear();
        switch (classType)
        {
            case PlayerClass.Wizard:
                allowedArmors.Add(ScriptableItem.ArmorType.Cloth);
                break;
            case PlayerClass.Assassin:
                allowedArmors.Add(ScriptableItem.ArmorType.Leather);
                break;
            case PlayerClass.Brawler:
                allowedArmors.Add(ScriptableItem.ArmorType.Cloth);
                allowedArmors.Add(ScriptableItem.ArmorType.Leather);
                break;
            case PlayerClass.Ranger:
                allowedArmors.Add(ScriptableItem.ArmorType.Leather);
                allowedArmors.Add(ScriptableItem.ArmorType.Mail);
                break;
            case PlayerClass.Gladiator:
                allowedArmors.Add(ScriptableItem.ArmorType.Mail);
                allowedArmors.Add(ScriptableItem.ArmorType.Plate);
                break;
            
            case PlayerClass.Redeemer:
                allowedArmors.Add(ScriptableItem.ArmorType.Cloth);
                allowedArmors.Add(ScriptableItem.ArmorType.Leather);
                allowedArmors.Add(ScriptableItem.ArmorType.Mail);
                allowedArmors.Add(ScriptableItem.ArmorType.Plate);
                break;
            case PlayerClass.Accuser:
                allowedArmors.Add(ScriptableItem.ArmorType.Leather);
                allowedArmors.Add(ScriptableItem.ArmorType.Mail);
                break;
            case PlayerClass.Sentry:
                allowedArmors.Add(ScriptableItem.ArmorType.Mail);
                allowedArmors.Add(ScriptableItem.ArmorType.Plate);
                break;
            default:
                allowedArmors.Add(ScriptableItem.ArmorType.None);
                break;
        }
    }
    public bool CanUseWeapon(ScriptableItem.WeaponType weaponType)
    {
        // If no restrictions defined, allow everything
        if (allowedWeapons == null || allowedWeapons.Count == 0)
            return true;

        // Allow "None" type items (like armor, accessories)
        if (weaponType == ScriptableItem.WeaponType.None)
            return true;

        return allowedWeapons.Contains(weaponType);
    }

    /// <summary>
    /// Check if a skill can be learned at a given player level.
    /// </summary>
    public bool CanLearnSkill(ScriptableSkill skill, int playerLevel)
    {
        if (skill == null)
            return false;

        // If no classSkills defined, allow all
        if (classSkills == null || classSkills.Count == 0)
            return true;

        foreach (var entry in classSkills)
        {
            if (entry.skill == skill && playerLevel >= entry.requiredLevel)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Get all skills available at a specific level.
    /// </summary>
    public List<ScriptableSkill> GetSkillsAtLevel(int level)
    {
        List<ScriptableSkill> available = new List<ScriptableSkill>();
        foreach (var entry in classSkills)
        {
            if (entry.requiredLevel <= level)
                available.Add(entry.skill);
        }
        return available;
    }

    /// <summary>
    /// Calculate health at a specific level.
    /// </summary>
    public int GetHealthAtLevel(int level)
    {
        return baseHealth + Mathf.RoundToInt(healthPerLevel * (level - 1));
    }

    /// <summary>
    /// Calculate mana at a specific level.
    /// </summary>
    public int GetManaAtLevel(int level)
    {
        return baseMana + Mathf.RoundToInt(manaPerLevel * (level - 1));
    }
}