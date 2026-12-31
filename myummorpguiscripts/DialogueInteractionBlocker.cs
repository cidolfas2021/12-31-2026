using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace uMMORPG
{
    public class DialogueInteractionBlocker : MonoBehaviour
    {
        public static DialogueInteractionBlocker singleton;

        [Header("Dialogue Roots")]
        [Tooltip("Any UI root that should block world clicks")]
        public GameObject[] dialogueRoots;

        [Header("Debug")]
        public bool debugMode = false;

        void Awake()
        {
            if (singleton == null)
                singleton = this;
            else
                Destroy(gameObject);
        }

        /// <summary>
        /// Returns true if the player is allowed to click the world.
        /// </summary>
        public bool WorldInteractionAllowed()
        {
            // Check if clicking on ANY UI element
            if (IsPointerOverUIElement())
            {
                if (debugMode)
                    Debug.Log("❌ World interaction blocked: Pointer over UI");
                return false;
            }

            // Check if any dialogue window is open
            foreach (GameObject root in dialogueRoots)
            {
                if (root != null && root.activeInHierarchy)
                {
                    if (debugMode)
                        Debug.Log($"❌ World interaction blocked: {root.name} is open");
                    return false;
                }
            }

            if (debugMode)
                Debug.Log("✅ World interaction allowed");

            return true;
        }

        /// <summary>
        /// More reliable UI detection that works on all platforms
        /// </summary>
        private bool IsPointerOverUIElement()
        {
            // Check EventSystem first
            if (EventSystem.current == null)
                return false;

            // Standard check for mouse
            if (EventSystem.current.IsPointerOverGameObject())
                return true;

            // Additional check: Raycast against all UI elements
            PointerEventData eventData = new PointerEventData(EventSystem.current);
            eventData.position = Input.mousePosition;

            var results = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);

            // Filter out results that aren't actually blocking (like disabled graphics)
            foreach (var result in results)
            {
                // Check if it's an actual UI element that should block
                if (result.gameObject.GetComponent<Graphic>() != null ||
                    result.gameObject.GetComponent<Canvas>() != null)
                {
                    if (debugMode)
                        Debug.Log($"UI Element detected: {result.gameObject.name}");
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Call this to register a new dialogue window at runtime
        /// </summary>
        public void RegisterDialogue(GameObject dialogue)
        {
            // Check if already registered
            foreach (var root in dialogueRoots)
            {
                if (root == dialogue)
                    return;
            }

            // Add to array
            var list = new System.Collections.Generic.List<GameObject>(dialogueRoots);
            list.Add(dialogue);
            dialogueRoots = list.ToArray();
        }
    }
}