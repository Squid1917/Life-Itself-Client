using System.Collections.Generic;


//Cell Data
public class Cell
{
    public Position Position { get; set; }
    public string Type { get; set; }
    public Building? Building { get; set; }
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
public class WorldData
{
    public List<Cell> Cells { get; set; }
}

public class SimSaveState
{
    public float CurrentTime { get; set; }
    public List<NPC> Npcs { get; set; }
    public WorldData WorldState { get; set; }
}


//Need Config
public class Need
{
    public string Name { get; set; } // Name of the need
    public float DecayRate { get; set; } // How many points it drops every hour
    public float Threshold { get; set; } // Threshold needed to be filled
    public float Amount { get; set; }
}

public class Satisfaction
{
    public string NeedName { get; set; }
    public float Amount { get; set; }
    public float TimeCostInHours { get; set; }
}

public class Building
{
    public string Name { get; set; }
    public double GenerationChance { get; set; }
    public List<Satisfaction>? Satisfactions { get; set; }
}
