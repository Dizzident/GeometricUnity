using System.Numerics;

namespace Phase632;

/// <summary>Solution analysis of a linear selector inside one bracket reading of the bilinear family.</summary>
public sealed class ReadingResult
{
    public string Brackets = "";
    public bool TiedParameters;
    public List<BigInteger[]> Rows = new();          // over monomials [a, b, a'c, a'd, b'c, b'd]
    public int Unknowns;                             // 2 tied (a,b) or 4 untied (a,b,a',b')
    public int GenericRank;
    public List<string> MaximalMinors = new();       // distinct normalised nonzero maximal minors in (c,d)
    public List<Poly2> MinorPolys = new();
    public Poly2[][] Matrix = [];

    public static readonly string[] Monomials = ["a", "b", "a'c", "a'd", "b'c", "b'd"];

    public string RowText(BigInteger[] r) => string.Join(" ", Enumerable.Range(0, 6).Where(i => !r[i].IsZero).Select(i => $"{(r[i].Sign > 0 ? "+" : "-")}{(BigInteger.Abs(r[i]).IsOne ? "" : BigInteger.Abs(r[i]) + "*")}{Monomials[i]}")) + " = 0";

    /// <summary>Kernel of the specialised matrix A(c,d) as primitive integer vectors over (a,b) or (a,b,a',b').</summary>
    public List<BigInteger[]> KernelAt(BigInteger c, BigInteger d)
    {
        var rows = Matrix.Select(r => r.Select(p => p.Eval(c, d)).ToArray()).ToList();
        return Analysis.NullspaceBig(Lin.Rref(rows, Unknowns), Unknowns);
    }
}

public static class Analysis
{
    public static List<BigInteger[]> NullspaceBig(List<BigInteger[]> rref, int nc)
    {
        var pivCol = rref.Select(r => Array.FindIndex(r, v => !v.IsZero)).ToList();
        var isPivot = new bool[nc];
        foreach (int c in pivCol) isPivot[c] = true;
        var kernel = new List<BigInteger[]>();
        for (int f = 0; f < nc; f++)
        {
            if (isPivot[f]) continue;
            BigInteger l = 1;
            for (int r = 0; r < rref.Count; r++)
                if (!rref[r][f].IsZero) { var d = rref[r][pivCol[r]]; l = l / BigInteger.GreatestCommonDivisor(l, d) * d; }
            var v = new BigInteger[nc];
            v[f] = l;
            for (int r = 0; r < rref.Count; r++) if (!rref[r][f].IsZero) v[pivCol[r]] = -rref[r][f] * (l / rref[r][pivCol[r]]);
            Lin.Primitive(v);
            kernel.Add(v);
        }
        return kernel;
    }

    /// <summary>
    /// Restricts a selector row space (width w) to one reading via the linear map T (6 x w) and analyses the
    /// resulting linear system A(c,d) x = 0 in x = (a,b) [tied] or (a,b,a',b') [untied].
    /// </summary>
    public static ReadingResult Analyze(List<BigInteger[]> basis, int x1, int x2, int x3, bool tied, Func<int, int, int, List<(int Monomial, int Source, int Weight)>> map)
    {
        var t = map(x1, x2, x3);
        var restricted = Lin.Rref(basis.Select(r =>
        {
            var o = new BigInteger[6];
            foreach (var (m, s, w) in t) o[m] += w * r[s];
            return o;
        }), 6);
        var res = new ReadingResult
        {
            Brackets = string.Concat(new[] { x1, x2, x3 }.Select(x => x == 0 ? 'C' : 'A')), TiedParameters = tied, Rows = restricted, Unknowns = tied ? 2 : 4,
        };
        var c = Poly2.Mono(1, 0, 1); var d = Poly2.Mono(0, 1, 1);
        res.Matrix = restricted.Select(r =>
        {
            Poly2 k(int i) => Poly2.Const(r[i]);
            Poly2 pa = k(2) * c + k(3) * d, pb = k(4) * c + k(5) * d;
            return tied ? new[] { k(0) + pa, k(1) + pb } : new[] { k(0), k(1), pa, pb };
        }).ToArray();
        int nr = res.Matrix.Length, nx = res.Unknowns;
        for (int size = System.Math.Min(nr, nx); size >= 1 && res.GenericRank == 0; size--)
        {
            var minors = new Dictionary<string, Poly2>();
            foreach (var rs in Subsets(nr, size))
                foreach (var cs in Subsets(nx, size))
                {
                    var det = Poly2.Det(rs.Select(r => cs.Select(cc => res.Matrix[r][cc]).ToArray()).ToArray());
                    if (det.IsZero) continue;
                    det.Normalize();
                    minors[det.Key()] = det;
                }
            if (minors.Count > 0)
            {
                res.GenericRank = size;
                if (size == nx) { res.MaximalMinors = minors.Keys.OrderBy(s => s.Length).ThenBy(s => s, StringComparer.Ordinal).ToList(); res.MinorPolys = res.MaximalMinors.Select(key => minors[key]).ToList(); }
            }
        }
        return res;
    }

    public static IEnumerable<int[]> Subsets(int n, int k)
    {
        var idx = Enumerable.Range(0, k).ToArray();
        if (k > n) yield break;
        while (true)
        {
            yield return (int[])idx.Clone();
            int i = k - 1;
            while (i >= 0 && idx[i] == n - k + i) i--;
            if (i < 0) yield break;
            idx[i]++;
            for (int j = i + 1; j < k; j++) idx[j] = idx[j - 1] + 1;
        }
    }

    public static List<(int, int, int)> PlainMap(int x1, int x2, int x3)
        => Member.Coords(x1, x2, x3).Select((src, m) => (m, src, 1)).ToList();
}
