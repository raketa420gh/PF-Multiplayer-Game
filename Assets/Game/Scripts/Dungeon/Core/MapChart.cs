using System.Collections.Generic;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// What a map has charted of a floor: the cells its bearer has walked. Only the server keeps it (the fog on screen is every
    /// client's own, MapFogView) and it is never networked: it goes with the map into the body of the fallen and on to
    /// whoever takes the map there.
    public sealed class MapChart
    {
        public const float CellSize = 4f;
        /// Cells per side: the floor lies centred on the scene origin, the grid spans 256 m of it.
        public const int Size = 64;
        /// The chart goes to a client in chunks of whole rows, each small enough for one RPC.
        public const int ChunkCount = 4;

        private const int RowBytes = Size / 8;
        private const int ChunkBytes = Size / ChunkCount * RowBytes;

        private readonly byte[] _cells = new byte[Size * RowBytes];

        public void Mark(Vector3 position)
        {
            int x = Mathf.FloorToInt(position.x / CellSize) + Size / 2;
            int y = Mathf.FloorToInt(position.z / CellSize) + Size / 2;

            if (x >= 0 && y >= 0 && x < Size && y < Size)
                _cells[y * RowBytes + x / 8] |= (byte)(1 << (x % 8));
        }

        public void Merge(MapChart other)
        {
            for (int i = 0; i < _cells.Length; i++)
                _cells[i] |= other._cells[i];
        }

        /// The cells of a chunk as they go over the network; null when none of them is charted.
        public byte[] GetChunk(int chunk)
        {
            byte[] cells = new byte[ChunkBytes];
            System.Array.Copy(_cells, chunk * ChunkBytes, cells, 0, ChunkBytes);

            return System.Array.Exists(cells, cell => cell != 0) ? cells : null;
        }

        /// Centres of the charted cells of a received chunk, on the floor plane.
        public static List<Vector3> GetPoints(int chunk, byte[] cells)
        {
            List<Vector3> points = new();

            for (int i = 0; i < cells.Length * 8; i++)
            {
                if ((cells[i / 8] & (1 << (i % 8))) == 0)
                    continue;

                int x = i % Size;
                int y = chunk * (Size / ChunkCount) + i / Size;
                points.Add(new Vector3(x - Size / 2 + 0.5f, 0f, y - Size / 2 + 0.5f) * CellSize);
            }

            return points;
        }
    }
}
