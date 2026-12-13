using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopSign
{
    public enum GridFit
    {
        /// "Before": fixed bubble size. Every row has the same number of columns, so offset rows hang off the screen edges.
        Legacy,
        /// "After": bubble radius comes from the field's real size, and offset rows hold one fewer bubble so every row fits.
        ScreenFit
    }

    public class Bubble
    {
        public int Word, Row, Col;
        public RectTransform Rt;
        public Image Img;
        public TextMeshProUGUI Label;
    }

    /// Hex-packed bubble grid ("odd rows shifted right"). It is laid out inside 'field', a RectTransform whose
    /// pivot is top-centre, so (0,0) is the top-centre of the play area, +x points right and -y points down.
    public class BubbleGrid
    {
        public const int Columns = 10;
        public const int MaxRows = 11;              // a bubble that lands in row MaxRows means the stack reached the cannon
        public const float LegacyRadius = 58f;      // close to the original's bubble size at a 1080-unit width
        const float Sqrt3 = 1.7320508f;

        public float Radius { get; private set; }
        public float GridWidth { get; private set; }
        public float RowHeight => Radius * Sqrt3;
        /// Half the distance between the walls the shot bounces off.
        public float WallHalfWidth { get; private set; }

        public int Count => all.Count;
        public IReadOnlyList<Bubble> All => all;

        readonly RectTransform field;
        readonly GridFit fit;
        readonly string[] words;
        readonly Color[] colors;
        readonly Bubble[,] cells = new Bubble[MaxRows + 1, Columns];
        readonly List<Bubble> all = new();

        public BubbleGrid(RectTransform field, GridFit fit, string[] words, Color[] colors)
        {
            this.field = field;
            this.fit = fit;
            this.words = words;
            this.colors = colors;
        }

        // ---------- Geometry ----------

        /// Recomputes bubble size from the field's current rect and moves every bubble to match.
        /// Call it whenever the screen size, orientation or safe area changes.
        public void Layout()
        {
            Vector2 size = field.rect.size;
            if (fit == GridFit.ScreenFit)
            {
                // Width:  even rows hold Columns bubbles edge to edge, so width = Columns * 2r.
                // Height: MaxRows rows of hex packing take 2r + (MaxRows-1) * r*sqrt(3).
                // The smaller radius wins, so the grid fits both ways (a short screen like an iPad shrinks it).
                float byWidth = size.x / (2f * Columns);
                float byHeight = size.y / (2f + (MaxRows - 1) * Sqrt3);
                Radius = Mathf.Min(byWidth, byHeight);
                GridWidth = Columns * 2f * Radius;
                WallHalfWidth = GridWidth * 0.5f;
            }
            else
            {
                Radius = LegacyRadius;
                GridWidth = Columns * 2f * Radius + Radius; // the offset rows overhang by r
                WallHalfWidth = size.x * 0.5f;             // the ball still bounces off the screen edge
            }

            foreach (var b in all) ApplyView(b);
        }

        public int CountInRow(int row) => (fit == GridFit.ScreenFit && (row & 1) == 1) ? Columns - 1 : Columns;

        public Vector2 CellPos(int row, int col)
        {
            float left = -GridWidth * 0.5f;
            float x = left + Radius + col * 2f * Radius + ((row & 1) == 1 ? Radius : 0f);
            float y = -(Radius + row * RowHeight);
            return new Vector2(x, y);
        }

        public bool InBounds(int r, int c) => r >= 0 && r <= MaxRows && c >= 0 && c < CountInRow(r);

        // Neighbour offsets for an "odd rows shifted right" layout.
        static readonly int[,] EvenN = { { 0, -1 }, { 0, 1 }, { -1, -1 }, { -1, 0 }, { 1, -1 }, { 1, 0 } };
        static readonly int[,] OddN = { { 0, -1 }, { 0, 1 }, { -1, 0 }, { -1, 1 }, { 1, 0 }, { 1, 1 } };

        IEnumerable<(int r, int c)> Neighbours(int row, int col)
        {
            var t = (row & 1) == 1 ? OddN : EvenN;
            for (int i = 0; i < 6; i++)
            {
                int r = row + t[i, 0], c = col + t[i, 1];
                if (InBounds(r, c)) yield return (r, c);
            }
        }

        // ---------- Contents ----------

        public void Clear()
        {
            foreach (var b in all) Object.Destroy(b.Rt.gameObject);
            all.Clear();
            System.Array.Clear(cells, 0, cells.Length);
        }

        /// Fills the top 'rows' rows with clumps of words 0..words-1, deterministic for a seed. Uses the same generator
        /// (Mulberry32) and the same rules as the Expo app, so a tuned seed gives the same starting board on both.
        public void Populate(int rows, int seed)
        {
            Clear();
            var rand = new Mulberry32(seed);
            int wordCount = words.Length;
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < CountInRow(r); c++)
            {
                int w;
                if (c > 0 && rand.Next() < 0.5) w = cells[r, c - 1].Word;
                else if (r > 0 && rand.Next() < 0.5)
                {
                    var up = new List<int>();
                    foreach (var (nr, nc) in Neighbours(r, c))
                        if (nr < r && cells[nr, nc] != null) up.Add(cells[nr, nc].Word);
                    w = up.Count > 0 ? up[(int)(rand.Next() * up.Count)] : (int)(rand.Next() * wordCount);
                }
                else w = (int)(rand.Next() * wordCount);
                Place(r, c, w);
            }
        }

        public Bubble Place(int row, int col, int word)
        {
            var b = CreateView(word);
            b.Row = row;
            b.Col = col;
            cells[row, col] = b;
            all.Add(b);
            ApplyView(b);
            return b;
        }

        public void Remove(Bubble b)
        {
            if (cells[b.Row, b.Col] == b) cells[b.Row, b.Col] = null;
            all.Remove(b);
        }

        public HashSet<int> WordsPresent()
        {
            var set = new HashSet<int>();
            foreach (var b in all) set.Add(b.Word);
            return set;
        }

        /// Bubbles with the same word that are connected to 'start', including 'start' itself.
        public List<Bubble> Cluster(Bubble start)
        {
            var result = new List<Bubble>();
            var seen = new HashSet<Bubble> { start };
            var q = new Queue<Bubble>();
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var b = q.Dequeue();
                result.Add(b);
                foreach (var (r, c) in Neighbours(b.Row, b.Col))
                {
                    var n = cells[r, c];
                    if (n != null && n.Word == start.Word && seen.Add(n)) q.Enqueue(n);
                }
            }
            return result;
        }

        /// Bubbles no longer connected to the ceiling (row 0). These fall once a cluster pops.
        public List<Bubble> Floating()
        {
            var seen = new HashSet<Bubble>();
            var q = new Queue<Bubble>();
            for (int c = 0; c < CountInRow(0); c++)
                if (cells[0, c] != null && seen.Add(cells[0, c])) q.Enqueue(cells[0, c]);
            while (q.Count > 0)
            {
                var b = q.Dequeue();
                foreach (var (r, c) in Neighbours(b.Row, b.Col))
                {
                    var n = cells[r, c];
                    if (n != null && seen.Add(n)) q.Enqueue(n);
                }
            }
            var floating = new List<Bubble>();
            foreach (var b in all)
                if (!seen.Contains(b)) floating.Add(b);
            return floating;
        }

        // ---------- Shot physics ----------

        /// True when a ball centred at p touches the ceiling or any bubble.
        public bool Hits(Vector2 p)
        {
            if (p.y >= -Radius) return true;
            float th = 2f * Radius * 0.85f; // a little forgiving, so a ball can slip through a near-miss gap
            float th2 = th * th;
            foreach (var b in all)
                if ((CellPos(b.Row, b.Col) - p).sqrMagnitude < th2) return true;
            return false;
        }

        /// Traces a shot from 'origin' and returns the polyline it follows: the start, each wall bounce and the
        /// stopping point. The aim preview and the real shot both use this, so the dots never lie.
        public List<Vector2> TracePath(Vector2 origin, Vector2 dir)
        {
            var pts = new List<Vector2> { origin };
            Vector2 p = origin;
            float step = Radius * 0.2f;
            float minX = -WallHalfWidth + Radius, maxX = WallHalfWidth - Radius;
            for (int i = 0; i < 5000; i++)
            {
                p += dir * step;
                if (p.x < minX) { p.x = 2f * minX - p.x; dir.x = -dir.x; pts.Add(p); }
                else if (p.x > maxX) { p.x = 2f * maxX - p.x; dir.x = -dir.x; pts.Add(p); }
                if (Hits(p)) break;
            }
            pts.Add(p);
            return pts;
        }

        /// The empty cell nearest to p that is attached to the ceiling or to another bubble.
        public (int row, int col) NearestFreeCell(Vector2 p)
        {
            (int, int) best = (0, 0);
            float bestD = float.MaxValue;
            for (int r = 0; r <= MaxRows; r++)
            for (int c = 0; c < CountInRow(r); c++)
            {
                if (cells[r, c] != null) continue;
                bool attached = r == 0;
                if (!attached)
                    foreach (var (nr, nc) in Neighbours(r, c))
                        if (cells[nr, nc] != null) { attached = true; break; }
                if (!attached) continue;
                float d = (CellPos(r, c) - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = (r, c); }
            }
            return best;
        }

        // ---------- Views ----------

        public Bubble CreateView(int word)
        {
            var img = UIKit.Img("Bubble_" + words[word], field, SpriteFactory.Disc, colors[word]);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);

            var gloss = UIKit.Img("Gloss", rt, SpriteFactory.Disc, new Color(1, 1, 1, 0.35f));
            gloss.rectTransform.anchorMin = gloss.rectTransform.anchorMax = new Vector2(0.72f, 0.72f);

            var label = UIKit.Label("Word", rt, Vocab.BubbleText(words[word]), 40, Vocab.IsLight(colors[word]) ? Theme.Body : Color.white);
            label.font = Ui.Bold;
            label.rectTransform.Stretch();
            label.enableAutoSizing = true;
            label.fontSizeMin = 8;
            label.lineSpacing = -28; // two-line labels ("heli-/copter") sit tight so they keep a larger size

            return new Bubble { Word = word, Rt = rt, Img = img, Label = label };
        }

        /// Sizes a bubble view for the current radius. Words are auto-sized to fit; words over 7 letters are split
        /// over two lines (Vocab.BubbleText) so they don't shrink below readable size.
        public void SizeView(Bubble b)
        {
            float d = Radius * 2f * 0.98f;
            b.Rt.sizeDelta = new Vector2(d, d);
            ((RectTransform)b.Rt.Find("Gloss")).sizeDelta = new Vector2(d * 0.22f, d * 0.22f);
            b.Label.rectTransform.Stretch(d * 0.05f, 0, d * 0.05f, 0);
            b.Label.fontSizeMax = Radius * 0.62f;
        }

        void ApplyView(Bubble b)
        {
            SizeView(b);
            b.Rt.anchoredPosition = CellPos(b.Row, b.Col);
        }
    }

    /// Mulberry32, bit-for-bit the same as the JavaScript version in the Expo app (src/game/logic.ts).
    public class Mulberry32
    {
        uint a;
        public Mulberry32(int seed) { a = unchecked((uint)seed); }

        /// Next value in [0, 1).
        public double Next()
        {
            unchecked
            {
                a += 0x6D2B79F5u;
                uint t = (a ^ (a >> 15)) * (1u | a);
                t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }
}
