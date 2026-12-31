using UnityEngine;
using UnityEngine.AddressableAssets;

public class addressableloader : MonoBehaviour
{
    async void Start()
    {
        Debug.Log("Initializing Addressables");
        await Addressables.InitializeAsync().Task;

        Debug.Log("Loading main scene");
        Addressables.LoadSceneAsync("Zone0"); // address
    }
}