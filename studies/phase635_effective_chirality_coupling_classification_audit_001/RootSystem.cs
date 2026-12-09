using Phase629;

namespace Phase635;

/// <summary>
/// Full-rank reductive subalgebra of so(14,C) given by simple roots inside the so(14) root system.
/// All weights are integer 7-vectors in the doubled units of phase629 (H1..H7). Exact integer arithmetic only:
/// characters by the Freudenthal recursion, decomposition by highest-weight peeling (self-validating: the
/// multiset must be exhausted exactly, any negative count throws).
/// </summary>
public sealed class RootSystem
{
    public string Name { get; }
    public IReadOnlyList<int[]> Simple { get; }
    public IReadOnlyList<int[]> Positive { get; }
    public int[] Rho { get; }
    private readonly Dictionary<string, Dictionary<string, int>> _characters = new();

    public RootSystem(string name, IEnumerable<int[]> simple)
    {
        Name = name;
        Simple = simple.ToList();
        var all = new Dictionary<string, int[]>();
        var queue = new Queue<int[]>();
        foreach (var s in Simple) { if (all.TryAdd(Alg.Key(s), s)) queue.Enqueue(s); }
        while (queue.Count > 0)
        {
            var r = queue.Dequeue();
            foreach (var s in Simple)
            {
                var x = Reflect(r, s);
                if (all.TryAdd(Alg.Key(x), x)) queue.Enqueue(x);
            }
        }
        var pos = new Dictionary<string, int[]>();
        foreach (var s in Simple) pos[Alg.Key(s)] = s;
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (var a in pos.Values.ToList())
                foreach (var s in Simple)
                {
                    var x = Add(a, s, 1);
                    var k = Alg.Key(x);
                    if (all.ContainsKey(k) && pos.TryAdd(k, x)) grew = true;
                }
        }
        if (2 * pos.Count != all.Count) throw new InvalidOperationException("positive root count mismatch");
        Positive = pos.Values.ToList();
        var rho = new int[Alg.Rank];
        foreach (var a in Positive) for (int i = 0; i < Alg.Rank; i++) rho[i] += a[i];
        for (int i = 0; i < Alg.Rank; i++)
        {
            if (rho[i] % 2 != 0) throw new InvalidOperationException("rho not integral in doubled units");
            rho[i] /= 2;
        }
        Rho = rho;
    }

    public static long Dot(int[] a, int[] b)
    {
        long s = 0;
        for (int i = 0; i < a.Length; i++) s += (long)a[i] * b[i];
        return s;
    }

    public static int[] Add(int[] a, int[] b, int c)
    {
        var x = new int[a.Length];
        for (int i = 0; i < a.Length; i++) x[i] = a[i] + c * b[i];
        return x;
    }

    public static int[] Reflect(int[] w, int[] alpha)
    {
        long num = 2 * Dot(w, alpha), den = Dot(alpha, alpha);
        if (num % den != 0) throw new InvalidOperationException("non-integral reflection");
        return Add(w, alpha, (int)(-num / den));
    }

    public int[] Dominant(int[] w)
    {
        var x = (int[])w.Clone();
        bool moved = true;
        while (moved)
        {
            moved = false;
            foreach (var s in Simple)
                if (Dot(x, s) < 0) { x = Reflect(x, s); moved = true; }
        }
        return x;
    }

    public bool IsDominant(int[] w) => Simple.All(s => Dot(w, s) >= 0);

    /// <summary>Weight multiset of the irreducible representation with highest weight hw (Freudenthal, exact).</summary>
    public Dictionary<string, int> Character(int[] hw)
    {
        var key = Alg.Key(hw);
        if (_characters.TryGetValue(key, out var cached)) return cached;
        if (!IsDominant(hw)) throw new InvalidOperationException("highest weight not dominant");
        var mult = new Dictionary<string, long> { [key] = 1 };
        var top = Add(hw, Rho, 1);
        long n0 = Dot(top, top), fTop = Dot(hw, Rho);
        var level = new List<int[]> { hw };
        while (level.Count > 0)
        {
            var cand = new Dictionary<string, int[]>();
            foreach (var v in level)
                foreach (var s in Simple)
                {
                    var w = Add(v, s, -1);
                    cand.TryAdd(Alg.Key(w), w);
                }
            var next = new List<int[]>();
            foreach (var (k, w) in cand)
            {
                var mr = Add(w, Rho, 1);
                long den = n0 - Dot(mr, mr), num = 0;
                foreach (var a in Positive)
                {
                    var x = Add(w, a, 1);
                    while (Dot(x, Rho) <= fTop)
                    {
                        if (mult.TryGetValue(Alg.Key(x), out var m)) num += m * Dot(x, a);
                        x = Add(x, a, 1);
                    }
                }
                num *= 2;
                if (den == 0)
                {
                    if (num != 0) throw new InvalidOperationException("Freudenthal: zero denominator with non-zero numerator");
                    continue;
                }
                if (num % den != 0) throw new InvalidOperationException("Freudenthal: non-integral multiplicity");
                long mu = num / den;
                if (mu < 0) throw new InvalidOperationException("Freudenthal: negative multiplicity");
                if (mu > 0) { mult[k] = mu; next.Add(w); }
            }
            level = next;
        }
        var res = mult.ToDictionary(kv => kv.Key, kv => checked((int)kv.Value));
        _characters[key] = res;
        return res;
    }

    public int Dimension(int[] hw) => Character(hw).Values.Sum();

    /// <summary>Irreducible content (highest-weight key -> multiplicity) of a weight multiset; throws unless exact.</summary>
    public Dictionary<string, int> Decompose(Dictionary<string, int> multiset)
    {
        var rem = new Dictionary<string, int>(multiset);
        var res = new Dictionary<string, int>();
        while (rem.Count > 0)
        {
            string? best = null;
            long bestF = long.MinValue;
            foreach (var k in rem.Keys)
            {
                long f = Dot(Alg.Parse(k), Rho);
                if (f > bestF) { bestF = f; best = k; }
            }
            int m0 = rem[best!];
            if (m0 <= 0) throw new InvalidOperationException("non-positive multiplicity while peeling");
            foreach (var (k, c) in Character(Alg.Parse(best!)))
            {
                int have = rem.GetValueOrDefault(k) - m0 * c;
                if (have < 0) throw new InvalidOperationException($"peeling went negative in {Name}");
                if (have == 0) rem.Remove(k); else rem[k] = have;
            }
            res[best!] = res.GetValueOrDefault(best!) + m0;
        }
        return res;
    }
}
