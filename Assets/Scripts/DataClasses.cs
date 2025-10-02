using System.Collections.Generic;
using MessagePack;


//Cell Data
[MessagePackObject]
public class Cell
{
    [Key(0)]
    public Position Position { get; set; }
    [Key(1)]
    public string Type { get; set; }
    [Key(2)]
    public Building Building { get; set; }
}

//Sim Settings
public class SimulationConfig
{
    public SimulationSettings SimulationSettings { get; set; }
    public List<Need> Needs { get; set; }
    public List<Building> Buildings { get; set; }
}

public class SimulationSettings
{
    public int TimeScale { get; set; } // Time multiplier in sim. Simulation minutes per real world minute
    public int WorldWidth { get; set; }
    public int WorldHeight { get; set; }
    public int InitialNPCs { get; set; }
    public int SaveIntervalInSimMinutes { get; set; } // How oten the sim saves it state
    public int IdleNextTick { get; set; } // Amount of minutes for next tick time when the npc is idle
}


//World Data
[MessagePackObject]
public class WorldData
{
    [Key(0)]
    public List<Cell> Cells { get; set; }
}

[MessagePackObject]
public class SimSaveState
{
    [Key(0)]
    public float CurrentTime { get; set; }
    [Key(1)]
    public List<NPC> Npcs { get; set; }
    [Key(2)]
    public WorldData WorldState { get; set; }
}


//Need Config
[MessagePackObject]
public class Need
{
    [Key(0)]
    public string Name { get; set; } // Name of the need
    [Key(1)]
    public float DecayRate { get; set; } // How many points it drops every hour
    [Key(2)]
    public float Threshold { get; set; } // Threshold needed to be filled
    [Key(3)]
    public float Amount { get; set; }
}

[MessagePackObject]
public class Satisfaction
{
    [Key(0)]
    public string NeedName { get; set; }
    [Key(1)]
    public float Amount { get; set; }
    [Key(2)]
    public float TimeCostInHours { get; set; }
}

[MessagePackObject]
public class Building
{
    [Key(0)]
    public string Name { get; set; }
    [Key(1)]
    public double GenerationChance { get; set; }
    [Key(2)]
    public List<Satisfaction> Satisfactions { get; set; }
}
