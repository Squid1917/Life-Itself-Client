using UnityEngine;
using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class WebSocketClient : MonoBehaviour
{
    // Configure in the Unity Inspector
    public string serverDomainOrIP = "localhost"; // Or "127.0.0.1", or a public IP/domain
    public int serverPort = 5000;
    
    // The full URI for the WebSocket connection
    private string _wsUri;
    private ClientWebSocket _webSocket;
    private CancellationTokenSource _cancellationTokenSource;

    private void Start()
    {
        // Construct the WebSocket URI, typically starting with ws:// or wss://
        // ws:// for unencrypted, wss:// for encrypted (like HTTPS)
        _wsUri = $"wss://{serverDomainOrIP}:{serverPort}/";
        
        Debug.Log($"Attempting to connect to: {_wsUri}");
        ConnectWebSocket();
    }

    private async void ConnectWebSocket()
    {
        // Ensure only one connection attempt is active
        if (_webSocket != null && _webSocket.State == WebSocketState.Open)
        {
            Debug.LogWarning("WebSocket is already open.");
            return;
        }

        _webSocket = new ClientWebSocket();
        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            // Connect to the server asynchronously
            await _webSocket.ConnectAsync(new Uri(_wsUri), _cancellationTokenSource.Token);
            Debug.Log("WebSocket connected!");

            // Start the message receiving loop in the background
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
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closing", CancellationToken.None);
                    Debug.Log("Server initiated close.");
                    break;
                }
                
                // Process the received message
                string message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                
                // IMPORTANT: Use Unity's main thread for UI updates or most game logic
                // The SimSaveState JSON is what you expect to receive.
                UnityMainThreadDispatcher.Instance().Enqueue(() => 
                {
                    // Handle the JSON data (SimSaveState) here
                    //? Debug.Log($"Received message (JSON data): {message.Substring(0, Math.Min(200, message.Length))}...");
                    // Example: Deserialize the JSON and update the game state
                    SimSaveState state = Newtonsoft.Json.JsonConvert.DeserializeObject<SimSaveState>(message);
                });
            }
            catch (OperationCanceledException)
            {
                // This is expected when the CancellationToken is signaled
                break;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in receiving loop: {ex.Message}");
                break;
            }
        }

        Debug.Log("WebSocket receiving loop finished. Disconnected.");
        // Ensure the WebSocket is closed and disposed
        if (_webSocket.State != WebSocketState.Closed)
        {
            await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
        }
        _webSocket.Dispose();
    }

    public async Task SendMessageAsync(string message)
    {
        if (_webSocket.State == WebSocketState.Open)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(message);
            await _webSocket.SendAsync(
                new ArraySegment<byte>(buffer), 
                WebSocketMessageType.Text, 
                true, 
                CancellationToken.None
            );
        }
        else
        {
            Debug.LogWarning("Cannot send message: WebSocket is not open.");
        }
    }

    private void OnApplicationQuit()
    {
        // Cancel the receiving task and close the socket when the application quits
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