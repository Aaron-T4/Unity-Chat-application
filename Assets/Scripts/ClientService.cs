using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using System.IO;
using System;

public class ClientService : MonoBehaviour
{
    private TcpClient client;
    NetworkStream stream;

    private StreamReader reader;
    private StreamWriter writer;

    private string playerName;
    private bool isRunning = false;

    public System.Action<string> OnMessageRecieved;
    public System.Action<string> OnStatusChanged;

    private Thread clientThread;

    void Start()
    {
        // We will connect when the player clicks the Join button
    }

    public void ConnectToServer(string ipAddress, string port)
    {
        if (isRunning)
            return;

        playerName = name;

        clientThread = new Thread(() =>
        {
            try
            {
                client = new TcpClient();
                client.Connect(ipAddress, 13000);

                stream = client.GetStream();

                reader = new StreamReader(stream, Encoding.UTF8);
                writer = new StreamWriter(stream, Encoding.UTF8);
                writer.AutoFlush = true;

                isRunning = true;

                Debug.Log("CLIENT :: Connected to server");

                clientThread = new Thread(receiverThread);
                clientThread.IsBackground = true;
                clientThread.Start();

                OnStatusChanged?.Invoke("Connected to Server");
            }
            catch (Exception ex)
            {
                Debug.LogError("CLIENT :: Connection failed: " + ex.Message);
                OnStatusChanged?.Invoke("Connection failed.");
            }
        });

        clientThread.IsBackground = true;
        clientThread.Start();
    }
        
    void CreateClient()
    {
        client = new TcpClient();
        Debug.Log("Client created");
        client.Connect("127.0.0.1", 13000);
        Debug.Log("Client Connect request");
        stream = client.GetStream();
        clientThread = new Thread(receiverThread);
        clientThread.Start();
        Send("Hello....");
    }

    private void receiverThread()
    {
        try
        {
            string message;

            while (isRunning && (message = reader.ReadLine()) != null)
            {
                Debug.Log("CLIENT :: Message Received: " + message);

                Debug.Log("CLIENT :: Sending message to ChatUIController");

                if (UnityMainThreadDispatcher.Exists())
                {
                    UnityMainThreadDispatcher.Instance().Enqueue(() =>
                    {
                        OnMessageRecieved?.Invoke(message);
                    });
                }
            }
        }
        catch (IOException)
        {
            Debug.Log("CLIENT :: Connection Lost.");
        }
        catch (ObjectDisposedException)
        {
            // Connection was closed
        }
        finally
        {
            isRunning = false;

            if (UnityMainThreadDispatcher.Exists())
            {
                UnityMainThreadDispatcher.Instance().Enqueue(() =>
                {
                    OnStatusChanged?.Invoke("Disconnected from server.");
                });
            }
        }
    }


    public void Send(string message)
    {
        if (!isRunning || writer == null || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        try
        {
            lock (writer)
            {
                writer.WriteLine(playerName + ": " + message);
                writer.Flush();
            }

            Debug.Log("CLIENT :: Message Sent: " + message);
        }
        catch (IOException)
        {
            Debug.LogWarning("CLIENT :: Failed to send message.");
        }
    }

    private void OnDisable()
    {
        isRunning = false;

        try
        {
            client?.Close();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("CLIENT :: Error while disconnecting: " + ex.Message);
        }

        reader?.Dispose();
        writer?.Dispose();

        Debug.Log("CLIENT :: Disconnected.");
    }
}
