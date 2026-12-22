using System;

namespace Frontline.Core
{
    /// <summary>
    /// Oyunun harita izgarasi. Dikey tutus icin tasarlanmistir:
    /// y = Height - 1 ust kenar (birliklerin girisi), y = 0 alt kenar (us).
    /// Unity'ye bagimli degildir; koordinatlar duz int indeks olarak tasinir.
    /// </summary>
    public sealed class BattleGrid
    {
        private readonly CellKind[] cells;
        private readonly bool[] bridge;
        private readonly byte[] gate;
        private readonly SceneryKind[] hint;

        public int Width { get; }
        public int Height { get; }
        public int CellCount => cells.Length;

        public BattleGrid(int width, int height)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Genislik pozitif olmali.");
            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height), "Yukseklik pozitif olmali.");

            Width = width;
            Height = height;
            cells = new CellKind[width * height];
            bridge = new bool[cells.Length];
            gate = new byte[cells.Length];
            hint = new SceneryKind[cells.Length];
        }

        public int Index(int x, int y) => y * Width + x;
        public int X(int index) => index % Width;
        public int Y(int index) => index / Width;

        /// <summary>Su ustunden gecen patika hucresi mi (kopru)?</summary>
        public bool IsBridge(int index) => bridge[index];
        public void SetBridge(int index, bool value) => bridge[index] = value;

        /// <summary>Bocek yuvasi numarasi (1..6); 0 = yuva degil.</summary>
        public int GateAt(int index) => gate[index];
        public void SetGate(int index, int value) => gate[index] = (byte)value;

        /// <summary>Planin istedigi ortu turu; None = tohum secer.</summary>
        public SceneryKind HintAt(int index) => hint[index];
        public void SetHint(int index, SceneryKind value) => hint[index] = value;

        public bool InBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public CellKind Get(int index) => cells[index];
        public void Set(int index, CellKind kind) => cells[index] = kind;

        /// <summary>Yalnizca koridor hucreleri yurunebilir.</summary>
        public bool IsWalkable(int index) => cells[index] == CellKind.Corridor;

        /// <summary>
        /// 4 yonlu komsulari buffer'a yazar ve sayisini dondurur.
        /// Buffer en az 4 elemanli olmalidir. Yurunebilirlik kontrolu yapmaz.
        /// </summary>
        public int GetNeighbors(int index, int[] buffer)
        {
            if (buffer == null || buffer.Length < 4)
                throw new ArgumentException("Buffer en az 4 elemanli olmali.", nameof(buffer));

            int x = X(index);
            int y = Y(index);
            int count = 0;

            if (y + 1 < Height) buffer[count++] = Index(x, y + 1);
            if (y - 1 >= 0)     buffer[count++] = Index(x, y - 1);
            if (x - 1 >= 0)     buffer[count++] = Index(x - 1, y);
            if (x + 1 < Width)  buffer[count++] = Index(x + 1, y);

            return count;
        }
    }
}
