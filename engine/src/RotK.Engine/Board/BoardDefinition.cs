using System.Collections.Generic;
using System.Linq;

namespace RotK.Engine.Board
{
    public enum SpaceType
    {
        Start, Path, Activity, Fruit, Scripture, Crown, InstantEscape, BonusPoints,
        TemptationSidetrack, PathOfSin, SidetrackLane, SinLane,
        Verse, Picture, Blank, EnterPathOfLife, PromotedToGlory, Gates, Heaven
    }

    public enum CrownType { Righteousness, Life, Glory, Incorruption, Rejoicing }

    public sealed class SpaceDefinition
    {
        public string Id { get; set; } = "";
        public SpaceType Type { get; set; }
        public string? Label { get; set; }
        public string? Color { get; set; }
        /// <summary>Normalised position on the board image, 0..1 from the top-left.</summary>
        public double X { get; set; }
        public double Y { get; set; }
        /// <summary>Text rotation in degrees, for later artwork.</summary>
        public double Rot { get; set; }
        /// <summary>Main-path successor (lane spaces leave this empty).</summary>
        public List<string> Next { get; set; } = new List<string>();
        /// <summary>For TemptationSidetrack / PathOfSin entrances: the lane's spaces in order away from the entrance.</summary>
        public List<string>? Lane { get; set; }
        public CrownType? Crown { get; set; }
        public int? Stars { get; set; }
    }

    public sealed class BoardMeta
    {
        public string? Image { get; set; }
        /// <summary>How and when the board was mapped.</summary>
        public string? Source { get; set; }
        public Dictionary<string, int> ExpectedCounts { get; set; } = new Dictionary<string, int>();
        public List<string> CountNotes { get; set; } = new List<string>();
    }

    public sealed class BoardDefinition
    {
        public int Version { get; set; }
        public BoardMeta Meta { get; set; } = new BoardMeta();
        public List<SpaceDefinition> Spaces { get; set; } = new List<SpaceDefinition>();

        Dictionary<string, SpaceDefinition>? _byId;

        Dictionary<string, SpaceDefinition> ById =>
            _byId ??= Spaces.GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First());

        public bool TryGet(string id, out SpaceDefinition space) => ById.TryGetValue(id, out space!);

        public SpaceDefinition Get(string id) =>
            TryGet(id, out var s) ? s : throw new KeyNotFoundException($"No space '{id}'.");

        public SpaceDefinition StartSpace => Spaces.First(s => s.Type == SpaceType.Start);
    }
}
