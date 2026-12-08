using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class ServerService : MonoBehaviour
{
    private IPAddress serverIp = IPAddress.Parse("127.0.0.1");
    private int port = 13000;
    private TcpListener server;
    private TcpClient client;
    NetworkStream stream;

    private readonly object clientsLock = new object();
    private readonly List<TcpClient> connections = new List<TcpClient>();

    public System.Action<string> OnMessageReceived;
    public System.Action<string> OnClientStatusChanged;

    bool isRunning = false;
    private Thread serverThread;
   

    private readonly object clientLock = new object();

    private readonly List<TcpClient> connectedClients = new List<TcpClient>();


    void Start()
    {
        // The Server will start when the player clicks Host Server
    }

    public void CreateServer()
    {
        if (isRunning)
        {
            Debug.LogWarning("SERVER :: Already running.");
            return;
        }

        server = new TcpListener(IPAddress.Any, port);
        Debug.Log("SERVER :: Created");

        server.Start();
        Debug.Log("SERVER :: Started");

        isRunning = true;
        serverThread = new Thread(recieverThread);
        serverThread.Start();
    }

    private void recieverThread()
    {
        while (isRunning)
        {
            TcpClient newClient = null;

            try
            {
                // Accept a new person to speak
                newClient = server.AcceptTcpClient();

                lock (clientsLock)
                {
                    connectedClients.Add(newClient);
                }

                Debug.Log("Server :: CLIENT CONNECTED");

                OnClientStatusChanged?.Invoke("A player connected");

                // Give this person its own receiving thread
                TcpClient playerClient = newClient;

                Thread playerThread = new Thread(() =>
                {
                    HandleClient(playerClient);
                });

                playerThread.IsBackground = true;
                playerThread.Start();
            }
            catch (SocketException)
            {
                if (isRunning)
                    Debug.LogWarning("SERVER :: Socket error");
            }
            catch (ObjectDisposedException)
            {
                break;
            }
        }
    }

    private void HandleClient(TcpClient connectedClient)
    {
        try
        {
            using (NetworkStream clientStream = connectedClient.GetStream())
            using (StreamReader reader = new StreamReader(clientStream, Encoding.UTF8))
            {
                string message;

                while (isRunning && (message = reader.ReadLine()) != null)
                {
                    Debug.Log("SERVER :: Message Received: " + message);

                    BroadcastChatMessage(message);
                }
            }
        }
        catch (IOException)
        {
            // The person disconnected
        }
        catch (ObjectDisposedException)
        {
            // connection closed off 
        }
        finally
        {
            lock (clientsLock)
            {
                connectedClients.Remove(connectedClient);
            }

            connectedClient.Close();

            if (isRunning && UnityMainThreadDispatcher.Exists())
            {
                UnityMainThreadDispatcher.Instance().Enqueue(() =>
                {
                    OnClientStatusChanged?.Invoke("A player disconnected.");
                });
            }
        }
    }

    private void BroadcastChatMessage(string message)
    {
        List<TcpClient> clientsSnapshot;

        lock (clientsLock)
        {
            clientsSnapshot = new List<TcpClient>(connectedClients);
        }

        foreach (TcpClient connectedClient in clientsSnapshot)
        {
            try
            {
                if (!connectedClient.Connected) continue;

                byte[] data = Encoding.UTF8.GetBytes(message + "\n");

                NetworkStream clientStream = connectedClient.GetStream();

                lock (clientStream)
                {
                    clientStream.Write(data, 0, data.Length);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("SERVER :: Broadcast failed: " + ex.Message);
            }
        }

        // inform and note the host's chat UI as well
        if (UnityMainThreadDispatcher.Exists())
        {
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                OnMessageReceived.Invoke(message);
            });
        }
    }

    public void SendHostMessage(string message)
    {
        if (!isRunning || string.IsNullOrWhiteSpace(message))
            return;

        BroadcastChatMessage("Host: " + message);
    }

    public void Send(string message)
    {
        byte[] data = Encoding.ASCII.GetBytes(message);
        stream.Write(data, 0, data.Length);
    }

    private void OnDisable()
    {
        isRunning = false;

        server?.Stop();

        lock (clientsLock)
        {
            foreach (TcpClient connectedClient in connectedClients)
            {
                connectedClient.Close();
            }

            connectedClients.Clear();
        }

        Debug.Log("SERVER :: Stopped.");
    }
}
