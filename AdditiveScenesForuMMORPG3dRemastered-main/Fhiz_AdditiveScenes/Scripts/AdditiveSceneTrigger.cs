using UnityEngine;
using Mirror;
using UnityEngine.SceneManagement;
using Tymski;
using Fhiz;
using uMMORPG;

namespace Fhiz
{
    /*
	* AdditiveSceneTrigger
	*/
    [RequireComponent(typeof(BoxCollider))]
    public partial class AdditiveSceneTrigger : MonoBehaviour
    {
        [Header("Components")]
        public AdditiveSceneManager additiveSceneManager;
        [Tooltip("Assign the additive scene to load for this zone")]
        public SceneReference additiveScene;
        [Header("Debug")]
        public bool isActive = true;
        [Header("Editor")]
        public Color gizmoColor = new Color(0, 1, 1, 0.25f);
        public Color gizmoWireColor = new Color(1, 1, 1, 0.8f);

        /*
		* Start
		* @Client
		* Destroys the game object when on a client as its not required
		*/
        [ClientCallback]
        void Start()
        {
            if (!NetworkServer.active)
                Destroy(this.gameObject);
        }

        /*
		* OnTriggerEnter
		* @Server
		* Adds the player to the new scene by increasing player count and loads the scene
		* on the server as well as on all nearby clients (works when logging in as well).
		*
		*/
        [ServerCallback]
        void OnTriggerEnter(Collider other)
        {
            if (!isActive)
                return;

            Player player = other.GetComponentInParent<Player>();
            if (player == null || !player.isServer)
                return;

            if (!NetworkServer.active)
                return;

            // ✅ Convert ScenePath to scene name (remove path and extension)
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(additiveScene.ScenePath);

            // ✅ CRITICAL: Check if scene is already loaded to prevent duplicates
            if (additiveSceneManager.getSceneLoaded(sceneName))
            {
                Debug.Log($"[AdditiveSceneTrigger] Scene {sceneName} ALREADY LOADED, skipping duplicate load");

                // ✅ Still add the player to the scene tracking (if not already added)
                additiveSceneManager.addPlayerToScene(sceneName, player);

                return; // Don't load again!
            }

            // ✅ Scene not loaded yet, load it now
            Debug.Log($"[AdditiveSceneTrigger] Loading new scene: {sceneName}");
            additiveSceneManager.LoadAdditiveSceneAsync(sceneName, player);
        }

        /*
		* OnTriggerExit
		* @Server
		* Removes the player from the scene again, reduces player count and unloads the scene
		* everywhere if no players are left inside (works when logging out as well).
		*
		*/
        [ServerCallback]
        void OnTriggerExit(Collider other)
        {
            if (!isActive)
                return;

            Player player = other.GetComponentInParent<Player>();
            if (player == null || !player.isServer)
                return;

            if (!NetworkServer.active)
                return;

            // ✅ Convert ScenePath to scene name
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(additiveScene.ScenePath);

            Debug.Log($"[AdditiveSceneTrigger] Player exiting {sceneName}, unloading scene");
            additiveSceneManager.UnloadAdditiveSceneAsync(sceneName, player);
        }

        /*
		* OnDrawGizmos
		* @Editor
		* Just to show the scene trigger area in editor
		*/
        void OnDrawGizmos()
        {
            BoxCollider collider = GetComponent<BoxCollider>();
            // we need to set the gizmo matrix for proper scale & rotation
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
            Gizmos.color = gizmoColor;
            Gizmos.DrawCube(collider.center, collider.size);
            Gizmos.color = gizmoWireColor;
            Gizmos.DrawWireCube(collider.center, collider.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}