using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Mirror;
using uMMORPG;

namespace uMMORPG
{
    public class aspnetlogin : MonoBehaviour
    {
        [Header("UI References")]
        public UIPopup uiPopup;
        public NetworkManagerMMO manager;
        public NetworkAuthenticatorMMO auth;
        public GameObject panel;
        public Text statusText;
        public InputField accountInput;
        public InputField passwordInput;
        public Dropdown serverDropdown;
        public Button loginButton;
        public Button registerButton;
        [TextArea(1, 30)] public string registerMessage = "First time? Just log in and we will\ncreate an account automatically.";
        public Button hostButton;
        public Button dedicatedButton;
        public Button cancelButton;
        public Button quitButton;

        private AuthService authService;

        void Awake()
        {
            authService = FindObjectOfType<AuthService>();
        }

        void Start()
        {
            // load last server by name
            if (PlayerPrefs.HasKey("LastServer"))
            {
                string last = PlayerPrefs.GetString("LastServer", "");
                serverDropdown.value = manager.serverList.FindIndex(s => s.name == last);
            }

            // hook buttons
            loginButton.onClick.RemoveAllListeners();
            loginButton.onClick.AddListener(OnLogin);

            registerButton.onClick.RemoveAllListeners();
            registerButton.onClick.AddListener(OnRegister);

            hostButton.onClick.RemoveAllListeners();
            hostButton.onClick.AddListener(() => manager.StartHost());

            dedicatedButton.onClick.RemoveAllListeners();
            dedicatedButton.onClick.AddListener(() => manager.StartServer());

            cancelButton.onClick.RemoveAllListeners();
            cancelButton.onClick.AddListener(() => manager.StopClient());

            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(() => NetworkManagerMMO.Quit());
        }

        void OnDestroy()
        {
            PlayerPrefs.SetString("LastServer", serverDropdown.captionText.text);
        }

        void Update()
        {
            // show panel only while offline or during handshake
            bool show = manager.state == NetworkState.Offline || manager.state == NetworkState.Handshake;
            panel.SetActive(show);

            if (!show) return;

            // update status text
            if (NetworkClient.isConnecting)
                statusText.text = "Connecting...";
            else if (manager.state == NetworkState.Handshake)
                statusText.text = "Handshake...";
            else
                statusText.text = "";

            // update dropdown and manager network address
            serverDropdown.interactable = !manager.isNetworkActive;
            serverDropdown.options = manager.serverList.Select(sv => new Dropdown.OptionData(sv.name)).ToList();
            manager.networkAddress = manager.serverList[serverDropdown.value].ip;

            // update button interactivity
            loginButton.interactable = !manager.isNetworkActive && auth.IsAllowedAccountName(accountInput.text);
            registerButton.interactable = !manager.isNetworkActive;
            hostButton.interactable = Application.platform != RuntimePlatform.WebGLPlayer && !manager.isNetworkActive && auth.IsAllowedAccountName(accountInput.text);
            dedicatedButton.interactable = Application.platform != RuntimePlatform.WebGLPlayer && !manager.isNetworkActive;
            cancelButton.gameObject.SetActive(NetworkClient.isConnecting);

            // update authenticator fields
            auth.loginAccount = accountInput.text;
            auth.loginPassword = passwordInput.text;
        }

        private void OnLogin()
        {
            if (string.IsNullOrWhiteSpace(accountInput.text) || string.IsNullOrWhiteSpace(passwordInput.text))
            {
                statusText.text = "Please enter username and password";
                return;
            }

            StartCoroutine(authService.Login(accountInput.text, passwordInput.text, (success, message) =>
            {
                if (success)
                {
                    statusText.text = "Login successful!";
                    auth.loginAccount = accountInput.text;
                    auth.loginPassword = passwordInput.text;
                    manager.StartClient();
                }
                else
                {
                    statusText.text = $"Login failed: {message}";
                }
            }));
        }

        private void OnRegister()
        {
            if (string.IsNullOrWhiteSpace(accountInput.text) || string.IsNullOrWhiteSpace(passwordInput.text))
            {
                statusText.text = "Please enter username and password";
                return;
            }

            string email = accountInput.text + "@gamezero.com"; // or add a separate email input

            StartCoroutine(authService.Register(accountInput.text, email, passwordInput.text, (success, message) =>
            {
                if (success)
                {
                    statusText.text = "Registration successful! You can now log in.";
                    uiPopup.Show(registerMessage);
                }
                else
                {
                    statusText.text = $"Registration failed: {message}";
                }
            }));
        }
    }
}
