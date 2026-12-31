using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UMA.CharacterSystem;
using UMA;

namespace uMMORPG
{
    /// <summary>
    /// Drop this component anywhere on (or under) the UICharacterCreation panel.
    /// It watches the class Dropdown and spawns a live 3D UMA preview at
    /// <see cref="previewLocation"/> whenever the selection changes.
    ///
    /// While the creation panel is open, the character-selection previews are
    /// hidden so they don't overlap. They are restored when the panel closes.
    ///
    /// UICharacterCreation.cs is NOT modified at all.
    /// </summary>
    public class UICharacterCreationPreview : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The same NetworkManagerMMO already referenced by UICharacterCreation.")]
        public NetworkManagerMMO manager;

        [Tooltip("The class Dropdown from UICharacterCreation - just drag the same one here.")]
        public Dropdown classDropdown;

        [Tooltip("The UICharacterCreation panel root - used to detect when it opens/closes.")]
        public GameObject creationPanel;

        [Header("Preview Location")]
        [Tooltip("Empty GameObject placed where the preview character should stand. " +
                 "Position it in front of a camera that's visible during character creation.")]
        public Transform previewLocation;

        // ── internal state ───────────────────────────────────────────────────────
        private int lastClassIndex = -1;
        private bool lastPanelVisible = false;
        private int previewGeneration = 0;
        private GameObject currentPreview;
        private DynamicCharacterAvatar currentDca; // kept so we can remove the listener on cleanup

        // ── Unity lifecycle ──────────────────────────────────────────────────────
        void Update()
        {
            if (creationPanel == null || classDropdown == null) return;

            bool panelVisible = creationPanel.activeSelf;

            // ── Panel just OPENED ────────────────────────────────────────────────
            if (panelVisible && !lastPanelVisible)
            {
                HideSelectionPreviews();
            }

            // ── Panel just CLOSED ────────────────────────────────────────────────
            if (!panelVisible && lastPanelVisible)
            {
                ClearPreview();
                lastClassIndex = -1;
                RestoreSelectionPreview();
            }

            lastPanelVisible = panelVisible;

            if (!panelVisible) return;

            // ── Dropdown changed while panel is open → rebuild preview ───────────
            if (classDropdown.value != lastClassIndex)
            {
                lastClassIndex = classDropdown.value;
                LoadPreview(lastClassIndex);
            }
        }

        // ── Selection preview hide / restore ─────────────────────────────────────

        /// <summary>Hides every preview sitting in the manager's selection locations.</summary>
        void HideSelectionPreviews()
        {
            if (manager == null || manager.selectionLocations == null) return;

            foreach (Transform location in manager.selectionLocations)
            {
                if (location == null) continue;
                for (int i = 0; i < location.childCount; i++)
                    location.GetChild(i).gameObject.SetActive(false);
            }

            Debug.Log("[CreationPreview] Selection previews hidden.");
        }

        /// <summary>
        /// Shows only the currently selected character preview
        /// (using manager.selection, the same index UICharacterSelectionPanel tracks).
        /// </summary>
        void RestoreSelectionPreview()
        {
            if (manager == null || manager.selectionLocations == null) return;

            int sel = manager.selection;

            var previews = manager.selectionLocations
                .Where(t => t != null && t.childCount > 0)
                .Select(t => t.GetChild(0).gameObject)
                .ToList();

            previews.ForEach(p => p.SetActive(false));

            if (sel >= 0 && sel < previews.Count)
            {
                var active = previews[sel];
                active.SetActive(true);
                active.transform.rotation = Quaternion.Euler(0, 180, 0);
            }
        }


        // ── Creation preview management ──────────────────────────────────────────
        void ClearPreview()
        {
            if (currentDca != null)
            {
                currentDca.CharacterCreated.RemoveListener(OnPreviewRebuilt);
                currentDca = null;
            }
            if (currentPreview != null)
            {
                Destroy(currentPreview);
                currentPreview = null;
            }
        }

        async void LoadPreview(int classIndex)
        {
            if (previewLocation == null) return;
            if (manager == null) return;
            if (classIndex < 0 || classIndex >= manager.playerClasses.Count) return;

            // Bump generation so any in-flight build from a previous class aborts.
            int myGen = ++previewGeneration;

            ClearPreview();

            Player prefab = manager.playerClasses[classIndex];
            if (prefab == null) return;

            // ── Spawn ─────────────────────────────────────────────────────────
            GameObject preview = Instantiate(
                prefab.gameObject,
                previewLocation.position,
                previewLocation.rotation);
            preview.transform.SetParent(previewLocation, worldPositionStays: true);
            preview.SetActive(true);
            currentPreview = preview;

            // ── Components ───────────────────────────────────────────────────
            Player player = preview.GetComponent<Player>();
            battlescripts bs = preview.GetComponent<battlescripts>();
            PlayerEquipment pe = preview.GetComponent<PlayerEquipment>();

            if (player == null || bs == null || pe == null)
            {
                Debug.LogWarning("[CreationPreview] Prefab missing Player / battlescripts / PlayerEquipment.");
                ClearPreview(); return;
            }
            if (player.nameOverlay != null)
                player.nameOverlay.gameObject.SetActive(false);
            DynamicCharacterAvatar dca = preview.GetComponentInChildren<DynamicCharacterAvatar>(true);
            if (dca == null)
            {
                Debug.LogWarning("[CreationPreview] Prefab has no DynamicCharacterAvatar.");
                ClearPreview(); return;
            }

            // Wire helpers (mirrors what LoadPreview in NetworkManagerMMO does)
            bs.dca = dca;
            bs.pe = pe;
            bs.isPreviewMode = true;
            player.name = "CreationPreview";
            currentDca = dca; // store so ClearPreview can remove the listener

            // ── Default starter equipment from slotInfo ───────────────────────
            pe.slots.Clear();
            for (int i = 0; i < pe.slotInfo.Length; i++)
            {
                EquipmentInfo info = pe.slotInfo[i];
                pe.slots.Add(info.defaultItem.item != null
                    ? new ItemSlot(new Item(info.defaultItem.item), info.defaultItem.amount)
                    : new ItemSlot());
            }

            // ── Wait for initial UMA base build ───────────────────────────────
            bool baseDone = false;
            UnityEngine.Events.UnityAction<UMAData> onBase = null;
            onBase = _ => { baseDone = true; dca.CharacterCreated.RemoveListener(onBase); };
            dca.CharacterCreated.AddListener(onBase);
            dca.BuildCharacter();

            float elapsed = 0f;
            while (!baseDone && elapsed < 10f)
            {
                await System.Threading.Tasks.Task.Delay(50);
                elapsed += 0.05f;
                if (myGen != previewGeneration || currentPreview == null) return;
            }
            if (!baseDone) dca.CharacterCreated.RemoveListener(onBase);
            if (myGen != previewGeneration || currentPreview == null) return;

            // ── Equipment visuals (UMA wardrobe / costume) ────────────────────
            for (int i = 0; i < pe.slots.Count; i++)
                bs.RefreshLocationdatacostume(i);

            bool equipDone = false;
            UnityEngine.Events.UnityAction<UMAData> onEquip = null;
            onEquip = _ => { equipDone = true; dca.CharacterCreated.RemoveListener(onEquip); };
            dca.CharacterCreated.AddListener(onEquip);
            bs.RefreshUMAEquipmentVisuals();

            elapsed = 0f;
            while (!equipDone && elapsed < 10f)
            {
                await System.Threading.Tasks.Task.Delay(50);
                elapsed += 0.05f;
                if (myGen != previewGeneration || currentPreview == null) return;
            }
            if (!equipDone) dca.CharacterCreated.RemoveListener(onEquip);
            if (myGen != previewGeneration || currentPreview == null) return;

            // ── Animator final state ──────────────────────────────────────────
            bs.cachedAnimators = bs.GetComponentsInChildren<Animator>().ToArray();

            bool rightHand = pe.slots.Count > 22 && pe.slots[22].amount != 0;
            bool leftHand = pe.slots.Count > 23 && pe.slots[23].amount != 0;

            foreach (Animator anim in bs.cachedAnimators)
            {
                if (anim == null) continue;
                anim.SetBool("OnGround", true);
                anim.SetBool("closeRight", rightHand);
                anim.SetBool("closeLeft", leftHand);
            }

            // Jetpack off
            var jet = bs.jet;
            if (jet != null && jet.equipmentObject != null)
                jet.equipmentObject.SetActive(false);

            // Wing animators
            RuntimeAnimatorController wingCtrl =
                Resources.Load<RuntimeAnimatorController>("Controllers/capewingcontroller");
            if (wingCtrl != null)
            {
                foreach (Animator a in preview.GetComponentsInChildren<Animator>())
                {
                    if (a == null || !a.gameObject.CompareTag("wings")) continue;

                    Transform origParent = a.transform.parent;
                    Vector3 origPos = a.transform.localPosition;
                    Quaternion origRot = a.transform.localRotation;
                    a.transform.parent = null;

                    a.avatar = null;
                    a.applyRootMotion = false;
                    a.runtimeAnimatorController = wingCtrl;
                    a.enabled = true;
                    a.Rebind();
                    a.Update(0f);

                    a.transform.parent = origParent;
                    a.transform.localPosition = origPos;
                    a.transform.localRotation = origRot;
                }
            }

            // Destroy the nameplate entirely - SetActive(false) can be undone by
            // whatever external manager calls UpdateOverlays every ~20s. Destroy cannot.
            

            // Kill everything on the preview so nothing can modify it after this
            // point. Whatever has a ~20s timer (coroutine, Invoke, or Update on
            // any component) gets stopped here. Animators are NOT MonoBehaviours
            // so they keep playing the idle animation normally.
            foreach (MonoBehaviour mb in preview.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null)
                {
                    mb.StopAllCoroutines();
                    mb.CancelInvoke();
                    mb.enabled = false;
                }
            }
            // Re-enable THIS component so our Update (panel/dropdown watching) keeps running.
            this.enabled = true;

            // UMA may fire CharacterCreated again ~20s later (a background rebuild),
            // which recreates the hierarchy and undoes all our cleanup. Register a
            // persistent listener so we re-apply everything after every future rebuild.
            dca.CharacterCreated.AddListener(OnPreviewRebuilt);

            Debug.Log($"[CreationPreview] Preview ready: {prefab.name}");
        }

        /// <summary>
        /// Called every time UMA rebuilds the preview character (can happen multiple
        /// times). Re-applies nameplate destroy and MonoBehaviour shutdown so a
        /// background rebuild can never undo our cleanup.
        /// </summary>
        void OnPreviewRebuilt(UMAData umaData)
        {
            if (currentPreview == null) return;

            Player player = currentPreview.GetComponent<Player>();
            if (player == null) return;

            Debug.Log("[CreationPreview] UMA rebuilt - re-applying cleanup.");

            if (player.nameOverlay != null)
                Destroy(player.nameOverlay.gameObject);

            foreach (MonoBehaviour mb in currentPreview.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null)
                {
                    mb.StopAllCoroutines();
                    mb.CancelInvoke();
                    mb.enabled = false;
                }
            }
            this.enabled = true;
        }
    }
}