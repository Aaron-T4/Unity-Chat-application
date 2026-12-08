using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChatUIController : MonoBehaviour
{
    [Header("Network Services")]
    public ServerService serverService;
    public ClientService clientService;

    [Header("Host / Join UI")]
    public TMP_InputField playerNameInput;
    public TMP_InputField serverIPInput;

    public Button hostButton;
    public Button joinButton;

    public TMP_Text statusText;

    [Header("Chat UI")]
    public TMP_InputField messageInput;
    public TMP_Text chatLogText;
    public Button sendButton;
    public ScrollRect chatScrollView;

    private bool isHost = false;


    public void HostServer()
    {
        serverService.CreateServer();

        isHost = true;

        statusText.text = "Hosting Server";

        Debug.Log("UI :: Host Server button clicked");
    }

    public void JoinServer()
    {
        string ipAddress = serverIPInput.text.Trim();
        string playerName = playerNameInput.text.Trim();

        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            statusText.text = "Please enter a server IP address.";
            return;
        }

        if (string.IsNullOrWhiteSpace(playerName))
        {
            statusText.text = "Please enter your player name.";
            return;
        }

        statusText.text = "Connecting...";

        isHost = false;
        clientService.ConnectToServer(ipAddress, playerName);

        Debug.Log("UI :: Join Server button clicked");
    }

    public void SendMessage()
    {
        string message = messageInput.text.Trim();

        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (isHost)
        {
            serverService.SendHostMessage(message);
        }

        else
        {
            clientService.Send(message);
        }

        messageInput.text = "";
        messageInput.ActivateInputField();
    }

    private void DisplayMessage(string message)
    {
        if (chatLogText == null)
        {
            Debug.LogWarning("Chat Log Text is not assigned!");
            return;
        }

        if (string.IsNullOrEmpty(chatLogText.text))
        {
            chatLogText.text = message;
        }
        else
        {
            chatLogText.text += "\n" + message;
        }

        Canvas.ForceUpdateCanvases();
        chatScrollView.verticalNormalizedPosition = 0;
    }

    private void OnEnable()
    {
        if (serverService != null)
        {
            serverService.OnMessageReceived += HandleServerMessage;
        }

        if (clientService != null)
        {
            clientService.OnMessageRecieved += HandleClientMessage;
            clientService.OnStatusChanged += HandleClientStatus;
        }
    }

    private void OnDisable()
    {
        if (serverService != null)
        {
            serverService.OnMessageReceived -= HandleServerMessage;
        }

        if (clientService != null)
        {
            clientService.OnMessageRecieved -= HandleClientMessage;
            clientService.OnStatusChanged -= HandleClientStatus;
        }
    }

    private void HandleServerMessage(string message)
    {
        if (isHost)
        {
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                DisplayMessage(message);
            });
        }
    }

    private void HandleClientMessage(string message)
    {
        Debug.Log("UI :: Client message...: recieved: " + message);

        DisplayMessage(message);
    }

    private void HandleClientStatus(string status)
    {
        statusText.text = status;
    }
}