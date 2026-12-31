using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using UMA.CharacterSystem;
using uMMORPG;
using System;
using System.Security.Cryptography;
using UnityEngine.SceneManagement;

public class MyEquipmentPreviewer : MonoBehaviour
{
    [SerializeField] float rotationSpeed = 15f;
    [SerializeField] public Player prefab;
    [SerializeField] public Player currentPreview;
    UIEquipmentPreview previewWindow;
    [SerializeField] public NetworkManagerMMO manager;
    [SerializeField] Transform cameraPivotX;
    [SerializeField] public DynamicCharacterAvatar DCA;
    public battlescripts bs;
    public PlayerEquipment pe;
    public Camera cam;

    // ── Animator Controllers (assign in Inspector or loaded from Resources) ──
    [SerializeField] public RuntimeAnimatorController humanAnimatorController;   // Glad / Wizard / Brawler / Assassin / Ranger
    [SerializeField] public RuntimeAnimatorController orcAnimatorController;     // Orc / ORCY

    // Per-class overrides – leave null to fall back to the shared human controller above
    [SerializeField] public RuntimeAnimatorController wizardAnimatorController;
    [SerializeField] public RuntimeAnimatorController brawlerAnimatorController;
    [SerializeField] public RuntimeAnimatorController assassinAnimatorController;
    [SerializeField] public RuntimeAnimatorController rangerAnimatorController;

    // ── Avatars ──
    [SerializeField] public Avatar humanAvatar;
    [SerializeField] public Avatar orcAvatar;

    // ── Camera presets per race ──
    [System.Serializable]
    public struct CameraPreset
    {
        public float orthographicSize;
        public float pivotY;
    }
    [SerializeField] CameraPreset orcCameraPreset = new CameraPreset { orthographicSize = 0.8f, pivotY = 0.75f };
    [SerializeField] CameraPreset humanCameraPreset = new CameraPreset { orthographicSize = 1.2f, pivotY = 1.15f };

    Player player => Player.localPlayer;
    private Animator[] previewAnimators;
    ItemSlot[] previewingSlots;
    private string baseUmaDna;
    private Scene previewScene;
    private bool isInitialized = false;

    // ────────────────────────────────────────────────────────────────────────────
    #region Helpers

    /// <summary>Returns the player's class name (matches the prefab name in playerClasses).</summary>
    string GetPlayerClassName()
    {
        // uMMORPG Player.className returns the prefab/class name
        return player != null ? player.className : string.Empty;
    }

    /// <summary>Returns true when the player's UMA race name contains "orc".</summary>
    bool PlayerIsOrc()
    {
        var dca = player?.GetComponentInChildren<DynamicCharacterAvatar>();
        string race = dca?.umaData?.umaRecipe?.GetRace()?.name?.ToLower() ?? string.Empty;
        return race.Contains("orc");
    }

    RuntimeAnimatorController PickAnimatorForClass(string className)
    {
        // Check explicit per-class overrides first, then fall back to shared human controller
        switch (className.ToLower())
        {
            case "orcy":
                return orcAnimatorController;
            case "wizard":
                return wizardAnimatorController != null ? wizardAnimatorController : humanAnimatorController;
            case "brawler":
                return brawlerAnimatorController != null ? brawlerAnimatorController : humanAnimatorController;
            case "assassin":
                return assassinAnimatorController != null ? assassinAnimatorController : humanAnimatorController;
            case "ranger":
                return rangerAnimatorController != null ? rangerAnimatorController : humanAnimatorController;
            default: // "Glad" and anything else
                return humanAnimatorController;
        }
    }

    Avatar PickAvatarForClass(string className)
    {
        return className.ToLower() == "orcy" ? orcAvatar : humanAvatar;
    }

    #endregion

    // ────────────────────────────────────────────────────────────────────────────
    #region Unity Messages

    public void Update() { }

    private void OnEnable()
    {
        isInitialized = false;
        previewScene = gameObject.scene;

        if (player == null)
        {
            Debug.LogWarning("[Preview] Local player is not ready yet.");
            return;
        }

        previewWindow ??= FindFirstObjectByType<UIEquipmentPreview>();

        if (player.equipment?.slots == null)
        {
            Debug.LogWarning("[Preview] Player equipment not ready.");
            return;
        }

        previewingSlots = player.equipment.slots.ToArray();

        if (manager == null)
        {
            manager = NetworkManager.singleton as NetworkManagerMMO;
            if (manager == null) { Debug.LogError("[Preview] NetworkManagerMMO not found!"); return; }
        }

        LoadAnimatorControllersIfMissing();

        // ── Pick the correct prefab by class name ──────────────────────────────
        string className = GetPlayerClassName();
        Debug.Log($"[Preview] Player class: '{className}'");

        Player actualPlayerPrefab = manager.playerClasses.Find(p => p.name == className);

        if (actualPlayerPrefab == null)
        {
            Debug.LogWarning($"[Preview] No prefab found for class '{className}'. Falling back to first available prefab.");
            actualPlayerPrefab = manager.playerClasses.Count > 0 ? manager.playerClasses[0] : null;
        }

        if (actualPlayerPrefab == null)
        {
            Debug.LogError("[Preview] No player prefabs available in NetworkManager!");
            return;
        }

        prefab = actualPlayerPrefab;
        Debug.Log($"[Preview] Using prefab: {prefab.name}");

        // ── Instantiate preview ────────────────────────────────────────────────
        if (currentPreview != null) { Destroy(currentPreview.gameObject); currentPreview = null; }

        GameObject previewObj = Instantiate(prefab.gameObject, transform.position, transform.rotation, transform);
        if (previewObj == null) { Debug.LogError("[Preview] Failed to instantiate preview object!"); return; }

        previewObj.hideFlags = HideFlags.DontSave;
        DisableNetworkComponents(previewObj);

        currentPreview = previewObj.GetComponent<Player>();
        if (currentPreview == null)
        {
            Debug.LogError("[Preview] Preview prefab missing Player component.");
            Destroy(previewObj);
            return;
        }

        pe = currentPreview.GetComponent<PlayerEquipment>();
        bs = currentPreview.GetComponent<battlescripts>();

        if (pe == null || bs == null)
        {
            Debug.LogError("[Preview] Preview missing required components (PlayerEquipment or battlescripts)!");
            Destroy(currentPreview.gameObject); currentPreview = null;
            return;
        }

        currentPreview.name = "Previewer";
        currentPreview.equipment.slots.Clear();
        currentPreview.equipment.slots.AddRange(previewingSlots);

        DCA = currentPreview.GetComponentInChildren<DynamicCharacterAvatar>();
        if (DCA == null)
        {
            Debug.LogError("[Preview] DynamicCharacterAvatar missing on preview prefab.");
            Destroy(currentPreview.gameObject); currentPreview = null;
            return;
        }

        previewAnimators = bs?.cachedAnimators ?? currentPreview.GetComponentsInChildren<Animator>();

        SetupAnimators(className);

        // ── Copy UMA appearance from live player ───────────────────────────────
        var originalDCA = player.GetComponentInChildren<DynamicCharacterAvatar>();
        if (originalDCA?.umaData?.umaRecipe?.GetRace() == null)
        {
            Debug.LogError("[Preview] Original player UMA recipe / race missing.");
            return;
        }

        try { baseUmaDna = originalDCA.GetCurrentRecipe(); }
        catch (Exception ex) { Debug.LogError("[Preview] Failed to get UMA recipe: " + ex); baseUmaDna = null; }

        DCA.umaData.umaRecipe = originalDCA.umaData.umaRecipe;
        DCA.BuildCharacter(true);
        Debug.Log("[Preview] UMA recipe applied.");

        RefreshPreviewEquipmentVisuals();
        CleanUpPreview();
        DCA.BuildCharacter();
        SetLayerRecursively(currentPreview.transform, 6);
        ApplyPlayerCosmetics();

        isInitialized = true;
        Debug.Log("[Preview] ✅ Initialization complete!");
    }

    private void OnDisable()
    {
        Debug.Log("[Preview] OnDisable called");
        isInitialized = false;

        if (currentPreview != null) { Destroy(currentPreview.gameObject); currentPreview = null; }

        previewAnimators = null;
        DCA = null;
        bs = null;
        pe = null;
    }

    #endregion

    // ────────────────────────────────────────────────────────────────────────────
    #region Setup

    void LoadAnimatorControllersIfMissing()
    {
        TryLoadController(ref humanAnimatorController,
            "mymancontrollerhotfixes", "Animators/mymancontrollerhotfixes");

        TryLoadController(ref orcAnimatorController,
            "orcyhotfixes12-18-2025", "Animators/orcyhotfixes12-18-2025");

        // Per-class controllers: only load from Resources if a named file exists
        // (leave null to fall back to humanAnimatorController)
        TryLoadController(ref wizardAnimatorController, "wizardAnimatorController", "Animators/wizardAnimatorController", warnIfMissing: false);
        TryLoadController(ref brawlerAnimatorController, "brawlerAnimatorController", "Animators/brawlerAnimatorController", warnIfMissing: false);
        TryLoadController(ref assassinAnimatorController, "assassinAnimatorController", "Animators/assassinAnimatorController", warnIfMissing: false);
        TryLoadController(ref rangerAnimatorController, "rangerAnimatorController", "Animators/rangerAnimatorController", warnIfMissing: false);

        TryLoadAvatar(ref orcAvatar, "orcy1-10-2026Avatar", "Avatars/orcy1-10-2026Avatar");
    }

    void TryLoadController(ref RuntimeAnimatorController field, string name, string path, bool warnIfMissing = true)
    {
        if (field != null) return;
        field = Resources.Load<RuntimeAnimatorController>(name)
             ?? Resources.Load<RuntimeAnimatorController>(path);
        if (field == null && warnIfMissing)
            Debug.LogError($"[Preview] Could not find animator controller '{name}' in Resources.");
    }

    void TryLoadAvatar(ref Avatar field, string name, string path)
    {
        if (field != null) return;
        field = Resources.Load<Avatar>(name) ?? Resources.Load<Avatar>(path);
        if (field == null)
            Debug.LogError($"[Preview] Could not find avatar '{name}' in Resources.");
    }

    /// <summary>Applies the correct animator controller and avatar for <paramref name="className"/>.</summary>
    void SetupAnimators(string className)
    {
        if (previewAnimators == null || previewAnimators.Length == 0)
        {
            Debug.LogWarning("[Preview] No animators found on preview character!");
            return;
        }

        RuntimeAnimatorController targetController = PickAnimatorForClass(className);
        Avatar targetAvatar = PickAvatarForClass(className);

        if (targetController == null)
        {
            Debug.LogError($"[Preview] ❌ No animator controller resolved for class '{className}'");
            return;
        }

        Debug.Log($"[Preview] Applying controller '{targetController.name}' (avatar: {targetAvatar?.name ?? "none"}) for class '{className}'");

        int updated = 0;

        void ApplyToAnimator(Animator anim)
        {
            if (anim == null) return;
            string before = anim.runtimeAnimatorController?.name ?? "NULL";
            anim.runtimeAnimatorController = null;
            anim.runtimeAnimatorController = targetController;
            if (targetAvatar != null) anim.avatar = targetAvatar;
            anim.keepAnimatorStateOnDisable = true;
            anim.Rebind();
            anim.Update(0f);
            string after = anim.runtimeAnimatorController?.name ?? "NULL";
            updated++;
            Debug.Log($"[Preview]   {anim.gameObject.name}: {before} → {after} {(after == targetController.name ? "✅" : "❌")}");
        }

        foreach (Animator anim in previewAnimators) ApplyToAnimator(anim);

        if (DCA != null) ApplyToAnimator(DCA.GetComponent<Animator>());

        // ── Camera adjustment ──────────────────────────────────────────────────
        bool isOrc = className.ToLower() == "orcy";
        ApplyCameraPreset(isOrc ? orcCameraPreset : humanCameraPreset);

        // Disable main animator until preview window opens
        Animator main = currentPreview.GetComponent<Animator>();
        if (main != null) { main.enabled = false; }

        Debug.Log($"[Preview] ✅ {updated} animators configured for class '{className}'.");
        StartCoroutine(VerifyAnimatorsAfterFrame(targetController.name));
    }

    void ApplyCameraPreset(CameraPreset preset)
    {
        if (cam == null || cameraPivotX == null) return;
        cam.orthographicSize = preset.orthographicSize;
        Vector3 p = cameraPivotX.localPosition;
        p.y = preset.pivotY;
        cameraPivotX.localPosition = p;
    }

    IEnumerator VerifyAnimatorsAfterFrame(string expectedName)
    {
        yield return null;
        Debug.Log("[Preview] === POST-FRAME VERIFICATION ===");
        if (previewAnimators == null) yield break;
        foreach (var anim in previewAnimators)
        {
            if (anim == null) continue;
            string cur = anim.runtimeAnimatorController?.name ?? "NULL";
            bool ok = cur == expectedName;
            Debug.Log($"[Preview] {anim.gameObject.name}: {cur} (avatar: {anim.avatar?.name ?? "NULL"}) {(ok ? "✅" : "❌ WRONG!")}");
        }
    }

    #endregion

    // ────────────────────────────────────────────────────────────────────────────
    #region Equipment Preview

    public void PreviewEquipmentItem(EquipmentItem itemData)
    {
        Debug.Log($"[Preview] PreviewEquipmentItem: {itemData?.name ?? "NULL"}");

        if (!isInitialized || currentPreview == null)
        {
            Debug.LogWarning("[Preview] Not initialized – attempting init…");
            OnEnable();
            if (!isInitialized || currentPreview == null)
            {
                Debug.LogError("[Preview] Init failed.");
                return;
            }
        }

        previewWindow?.Open();

        // Re-enable main animator
        Animator mainAnim = currentPreview.GetComponent<Animator>();
        if (mainAnim != null) { mainAnim.enabled = true; mainAnim.Rebind(); mainAnim.Update(0f); }

        if (itemData == null) { Debug.LogWarning("[Preview] ItemData is null."); return; }
        if (player?.equipment == null) { Debug.LogWarning("[Preview] Player equipment is null."); return; }

        if (previewingSlots == null || previewingSlots.Length != player.equipment.slots.Count)
            previewingSlots = player.equipment.slots.ToArray();

        // Sync weapon-hand animator bools
        if (currentPreview.equipment != null && currentPreview.equipment.slots.Count > 23)
        {
            bool rightClosed = currentPreview.equipment.slots[22].amount != 0;
            bool leftClosed = currentPreview.equipment.slots[23].amount != 0;
            foreach (Animator a in GetComponentsInChildren<Animator>())
            {
                if (a == null) continue;
                a.SetBool("closeRight", rightClosed);
                a.SetBool("closeLeft", leftClosed);
            }
        }

        int targetSlot = -1;

        if (UIAppearances.singleton != null)
        {
            if (UIAppearances.singleton.currentTab == AppearanceTab.Mainhand) targetSlot = 22;
            else if (UIAppearances.singleton.currentTab == AppearanceTab.Offhand) targetSlot = 23;
        }

        if (targetSlot == -1)
        {
            for (int i = 0; i < previewingSlots.Length; i++)
            {
                EquipmentInfo info = ((PlayerEquipment)player.equipment).slotInfo[i];
                if (info.requiredCategory == itemData.category) { targetSlot = i; break; }
            }
        }

        if (targetSlot >= 0 && targetSlot < previewingSlots.Length)
        {
            previewingSlots[targetSlot] = new ItemSlot { amount = 1, item = new Item(itemData) };
            Debug.Log($"[Preview] ✅ Assigned '{itemData.name}' to slot {targetSlot}");

            currentPreview.equipment.slots.Clear();
            currentPreview.equipment.slots.AddRange(previewingSlots);

            RefreshPreviewEquipmentVisuals();
            CleanUpPreview();
        }
        else
        {
            Debug.LogWarning($"[Preview] No valid slot found for '{itemData.name}'");
        }
    }

    void RefreshPreviewEquipmentVisuals()
    {
        if (currentPreview == null || DCA == null) return;

        bs ??= currentPreview.GetComponent<battlescripts>();
        pe ??= currentPreview.equipment as PlayerEquipment;

        for (int i = 0; i < previewingSlots.Length; i++)
        {
            ItemSlot slot = previewingSlots[i];
            if (slot.amount <= 0) continue;

            ScriptableItem baseItem = slot.item.dataCostume ?? slot.item.data;

            if (baseItem is EquipmentItem eq)
                DCA.SetSlot(eq.maleUmaRecipe ?? eq.femaleUmaRecipe);
            else if (baseItem is WeaponItem wp)
                DCA.SetSlot(wp.maleUmaRecipe ?? wp.femaleUmaRecipe);
        }

        for (int i = 0; i < previewingSlots.Length; i++)
        {
            ItemSlot slot = previewingSlots[i];
            if (slot.amount > 0 && slot.item.dataCostume != null)
                bs?.RefreshLocationdatacostume(i);
            else
                pe?.RefreshLocation(i);
        }

        if (bs != null)
        {
            bs.CURRENT_HOLSTER_STATE = HOLSTER_STATE.DRAWN;
            bs.HandleHolsterLogic();
        }

        DCA.BuildCharacter();
        ApplyPlayerCosmetics();
    }

    void ApplyPlayerCosmetics()
    {
        if (player == null || DCA == null) return;

        var playerDCA = player.GetComponentInChildren<DynamicCharacterAvatar>();
        if (playerDCA?.umaData == null) return;

        DCA.ClearSlots();

        // Equipment appearance
        if (currentPreview.equipment is PlayerEquipment)
        {
            for (int i = 0; i < previewingSlots.Length; i++)
            {
                var slot = previewingSlots[i];
                if (slot.amount <= 0 || slot.item.data == null) continue;

                ScriptableItem baseItem = slot.item.dataCostume ?? slot.item.data;
                if (baseItem is EquipmentItem eq)
                    DCA.SetSlot(eq.maleUmaRecipe ?? eq.femaleUmaRecipe);
                else if (baseItem is WeaponItem wp)
                    DCA.SetSlot(wp.maleUmaRecipe ?? wp.femaleUmaRecipe);
            }
        }

        // Cosmetic slots (hair, beard, etc.)
        string[] cosmeticSlots = { "Hair", "Beard", "Eyebrows" };
        foreach (string slotName in cosmeticSlots)
        {
            if (playerDCA.WardrobeRecipes.TryGetValue(slotName, out var recipe))
                DCA.SetSlot(recipe);
        }

        // Colors
        foreach (var color in playerDCA.characterColors.Colors)
            DCA.SetColor(color.name, color.color);

        DCA.BuildCharacter(true);
    }

    public void ResetToCurrent()
    {
        if (!isInitialized || currentPreview == null || DCA == null)
        {
            Debug.LogWarning("[Preview] Cannot reset – preview not initialized.");
            return;
        }

        string[] targetWardrobeSlots = {
            "Chest", "Legs", "Shoulders", "Gloves", "Feet", "Glasses", "Cigar",
            "Helmet", "Mask", "Tabard", "Shirt", "Tie", "Waist"
        };

        foreach (string slotName in targetWardrobeSlots)
            DCA.ClearSlot(slotName);

        if (!(player.equipment is PlayerEquipment pe)) return;

        ItemSlot[] currentSlots = player.equipment.slots.ToArray();
        for (int i = 0; i < currentSlots.Length; i++)
        {
            ItemSlot slot = currentSlots[i];
            EquipmentInfo info = pe.slotInfo[i];
            if (slot.amount <= 0 || !targetWardrobeSlots.Contains(info.requiredCategory)) continue;

            ScriptableItem baseItem = slot.item.dataCostume ?? slot.item.data;
            if (baseItem is EquipmentItem eq)
                DCA.SetSlot(eq.maleUmaRecipe ?? eq.femaleUmaRecipe);
            else if (baseItem is WeaponItem wp)
                DCA.SetSlot(wp.maleUmaRecipe ?? wp.femaleUmaRecipe);
        }

        if (currentPreview.equipment is PlayerEquipment previewEquipment && player.equipment is PlayerEquipment playerEquipment)
        {
            for (int i = 0; i < previewingSlots.Length; i++)
            {
                ItemSlot playerSlot = playerEquipment.slots[i];
                if (playerSlot.amount == 0)
                {
                    previewingSlots[i] = new ItemSlot();
                    previewEquipment.RefreshLocation(i);
                }
                else if (previewingSlots[i].amount == 0 || !previewingSlots[i].item.Equals(playerSlot.item))
                {
                    previewingSlots[i] = playerSlot;
                    previewEquipment.RefreshLocation(i);
                }
            }
        }

        previewingSlots = pe.slots.ToArray();
        DCA.BuildCharacter();
        previewingSlots = player.equipment.slots.ToArray();
    }

    #endregion

    // ────────────────────────────────────────────────────────────────────────────
    #region Utilities

    void DisableNetworkComponents(GameObject obj)
    {
        foreach (var c in obj.GetComponentsInChildren<NetworkIdentity>(true)) { c.enabled = false; SafeDestroy(c); }
        foreach (var c in obj.GetComponentsInChildren<NetworkTransform>(true)) { c.enabled = false; SafeDestroy(c); }
        foreach (var c in obj.GetComponentsInChildren<NetworkAnimator>(true)) { c.enabled = false; SafeDestroy(c); }
        Debug.Log("[Preview] ✅ Network components removed.");
    }

    void SafeDestroy(UnityEngine.Object obj)
    {
#if UNITY_EDITOR
        if (!UnityEditor.EditorApplication.isPlaying) DestroyImmediate(obj);
        else
#endif
            Destroy(obj);
    }

    void CleanUpPreview()
    {
        if (currentPreview != null)
            SetLayerRecursively(currentPreview.transform, 6);
    }

    void SetLayerRecursively(Transform t, int layer)
    {
        if (t == null) return;
        t.gameObject.layer = layer;
        foreach (Transform child in t) SetLayerRecursively(child, layer);
    }

    public void RotateLeft() => RotateCharacter(-rotationSpeed);
    public void RotateRight() => RotateCharacter(rotationSpeed);

    void RotateCharacter(float angle)
    {
        currentPreview?.transform.Rotate(Vector3.up, angle);
    }

    #endregion
}