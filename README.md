# Life-Itself-Client

This is a Unity project designed to be a real-time visualization client for the `Life-Itself` C# simulation. It connects to the core simulation's WebSocket server to receive and render the dynamic world state, including NPC positions, needs, and statuses.

## Features
* **Real-Time Data Visualization:** Connects to the `Life-Itself` WebSocket server to receive live updates of the simulation's state.
* **Dynamic World Grid:** Renders the grid-based world, showing buildings and paths as defined by the simulation.
* **NPC Representation:** Visualizes NPCs moving around the world, reflecting their current positions and statuses.
* **Needs and Status Display:** Displays the current needs and status of each NPC (e.g., "Idle," "Filling Hunger," "Traveling") for a clear overview of the simulation.

## How It Works
The client uses a C# script within Unity to establish a WebSocket connection to the simulation server. It listens for incoming JSON data, which is then deserialized to update the state of the Unity scene. This allows for a live, graphical representation of the headless simulation running on your server.

## Getting Started
### Prerequisites
* Unity Hub and a compatible version of the Unity Editor.
* The `Life-Itself` C# simulation running and accessible on a remote server.

### Setup
1.  Clone this repository to your local machine.
    ```
    git clone [https://github.com/Squid1917/Life-Itself-Client.git](https://github.com/Squid1917/Life-Itself-Client.git)
    ```
2.  Open the project in the Unity Editor.
3.  Locate the WebSocket client script (e.g., `WebSocketClient.cs`) in your Unity project's Assets folder.
4.  In the script's inspector, update the `serverAddress` variable to the IP address or domain name of your remote server where the `Life-Itself` simulation is running.
5.  Press the Play button in the Unity Editor to connect to the server and begin the visualization.
