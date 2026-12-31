using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using uMMORPG;

public class AuthService : MonoBehaviour
{
    public string apiBaseUrl = "http://localhost:5000/api/auth"; // your ASP.NET Core API

    public IEnumerator Login(string username, string password, System.Action<bool, string> callback)
    {
        var loginData = new { Username = username, Password = password };
        string json = JsonUtility.ToJson(loginData);

        using (UnityWebRequest www = UnityWebRequest.PostWwwForm($"{apiBaseUrl}/login", json))
        {
            www.SetRequestHeader("Content-Type", "application/json");
            www.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            www.downloadHandler = new DownloadHandlerBuffer();

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                callback(false, www.error);
            }
            else
            {
                callback(true, www.downloadHandler.text);
            }
        }
    }

    public IEnumerator Register(string username, string email, string password, System.Action<bool, string> callback)
    {
        var regData = new { Username = username, Email = email, Password = password };
        string json = JsonUtility.ToJson(regData);

        using (UnityWebRequest www = UnityWebRequest.PostWwwForm($"{apiBaseUrl}/register", json))
        {
            www.SetRequestHeader("Content-Type", "application/json");
            www.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            www.downloadHandler = new DownloadHandlerBuffer();

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                callback(false, www.error);
            }
            else
            {
                callback(true, www.downloadHandler.text);
            }
        }
    }
}