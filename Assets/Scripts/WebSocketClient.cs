using UnityEngine;
using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.Compression;
using MessagePack;

// Re-defining the protocol here for the client to use
public enum MessageType : byte
{
    FullState = 1,
    DeltaState = 2
}

public class WebSocketClient : MonoBehaviour
{
    // Configure in the Unity Inspector
    public string serverDomainOrIP = "localhost";
    public int serverPort = 5000;

    private string _wsUri;
    private ClientWebSocket _webSocket;
    private CancellationTokenSource _cancellationTokenSource;
    
    // NOTE: DataRenderer must have InitializeState(SimSaveState) and PatchState(SimDeltaState)
    private DataRenderer dataRenderer; 
    
    // Store the current full state on the client after the first sync
    private SimSaveState _currentState; 

    private void Start()
    {
        _wsUri = $"ws://{serverDomainOrIP}:{serverPort}/"; 
        dataRenderer = GetComponent<DataRenderer>();
        
        if (UnityMainThreadDispatcher.Instance() == null)
        {
             Debug.LogError("UnityMainThreadDispatcher is missing from the scene!");
        }

        Debug.Log($"Attempting to connect to: {_wsUri}");
        ConnectWebSocket();
    }

    private async void ConnectWebSocket()
    {
        // ... (Connection logic remains the same)
        if (_webSocket != null && _webSocket.State == WebSocketState.Open)
        {
            Debug.LogWarning("WebSocket is already open.");
            return;
        }

        _webSocket = new ClientWebSocket();
        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            await _webSocket.ConnectAsync(new Uri(_wsUri), _cancellationTokenSource.Token);
            Debug.Log("WebSocket connected!");

            _ = Task.Run(() => ReceiveMessagesAsync(_cancellationTokenSource.Token));
        }
        catch (WebSocketException ex)
        {
            Debug.LogError($"WebSocket connection failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"An error occurred during connection: {ex.Message}");
        }
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[8192]; 
        
        while (_webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                var messageData = new List<byte>();
                WebSocketReceiveResult result;

                do
                {
                    var segment = new ArraySegment<byte>(buffer);
                    result = await _webSocket.ReceiveAsync(segment, cancellationToken);
                    messageData.AddRange(segment.Array.Take(result.Count));

                } while (!result.EndOfMessage && !cancellationToken.IsCancellationRequested);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closing", CancellationToken.None);
                    Debug.Log("Server initiated close.");
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Binary && messageData.Count > 0)
                {
                    // 🎯 CORE FIX: Read the 1-byte message header
                    MessageType messageType = (MessageType)messageData[0];
                    byte[] compressedPayload = messageData.Skip(1).ToArray(); // Skip the header byte

                    // Deserialize on the background thread
                    ProcessIncomingMessage(messageType, compressedPayload);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in receiving loop: {ex.Message}");
                break;
            }
        }

        Debug.Log("WebSocket receiving loop finished. Disconnected.");
        if (_webSocket.State != WebSocketState.Closed)
        {
            await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
        }
        _webSocket.Dispose();
    }
    
    private void ProcessIncomingMessage(MessageType messageType, byte[] compressedPayload)
    {
        try
        {
            // 1. Decompress and Deserialize based on type
            object deserializedObject = DeserializePayload(compressedPayload, messageType);
            
            // 2. Queue the rendering/state update to the Unity main thread
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                if (messageType == MessageType.FullState)
                {
                    // Full state: Replace the entire world
                    _currentState = (SimSaveState)deserializedObject;
                    Debug.Log("Received FULL STATE. Initializing world...");
                    // dataRenderer.InitializeState(_currentState); // Call your initialization logic
                }
                else if (messageType == MessageType.DeltaState)
                {
                    // Delta state: Apply patch to the existing world
                    var delta = (SimDeltaState)deserializedObject;
                    if (_currentState != null)
                    {
                        Debug.Log("Received DELTA STATE. Patching world...");
                        // dataRenderer.PatchState(delta, _currentState); // Call your patching logic
                    }
                    else
                    {
                        Debug.LogWarning("Received DELTA before FULL STATE. Dropping update.");
                    }
                }
            });
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error processing incoming data: {ex.Message}");
        }
    }
    
    private object DeserializePayload(byte[] compressedData, MessageType messageType)
    {
        // This runs on the background thread!
        using (var compressedStream = new MemoryStream(compressedData))
        using (var decompressor = new GZipStream(compressedStream, CompressionMode.Decompress))
        {
            if (messageType == MessageType.FullState)
            {
                // Deserialize the large SimSaveState
                return MessagePackSerializer.Deserialize<SimSaveState>(decompressor);
            }
            else if (messageType == MessageType.DeltaState)
            {
                // Deserialize the small SimDeltaState
                return MessagePackSerializer.Deserialize<SimDeltaState>(decompressor);
            }
        }
        return null;
    }
    
    private void OnApplicationQuit()
    {
        DisconnectWebSocket();
    }
    
    public void DisconnectWebSocket()
    {
        if (_cancellationTokenSource != null)
        {
            _cancellationTokenSource.Cancel();
        }
    }
}