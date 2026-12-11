using System.Numerics;

namespace P669;

/// <summary>Part B: the graded algebra gl(N) + S + S* with the charge-one identification, its invariant form,
/// the real form, and the single-real-spinor alternatives. All arithmetic exact.</summary>
public static class PartB
{
    /// <summary>Homogeneous element of the abstract graded algebra: even = matrix A; odd = (psi column, chi row).</summary>
    public sealed class El
    {
        public readonly bool Odd;
        public readonly long[,]? A;
        public readonly long[]? Psi, Chi;
        public El(long[,] a) { Odd = false; A = a; }
        public El(long[] psi, long[] chi) { Odd = true; Psi = psi; Chi = chi; }
        public bool IsZero
        {
            get
            {
                if (!Odd) { foreach (var x in A!) if (x != 0) return false; return true; }
                return Psi!.All(x => x == 0) && Chi!.All(x => x == 0);
            }
        }
    }

    public static El Add(El x, El y, long sy)
    {
        if (x.Odd != y.Odd) throw new InvalidOperationException("parity");
        if (!x.Odd)
        {
            int n = x.A!.GetLength(0);
            var a = new long[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) a[i, j] = checked(x.A[i, j] + sy * y.A![i, j]);
            return new El(a);
        }
        else
        {
            int n = x.Psi!.Length;
            var p = new long[n]; var c = new long[n];
            for (int i = 0; i < n; i++) { p[i] = checked(x.Psi[i] + sy * y.Psi![i]); c[i] = checked(x.Chi![i] + sy * y.Chi![i]); }
            return new El(p, c);
        }
    }

    /// <summary>Graded bracket; odd-odd: {(psi1,chi1),(psi2,chi2)} = psi1 (x) chi2 + psi2 (x) chi1 + s (chi2.psi1 + chi1.psi2) 1.</summary>
    public static El Br(El x, El y, long s)
    {
        if (!x.Odd && !y.Odd)
        {
            var a = x.A!; var b = y.A!;
            int n = a.GetLength(0);
            var r = new long[n, n];
            for (int i = 0; i < n; i++)
                for (int k = 0; k < n; k++)
                {
                    long aik = a[i, k], bik = b[i, k];
                    if (aik != 0) for (int j = 0; j < n; j++) r[i, j] = checked(r[i, j] + aik * b[k, j]);
                    if (bik != 0) for (int j = 0; j < n; j++) r[i, j] = checked(r[i, j] - bik * a[k, j]);
                }
            return new El(r);
        }
        if (!x.Odd && y.Odd)
        {
            var a = x.A!;
            int n = a.GetLength(0);
            var p = new long[n]; var c = new long[n];
            for (int i = 0; i < n; i++)
                for (int k = 0; k < n; k++)
                {
                    long v = a[i, k];
                    if (v == 0) continue;
                    p[i] = checked(p[i] + v * y.Psi![k]);      // A psi
                    c[k] = checked(c[k] - y.Chi![i] * v);      // -chi A
                }
            return new El(p, c);
        }
        if (x.Odd && !y.Odd)
        {
            var r = Br(y, x, s);
            return new El(r.Psi!.Select(v => -v).ToArray(), r.Chi!.Select(v => -v).ToArray());
        }
        {
            int n = x.Psi!.Length;
            var r = new long[n, n];
            long tr = 0;
            for (int i = 0; i < n; i++)
            {
                tr = checked(tr + y.Chi![i] * x.Psi[i] + x.Chi![i] * y.Psi![i]);
                long xp = x.Psi[i], yp = y.Psi![i];
                if (xp != 0) for (int j = 0; j < n; j++) r[i, j] = checked(r[i, j] + xp * y.Chi[j]);
                if (yp != 0) for (int j = 0; j < n; j++) r[i, j] = checked(r[i, j] + yp * x.Chi[j]);
            }
            if (s != 0 && tr != 0) for (int i = 0; i < n; i++) r[i, i] = checked(r[i, i] + s * tr);
            return new El(r);
        }
    }

    /// <summary>Graded Jacobi defect [x,[y,z]] - [[x,y],z] - (-1)^{|x||y|} [y,[x,z]].</summary>
    public static El Jac(El x, El y, El z, long s)
    {
        var t1 = Br(x, Br(y, z, s), s);
        var t2 = Br(Br(x, y, s), z, s);
        var t3 = Br(y, Br(x, z, s), s);
        long sg = (x.Odd && y.Odd) ? -1 : 1;
        return Add(Add(t1, t2, -1), t3, -sg);
    }

    public static List<El> Basis(int n)
    {
        var l = new List<El>();
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var a = new long[n, n]; a[i, j] = 1; l.Add(new El(a)); }
        for (int i = 0; i < n; i++) { var p = new long[n]; p[i] = 1; l.Add(new El(p, new long[n])); }
        for (int i = 0; i < n; i++) { var c = new long[n]; c[i] = 1; l.Add(new El(new long[n], c)); }
        return l;
    }

    public static string Describe(El e, int n)
    {
        if (!e.Odd)
        {
            var parts = new List<string>();
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (e.A![i, j] != 0) parts.Add($"{e.A[i, j]} E[{i},{j}]");
            return parts.Count == 0 ? "0" : string.Join(" + ", parts);
        }
        var q = new List<string>();
        for (int i = 0; i < n; i++) if (e.Psi![i] != 0) q.Add($"{e.Psi[i]} psi[{i}]");
        for (int i = 0; i < n; i++) if (e.Chi![i] != 0) q.Add($"{e.Chi[i]} chibar[{i}]");
        return q.Count == 0 ? "0" : string.Join(" + ", q);
    }

    /// <summary>Full enumeration of the graded Jacobi identity over all ordered basis triples.</summary>
    public static (long triples, long violations, long oddOddOdd, string? first) JacobiAllBasis(int n, long s, ParallelOptions po)
    {
        var basis = Basis(n);
        int nb = basis.Count;
        long viol = 0, ooo = 0;
        string? first = null;
        object gate = new();
        Parallel.For(0, nb, po, ix =>
        {
            long lv = 0, lo = 0; string? lf = null; int lfKey = int.MaxValue;
            for (int iy = 0; iy < nb; iy++)
                for (int iz = 0; iz < nb; iz++)
                {
                    var j = Jac(basis[ix], basis[iy], basis[iz], s);
                    if (j.IsZero) continue;
                    lv++;
                    if (basis[ix].Odd && basis[iy].Odd && basis[iz].Odd) lo++;
                    int key = iy * nb + iz;
                    if (lf == null || key < lfKey)
                    {
                        lfKey = key;
                        lf = $"x = {Describe(basis[ix], n)}, y = {Describe(basis[iy], n)}, z = {Describe(basis[iz], n)}: defect = {Describe(j, n)}";
                    }
                }
            lock (gate)
            {
                viol += lv; ooo += lo;
                if (lf != null && (first == null || string.CompareOrdinal(lf, first) < 0)) first = lf;
            }
        });
        return ((long)nb * nb * nb, viol, ooo, first);
    }

    // ---- supermatrix image phi ----

    public static Q[,] Phi(El e, int n)
    {
        var m = new Q[n + 1, n + 1];
        if (!e.Odd)
        {
            long tr = 0;
            for (int i = 0; i < n; i++) tr += e.A![i, i];
            Q c = new Q(tr, n - 1);
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = e.A![i, j];
            for (int i = 0; i < n; i++) m[i, i] -= c;
            m[n, n] = -c;
        }
        else
        {
            for (int i = 0; i < n; i++) { m[i, n] = e.Psi![i]; m[n, i] = e.Chi![i]; }
        }
        return m;
    }

    public static Q Str(Q[,] m)
    {
        int n = m.GetLength(0) - 1;
        Q t = Q.Zero;
        for (int i = 0; i < n; i++) t += m[i, i];
        return t - m[n, n];
    }

    public static (bool hom, bool form, bool strZero, bool injective) PhiChecks(int n)
    {
        var basis = Basis(n);
        var img = basis.Select(b => Phi(b, n)).ToArray();
        bool hom = true, form = true, strZero = true;
        for (int i = 0; i < basis.Count; i++)
        {
            if (!Str(img[i]).IsZero) strZero = false;
            for (int j = 0; j < basis.Count; j++)
            {
                var xy = QM.Mul(img[i], img[j]);
                var yx = QM.Mul(img[j], img[i]);
                bool bothOdd = basis[i].Odd && basis[j].Odd;
                var sb = bothOdd ? QM.Add(xy, yx) : QM.Sub(xy, yx);
                if (!QM.Eq(sb, Phi(Br(basis[i], basis[j], -1), n))) hom = false;
                if (!basis[i].Odd && !basis[j].Odd)
                {
                    // tr(AB) - trA trB/(N-1)
                    var a = basis[i].A!; var b = basis[j].A!;
                    long trab = 0, tra = 0, trb = 0;
                    for (int p = 0; p < n; p++) { tra += a[p, p]; trb += b[p, p]; for (int q = 0; q < n; q++) trab += a[p, q] * b[q, p]; }
                    Q want = (Q)trab - new Q(tra * trb, n - 1);
                    if (Str(xy) != want) form = false;
                }
            }
        }
        // injectivity: the images of the basis are linearly independent (rank = number of basis elements)
        var rows = img.Select(m => { var l = new List<Q>(); foreach (var x in m) l.Add(x); return l.ToArray(); }).ToArray();
        bool inj = Lin.RankQ(rows) == basis.Count;
        return (hom, form, strZero, inj);
    }

    /// <summary>str(phi(1) phi(1)) computed from the definition at size N.</summary>
    public static Q CentreConstant(int n)
    {
        // phi(1) = diag(1 - c, ..., 1 - c | -c), c = N/(N-1)
        Q c = Q.Of(n, n - 1);
        Q d = Q.One - c;
        return (Q)n * d * d - c * c;
    }

    // ---- N = 128 samples ----

    public static El RandEven(Cl cl, Lcg rnd, SP[] monos)
    {
        int n = cl.Ns;
        var a = new long[n, n];
        for (int t = 0; t < 4; t++)
        {
            var m = monos[rnd.Next(0, monos.Length - 1)];
            long c = rnd.Next(1, 3) * (rnd.Next(0, 1) == 0 ? 1 : -1);
            for (int i = 0; i < n; i++) a[i, m.C[i]] += c * m.S[i];
        }
        for (int i = 0; i < n; i++) a[i, i] += rnd.Next(-2, 2);
        long idm = rnd.Next(1, 3);
        for (int i = 0; i < n; i++) a[i, i] += idm;
        // a few dense rows so that the element is not a combination of monomials only
        for (int t = 0; t < 3; t++) { int r = rnd.Next(0, n - 1); for (int j = 0; j < n; j++) a[r, j] += rnd.Next(-1, 1); }
        return new El(a);
    }

    public static El RandOdd(int n, Lcg rnd)
    {
        var p = new long[n]; var c = new long[n];
        for (int i = 0; i < n; i++) { p[i] = rnd.Next(-3, 3); c[i] = rnd.Next(-3, 3); }
        return new El(p, c);
    }

    public static (int triples, int viol) JacobiSamples(List<El> els, long s)
    {
        int v = 0, t = 0;
        foreach (var x in els) foreach (var y in els) foreach (var z in els)
                {
                    t++;
                    if (!Jac(x, y, z, s).IsZero) v++;
                }
        return (t, v);
    }

    // ---- real form u(h|1), Gaussian integers ----

    public readonly struct GI
    {
        public readonly long Re, Im;
        public GI(long re, long im) { Re = re; Im = im; }
        public static GI operator +(GI a, GI b) => new(checked(a.Re + b.Re), checked(a.Im + b.Im));
        public static GI operator -(GI a, GI b) => new(checked(a.Re - b.Re), checked(a.Im - b.Im));
        public static GI operator *(GI a, GI b) => new(checked(a.Re * b.Re - a.Im * b.Im), checked(a.Re * b.Im + a.Im * b.Re));
        public GI Conj => new(Re, -Im);
        public bool IsZero => Re == 0 && Im == 0;
        public static readonly GI I = new(0, 1);
    }

    /// <summary>Closure of the real form with Hermitian form h (signed permutation, h^T = h, h^2 = 1):
    /// even X with X^dagger h + h X = 0; odd (psi, chibar = i psi^dagger h).</summary>
    public static (bool evenIn, bool oddOddIn, bool evenOddIn, bool centreIn, bool gensIn) RealFormChecks(Cl cl, SP h, int seed)
    {
        int n = cl.Ns;
        var rnd = new Lcg(seed);
        GI[] RandPsi() { var p = new GI[n]; for (int i = 0; i < n; i++) p[i] = new GI(rnd.Next(-3, 3), rnd.Next(-3, 3)); return p; }
        // chibar_j = i sum_k conj(psi_k) h[k,j] ; h[k, C[k]] = S[k]
        GI[] Bar(GI[] psi) { var c = new GI[n]; for (int k = 0; k < n; k++) c[h.C[k]] = GI.I * psi[k].Conj * new GI(h.S[k], 0); return c; }
        // X^dagger h + h X
        bool InU(GI[,] x)
        {
            // (X^dagger h)[i,j] = sum_k conj(X[k,i]) h[k,j] = conj(X[k0,i]) S[k0] with C[k0] = j ; (h X)[i,j] = S[i] X[C[i], j]
            var inv = new int[n];
            for (int k = 0; k < n; k++) inv[h.C[k]] = k;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    int k0 = inv[j];
                    var v = x[k0, i].Conj * new GI(h.S[k0], 0) + new GI(h.S[i], 0) * x[h.C[i], j];
                    if (!v.IsZero) return false;
                }
            return true;
        }
        GI[,] RandU()
        {
            // X = Y - h Y^dagger h for a sparse random Gaussian-integer Y
            var y = new GI[n, n];
            int cnt = System.Math.Max(4 * n, 16);
            for (int t = 0; t < cnt; t++) y[rnd.Next(0, n - 1), rnd.Next(0, n - 1)] = new GI(rnd.Next(-2, 2), rnd.Next(-2, 2));
            var x = new GI[n, n];
            // (h Y^dagger h)[i,j] = S[i] conj(Y[k0, C[i]]) S[k0], C[k0] = j
            var inv = new int[n];
            for (int k = 0; k < n; k++) inv[h.C[k]] = k;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    int k0 = inv[j];
                    x[i, j] = y[i, j] - y[k0, h.C[i]].Conj * new GI(h.S[i] * h.S[k0], 0);
                }
            return x;
        }
        bool evenIn = true, ooIn = true, eoIn = true;
        var evens = new[] { RandU(), RandU() };
        foreach (var x in evens) if (!InU(x)) evenIn = false;
        var odds = new[] { RandPsi(), RandPsi(), RandPsi() };
        foreach (var p1 in odds)
            foreach (var p2 in odds)
            {
                var c1 = Bar(p1); var c2 = Bar(p2);
                var a = new GI[n, n];
                GI tr = new(0, 0);
                for (int i = 0; i < n; i++) tr = tr + c2[i] * p1[i] + c1[i] * p2[i];
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++) a[i, j] = p1[i] * c2[j] + p2[i] * c1[j];
                for (int i = 0; i < n; i++) a[i, i] = a[i, i] - tr;
                if (!InU(a)) ooIn = false;
            }
        foreach (var x in evens)
            foreach (var p in odds)
            {
                // [X, odd(psi)] = (X psi, -chibar X) must equal (psi', i psi'^dagger h)
                var xp = new GI[n];
                for (int i = 0; i < n; i++) { GI acc = new(0, 0); for (int k = 0; k < n; k++) if (!x[i, k].IsZero) acc = acc + x[i, k] * p[k]; xp[i] = acc; }
                var c = Bar(p);
                var cx = new GI[n];
                for (int j = 0; j < n; j++) { GI acc = new(0, 0); for (int k = 0; k < n; k++) if (!x[k, j].IsZero) acc = acc + c[k] * x[k, j]; cx[j] = new GI(0, 0) - acc; }
                var want = Bar(xp);
                for (int j = 0; j < n; j++) if (!(cx[j] - want[j]).IsZero) eoIn = false;
            }
        var centre = new GI[n, n];
        for (int i = 0; i < n; i++) centre[i, i] = GI.I;
        bool gens = true;
        foreach (var g in cl.G)
        {
            var d = new GI[n, n];
            for (int i = 0; i < n; i++) d[i, g.C[i]] = new GI(g.S[i], 0);
            if (!InU(d)) gens = false;
        }
        return (evenIn, ooIn, eoIn, InU(centre), gens);
    }

    // ---- Clifford degree patterns ----

    public sealed class Pattern
    {
        public int N;
        public bool CmSym, CmAnti, CpSym, CpAnti, CmSquareOne;
        public long CmTrace;
        public int[] CmIdx = [], CpIdx = [];
        public bool DegreeOnly;
        public string AntiMinusDegrees = "", AntiPlusDegrees = "";
        public bool AntiMinusIs12Mod4, AntiPlusIs23Mod4;
        public int DimSoMinus, DimSpPlus, CompactU, DimIntersection, CompactIntersection;
        public bool VolumeAnticommutesWithCm;
        public sbyte[] AdjM = [], AdjP = [];
        public SP[] Monos = [];
    }

    public static Pattern Structure(Cl cl)
    {
        var p = new Pattern { N = cl.Nv };
        var cm = cl.FindC(-1) ?? throw new InvalidOperationException("no C_-");
        var cp = cl.FindC(+1) ?? throw new InvalidOperationException("no C_+");
        p.CmIdx = cm.idx; p.CpIdx = cp.idx;
        p.CmSym = cm.c.IsSymmetric(); p.CmAnti = cm.c.IsAntisymmetric();
        p.CpSym = cp.c.IsSymmetric(); p.CpAnti = cp.c.IsAntisymmetric();
        p.CmSquareOne = cm.c.SquareSign() == 1;
        p.CmTrace = cm.c.Trace();
        var vol = cl.Volume();
        p.VolumeAnticommutesWithCm = (vol * cm.c).Compare(cm.c * vol) == -1;
        var monos = cl.AllMonomials();
        p.Monos = monos;
        int tot = monos.Length;
        p.AdjM = new sbyte[tot]; p.AdjP = new sbyte[tot];
        var sq = new sbyte[tot];
        var degM = new int[cl.Nv + 1]; var degP = new int[cl.Nv + 1];
        bool degreeOnly = true;
        for (int mask = 0; mask < tot; mask++)
        {
            var m = monos[mask];
            var mt = m.T();
            int am = (mt * cm.c).Compare(cm.c * m);     // +1 self-adjoint, -1 anti-self-adjoint
            int ap = (mt * cp.c).Compare(cp.c * m);
            if (am == 0 || ap == 0) throw new InvalidOperationException("monomial neither self- nor anti-self-adjoint");
            p.AdjM[mask] = (sbyte)am; p.AdjP[mask] = (sbyte)ap;
            sq[mask] = (sbyte)m.SquareSign();
            int d = BitOperations.PopCount((uint)mask);
            if (degM[d] == 0) degM[d] = am; else if (degM[d] != am) degreeOnly = false;
            if (degP[d] == 0) degP[d] = ap; else if (degP[d] != ap) degreeOnly = false;
        }
        p.DegreeOnly = degreeOnly;
        var antiM = Enumerable.Range(0, cl.Nv + 1).Where(d => degM[d] == -1).ToArray();
        var antiP = Enumerable.Range(0, cl.Nv + 1).Where(d => degP[d] == -1).ToArray();
        p.AntiMinusDegrees = string.Join(",", antiM);
        p.AntiPlusDegrees = string.Join(",", antiP);
        p.AntiMinusIs12Mod4 = antiM.SequenceEqual(Enumerable.Range(0, cl.Nv + 1).Where(d => d % 4 == 1 || d % 4 == 2));
        p.AntiPlusIs23Mod4 = antiP.SequenceEqual(Enumerable.Range(0, cl.Nv + 1).Where(d => d % 4 == 2 || d % 4 == 3));
        for (int mask = 0; mask < tot; mask++)
        {
            bool aM = p.AdjM[mask] == -1, aP = p.AdjP[mask] == -1;
            if (aM) p.DimSoMinus++;
            if (aP) p.DimSpPlus++;
            // u(h): real monomial if anti, i * monomial if self; compact iff the element squares to -1
            bool compact = aM ? sq[mask] == -1 : sq[mask] == 1;
            if (compact) p.CompactU++;
            if (aP) { p.DimIntersection++; if (compact) p.CompactIntersection++; }
        }
        return p;
    }

    /// <summary>For every monomial X and every a&lt;b&lt;c: if {G_abc, X} != 0 its monomial has (i) the C_+ adjointness
    /// opposite to an element of sp(C_+) whenever X is in sp(C_+) [so the anticommutator-type form vanishes on sp(C_+)],
    /// (ii) the same C_- adjointness as X [so {G_abc, .} preserves u(C_-)]. Also counts the non-zero anticommutators.</summary>
    public static (bool spOrthogonal, bool uPreserved, bool commutatorLeavesU, long nonzeroOnSp, long nonzeroOnU) AnticommutatorPattern(Cl cl, Pattern p, ParallelOptions po)
    {
        int n = cl.Nv;
        var triples = new List<(int a, int b, int c)>();
        for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int c = b + 1; c < n; c++) triples.Add((a, b, c));
        bool spOk = true, uOk = true, commLeaves = true;
        long nzSp = 0, nzU = 0;
        object gate = new();
        Parallel.For(0, triples.Count, po, it =>
        {
            var (a, b, c) = triples[it];
            int gm = (1 << a) | (1 << b) | (1 << c);
            var g = p.Monos[gm];
            bool lsp = true, lu = true, lc = true; long ls = 0, lun = 0;
            for (int mask = 0; mask < p.Monos.Length; mask++)
            {
                var x = p.Monos[mask];
                int rel = (g * x).Compare(x * g);        // +1 commute (anticommutator = 2 g x), -1 anticommute
                if (rel == 0) { lsp = false; lu = false; continue; }
                int prod = gm ^ mask;
                if (rel == 1)
                {
                    lun++;
                    if (p.AdjM[prod] != p.AdjM[mask]) lu = false;
                    if (p.AdjP[mask] == -1) { ls++; if (p.AdjP[prod] != 1) lsp = false; }
                }
                else
                {
                    // commutator 2 g x: adjointness flips with respect to C_-, so [G_abc, u] is not in u (i times it is)
                    if (p.AdjM[prod] != -p.AdjM[mask]) lc = false;
                }
            }
            lock (gate) { spOk &= lsp; uOk &= lu; commLeaves &= lc; nzSp += ls; nzU += lun; }
        });
        return (spOk, uOk, commLeaves, nzSp, nzU);
    }

    // ---- single real spinor ----

    /// <summary>{p,q} = (p q^T + q p^T) C: number of basis triples violating the odd Jacobi identity, and whether the
    /// bracket of basis vectors lands in {X : X^T C + C X = 0}.</summary>
    public static (long triples, long violations, bool lands) SingleSpinor(SP c)
    {
        int n = c.N;
        // dense C as a lookup: C[i,j]
        long Cij(int i, int j) => c.C[i] == j ? c.S[i] : 0;
        long viol = 0;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                for (int k = 0; k < n; k++)
                {
                    // sum over cyclic of (e_i e_j^T + e_j e_i^T) C e_k = e_i (C_jk + C_kj) + e_j (C_ik + C_ki) + e_k (C_ij + C_ji)
                    var v = new Dictionary<int, long>();
                    void A(int idx, long val) { v[idx] = v.GetValueOrDefault(idx) + val; }
                    A(i, Cij(j, k) + Cij(k, j));
                    A(j, Cij(i, k) + Cij(k, i));
                    A(k, Cij(i, j) + Cij(j, i));
                    if (v.Values.Any(x => x != 0)) viol++;
                }
        // lands: X = (E_ij + E_ji) C ; X^T C + C X = (C^T + C)(E_ij + E_ji) C, zero for all i,j iff C^T = -C
        bool lands = true;
        var ct = c.T();
        for (int i = 0; i < n && lands; i++)
            for (int j = i; j < n && lands; j++)
            {
                // column structure: ((C^T + C) S C) is zero iff (C^T + C) S = 0 (C invertible); S = E_ij + E_ji
                // (C^T + C) E_ij has column j equal to column i of (C^T + C)
                long ColEntry(int row, int col) => (ct.C[row] == col ? ct.S[row] : 0) + (c.C[row] == col ? c.S[row] : 0);
                for (int r = 0; r < n; r++)
                {
                    long e1 = ColEntry(r, i), e2 = ColEntry(r, j);
                    if (i == j ? e1 != 0 : (e1 != 0 || e2 != 0)) { lands = false; break; }
                }
            }
        return ((long)n * n * n, viol, lands);
    }

    /// <summary>n = 6: dimension of the space of so(C_-)-equivariant symmetric bilinear maps R^8 x R^8 -> so(C_-),
    /// as (number of unknowns, constraint rank modulo two primes).</summary>
    public static (int unknowns, int rank1, int rank2, int dimSo) EquivariantSymmetricMaps(Cl cl, Pattern p)
    {
        int n = cl.Ns;
        var so = new List<long[,]>();
        for (int mask = 0; mask < p.Monos.Length; mask++) if (p.AdjM[mask] == -1) so.Add(p.Monos[mask].Dense());
        int d = so.Count;
        int PairIdx(int a, int b) { if (a > b) (a, b) = (b, a); return a * n - a * (a - 1) / 2 + (b - a); }
        int npairs = n * (n + 1) / 2;
        int unknowns = npairs * d;
        // structure constants [X_l, X_k] = sum_m f X_m (monomial basis: at most one m)
        var f = new (int m, long val)[d, d];
        for (int l = 0; l < d; l++)
            for (int k = 0; k < d; k++)
            {
                var cm = new long[n, n];
                for (int i = 0; i < n; i++) for (int t = 0; t < n; t++) { if (so[l][i, t] == 0) continue; for (int j = 0; j < n; j++) cm[i, j] += so[l][i, t] * so[k][t, j] - 0; }
                for (int i = 0; i < n; i++) for (int t = 0; t < n; t++) { if (so[k][i, t] == 0) continue; for (int j = 0; j < n; j++) cm[i, j] -= so[k][i, t] * so[l][t, j]; }
                bool zero = true; foreach (var x in cm) if (x != 0) zero = false;
                if (zero) { f[l, k] = (-1, 0); continue; }
                int found = -1; long val = 0;
                for (int m = 0; m < d && found < 0; m++)
                {
                    long ratio = 0; bool ok = true;
                    for (int i = 0; i < n && ok; i++)
                        for (int j = 0; j < n && ok; j++)
                        {
                            long b = so[m][i, j], a = cm[i, j];
                            if (b == 0) { if (a != 0) ok = false; }
                            else { long r = a / b; if (r * b != a) ok = false; else if (ratio == 0) ratio = r; else if (ratio != r) ok = false; }
                        }
                    if (ok && ratio != 0) { found = m; val = ratio; }
                }
                if (found < 0) throw new InvalidOperationException("commutator left the algebra");
                f[l, k] = (found, val);
            }
        var rs1 = new Lin.ModRowSpace(unknowns, Lin.P1);
        var rs2 = new Lin.ModRowSpace(unknowns, Lin.P2);
        for (int l = 0; l < d; l++)
        {
            // X_l e_p = sum_i X_l[i,p] e_i  (one non-zero entry)
            var img = new (int i, long s)[n];
            for (int pp = 0; pp < n; pp++) for (int i = 0; i < n; i++) if (so[l][i, pp] != 0) img[pp] = (i, so[l][i, pp]);
            for (int pp = 0; pp < n; pp++)
                for (int q = pp; q < n; q++)
                    for (int m = 0; m < d; m++)
                    {
                        var row = new Dictionary<int, long>();
                        void A(int idx, long v) { row[idx] = row.GetValueOrDefault(idx) + v; }
                        A(PairIdx(img[pp].i, q) * d + m, img[pp].s);
                        A(PairIdx(pp, img[q].i) * d + m, img[q].s);
                        for (int k = 0; k < d; k++) if (f[l, k].m == m) A(PairIdx(pp, q) * d + k, -f[l, k].val);
                        if (row.Values.All(v => v == 0)) continue;
                        foreach (var (rs, prime) in new[] { (rs1, Lin.P1), (rs2, Lin.P2) })
                        {
                            if (rs.Rank == unknowns) continue;
                            var dense = new long[unknowns];
                            foreach (var kv in row) dense[kv.Key] = ((kv.Value % prime) + prime) % prime;
                            rs.Add(dense);
                        }
                    }
        }
        return (unknowns, rs1.Rank, rs2.Rank, d);
    }
}
