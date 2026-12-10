using System.Collections.Generic;
using System.Linq;

namespace RotK.Engine.Board
{
    public sealed class BoardIssue
    {
        public BoardIssue(string spaceId, string message) { SpaceId = spaceId; Message = message; }
        public string SpaceId { get; }
        public string Message { get; }
        public override string ToString() => $"{SpaceId}: {Message}";
    }

    public static class BoardValidator
    {
        static readonly SpaceType[] Entrances = { SpaceType.TemptationSidetrack, SpaceType.PathOfSin };

        public static IReadOnlyList<BoardIssue> Validate(BoardDefinition board)
        {
            var issues = new List<BoardIssue>();
            void Add(string id, string msg) => issues.Add(new BoardIssue(id, msg));

            foreach (var dup in board.Spaces.GroupBy(s => s.Id).Where(g => g.Count() > 1))
                Add(dup.Key, "duplicate id");

            var ids = new HashSet<string>(board.Spaces.Select(s => s.Id));
            if (board.Spaces.Count(s => s.Type == SpaceType.Start) != 1) Add("-", "board needs exactly one Start");
            if (board.Spaces.Count(s => s.Type == SpaceType.Heaven) != 1) Add("-", "board needs exactly one Heaven");

            var laneMembers = new HashSet<string>(board.Spaces.Where(s => s.Lane != null).SelectMany(s => s.Lane!));

            foreach (var s in board.Spaces)
            {
                foreach (var n in s.Next.Concat(s.Lane ?? new List<string>()))
                    if (!ids.Contains(n)) Add(s.Id, $"links to unknown space '{n}'");

                bool isLaneSpace = laneMembers.Contains(s.Id);
                if (s.Type != SpaceType.Heaven && !isLaneSpace && s.Next.Count == 0) Add(s.Id, "has no next");

                bool isEntrance = Entrances.Contains(s.Type);
                if (s.Lane != null && !isEntrance) Add(s.Id, "lane only allowed on TemptationSidetrack or PathOfSin");
                if (isEntrance && (s.Lane == null || s.Lane.Count == 0)) Add(s.Id, "entrance needs a lane");
                if (isEntrance && s.Lane != null)
                {
                    var want = s.Type == SpaceType.TemptationSidetrack ? SpaceType.SidetrackLane : SpaceType.SinLane;
                    foreach (var laneId in s.Lane)
                    {
                        if (!board.TryGet(laneId, out var lane)) continue;
                        if (lane.Type != want && lane.Type != SpaceType.InstantEscape)
                            Add(laneId, $"lane space type {lane.Type} does not match {s.Type}");
                    }
                }

                if (s.Type == SpaceType.Crown && s.Crown == null) Add(s.Id, "Crown space needs a crown");
                if (s.Type == SpaceType.BonusPoints && (s.Stars == null || s.Stars <= 0)) Add(s.Id, "BonusPoints space needs stars");
                if (s.X < 0 || s.X > 1 || s.Y < 0 || s.Y > 1) Add(s.Id, "coordinates outside 0..1");
            }

            foreach (var g in board.Spaces.Where(s => s.Crown != null).GroupBy(s => s.Crown!.Value).Where(g => g.Count() > 1))
                Add(g.First().Id, $"crown {g.Key} appears {g.Count()} times");

            // Only walk the path once the links are known to be sound.
            if (issues.Count == 0 && !HeavenReachable(board)) Add("-", "Heaven is not reachable from Start");
            return issues;
        }

        static bool HeavenReachable(BoardDefinition board)
        {
            var seen = new HashSet<string>();
            var cur = board.StartSpace;
            while (cur.Type != SpaceType.Heaven)
            {
                if (!seen.Add(cur.Id) || cur.Next.Count == 0) return false;
                cur = board.Get(cur.Next[0]);
            }
            return true;
        }

        /// <summary>Counts spaces in the categories used by the board's margin statistics.</summary>
        public static IReadOnlyDictionary<string, int> CountByCategory(BoardDefinition board)
        {
            int C(params SpaceType[] t) => board.Spaces.Count(s => t.Contains(s.Type));
            return new Dictionary<string, int>
            {
                ["Total"] = board.Spaces.Count,
                ["Crown"] = C(SpaceType.Crown),
                ["Activity"] = C(SpaceType.Activity),
                ["Fruit"] = C(SpaceType.Fruit),
                ["Scripture"] = C(SpaceType.Scripture),
                ["InstantEscape"] = C(SpaceType.InstantEscape),
                ["BonusPoints"] = C(SpaceType.BonusPoints),
                ["Extra"] = C(SpaceType.Verse, SpaceType.Blank),
            };
        }

        /// <summary>Categories whose count differs from meta.expectedCounts and that no countNotes entry ("Category: why") explains.</summary>
        public static IReadOnlyList<string> UnexplainedCountMismatches(BoardDefinition board)
        {
            var actual = CountByCategory(board);
            int Found(string key) => actual.TryGetValue(key, out var a) ? a : 0;
            return board.Meta.ExpectedCounts
                .Where(kv => Found(kv.Key) != kv.Value)
                .Where(kv => !board.Meta.CountNotes.Any(n => n.StartsWith(kv.Key + ":")))
                .Select(kv => $"{kv.Key}: expected {kv.Value}, found {Found(kv.Key)}")
                .ToList();
        }
    }
}
