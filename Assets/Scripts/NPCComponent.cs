using UnityEngine;

public class NPCComponent : MonoBehaviour
{
    [HideInInspector]
    public string NPCName; 
    
    public DataRenderer Renderer;

    public void UpdatePosition(float x, float y)
    {
        transform.position = new Vector3(x + 0.5f, y + 0.5f, 0); 
    }
    
    private void OnMouseDown()
    {
        if (Renderer != null)
        {
            Renderer.SelectNPCByName(NPCName);
        }
    }
}