using System.Text;

namespace BloogBot.Game
{
    public class Spell
    {
        public Spell(int id, int cost, string name, string description, string tooltip, int dispelType = 0, int mechanic = 0)
        {
            Id = id;
            Cost = cost;
            Name = name;
            Description = description;
            Tooltip = tooltip;
            DispelType = dispelType;
            Mechanic = mechanic;
        }

        public int Id { get; }

        public int Cost { get; }

        public string Name { get; }
        
        public string Description { get; }

        public string Tooltip { get; }

        public int DispelType { get; }

        public int Mechanic { get; }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Spell {Id}:");
            sb.AppendLine($"  Cost: {Cost}");
            sb.AppendLine($"  Name: {Name}");
            sb.AppendLine($"  Description: {Description}");
            sb.AppendLine($"  Tooltip: {Tooltip}");
            return sb.ToString();
        }
    }
}
