using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Mirror;
using System;
using System.Linq;
using Fhiz;
using uMMORPG;
namespace Fhiz {

	/*
	* PlayerAdditiveSceneController
	*/
	[RequireComponent(typeof(Player))]
	[DisallowMultipleComponent]
	public partial class PlayerAdditiveSceneController : NetworkBehaviour
	{

		protected AdditiveSceneManager additiveScenesManager;

		/*
		* Start
		* @Client @Server
		*/
		public void Start()
		{
			additiveScenesManager = ((NetworkManagerMMO)NetworkManager.singleton).GetComponent<AdditiveSceneManager>();
		}
        [ClientRpc]
        public void RpcShowLoadingScreenWithRace(string playerRace)
        {
            Debug.Log($"[PlayerAdditiveSceneController] RpcShowLoadingScreenWithRace called with race: {playerRace}");

            if (UILoadingScreen.singleton != null)
            {
                UILoadingScreen.singleton.Show(playerRace);
                Debug.Log($"[PlayerAdditiveSceneController] Loading screen shown with race: {playerRace}");
            }
            else
            {
                Debug.LogWarning("[PlayerAdditiveSceneController] UILoadingScreen.singleton is null!");
            }
        }

        // Keep your existing RpcShowLoadingScreen for backwards compatibility (overload 1)
        [ClientRpc]
        public void RpcShowLoadingScreen()
        {
            RpcShowLoadingScreen(false);
        }

        // Overload 2 with isArena parameter
        [ClientRpc]
        public void RpcShowLoadingScreen(bool isArena)
        {
            Debug.Log($"[PlayerAdditiveSceneController] RpcShowLoadingScreen called (legacy), isArena: {isArena}");

            // ✅ FIX: Try to get player's race from local player
            string playerRace = "default";

            if (Player.localPlayer != null && !string.IsNullOrEmpty(Player.localPlayer.className))
            {
                string className = Player.localPlayer.className.ToLower();

                if (className.Contains("orc"))
                    playerRace = "orc";
                else if (className.Contains("glad") || className.Contains("human"))
                    playerRace = "human";

                Debug.Log($"[PlayerAdditiveSceneController] Detected player race: {playerRace}");
            }

            if (UILoadingScreen.singleton != null)
            {
                UILoadingScreen.singleton.enteringArena = isArena;
                UILoadingScreen.singleton.Show(playerRace);
            }
            else
            {
                Debug.LogWarning("[PlayerAdditiveSceneController] UILoadingScreen.singleton is null!");
            }
        }

        [ClientRpc]
        public void RpcUpdateLoadingProgress(float progress)
        {
            if (UILoadingScreen.singleton != null)
            {
                UILoadingScreen.singleton.UpdateProgress(progress);
            }
        }

        [ClientRpc]
        public void RpcFinishLoadingScreen()
        {
            Debug.Log("[PlayerAdditiveSceneController] RpcFinishLoadingScreen called");

            if (UILoadingScreen.singleton != null)
            {
                UILoadingScreen.singleton.UpdateProgress(1f);
                UILoadingScreen.singleton.Finish();
            }
            else
            {
                Debug.LogWarning("[PlayerAdditiveSceneController] UILoadingScreen.singleton is null!");
            }
        }

        // ✅ NEW: Set arena flag on loading screen
        [ClientRpc]
        public void RpcSetArenaFlag(bool isArena)
        {
            Debug.Log($"[PlayerAdditiveSceneController] RpcSetArenaFlag called with: {isArena}");

            if (UILoadingScreen.singleton != null)
            {
                UILoadingScreen.singleton.enteringArena = isArena;
            }
        }

        [ClientRpc]
        public void RpcHideLoadingScreen()
        {
            Debug.Log("[PlayerAdditiveSceneController] RpcHideLoadingScreen called");

            if (UILoadingScreen.singleton != null)
            {
                UILoadingScreen.singleton.Finish();
            }
        }

        // Keep existing RpcClientLoadAdditiveScene method
        [ClientRpc]
        public void RpcClientLoadAdditiveScene(string sceneName)
        {
            // Your existing implementation
            Debug.Log($"[PlayerAdditiveSceneController] RpcClientLoadAdditiveScene: {sceneName}");
        }
        /*
		* RpcClientLoadAdditiveScene
		* @Client
		* Loads the scene on all nearby clients except the client who triggered this
		* (as it is loaded on the local client already)
		*
		*/


        /*
		* RpcClientUnloadAdditiveScene
		* @Client
		* Unloads the the scene on all nearby clients except the client who triggered this
		* (as it is unloaded on the local client already
		*
		*/
        [ClientRpc(includeOwner = false)]
		public void RpcClientUnloadAdditiveScene(string additiveSceneName)
		{
			additiveScenesManager.UnloadAdditiveSceneAsync(additiveSceneName);
		}

        // Updated RPC methods with better debugging and race detection

        





        [ClientRpc]
        public void RpcShowLoadingScreenForRace(string raceName)
        {
            if (UILoadingScreen.singleton != null)
            {
                // ⭐ We are entering the arena
                UILoadingScreen.singleton.enteringArena = true;

                UILoadingScreen.singleton.Show(raceName);
                UILoadingScreen.singleton.UpdateProgress(0f);
                Debug.Log($"[Client] Loading screen shown for race: {raceName}");
            }
        }





        // Helper method to determine player's race
        
        private string GetPlayerRace()
        {
            Player player = GetComponent<Player>();
            if (player == null)
            {
                Debug.LogWarning("[GetPlayerRace] Player component is NULL!");
                return "default";
            }

            string className = player.className.ToLower();
            Debug.Log($"[GetPlayerRace] className (lowercase): '{className}'");

            if (className.Contains("orc"))
            {
                Debug.Log("[GetPlayerRace] Detected ORC");
                return "orc";
            }
            else if (className.Contains("glad") || className.Contains("human"))
            {
                Debug.Log("[GetPlayerRace] Detected HUMAN/GLADIATOR");
                return "human";
            }
            else
            {
                Debug.LogWarning($"[GetPlayerRace] Unknown race, using default. className was: '{className}'");
                return "default";
            }
        }
        // In PlayerAdditiveSceneController
        




        [TargetRpc]
        public void TargetShowLoadingScreen(NetworkConnection conn, string raceName)
        {
            Debug.Log($"[Client] TargetShowLoadingScreen called with race={raceName}");
            UILoadingScreen.singleton.Show(raceName);
            UILoadingScreen.singleton.WaitingForNetwork();
            //StartCoroutine(WaitForClientScenesAndNotify());
        }



        [TargetRpc]
        public void TargetHideLoadingScreen()
        {
            UILoadingScreen.singleton.PlayerSpawned();
            UILoadingScreen.singleton.Finish();
            GetComponent<CharacterController>().enabled = true; // physics only now
        }
        [Command]
        public void CmdClientScenesReady()
        {
            Debug.Log($"[Server] Client {netId} reports scenes are ready!");
            // Forward to the NetworkManager to finalize spawn
            ((NetworkManagerMMO)NetworkManager.singleton).OnClientScenesReady(connectionToClient);
        }


    }

}