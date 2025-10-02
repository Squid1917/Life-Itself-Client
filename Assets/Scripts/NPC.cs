using System.Collections.Generic;
using MessagePack;

[MessagePackObject]
public class NPC
{
    [Key(1)]
    public string Name { get; set; }
    [Key(2)]
    public Position Position { get; set; }
    [Key(3)]
    public string CurrentStatus { get; set; }
    [Key(4)]
    public float NextTickTime { get; set; }
    [Key(5)]
    public int age { get; set; } = 50;
    [Key(6)]
    public int health { get; set; } = 100;

    [Key(7)]
    public List<Need> _Needs { get; set; }
}