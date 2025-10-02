using System;
using System.Collections; // Required for Coroutines
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Tilemaps;
using System.Linq;

public class DataRenderer : MonoBehaviour
{
    // --- Public Fields ---

    [Header("Prefabs")]
    public GameObject NeedsPrefab;
    public GameObject NPC_Prefab; 

    [Header("UI References")]
    public TMP_Text TimeText;
    public TMP_Text NPC_Name;
    public TMP_Text NPC_Health;
    public TMP_Text NPC_Age;
    public Transform NPC_NeedsContainer; // Changed from GameObject to Transform

    [Header("Tilemap References")]
    public Tilemap Tilemap;
    public List<Tile> Tiles;



    private Dictionary<string, GameObject> _npcGameObjects = new Dictionary<string, GameObject>();
    private NPC SelectedNPC;
    private List<NPC> CurrentNPCs = new List<NPC>();
    private Dictionary<string, Tile> _tileLookup;
    private const string DefaultCellType = "Path";
    private bool _hasWorldBeenRendered = false;
    private const int worldWidth = 500;

    void Start()
    {
        if (Tilemap != null)
        {
            Tilemap.ClearAllTiles();
        }

        InitializeTileLookup();
    }

    private void InitializeTileLookup()
    {
        if (Tiles == null || Tiles.Count == 0)
        {
            Debug.LogError("Tiles list is empty. Cannot initialize tile lookup.");
            return;
        }

        _tileLookup = new Dictionary<string, Tile>();
        foreach (var tile in Tiles)
        {
            if (tile != null)
            {
                _tileLookup[tile.name] = tile;
            }
        }
    }

    public void Render(SimSaveState state)
    {
        if (state == null) return;

        CurrentNPCs = state.Npcs;

        if (!_hasWorldBeenRendered)
        {
            InitializeNPCs(state.Npcs);
            StartCoroutine(RenderCellsCo(state.WorldState.Cells));
            _hasWorldBeenRendered = true;
        }

        // 2. Per-Frame Update (Runs EVERY TIME Render is called)
        UpdateNPCGameObjects(state.Npcs);

        // --- UI Updates ---
        // ... (rest of the UI update logic for time and selected NPC) ...
        TimeText.text = new DateTime(2020, 1, 1).Add(TimeSpan.FromHours(state.CurrentTime)).ToString("yyyy-MM-dd HH:mm");

        // Logic to ensure the SelectedNPC reference points to the new data object
        UpdateSelectedNPCReference(state.Npcs);

        if (SelectedNPC != null)
        {
            ClickNPC();
        }
        else
        {
            NPC_Name.text = "No NPC Selected";
            NPC_Health.text = "";
            NPC_Age.text = "";
            ClearNeedsDisplay();
        }
    }

    private void InitializeNPCs(List<NPC> npcs)
{
    foreach (var npcData in npcs)
    {
        // Check if the NPC GameObject already exists (it shouldn't here, but safe)
        if (!_npcGameObjects.ContainsKey(npcData.Name))
        {
            // Instantiate the GameObject
            GameObject npcObject = Instantiate(
                NPC_Prefab, 
                new Vector3(npcData.Position.X, npcData.Position.Y, 0), // Set initial position
                Quaternion.identity
            );
            
            // Get the linking component
            NPCComponent npcComp = npcObject.GetComponent<NPCComponent>();
            if (npcComp != null)
            {
                // Set the unique identifier
                npcComp.NPCName = npcData.Name;
                // Set the reference back to the DataRenderer for click detection
                npcComp.Renderer = this;
            }
            else
            {
                Debug.LogError($"NPC Prefab '{NPC_Prefab.name}' is missing the NPCComponent script!");
            }

            // Store the GameObject reference
            _npcGameObjects.Add(npcData.Name, npcObject);
        }
    }
}

// Runs EVERY FRAME to move/update existing NPC GameObjects
private void UpdateNPCGameObjects(List<NPC> npcs)
{
    // 1. Update existing NPCs
    foreach (var npcData in npcs)
    {
        if (_npcGameObjects.TryGetValue(npcData.Name, out GameObject npcObject))
        {
            // Update the GameObject's position based on the new state
            NPCComponent npcComp = npcObject.GetComponent<NPCComponent>();
            if (npcComp != null)
            {
                npcComp.UpdatePosition(npcData.Position.X, npcData.Position.Y);
            }
            
            // NOTE: If NPCs can be destroyed, you need logic here to clean up 
            // GameObjects for NPCs that are no longer in the 'npcs' list.
        }
    }
}

// Ensure SelectedNPC points to the correct, updated data model object from the new state
private void UpdateSelectedNPCReference(List<NPC> newNpcs)
{
    if (SelectedNPC == null)
    {
        SelectedNPC = newNpcs.FirstOrDefault();
    }
    else
    {
        // Find the new data object that matches the name of the currently selected NPC
        NPC updatedNPC = newNpcs.FirstOrDefault(n => n.Name == SelectedNPC.Name);
        if (updatedNPC != null)
        {
            // Update the reference to the fresh, new data
            SelectedNPC = updatedNPC;
        }
        else
        {
            // NPC was destroyed in the simulation, select the first available
            SelectedNPC = newNpcs.FirstOrDefault();
        }
    }
}

// NEW: Public method for the NPCComponent to call when clicked
public void SelectNPCByName(string npcName)
{
    // Find the NPC data model instance using the stored list
    NPC clickedNPC = CurrentNPCs.FirstOrDefault(npc => npc.Name == npcName);

    if (clickedNPC != null)
    {
        SelectedNPC = clickedNPC;
        ClickNPC(); // Update the UI
    }
}

    // --- NPC UI Methods ---
    public void ClickNPC()
    {
        if (SelectedNPC == null) return;

        NPC_Name.text = SelectedNPC.Name;
        NPC_Health.text = $"Health: {SelectedNPC.health:F2}";
        NPC_Age.text = $"Age: {SelectedNPC.age:F2}";

        UpdateNeedsDisplay();
    }

    void ClearNeedsDisplay()
    {
        // Use NPC_NeedsContainer (Transform)
        foreach (Transform child in NPC_NeedsContainer)
        {
            child.gameObject.SetActive(false);
        }
    }

    void UpdateNeedsDisplay()
    {
        if (SelectedNPC?._Needs == null) return;

        // FIX: Replaced LINQ OrderBy/ToList with a GC-friendly in-place sort.
        SelectedNPC._Needs.Sort((a, b) => string.Compare(a.Name, b.Name));

        int npcNeedsCount = SelectedNPC._Needs.Count;
        int gameObjectNpcCount = NPC_NeedsContainer.childCount;

        for (int i = 0; i < npcNeedsCount; i++)
        {
            Transform needItemTransform;

            if (i >= gameObjectNpcCount)
            {
                // Instantiation still generates garbage, but is necessary for pooling new objects.
                GameObject newNeedObject = Instantiate(NeedsPrefab, NPC_NeedsContainer);
                needItemTransform = newNeedObject.transform;
            }
            else
            {
                needItemTransform = NPC_NeedsContainer.GetChild(i);
            }

            needItemTransform.gameObject.SetActive(true);

            var currentNeed = SelectedNPC._Needs[i];
            TextMeshProUGUI textComponent = needItemTransform.GetComponentInChildren<TextMeshProUGUI>();

            if (textComponent != null)
            {
                // GC is minimal here (string interpolation for simple assignment)
                textComponent.text = $"Need: {currentNeed.Name}\nAmount: {currentNeed.Amount:F2}";
            }
            else
            {
                Debug.LogWarning("TextMeshProUGUI component not found on NeedPrefab child.");
            }
        }

        for (int i = npcNeedsCount; i < gameObjectNpcCount; i++)
        {
            NPC_NeedsContainer.GetChild(i).gameObject.SetActive(false);
        }
    }

    // --- Tilemap Rendering Coroutine (for Spreading Work) ---

    // FIX: Replaced the single blocking RenderCells method with a Coroutine.
    public IEnumerator RenderCellsCo(List<Cell> sparseCells)
    {
        if (Tilemap == null || _tileLookup == null || Tiles.Count == 0)
        {
            Debug.LogError("Tilemap or Tile Lookup is not initialized.");
            yield break;
        }

        // --- HARDCODED WORLD SIZE ---
        const int worldHeight = worldWidth;
        Tile defaultTile = Tiles[0];

        // 1. Full-Fill with Default Tile (Chunked to prevent spike)
        // Chunk size: 100 columns (100 * 1000 rows = 100,000 tiles per frame)
        const int chunkSize = 100;

        for (int chunkX = 0; chunkX < worldWidth; chunkX += chunkSize)
        {
            int currentChunkWidth = Mathf.Min(chunkSize, worldWidth - chunkX);

            // Use Lists for collecting chunk data (converted to arrays once per chunk)
            var chunkPositions = new List<Vector3Int>(currentChunkWidth * worldHeight);
            var chunkTiles = new List<Tile>(currentChunkWidth * worldHeight);

            for (int y = 0; y < worldHeight; y++)
            {
                for (int x = chunkX; x < chunkX + currentChunkWidth; x++)
                {
                    chunkPositions.Add(new Vector3Int(x, y, 0));
                    chunkTiles.Add(defaultTile);
                }
            }

            // Set the tiles for this chunk
            Tilemap.SetTiles(chunkPositions.ToArray(), chunkTiles.ToArray());

            // Pauses execution for one frame, allowing the game to maintain FPS
            yield return null;
        }

        // 2. Overwrite with Sparse (Non-Default) Cells (Runs immediately after full fill)
        var positionsToOverwrite = new List<Vector3Int>(sparseCells.Count);
        var customTilesToSet = new List<Tile>(sparseCells.Count);

        foreach (Cell cell in sparseCells)
        {
            if (cell.Type != DefaultCellType)
            {
                if (_tileLookup.TryGetValue(cell.Type, out Tile customTile))
                {
                    positionsToOverwrite.Add(new Vector3Int(cell.Position.X, cell.Position.Y, 0));
                    customTilesToSet.Add(customTile);
                }
            }
        }

        // Set all custom tiles in a single batch
        if (positionsToOverwrite.Count > 0)
        {
            Tilemap.SetTiles(
                positionsToOverwrite.ToArray(),
                customTilesToSet.ToArray()
            );
        }

        Debug.Log("Full world map rendering complete.");
    }
}