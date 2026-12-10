using System.Collections.Generic;
using System.IO;
using System.Linq;
using RotK.Engine.Board;

namespace RotK.Engine
{
    /// <summary>The main path in order, and the out-and-back route of every lane.</summary>
    public sealed class BoardRoutes
    {
        readonly Dictionary<string, int> _index = new Dictionary<string, int>();
        readonly Dictionary<string, List<string>> _routes = new Dictionary<string, List<string>>();

        public IReadOnlyList<string> MainPath { get; }
        public int HeavenIndex { get; }

        public BoardRoutes(BoardDefinition board)
        {
            var path = new List<string>();
            var cur = board.StartSpace;
            while (true)
            {
                if (_index.ContainsKey(cur.Id) || path.Count > 10_000) throw new InvalidDataException($"Main path loops at {cur.Id}.");
                _index[cur.Id] = path.Count;
                path.Add(cur.Id);
                if (cur.Type == SpaceType.Heaven || cur.Next.Count == 0) break;
                cur = board.Get(cur.Next[0]);
            }
            if (board.Get(path[path.Count - 1]).Type != SpaceType.Heaven) throw new InvalidDataException("Main path does not reach Heaven.");
            MainPath = path;
            HeavenIndex = path.Count - 1;

            foreach (var s in board.Spaces.Where(s => s.Lane != null && s.Lane.Count > 0))
            {
                // Out to the end, then back toward the entrance (R8.1, R8.3). The entrance itself ends the trip.
                var route = new List<string>(s.Lane!);
                for (int i = s.Lane!.Count - 2; i >= 0; i--) route.Add(s.Lane[i]);
                _routes[s.Id] = route;
            }
        }

        public int IndexOf(string spaceId) =>
            _index.TryGetValue(spaceId, out var i) ? i : throw new KeyNotFoundException($"'{spaceId}' is not on the main path.");

        public bool OnMainPath(string spaceId) => _index.ContainsKey(spaceId);

        /// <summary>Lane spaces visited out and back, not counting the entrance.</summary>
        public IReadOnlyList<string> DetourRoute(string entranceId) => _routes[entranceId];
    }
}
