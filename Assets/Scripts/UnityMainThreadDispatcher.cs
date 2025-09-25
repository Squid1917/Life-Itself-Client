using UnityEngine;
using System;
using System.Collections.Generic;

public class UnityMainThreadDispatcher : MonoBehaviour
{
    private static readonly Queue<Action> _executionQueue = new Queue<Action>();
    // Make sure this is volatile or handled in a thread-safe manner (read/write access is atomic)
    private static UnityMainThreadDispatcher _instance = null; 
    private static bool initialized = false;

    // Thread-safe getter for the single instance
    public static UnityMainThreadDispatcher Instance()
    {
        // Check if the instance is available. Do NOT use FindObjectOfType here.
        if (_instance == null && initialized == false)
        {
            // If called too early before Awake() ran, log an error.
            Debug.LogError("UnityMainThreadDispatcher accessed before being initialized on the main thread. Ensure it is placed in the scene.");
        }
        return _instance;
    }

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            initialized = true;
        }
        else if (_instance != this)
        {
            // Destroy duplicate instances
            Destroy(gameObject);
        }
    }

    // Call this from a background thread to safely add an action to the queue
    public void Enqueue(Action action)
    {
        // Use a lock to ensure thread safety when accessing the queue
        lock (_executionQueue)
        {
            _executionQueue.Enqueue(action);
        }
    }

    // Unity's main thread loop - executes queued actions every frame
    private void Update()
    {
        lock (_executionQueue)
        {
            while (_executionQueue.Count > 0)
            {
                // Execute the action on the main thread
                _executionQueue.Dequeue().Invoke();
            }
        }
    }
}