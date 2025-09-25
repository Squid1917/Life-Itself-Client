using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

public class NPC
{
    public string Name { get; set; }
    public Position Position { get; set; }
    public string CurrentStatus { get; set; }
    public float NextTickTime { get; set; }
}