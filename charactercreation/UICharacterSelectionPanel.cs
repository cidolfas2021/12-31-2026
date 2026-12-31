using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mirror;
using uMMORPG;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using System.Linq;

namespace GameZero
{
    public class UICharacterSelectionPanel : MonoBehaviour
    {

        // ✅ Public method to call when a character is created
        public void OnCharacterCreated(string characterName)
        {
            newlyCreatedCharacterName = characterName;
            Debug.Log($"📝 Character created: {characterName} - will be selected when list refreshes");
        }

        [Header("References")]
        public NetworkManagerMMO manager;
        public GameObject panel;

        public Button startButton;
        public Button deleteButton;
        public Button createButton;
        public Button quitButton;

        [Header("Character List")]
        public Transform characterListContent;
        public GameObject characterListItemPrefab;
        [Header("Rotation")]
        public Button rotateLeftButton;
        public Button rotateRightButton;
        public float rotationSpeed = 45f; // Degrees per click

        private float targetRotation = 0f;
        private float currentRotationVelocity = 0f;
        private bool isRotating = false;

        private int selectedIndex = -1;
        private GameObject[] currentRows;
        private string newlyCreatedCharacterName = ""; // Track the character we just created

        [Header("Row Colors")]
        public Sprite normalSprite;      // selected/normal sprite
        public Sprite disabledSprite;    // unselected sprite
        public Color selectedColor = Color.black;
        public Color deselectedColor = new Color(0.05f, 0.05f, 0.05f, 1f);

        void Start()
        {
            SetupButtons();
            SetupRotationButtons();
            if (manager != null)
            {
                manager.onClientCharactersAvailable.AddListener(OnCharactersAvailableEvent);
                Debug.Log("✅ Added listener to NetworkManagerMMO.onClientCharactersAvailable");
            }
            else
            {
                Debug.LogError("❌ NetworkManagerMMO reference is NULL! Assign in Inspector.");
            }
        }
        void SetupRotationButtons()
        {
            if (rotateLeftButton != null)
            {
                rotateLeftButton.onClick.RemoveAllListeners();
                rotateLeftButton.onClick.AddListener(RotateLeft);
            }

            if (rotateRightButton != null)
            {
                rotateRightButton.onClick.RemoveAllListeners();
                rotateRightButton.onClick.AddListener(RotateRight);
            }
        }
        void OnDestroy()
        {
            if (manager != null)
                manager.onClientCharactersAvailable.RemoveListener(OnCharactersAvailableEvent);
        }

        void SetupButtons()
        {
            // Start button
            if (startButton != null)
            {
                startButton.onClick.RemoveAllListeners();
                startButton.onClick.AddListener(OnStartButtonClicked);
                startButton.gameObject.SetActive(false); // initially hidden
            }

            // Delete button
            if (deleteButton != null)
            {
                deleteButton.onClick.RemoveAllListeners();
                deleteButton.onClick.AddListener(OnDeleteButtonClicked);
                deleteButton.gameObject.SetActive(false);
            }

            // Create button
            if (createButton != null)
            {
                createButton.onClick.RemoveAllListeners();
                createButton.onClick.AddListener(() =>
                {
                    Debug.Log("Create character clicked");
                    panel.SetActive(false);
                    // Mark that we're creating a new character
                    newlyCreatedCharacterName = ""; // Will be set when character is created
                    // TODO: open your character creation panel
                });
            }

            // Quit button
            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(() =>
                {
                    Debug.Log("Quit button clicked");
                    NetworkManagerMMO.Quit();
                });
            }
        }

        void OnStartButtonClicked()
        {
            if (!NetworkClient.ready)   // ✅ Only call Ready once
                NetworkClient.Ready();

            NetworkClient.Send(new CharacterSelectMsg { index = selectedIndex });
            manager.ClearPreviews();
            panel.SetActive(false);
        }

        void OnDeleteButtonClicked()
        {
            if (selectedIndex < 0 || manager.charactersAvailableMsg.characters == null) return;

            CharactersAvailableMsg.CharacterPreview character = manager.charactersAvailableMsg.characters[selectedIndex];
            if (string.IsNullOrEmpty(character.name)) return;

            Debug.Log($"Delete character: {character.name}");
            NetworkClient.Send(new CharacterDeleteMsg { index = selectedIndex });
        }

        void Update()
        {
            // Enable/disable start & delete buttons based on selection
            bool hasSelection = selectedIndex != -1;
            if (startButton != null) startButton.gameObject.SetActive(hasSelection);
            if (deleteButton != null) deleteButton.gameObject.SetActive(hasSelection);

            // Enable create button if under limit
            if (createButton != null && manager != null && manager.charactersAvailableMsg.characters != null)
            {
                createButton.interactable = manager.charactersAvailableMsg.characters.Length < manager.characterLimit;
            }
        }

        void OnCharactersAvailableEvent(CharactersAvailableMsg msg)
        {
            Debug.Log($"🎉 OnCharactersAvailableEvent: {msg.characters?.Length ?? 0} characters");
            if (msg.characters == null || msg.characters.Length == 0) return;

            // ✅ Wait a frame for NetworkManager to spawn all previews
            StartCoroutine(OnCharactersAvailableDelayed(msg));
        }

        System.Collections.IEnumerator OnCharactersAvailableDelayed(CharactersAvailableMsg msg)
        {
            // Wait for end of frame to ensure all previews are spawned
            yield return new WaitForEndOfFrame();

            // ✅ WAIT for previews to actually spawn (give NetworkManager time)
            float timeout = 2f;
            float elapsed = 0f;
            int expectedCount = msg.characters.Length;

            while (elapsed < timeout)
            {
                int spawnedCount = CountSpawnedPreviews();
                Debug.Log($"Waiting for previews... {spawnedCount}/{expectedCount} spawned");

                if (spawnedCount >= expectedCount)
                {
                    Debug.Log("✅ All previews spawned!");
                    break;
                }

                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
            }

            // ✅ Rebind ALL animators for ALL previews when characters become available
            RebindAllPreviewAnimators();

            // ✅ Check if previews exist BEFORE showing panel
            Debug.Log($"Checking previews in {manager.selectionLocations.Length} locations:");
            for (int i = 0; i < manager.selectionLocations.Length; i++)
            {
                Transform loc = manager.selectionLocations[i];
                Debug.Log($"  Location {i}: {loc.childCount} children");
                if (loc.childCount > 0)
                {
                    GameObject child = loc.GetChild(0).gameObject;
                    Debug.Log($"    Child: {child.name}, active: {child.activeSelf}");
                }
            }

            panel.SetActive(true);
            BuildCharacterList();
        }

        // ✅ NEW helper method
        int CountSpawnedPreviews()
        {
            if (manager == null || manager.selectionLocations == null) return 0;

            int count = 0;
            foreach (Transform location in manager.selectionLocations)
            {
                if (location != null && location.childCount > 0)
                    count++;
            }
            return count;
        }

        void RebindAllPreviewAnimators()
        {
            if (manager == null || manager.selectionLocations == null) return;

            foreach (Transform location in manager.selectionLocations)
            {
                if (location == null || location.childCount == 0) continue;

                GameObject preview = location.GetChild(0).gameObject;
                Player player = preview.GetComponent<Player>();

                if (player != null)
                {
                    // Rebind all Animators on this preview
                    Animator[] animators = preview.GetComponentsInChildren<Animator>(true);
                    foreach (Animator anim in animators)
                    {
                        if (anim != null)
                        {
                            anim.Rebind();
                            Debug.Log($"✅ Rebound animator on {preview.name}");
                        }
                    }
                }
            }
        }

        void HideDefaultPreviews()
        {
            if (manager == null || manager.selectionLocations == null) return;

            foreach (Transform location in manager.selectionLocations)
            {
                if (location == null) continue;

                foreach (Transform child in location)
                    child.gameObject.SetActive(false);
            }
        }

        void BuildCharacterList()
        {
            if (manager == null || manager.charactersAvailableMsg.characters == null) return;
            if (characterListItemPrefab == null || characterListContent == null) return;

            foreach (Transform child in characterListContent)
                Destroy(child.gameObject);

            var characters = manager.charactersAvailableMsg.characters;

            // ✅ SAFETY CHECK: Don't try to select if no previews spawned yet
            int previewCount = CountSpawnedPreviews();
            if (previewCount == 0)
            {
                Debug.LogWarning("⚠️ No previews spawned yet - skipping selection");
                return;
            }

            // ✅ Remember the previously selected character name (if any)
            string previouslySelectedName = "";
            if (selectedIndex >= 0 && selectedIndex < characters.Length)
            {
                previouslySelectedName = characters[selectedIndex].name;
            }

            currentRows = new GameObject[characters.Length];

            for (int i = 0; i < characters.Length; i++)
            {
                int index = i;
                var item = Instantiate(characterListItemPrefab, characterListContent, false);
                currentRows[i] = item;

                item.SetActive(true);
                var nameText = item.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
                if (nameText != null) nameText.text = characters[i].name;

                var levelText = item.transform.Find("Level")?.GetComponent<TextMeshProUGUI>();
                if (levelText != null) levelText.text = "Lvl " + characters[i].level;

                var classText = item.transform.Find("Class")?.GetComponent<TextMeshProUGUI>();
                if (classText != null)
                {
                    classText.text = characters[i].className;

                    // Look up class data in the ScriptableObject list
                    PlayerClassData classData = manager.playerClassData.Find(c => c.className == characters[i].className);
                    if (classData != null)
                    {
                        classText.color = classData.classColor; // ✅ Correct
                    }
                    else
                    {
                        classText.color = Color.white; // fallback
                    }
                }





                var classIcon = item.transform.Find("ClassIcon")?.GetComponent<Image>();
                if (classIcon != null)
                {
                    Player classPrefab = manager.playerClasses.Find(p => p.name == characters[i].className);
                    classIcon.sprite = classPrefab != null ? classPrefab.classIcon : null;
                    classIcon.enabled = classIcon.sprite != null;
                }

                // Row button
                var button = item.GetComponent<Button>();
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => SelectCharacter(index));
                }
            }

            // ✅ Smart selection logic
            if (characters.Length > 0)
            {
                int indexToSelect = -1;

                // Priority 1: If a new character was just created, select it
                if (!string.IsNullOrEmpty(newlyCreatedCharacterName))
                {
                    for (int i = 0; i < characters.Length; i++)
                    {
                        if (characters[i].name == newlyCreatedCharacterName)
                        {
                            indexToSelect = i;
                            Debug.Log($"✅ Selecting newly created character: {newlyCreatedCharacterName} at index {i}");
                            newlyCreatedCharacterName = ""; // Clear it after use
                            break;
                        }
                    }
                }

                // Priority 2: If we had a previous selection, try to keep it
                if (indexToSelect == -1 && !string.IsNullOrEmpty(previouslySelectedName))
                {
                    for (int i = 0; i < characters.Length; i++)
                    {
                        if (characters[i].name == previouslySelectedName)
                        {
                            indexToSelect = i;
                            break;
                        }
                    }
                }

                // Priority 3: Default to the last character (newest by position)
                if (indexToSelect == -1)
                {
                    indexToSelect = characters.Length - 1;
                }

                SelectCharacter(indexToSelect);
            }
        }

        void SelectCharacter(int index)
        {
            selectedIndex = index;
            manager.selection = index;

            // Update row colors
            UpdateRowColors();

            // Update preview
            ShowSelectedPreview(index);
        }

        // ✅ FIXED: Now changes both sprite AND color tint
        void UpdateRowColors()
        {
            if (currentRows == null) return;

            for (int i = 0; i < currentRows.Length; i++)
            {
                var btn = currentRows[i].GetComponent<Button>();
                if (btn == null) continue;

                var img = btn.GetComponent<Image>();
                if (img == null) continue;

                if (i == selectedIndex)
                {
                    // ✅ SELECTED: Bright and highlighted
                    btn.interactable = true;
                    img.sprite = normalSprite;
                    img.color = selectedColor;  // ✅ Make it bright
                    btn.Select();
                }
                else
                {
                    // ✅ DESELECTED: Darker/dimmed
                    btn.interactable = true;
                    img.sprite = disabledSprite;
                    img.color = deselectedColor;  // ✅ Make it darker
                }
            }
        }

        void ShowSelectedPreview(int index)
        {
            Debug.Log($"ShowSelectedPreview called with index: {index}");

            if (manager == null || manager.selectionLocations == null)
            {
                Debug.LogError("Manager or selectionLocations is null!");
                return;
            }

            List<GameObject> allPreviews = new List<GameObject>();

            foreach (Transform location in manager.selectionLocations)
            {
                if (location != null && location.childCount > 0)
                {
                    GameObject preview = location.GetChild(0).gameObject;
                    allPreviews.Add(preview);
                    Debug.Log($"Found preview: {preview.name} at location {location.name}");
                }
            }

            Debug.Log($"Total previews found: {allPreviews.Count}");

            // ✅ SAFETY: If no previews, don't continue
            if (allPreviews.Count == 0)
            {
                Debug.LogError("❌ No previews available yet!");
                return;
            }

            // Hide ALL previews first
            foreach (GameObject preview in allPreviews)
            {
                preview.SetActive(false);
                Debug.Log($"Hiding preview: {preview.name}");
            }

            // Show the selected one if it exists
            if (index >= 0 && index < allPreviews.Count)
            {
                GameObject selectedPreview = allPreviews[index];
                selectedPreview.SetActive(true);
                targetRotation = 180f;
                selectedPreview.transform.rotation = Quaternion.Euler(0, 180, 0);

                // ✅ FIX: Force refresh equipment visuals before applying enchants
                Player player = selectedPreview.GetComponent<Player>();
                if (player != null)
                {
                    battlescripts bs = player.GetComponent<battlescripts>();
                    if (bs != null)
                    {
                        bs.StopAllCoroutines();
                        // ✅ Force weapon refresh first, then apply enchants
                        StartCoroutine(RefreshPreviewEquipment(player, bs));
                    }
                }
                Debug.Log($"✅ Showing preview for {selectedPreview.name}");
            }
            else
            {
                Debug.LogError($"Index {index} out of range for {allPreviews.Count} previews!");
            }
        }


        // ✅ NEW: Helper coroutine to refresh preview equipment properly
        System.Collections.IEnumerator RefreshPreviewEquipment(Player player, battlescripts bs)
        {
            yield return null;

            PlayerEquipment pe = player.GetComponent<PlayerEquipment>();
            if (pe != null)
            {
                for (int i = 0; i < pe.slots.Count; ++i)
                {
                    ItemSlot slot = pe.slots[i];
                    if (i == 22 || i == 23)
                    {
                        if (slot.amount > 0 && slot.item.dataCostume != null)
                            bs.RefreshLocationdatacostume(i);
                        else
                            pe.RefreshLocation(i);
                    }
                }
            }

            yield return new WaitForSeconds(0.3f);

            var holsterField = bs.GetType().GetField("CURRENT_HOLSTER_STATE");
            if (holsterField != null)
                holsterField.SetValue(bs, (byte)1);
            bs.HandleHolsterLogic();

            yield return new WaitForSeconds(0.2f);

            // ✅ Apply stance RIGHT HERE before enchants start
            bs.isPreviewMode = true;
            bs.cachedAnimators = bs.GetComponentsInChildren<Animator>().ToArray();
            WeaponItem previewMain = bs.GetWeaponInSlot(battlescripts.PRIMARY_WEAPON_SLOT);
            WeaponItem previewOff = bs.GetWeaponInSlot(battlescripts.SECONDARY_WEAPON_SLOT);
            bs.ApplyStance(previewMain, previewOff);

            // ✅ Let enchants run in the background - don't wait for them
            bs.StartCoroutine(bs.ApplyEnchantsAfterInitialLoad());
        }

        // ✅ ADD THESE METHODS AT THE END OF THE CLASS

        void RotateLeft()
        {
            RotateCurrentPreview(-rotationSpeed);
        }

        void RotateRight()
        {
            RotateCurrentPreview(rotationSpeed);
        }

        void RotateCurrentPreview(float angle)
        {
            if (selectedIndex < 0 || manager == null || manager.selectionLocations == null)
                return;

            // Get the currently visible preview
            if (selectedIndex >= manager.selectionLocations.Length)
                return;

            Transform location = manager.selectionLocations[selectedIndex];
            if (location == null || location.childCount == 0)
                return;

            GameObject preview = location.GetChild(0).gameObject;
            if (preview != null && preview.activeSelf)
            {
                preview.transform.Rotate(Vector3.up, angle, Space.World);
                Debug.Log($"Rotated preview {preview.name} by {angle} degrees");
            }
        }
    }
}