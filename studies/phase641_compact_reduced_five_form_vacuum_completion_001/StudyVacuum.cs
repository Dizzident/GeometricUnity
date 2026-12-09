using System.Numerics;
using Phase633;
using Phase639;

namespace Phase641;

public sealed record Flat(int I, int J, int Rows, int Cols, List<(int r, int c, int idx, int sign)> Entries)
{
    public CM Of(long[] w)
    {
        var m = new CM(Rows, Cols);
        foreach (var (r, c, idx, sign) in Entries) m.Re[r * Cols + c] = sign * w[idx];
        return m;
    }
}

public sealed record Couplings(string Name, Fr Mu2, Fr L1, Fr L2, Fr M2);

/// <summary>Parts 4-7: quartic invariants, Hessians, stability, competitors, fermion/gauge data, controls.</summary>
public static partial class Study
{
    // ---- generic orbit-kernel / finite-difference code (shared by the main result and the toy control) ----
    public static (int orbitDim, bool annihilatesOrbit, (int pos, int neg, int zero) inertia, bool strictMinimumModuloGroup) OrbitKernel(IReadOnlyList<Fr[]> orbitVectors, Fr[,] hess)
    {
        int od = RankOf(orbitVectors);
        bool ann = orbitVectors.All(t => Lx.MulVec(hess, t).All(x => x.IsZero));
        var inertia = Mx.Inertia(hess);
        return (od, ann, inertia, ann && inertia.neg == 0 && inertia.zero == od);
    }

    private static Fr[] Shift(Fr[] v, int a, Fr[] x, int b, Fr[] y) => v.Select((t, i) => t + Q(a) * x[i] + Q(b) * y[i]).ToArray();

    /// <summary>Exact mixed second derivative of a polynomial of degree at most 4.</summary>
    public static Fr SecondDeriv(Func<Fr[], Fr> f, Fr[] v, Fr[] x, Fr[] y)
    {
        Fr D(int h) => (f(Shift(v, h, x, h, y)) - f(Shift(v, h, x, -h, y)) - f(Shift(v, -h, x, h, y)) + f(Shift(v, -h, x, -h, y))) / Q(4);
        return (Q(16) * D(1) - D(2)) / Q(12);
    }

    /// <summary>Exact first derivative of a polynomial of degree at most 4.</summary>
    public static Fr FirstDeriv(Func<Fr[], Fr> f, Fr[] v, Fr[] x)
    {
        var z = Zero(v.Length);
        return (Q(8) * (f(Shift(v, 1, x, 0, z)) - f(Shift(v, -1, x, 0, z))) - (f(Shift(v, 2, x, 0, z)) - f(Shift(v, -2, x, 0, z)))) / Q(12);
    }

    public static Fr[,] ToFrM(long[,] m)
    {
        int n = m.GetLength(0), k = m.GetLength(1);
        var r = new Fr[n, k];
        for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) r[i, j] = Q(m[i, j]);
        return r;
    }

    // ---- h-isotypic block decomposition of a subspace of a representation ----
    private static List<(Fr[,] t, Fr n)> _su3Orth = new(), _suLOrth = new();

    private static List<(Fr[,], Fr)> Orthogonalise(IReadOnlyList<Fr[,]> basis)
    {
        var list = new List<(Fr[,], Fr)>();
        foreach (var b in basis)
        {
            var x = b;
            foreach (var (t, n) in list) x = Mx.Sub(x, Mx.Scale(-Mx.Tr(Mx.Mul(x, t)) / n, t));
            list.Add((x, -Mx.Tr(Mx.Mul(x, x))));
        }
        return list;
    }

    private static Fr[] Casimir(List<(Fr[,] t, Fr n)> basis, Func<Fr[,], Fr[], Fr[]> rep, Fr[] v)
    {
        var r = Zero(v.Length);
        foreach (var (t, n) in basis)
        {
            var w = rep(t, rep(t, v));
            for (int i = 0; i < r.Length; i++) r[i] -= w[i] / n;
        }
        return r;
    }

    public static Fr[] RepVector(Fr[,] x, Fr[] v) => Lx.MulVec(x, v);

    public static void InitBlocks()
    {
        _su3Orth = Orthogonalise(Su3);
        _suLOrth = Orthogonalise(SuL);
        var e0 = Zero(10); e0[0] = Fr.One;
        var e6 = Zero(10); e6[6] = Fr.One;
        Kappa3 = Casimir(_su3Orth, RepVector, e0)[0];
        KappaL = Casimir(_suLOrth, RepVector, e6)[6];
    }

    public static List<Block> Blocks(IReadOnlyList<Fr[]> space, Func<Fr[,], Fr[], Fr[]> rep)
    {
        var result = new List<Block>();
        var su3Names = new (Fr ratio, string name)[] { (Fr.Zero, "1"), (Fr.One, "3"), (Fr.Of(5, 2), "6"), (Fr.Of(9, 4), "8") };
        var suLNames = new (Fr ratio, string name)[] { (Fr.Zero, "1"), (Fr.One, "2"), (Fr.Of(8, 3), "3") };
        foreach (var (y2, sy) in Split(space, v => rep(Y10, rep(Y10, v)).Select(x => -x).ToArray(), Enumerable.Range(0, 13).Select(k => Q(k * k))))
            foreach (var (c3, s3) in Split(sy, v => Casimir(_su3Orth, rep, v), su3Names.Select(n => n.ratio * Kappa3)))
                foreach (var (cl, sl) in Split(s3, v => Casimir(_suLOrth, rep, v), suLNames.Select(n => n.ratio * KappaL)))
                {
                    int y = Enumerable.Range(0, 13).First(k => Q(k * k) == y2);
                    result.Add(new Block(su3Names.First(n => n.ratio * Kappa3 == c3).name, suLNames.First(n => n.ratio * KappaL == cl).name, Fr.Of(y, 6), sl));
                }
        return result;
    }

    // ---- flattenings and the spinor bilinear matrix ----
    private static IEnumerable<int> SubMasks(int lo, int hi, int k)
    {
        for (int m = 0; m < 1 << F5.N; m++)
            if (BitOperations.PopCount((uint)m) == k && (m >> hi) == 0 && (m & ((1 << lo) - 1)) == 0) yield return m;
    }

    public static Flat BuildFlat(int i, int j)
    {
        var rows = SubMasks(0, 6, i).SelectMany(a => SubMasks(6, 10, j).Select(b => a | b)).ToList();
        var cols = SubMasks(0, 6, 3 - i).SelectMany(a => SubMasks(6, 10, 2 - j).Select(b => a | b)).ToList();
        var entries = new List<(int, int, int, int)>();
        for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < cols.Count; c++)
            {
                if ((rows[r] & cols[c]) != 0) continue;
                int s = F5.SortSign(F5.Bits(rows[r]).Concat(F5.Bits(cols[c])).ToArray());
                entries.Add((r, c, F5.IndexOf[rows[r] | cols[c]], s));
            }
        return new Flat(i, j, rows.Count, cols.Count, entries);
    }

    public static Spinor Sp = null!;
    public static int[] Plus = Array.Empty<int>(), Minus = Array.Empty<int>();
    public static CM[] SpA = Array.Empty<CM>();
    public static QuarticForm FormF = null!;
    public static long CNorm;

    private static CM BlockOf(Gi[,] m, int[] rows, int[] cols)
    {
        var r = new CM(rows.Length, cols.Length);
        for (int i = 0; i < rows.Length; i++)
            for (int j = 0; j < cols.Length; j++) { r.Re[i * cols.Length + j] = m[rows[i], cols[j]].Re; r.Im[i * cols.Length + j] = m[rows[i], cols[j]].Im; }
        return r;
    }

    private static Gi[,] GammaProduct(int[] idx)
    {
        var m = Gm.Id(Sp.Dim);
        foreach (int i in idx) m = Gm.Mul(m, Sp.Gamma[i]);
        return m;
    }

    /// <summary>2 rho(X) = sum_{a&lt;b} x_ab gamma_a gamma_b for integer antisymmetric X.</summary>
    private static Gi[,] TwoRho(Fr[,] x)
    {
        var r = Gm.Zero(Sp.Dim);
        for (int a = 0; a < 10; a++)
            for (int b = a + 1; b < 10; b++)
            {
                if (x[a, b].IsZero) continue;
                if (!x[a, b].D.IsOne) throw new InvalidOperationException("integer generator expected");
                r = Gm.Add(r, Gm.Scale(new Gi((long)x[a, b].N, 0), Gm.Mul(Sp.Gamma[a], Sp.Gamma[b])));
            }
        return r;
    }

    private static CM Sub(CM a, CM b)
    {
        var r = new CM(a.R, a.C);
        for (int i = 0; i < r.Re.Length; i++) { r.Re[i] = a.Re[i] - b.Re[i]; r.Im[i] = a.Im[i] - b.Im[i]; }
        return r;
    }

    private static CM Scale(long k, CM a)
    {
        var r = new CM(a.R, a.C);
        for (int i = 0; i < r.Re.Length; i++) { r.Re[i] = k * a.Re[i]; r.Im[i] = k * a.Im[i]; }
        return r;
    }

    // ---- W-coordinates ----
    public static long[] FromW(long[] x)
    {
        var r = new long[F5.Dim];
        for (int m = 0; m < x.Length; m++)
            if (x[m] != 0) for (int i = 0; i < r.Length; i++) r[i] += x[m] * W.Basis[m][i];
        return r;
    }

    public static Fr[] ToW(Fr[] u) => W.Basis.Select(b => Dot(ToFr(b), u) / Q(2)).ToArray();

    public static List<QuarticForm> WBasisForms = new();
    public static long[] X0 = Array.Empty<long>();
    public static Fr[] FCoeff = Array.Empty<Fr>();
    public static Fr[,] PW = Mx.Zero(1);
    public static long[,] HF0 = new long[1, 1];
    public static List<Couplings> Points = new();

    public static Fr FHat(long[] u) => Fr.Of(FormF.Eval(u), (BigInteger)CNorm * CNorm);

    public static Fr Potential(Couplings c, long[] u)
    {
        var q = Norm2(u);
        var qw = ProjNorm(W, ToFr(u));
        return -c.Mu2 * q + c.L1 * q * q - c.L2 * FHat(u) + c.M2 * (q - qw);
    }

    public static Fr[,] HessianOf(Couplings c, long[] u, Fr s, long[,] hf)
    {
        // Hessian of the potential at t.u with t^2 = s
        int n = F5.Dim;
        var q = Norm2(u);
        var h = new Fr[n, n];
        var c2 = Q((long)CNorm * CNorm);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var t = s * (c.L1 * Q(8 * u[i] * u[j]) - c.L2 * Q(hf[i, j]) / c2);
                t += Q(2) * c.M2 * ((i == j ? Fr.One : Fr.Zero) - PW[i, j]);
                if (i == j) t += -Q(2) * c.Mu2 + s * c.L1 * Q(4) * q;
                h[i, j] = t;
            }
        return h;
    }

    public static void Part4(Report rep)
    {
        InitBlocks();
        var wb = W.Basis;
        var iwb = wb.Select(F5.Star6).ToList();
        bool iOk = iwb.All(v => ProjNorm(W, ToFr(v)) == Norm2(v)) && wb.Select((b, m) => F5.Star6(iwb[m]).Zip(b, (p, q) => p == -q).All(t => t)).All(t => t);
        bool iCommutes = KBasis.All(g => wb.Take(12).All(b => ApplyL(g.M, F5.Star6(b)).SequenceEqual(F5.Star6(ApplyL(g.M, b)))));

        // candidate quartic invariants on W: fourth-power traces of flattenings, with the complex structure inserted
        var types = new[] { (0, 0), (1, 0), (0, 1), (1, 1), (0, 2), (2, 0) };
        var cands = new List<QuarticForm>();
        foreach (var (i, j) in types)
        {
            var fl = BuildFlat(i, j);
            var plain = wb.Select(fl.Of).ToArray();
            var twisted = iwb.Select(fl.Of).ToArray();
            for (int pat = 0; pat < 16; pat++)
            {
                CM[] S(int p) => ((pat >> p) & 1) == 0 ? plain : twisted;
                cands.Add(new QuarticForm($"flat({i},{j})[{(pat & 1)}{(pat >> 1) & 1}{(pat >> 2) & 1}{(pat >> 3) & 1}]", S(0), S(1), S(2), S(3)));
            }
        }
        var rng = new Lcg(641);
        var pts = Enumerable.Range(0, 16).Select(_ => rng.Vector(60, -2, 2)).ToList();
        var rows = new List<Fr[]>();
        foreach (var c in cands)
        {
            var row = pts.Select(p => Q(c.Eval(p))).ToArray();
            if (Mx.Rank(rows.Append(row)) > rows.Count) { rows.Add(row); WBasisForms.Add(c); }
        }
        // invariance of the selected forms: <grad Q(w), X.w> = 0
        bool inv = true, euler = true;
        foreach (var f in WBasisForms)
            foreach (var p in pts.Take(2))
            {
                var g = f.Gradient(p);
                euler &= F5.Dot(g, p) == 4 * f.Eval(p);
                var w = FromW(p);
                foreach (var (_, m) in KBasis)
                {
                    var xw = ToLong(ToW(Apply(m, ToFr(w))));
                    inv &= F5.Dot(g, xw) == 0;
                }
            }
        bool complete = WBasisForms.Count == N4W;
        rep.Check("explicit-basis-of-quartic-invariants-on-w-is-complete", complete && inv && euler && iOk && iCommutes && WBasisForms[0].Name == "flat(0,0)[0000]",
            $"{cands.Count} candidate quartics tr(M M^T M M^T) built from the six flattenings of a (3,2)-form with the invariant complex structure I = star_6 inserted; exact rank of their values at 16 integer points = {WBasisForms.Count}; exact character count of K-invariant quartics on W = {N4W}; so the selected forms are a BASIS of all quartic invariants on W: {complete}. Each selected form is K-invariant (<grad Q, X.w> = 0 for all 21 generators at 2 points: {inv}) and satisfies Euler's identity ({euler}). Selected: {string.Join("; ", WBasisForms.Select(f => f.Name))}");

        // spinor bilinear matrix A(w): S+ -> S-, and F16 = tr((A^dagger A)^2)
        Sp = new Spinor(Enumerable.Repeat(1, 10).ToArray());
        Plus = Enumerable.Range(0, 32).Where(s => Sp.Chirality(s) == 1).ToArray();
        Minus = Enumerable.Range(0, 32).Where(s => Sp.Chirality(s) == -1).ToArray();
        SpA = F5.Masks.Select(m => BlockOf(GammaProduct(F5.Bits(m)), Minus, Plus)).ToArray();
        FormF = new QuarticForm("F16", SpA, SpA, SpA, SpA);
        bool gram = true;
        CNorm = CM.ReInner(SpA[0], SpA[0]);
        for (int i = 0; i < 252; i++) for (int j = 0; j <= i; j++) gram &= CM.ReInner(SpA[i], SpA[j]) == (i == j ? CNorm : 0);
        var a0 = CM.Combo(V0, SpA);
        bool equiv = true;
        var probe = new Lcg(7).Vector(252, -1, 1);
        foreach (var u in new[] { V0, probe })
        {
            var au = CM.Combo(u, SpA);
            foreach (var (_, m) in KBasis)
            {
                var tr = TwoRho(m);
                var lhs = Sub(CM.Mul(BlockOf(tr, Minus, Minus), au), CM.Mul(au, BlockOf(tr, Plus, Plus)));
                equiv &= Sub(lhs, Scale(2, CM.Combo(ApplyL(m, u), SpA))).IsZero;
            }
        }
        long f0 = FormF.Eval(V0);
        bool rankOne = !a0.IsZero;
        for (int i = 0; i < 16 && rankOne; i++) for (int j = 0; j < 16; j++) for (int k = 0; k < i; k++) for (int l = 0; l < j; l++)
        {
            long ar = a0.Re[i * 16 + j], ai = a0.Im[i * 16 + j], br = a0.Re[k * 16 + l], bi = a0.Im[k * 16 + l];
            long cr = a0.Re[i * 16 + l], ci = a0.Im[i * 16 + l], dr = a0.Re[k * 16 + j], di = a0.Im[k * 16 + j];
            if (ar * br - ai * bi != cr * dr - ci * di || ar * bi + ai * br != cr * di + ci * dr) rankOne = false;
        }
        bool saturates = f0 == CNorm * CNorm * 256;
        rep.Check("spinor-quartic-f16-is-invariant-and-saturated-exactly-at-rank-one", gram && equiv && rankOne && saturates,
            $"A(w) = sum w_I Gamma_I restricted S+ -> S- (16x16, Euclidean Clifford algebra): Re tr(A(e_I) A(e_J)^dagger) = {CNorm} delta_IJ on all 252x252 pairs ({gram}), so tr(A^dagger A) = {CNorm} q(w); equivariance 2rho_-(X) A(w) - A(w) 2rho_+(X) = 2 A(X.w) for all 21 generators at v0 and at a probe ({equiv}); hence F16(w) = tr((A^dagger A)^2) is K-invariant (indeed so(10)-invariant) and F16 <= ({CNorm} q)^2 with equality iff rank A = 1 (PROVED: sum sigma_i^4 <= (sum sigma_i^2)^2). A(v0) has rank exactly 1 ({rankOne}) and F16(v0) = {f0} = ({CNorm}*16)^2 ({saturates})");

        // F16 restricted to W in the basis
        var spW = wb.Select(b => CM.Combo(b, SpA)).ToArray();
        var formFW = new QuarticForm("F16|W", spW, spW, spW, spW);
        var sysRows = pts.Select(p => WBasisForms.Select(f => Q(f.Eval(p))).Append(-Q(formFW.Eval(p))).ToArray()).ToList();
        var ns = Mx.NullSpace(sysRows, WBasisForms.Count + 1);
        bool expOk = ns.Count == 1 && !ns[0][^1].IsZero;
        FCoeff = expOk ? ns[0].Take(WBasisForms.Count).Select(x => x / ns[0][^1]).ToArray() : Zero(WBasisForms.Count);
        var extra = Enumerable.Range(0, 6).Select(_ => rng.Vector(60, -3, 3)).ToList();
        foreach (var p in extra)
        {
            var t = Fr.Zero;
            for (int a = 0; a < WBasisForms.Count; a++) t += FCoeff[a] * Q(WBasisForms[a].Eval(p));
            expOk &= t == Q(formFW.Eval(p));
        }

        // Hessians at v0 in W-coordinates
        X0 = ToLong(ToW(ToFr(V0)));
        bool x0Ok = FromW(X0).SequenceEqual(V0) && F5.Dot(X0, X0) == 8;
        var q0 = WBasisForms.Select(f => f.Eval(X0)).ToArray();
        var hess = WBasisForms.Select(f => f.Hessian(X0)).ToArray();
        bool gradRadial = true, eulerH = true;
        for (int a = 0; a < WBasisForms.Count; a++)
        {
            var g = WBasisForms[a].Gradient(X0);
            for (int m = 0; m < 60; m++)
            {
                gradRadial &= 8 * g[m] == 4 * q0[a] * X0[m];
                long hv = 0;
                for (int n = 0; n < 60; n++) hv += hess[a][m, n] * X0[n];
                eulerH &= hv == 3 * g[m];
            }
        }
        var hessFW = formFW.Hessian(X0);
        bool hessLinear = true;
        for (int m = 0; m < 60; m++) for (int n = 0; n < 60; n++)
        {
            var t = Fr.Zero;
            for (int a = 0; a < WBasisForms.Count; a++) t += FCoeff[a] * Q(hess[a][m, n]);
            hessLinear &= t == Q(hessFW[m, n]);
        }
        // C_a = B_a - (Q_a(x0)/2) 1 : Hessian contribution of coupling a after eliminating mu^2 by the radial equation
        var cmat = new Fr[WBasisForms.Count][,];
        for (int a = 0; a < cmat.Length; a++)
        {
            cmat[a] = ToFrM(hess[a]);
            for (int m = 0; m < 60; m++) cmat[a][m, m] -= Fr.Of(q0[a], 2);
        }
        var orbitW = OrbitV0.Select(ToW).ToList();
        bool goldstone = cmat.All(c => orbitW.All(t => Lx.MulVec(c, t).All(x => x.IsZero)));
        rep.Check("hessians-at-v0-annihilate-the-nine-orbit-directions", x0Ok && gradRadial && eulerH && goldstone && expOk && hessLinear,
            $"for each of the {WBasisForms.Count} basis quartics: gradient at v0 is radial ({gradRadial}; this is the automatic criticality), H.v0 = 3 grad ({eulerH}), and after eliminating mu^2 by the radial equation the Hessian annihilates all 9 orbit directions ({goldstone}). F16 restricted to W = sum f_a Q_a with f = ({string.Join(", ", FCoeff.Select(x => x.ToString()))}), verified at 6 further points and for the Hessian entrywise ({expOk && hessLinear})");

        // h-isotypic blocks of W and the curvature map
        var blocksW = Blocks(wb.Select(ToFr).ToList(), Apply);
        var blockRows = new List<(string label, int realDim, int orbitDim, List<Fr[]> phys)>();
        foreach (var b in blocksW)
        {
            var images = b.Vectors.Select(u => OrbitV0.Select(t => Dot(u, t)).ToArray()).ToList();
            var phys = KernelIn(b.Vectors, images);
            blockRows.Add((b.Label, b.Vectors.Count, b.Vectors.Count - phys.Count, phys));
        }
        var curv = new List<(string label, int dim, Fr[] kappa)>();
        bool scalar = true;
        foreach (var (label, _, _, phys) in blockRows.Where(r => r.phys.Count > 0))
        {
            var kap = new Fr[cmat.Length];
            for (int a = 0; a < cmat.Length; a++)
            {
                Fr? k = null;
                foreach (var u in phys)
                {
                    var x = ToW(u);
                    var cx = Lx.MulVec(cmat[a], x);
                    int p = Array.FindIndex(x, t => !t.IsZero);
                    var kk = cx[p] / x[p];
                    for (int e = 0; e < 60; e++) scalar &= (cx[e] - kk * x[e]).IsZero;
                    if (k is { } k0) scalar &= k0 == kk;
                    k = kk;
                }
                kap[a] = k!.Value / Q(2);
            }
            string lab = phys.Count == 1 && RankOf(new[] { phys[0], ToFr(V0) }) == 1 ? "radial " + label : label;
            curv.Add((lab, phys.Count, kap));
        }
        int rankCurv = Mx.Rank(curv.Select(c => c.kappa));
        var relations = Mx.NullSpace(Enumerable.Range(0, cmat.Length).Select(a => curv.Select(c => c.kappa[a]).ToArray()), curv.Count);
        int zeroCols = Enumerable.Range(0, cmat.Length).Count(a => curv.All(c => c.kappa[a].IsZero));
        int physTotal = curv.Sum(c => c.dim), orbTotal = blockRows.Sum(r => r.orbitDim);
        rep.Check("hessian-on-w-is-scalar-on-each-h-block-and-curvature-map-computed", scalar && physTotal == 51 && orbTotal == 9 && curv.Count == SymHSliceW,
            $"W splits under h into {blocksW.Count} blocks: {string.Join(", ", blockRows.Select(r => $"{r.label}:dim {r.realDim} (orbit {r.orbitDim})"))}. Non-orbit directions in W: {physTotal} in {curv.Count} blocks (= the {SymHSliceW} h-invariant forms allowed by symmetry); every basis Hessian is a scalar on each block ({scalar}). The linear map (7 quartic couplings) -> ({curv.Count} block curvatures) has rank {rankCurv}; {relations.Count} linear relation(s) among the curvatures hold for EVERY quartic K-invariant potential on W; the kernel of the map has dimension {cmat.Length - rankCurv} (quartic combinations that do not affect the Hessian at v0 at all; {zeroCols} of the basis forms is itself in the kernel). The relations concern the W-W block; W^3 X invariants, if switched on, add W-X mixing in the (3,1)|Y|=1/3 sector");
        rep.Tables["wBlocks"] = blockRows.Select(r => new { block = r.label, realDimension = r.realDim, orbitDirections = r.orbitDim, physicalDirections = r.phys.Count }).ToList();
        rep.Tables["curvatureMap"] = new
        {
            normalisation = "curvature = eigenvalue of the Hessian of sum l_a Q_a (after eliminating mu^2 by the radial equation at v0, |v0|^2 = 16) in an orthonormal basis",
            quarticBasis = WBasisForms.Select(f => f.Name).ToList(),
            quarticValuesAtV0 = q0,
            rows = curv.Select(c => new { block = c.label, realDimension = c.dim, curvaturePerUnitCoupling = c.kappa.Select(x => x.ToString()).ToList() }).ToList(),
            rank = rankCurv,
            kernelDimension = cmat.Length - rankCurv,
            relationsAmongCurvatures = relations.Select(r => string.Join(" + ", r.Select((x, i) => (x, i)).Where(t => !t.x.IsZero).Select(t => $"({t.x})*k[{curv[t.i].label}]")) + " = 0").ToList(),
            stableConeDescription = "v0 is a strict local minimum modulo K of the potential restricted to W iff every row of this table, contracted with the couplings, is positive (an open polyhedral cone in the 7 couplings); boundedness is a separate open condition",
        };
        CurvRows = curv;
        RankCurv = rankCurv;
        RelationCount = relations.Count;

        // explicit stable coupling point on all of Lambda^5
        PW = Mx.Zero(252);
        foreach (var b in wb)
            for (int i = 0; i < 252; i++) if (b[i] != 0) for (int j = 0; j < 252; j++) if (b[j] != 0) PW[i, j] += Fr.Of(b[i] * b[j], 2);
        Points = new List<Couplings>
        {
            new("stable point: mu2=32, l1=2, l2=1, m2=64", Q(32), Q(2), Q(1), Q(64)),
            new("reversed point: mu2=96, l1=2, l2=-1, m2=192", Q(96), Q(2), Q(-1), Q(192)),
        };
        HF0 = FormF.Hessian(V0);
        var gF = FormF.Gradient(V0);
        bool gFok = Enumerable.Range(0, 252).All(i => 16 * gF[i] == 4 * f0 * V0[i]);
        var v0f = ToFr(V0);
        var results = new List<object>();
        bool stable0 = false, unstable1 = false, critical = gFok, fdOk = true, wConsistent = true;
        var lam0 = new Fr[cmat.Length];
        foreach (var (pt, idx) in Points.Select((p, i) => (p, i)))
        {
            // radial equation at t = 1: -2 mu2 + 4 l1 q0 - 4 l2 FHat(v0)/q0 = 0
            critical &= (-Q(2) * pt.Mu2 + Q(4) * pt.L1 * Q(16) - Q(4) * pt.L2 * FHat(V0) / Q(16)).IsZero;
            var h = HessianOf(pt, V0, Fr.One, HF0);
            var ok = OrbitKernel(OrbitV0, h);
            if (idx == 0) stable0 = ok.strictMinimumModuloGroup && ok.inertia == (243, 0, 9);
            else unstable1 = ok.inertia.neg > 0 && ok.annihilatesOrbit;
            // finite-difference spot check with the generic polynomial code
            var fr = new Lcg(99 + (ulong)idx);
            for (int k = 0; k < 4; k++)
            {
                var x = ToFr(fr.Vector(252, -1, 1)); var y = ToFr(fr.Vector(252, -1, 1));
                var exact = Dot(x, Lx.MulVec(h, y));
                var fd = SecondDeriv(w => Potential(pt, ToLong(w)), v0f, x, y);
                fdOk &= exact == fd;
            }
            // consistency with the W-coordinate curvature map
            var lam = new Fr[cmat.Length];
            for (int a = 0; a < lam.Length; a++) lam[a] = (a == 0 ? pt.L1 : Fr.Zero) - pt.L2 * FCoeff[a] / Q((long)CNorm * CNorm);
            if (idx == 0) lam0 = lam;
            var hw = Lx.Restrict(h, wb.Select(ToFr).ToList());
            for (int m = 0; m < 60; m++) for (int n = 0; n < 60; n++)
            {
                var t = Fr.Zero;
                for (int a = 0; a < lam.Length; a++) t += lam[a] * cmat[a][m, n];
                wConsistent &= t == hw[m, n];
            }
            var curvHere = curv.Select(c => new { block = c.label, realDimension = c.dim, curvature = c.kappa.Select((k, a) => k * lam[a]).Aggregate(Fr.Zero, (s, t) => s + t).ToString() }).ToList();
            results.Add(new
            {
                point = pt.Name,
                potential = "V = -mu2 q + l1 q^2 - l2 Fhat + m2 (q - q_W), q = |w|^2, Fhat = F16/16^2 <= q^2, q_W = squared norm of the W-component",
                couplingsInWBasis = lam.Select(x => x.ToString()).ToList(),
                valueAtV0 = Potential(pt, V0).ToString(),
                orbitDimension = ok.orbitDim,
                hessianAnnihilatesOrbit = ok.annihilatesOrbit,
                hessianInertiaOn252 = Lx.I3(ok.inertia),
                strictLocalMinimumModuloK = ok.strictMinimumModuloGroup,
                blockCurvaturesInsideW = curvHere,
            });
        }
        rep.Check("explicit-stable-coupling-point-hessian-positive-with-kernel-exactly-the-orbit", critical && stable0 && fdOk && wConsistent,
            $"at mu2=32, l1=2, l2=1, m2=64: v0 is critical ({critical}); the exact 252x252 Hessian annihilates the 9 orbit directions and has inertia (243,0,9): {stable0}; Hessian entries agree with the generic exact finite-difference second derivative of the potential on 8 random direction pairs ({fdOk}) and with the W-coordinate curvature map ({wConsistent})");
        rep.Check("reversed-sign-point-is-unstable", unstable1,
            "at mu2=96, l1=2, l2=-1, m2=192 (same family, sign of l2 reversed, still bounded below): v0 is still critical but the Hessian has negative directions; the vacuum is not forced");
        rep.Tables["couplingPoints"] = results;
        rep.Tables["globalMinimumArgument"] = new
        {
            statement = "For l1 > l2 > 0, m2 > 0, mu2 > 0: V >= -mu2^2/(4(l1-l2)) on all of Lambda^5, with equality exactly on the K-orbit of sqrt(mu2/(32(l1-l2))) v0. So the orbit of v0 is the unique global minimum, and V is bounded below.",
            proof = "V = [-mu2 q + (l1-l2) q^2] + l2 (q^2 - Fhat) + m2 (q - q_W). Each bracket is bounded below; the second and third are >= 0 (Fhat <= q^2 from sum sigma^4 <= (sum sigma^2)^2 for the singular values of A(w), computed normalisation tr(A^dagger A) = 16 q). Equality needs w in W, rank A(w) = 1 and q fixed. A rank-one symmetric bilinear x (x) x on the 16 lies in W iff x is a decomposable element a (x) b of the (4,1,2)-type half (hand argument: the Lambda^2 (x) Lambda^2 part of x (x) x must vanish), and such unit x form one orbit of SU(4) x SU(2)_R.",
            evidence = "proved by hand from computed ingredients (normalisation, invariance, saturation at v0); the local statement (Hessian inertia (243,0,9)) is computed exactly and independently",
            exactMinimumValueAtStablePoint = Potential(Points[0], V0).ToString(),
        };
    }

    public static List<(string label, int dim, Fr[] kappa)> CurvRows = new();
    public static int RankCurv, RelationCount;

    public static void Part5(Report rep)
    {
        var w3 = new[] { F5.Z(0, 1), F5.Z(1, 1), F5.Z(2, 1) };
        (int, Gi)[] E(int i) => new[] { (i, Gi.One) };
        long[] Re(params (int, Gi)[][] f) => F5.ComplexProduct(f).re;
        long[] Add(params long[][] vs) => vs.Aggregate(new long[252], (acc, v) => acc.Zip(v, (a, b) => a + b).ToArray());
        long[] Neg(long[] v) => v.Select(x => -x).ToArray();
        var w2 = new[] { F5.Z(3, 1), F5.Z(4, -1) };
        long[] Rank(int k)
        {
            var signs = new[] { (1, 1, 1), (1, -1, -1), (-1, 1, -1), (-1, -1, 1) };
            return Add(signs.Take(k).Select(s => Re(F5.Z(0, s.Item1), F5.Z(1, s.Item2), F5.Z(2, s.Item3), w2[0], w2[1])).ToArray());
        }
        var cands = new List<(string name, string note, long[] u)>
        {
            ("v0 = Re Omega_J", "target vacuum (W)", V0),
            ("Re(omega3) ^ (e67 - e89)", "W; same su(3)+su(2)_L, different u(1) (the neutral member of the su(2)_R triplet)", Add(Re(w3[0], w3[1], w3[2], E(6), E(7)), Neg(Re(w3[0], w3[1], w3[2], E(8), E(9))))),
            ("mirror: Re Omega_J', J4' = L67+L89", "CL; unbroken su(3)+su(2)_R+u(1)", Re(w3[0], w3[1], w3[2], F5.Z(3, 1), F5.Z(4, 1))),
            ("rank-2 sum in W", "W; sum of two orbit-type weight vectors", Rank(2)),
            ("rank-3 sum in W", "W; sum of three", Rank(3)),
            ("rank-4 sum in W", "W; sum of four (so(4) inside su(4))", Rank(4)),
            ("e012 ^ (e67 - e89)", "W; decomposable three-form times anti-self-dual two-form", Add(F5.Wedge(0, 1, 2, 6, 7), Neg(F5.Wedge(0, 1, 2, 8, 9)))),
            ("e012 ^ (e67 + e89)", "CL", Add(F5.Wedge(0, 1, 2, 6, 7), F5.Wedge(0, 1, 2, 8, 9))),
            ("e012 ^ e67", "decomposable; mixes CL and W", F5.Wedge(0, 1, 2, 6, 7)),
            ("e01234", "decomposable; A5; so(5)+so(4)", F5.Wedge(0, 1, 2, 3, 4)),
            ("e0 ^ e6789", "decomposable; A1; so(5)+so(4)", F5.Wedge(0, 6, 7, 8, 9)),
            ("e01 ^ e678", "decomposable; B2", F5.Wedge(0, 1, 6, 7, 8)),
            ("e0123 ^ e6", "decomposable; B4", F5.Wedge(0, 1, 2, 3, 6)),
            ("(e01+e23+e45) ^ e678", "B2; Kaehler form of R^6 times a three-form", Add(F5.Wedge(0, 1, 6, 7, 8), F5.Wedge(2, 3, 6, 7, 8), F5.Wedge(4, 5, 6, 7, 8))),
            ("(e0123+e0145+e2345) ^ e6", "B4; square of the Kaehler form times a one-form", Add(F5.Wedge(0, 1, 2, 3, 6), F5.Wedge(0, 1, 4, 5, 6), F5.Wedge(2, 3, 4, 5, 6))),
        };
        var kMats = KBasis.Select(g => g.M).ToList();
        var v0Values = Points.Select(p => Potential(p, V0)).ToArray();
        var table = new object[cands.Count];
        var summary = new (string name, int stabDim, bool auto, Fr[] rayMin, bool[] crit, (int, int, int)?[] inertia)[cands.Count];
        QuarticForm.Parallelism = 1;
        Parallel.For(0, cands.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, ci =>
        {
            var (name, note, u) = cands[ci];
            var uf = ToFr(u);
            var orbit = kMats.Select(m => Apply(m, uf)).ToList();
            var stab = KernelCoefficients(orbit).Select(c => Mx.Combo(kMats, c)).ToList();
            int derived = Mx.Derived(stab).Count, centre = Mx.Centralizer(stab, stab).Count;
            var fixedSpace = stab.Count == 0 ? Enumerable.Range(0, 252).Select(i => { var e = Zero(252); e[i] = Fr.One; return e; }).ToList() : Lx.Invariants(stab.Select(Dense), 252);
            int orbitDim = RankOf(orbit);
            int fixedInOrbit = fixedSpace.Count + orbitDim - RankOf(fixedSpace.Concat(orbit));
            bool auto = fixedSpace.Count - fixedInOrbit == 1;
            var comps = Components.Select(c => (c.Name, n: ProjNorm(c, uf))).Where(t => !t.n.IsZero).Select(t => $"{t.Name}:{t.n}").ToList();
            var q = Norm2(u);
            var qRest = q - ProjNorm(W, uf);
            var fh = FHat(u);
            var gradF = FormF.Gradient(u);
            long[,]? hf = null;
            var perPoint = new List<object>();
            var rayMin = new Fr[Points.Count]; var crit = new bool[Points.Count]; var inertias = new (int, int, int)?[Points.Count];
            for (int pi = 0; pi < Points.Count; pi++)
            {
                var pt = Points[pi];
                var a2 = -pt.Mu2 * q + pt.M2 * qRest;
                var a4 = pt.L1 * q * q - pt.L2 * fh;
                bool condenses = a2.Sign < 0;
                var s = condenses ? -a2 / (Q(2) * a4) : Fr.Zero;
                rayMin[pi] = condenses ? -a2 * a2 / (Q(4) * a4) : Fr.Zero;
                // gradient at t.u divided by t: 2(-mu2 u + m2 P_rest u) + s (4 l1 q u - l2 grad Fhat(u))
                var prest = Lx.MulVec(PW, uf).Select((x, i) => uf[i] - x).ToArray();
                bool isCrit = condenses;
                if (condenses)
                    for (int i = 0; i < 252; i++)
                    {
                        var g = Q(2) * (-pt.Mu2 * uf[i] + pt.M2 * prest[i]) + s * (Q(4) * pt.L1 * q * uf[i] - pt.L2 * Fr.Of(gradF[i], (BigInteger)CNorm * CNorm));
                        if (!g.IsZero) { isCrit = false; break; }
                    }
                crit[pi] = isCrit;
                string inertia = "not computed (not a critical point of this potential)";
                bool? localMin = null;
                if (isCrit)
                {
                    hf ??= FormF.Hessian(u);
                    var ok = OrbitKernel(orbit, HessianOf(pt, u, s, hf));
                    inertia = Lx.I3(ok.inertia);
                    inertias[pi] = ok.inertia;
                    localMin = ok.strictMinimumModuloGroup;
                }
                perPoint.Add(new
                {
                    point = pt.Name,
                    quadraticCoefficientAlongRay = a2.ToString(),
                    quarticCoefficientAlongRay = a4.ToString(),
                    minimumAlongRay = rayMin[pi].ToString(),
                    minusValueAtV0 = (rayMin[pi] - v0Values[pi]).ToString(),
                    rayMinimumIsCriticalPoint = isCrit,
                    hessianInertia = inertia,
                    strictLocalMinimumModuloK = localMin,
                });
            }
            summary[ci] = (name, stab.Count, auto, rayMin, crit, inertias);
            table[ci] = new
            {
                candidate = name,
                note,
                components = comps,
                stabiliserDimension = stab.Count,
                stabiliserDerivedDimension = derived,
                stabiliserCentreDimension = centre,
                orbitDimension = orbitDim,
                fixedSpaceDimension = fixedSpace.Count,
                sliceFixedDimension = fixedSpace.Count - fixedInOrbit,
                automaticallyCriticalDirection = auto,
                fhatOverQSquared = (fh / (q * q)).ToString(),
                perPoint,
            };
        });
        // subalgebras with no fixed vector at all
        var su4 = kMats.Take(15).ToList();
        var so6so3 = kMats.Take(15).Concat(new[] { LM((6, 7, 1)), LM((6, 8, 1)), LM((7, 8, 1)) }).ToList();
        var g3221 = Su3.Concat(SuL).Concat(SuR).Append(J6).ToList();
        var so5so4 = kMats.Where((_, i) => i >= 15).Concat(Enumerable.Range(0, 5).SelectMany(a => Enumerable.Range(a + 1, 4 - a).Select(b => LM((a, b, 1))))).ToList();
        int fSu4 = Lx.Invariants(su4.Select(Dense), 252).Count;
        int f63 = Lx.Invariants(so6so3.Select(Dense), 252).Count;
        int f3221 = Lx.Invariants(g3221.Select(Dense), 252).Count;
        int f54 = Lx.Invariants(so5so4.Select(Dense), 252).Count;
        bool v0Lowest0 = summary.Skip(1).All(s => (s.rayMin[0] - v0Values[0]).Sign > 0);
        bool sameDim = summary[1].stabDim == 12 && summary[2].stabDim == 12;
        var best1 = summary.Aggregate((a, b) => (b.rayMin[1] - a.rayMin[1]).Sign < 0 ? b : a);
        var localMinima0 = summary.Where(s => s.inertia[0] is { } t && t.Item2 == 0).Select(s => s.name).ToList();
        var localMinima1 = summary.Where(s => s.inertia[1] is { } t && t.Item2 == 0).Select(s => s.name).ToList();
        rep.Check("competing-strata-examined-and-compared", summary[0].stabDim == 12 && summary[0].auto && v0Lowest0 && fSu4 == 0 && f63 == 0 && f3221 == 0 && f54 == 2,
            $"{cands.Count} candidate directions examined (exact stabilisers, fixed spaces, ray minima at both coupling points). At the stable point v0 has the strictly lowest value of all examined ({v0Lowest0}; consistent with the global-minimum proof); candidates that are critical there with no negative Hessian direction: {string.Join(" | ", localMinima0)}. At the reversed point the lowest examined ray minimum is '{best1.name}' ({best1.rayMin[1]} vs v0 {v0Values[1]}); critical with no negative direction there: {string.Join(" | ", localMinima1)}. Fixed vectors in Lambda^5: su(4): {fSu4}, so(6)+so(3): {f63}, su(3)+su(2)+su(2)+u(1): {f3221} (none), so(5)+so(4): {f54} (a plane, one line in A1 and one in A5)");
        rep.Tables["competingStrata"] = table;
        rep.Tables["subalgebrasWithoutFixedVector"] = new { su4 = fSu4, so6PlusSo3 = f63, su3PlusSu2PlusSu2PlusU1 = f3221, so5PlusSo4FixedPlane = f54 };
        Competitors = summary.Select(s => (s.name, s.stabDim, s.rayMin, s.crit, s.inertia)).ToList();
        WrongU1Above = (summary[1].rayMin[0] - v0Values[0]).Sign > 0 && sameDim;
        MirrorNote = $"mirror stabiliser dimension {summary[2].stabDim}; ray minimum at the stable point {summary[2].rayMin[0]} vs v0 {v0Values[0]}";
    }

    public static List<(string name, int stabDim, Fr[] rayMin, bool[] crit, (int, int, int)?[] inertia)> Competitors = new();
    public static bool WrongU1Above;
    public static string MirrorNote = "";

    public static bool FermionRankOne, BrokenOk, EwOk;

    public static void Part6(Report rep)
    {
        // (a) fermion bilinear
        var a0 = CM.Combo(V0, SpA);
        var nz = Enumerable.Range(0, 256).Where(i => a0.Re[i] != 0 || a0.Im[i] != 0).ToList();
        int row = nz.Count == 1 ? nz[0] / 16 : -1, col = nz.Count == 1 ? nz[0] % 16 : -1;
        bool single = nz.Count == 1;
        int sPlus = single ? Plus[col] : 0, sMinus = single ? Minus[row] : 0;
        bool conjugate = single && (sPlus ^ sMinus) == 31;
        bool singlet = single;
        var charges = new Dictionary<string, string>();
        if (single)
        {
            foreach (var x in Stab)
            {
                var xi = Lx.IntegerMultiple(x, out _);
                var r = BlockOf(TwoRho(xi), Plus, Plus);
                for (int i = 0; i < 16; i++) singlet &= r.Re[i * 16 + col] == 0 && r.Im[i * 16 + col] == 0;
            }
            foreach (var (name, m) in new[] { ("J", J10), ("J6", J6), ("J4", J4), ("Y", Y10) })
            {
                var r = BlockOf(TwoRho(m), Plus, Plus);
                charges[name] = Fr.Of(r.Im[col * 16 + col], 2).ToString();
            }
        }
        // opposite chirality block
        var gFull = Gm.Zero(32);
        for (int i = 0; i < 252; i++) if (V0[i] != 0) gFull = Gm.Add(gFull, Gm.Scale(new Gi(V0[i], 0), GammaProduct(F5.Bits(F5.Masks[i]))));
        int nzFull = 0;
        foreach (var g in gFull) if (!g.IsZero) nzFull++;
        var weights = single ? string.Join(",", Enumerable.Range(0, 5).Select(k => Sp.TwiceEps(sPlus, k) > 0 ? "+1/2" : "-1/2")) : "";
        FermionRankOne = single && conjugate && singlet && nzFull == 2 && charges["Y"] == "0" && charges["J"] != "0";
        rep.Check("fermion-bilinear-at-v0-pairs-only-the-singlet-state", FermionRankOne,
            $"the 16x16 matrix A(v0): S+ -> S- has exactly {nz.Count} nonzero entry in the weight basis (rank 1; the full 32x32 matrix has {nzFull}, one per chirality); the single S+ state n it acts on has weights ({weights}), is annihilated by all 12 generators of h ({singlet}: the Standard Model singlet, right-handed-neutrino direction), with charges {string.Join(", ", charges.Select(kv => kv.Key + "=" + kv.Value))}; A(v0) n has exactly the opposite weights ({conjugate}), i.e. the bilinear pairs n with itself (Majorana-type) and leaves the other 15 states of the family unpaired");
        rep.Tables["fermionBilinear"] = new
        {
            rankOnS16 = single ? 1 : -1,
            pairedState = new { weights, annihilatedByH = singlet, charges },
            pairing = "self-pairing of the Standard Model singlet (Majorana-type); verified by weights: weight(A n) = -weight(n)",
            otherFifteenStates = "no mass-type pairing from the five-form at v0 (h is unbroken, so none is allowed for chiral components)",
            evidence = "computed",
        };

        // (b) broken generators
        var kMats = KBasis.Select(g => g.M).ToList();
        var kn = kMats.Select(m => Mx.Tr(Mx.Mul(Mx.T(m), m))).ToArray();
        Fr[] RepAd(Fr[,] x, Fr[] z)
        {
            var zm = Mx.Combo(kMats, z);
            var c = Mx.Comm(x, zm);
            return kMats.Select((b, i) => Mx.Tr(Mx.Mul(Mx.T(b), c)) / kn[i]).ToArray();
        }
        Fr[] Coords(Fr[,] x) => kMats.Select((b, i) => Mx.Tr(Mx.Mul(Mx.T(b), x)) / kn[i]).ToArray();
        var stabCoords = Stab.Select(Coords).ToList();
        var mSpace = Mx.NullSpace(stabCoords.Select(s => s.Select((x, i) => x * kn[i]).ToArray()), 21);
        var blocks = Blocks(mSpace, RepAd);
        var v0f = ToFr(V0);
        var broken = new List<object>();
        bool scalar = true;
        var sig = new List<string>();
        foreach (var b in blocks)
        {
            Fr? val = null;
            string factor = "";
            foreach (var z in b.Vectors)
            {
                var x = Mx.Combo(kMats, z);
                var xv = Apply(x, v0f);
                var n = Mx.Tr(Mx.Mul(Mx.T(x), x)) / Q(2);
                var m2 = Dot(xv, xv) / (n * Q(16));
                if (val is { } v) scalar &= v == m2;
                val = m2;
                bool in6 = Enumerable.Range(6, 4).All(i => Enumerable.Range(6, 4).All(j => x[i, j].IsZero));
                bool in4 = Enumerable.Range(0, 6).All(i => Enumerable.Range(0, 6).All(j => x[i, j].IsZero));
                factor = in6 ? "so(6) = su(4) only" : in4 ? "so(4): su(2)_R only" : "mixture of the su(4) and su(2)_R abelian generators";
            }
            var j6sq = Split(b.Vectors, z => RepAd(J6, RepAd(J6, z)).Select(x => -x).ToArray(), Enumerable.Range(0, 7).Select(k => Q(k * k)));
            sig.Add($"{b.Label}:{b.Vectors.Count}");
            broken.Add(new
            {
                block = b.Label,
                realDimension = b.Vectors.Count,
                gaugeFactor = factor,
                massSquaredPerUnitCouplingSquaredAndUnitNormSquared = val!.Value.ToString(),
                j6ChargeSquared = string.Join(",", j6sq.Select(t => t.val.ToString())),
            });
        }
        var gram = new Fr[2, 2];
        var gens = new[] { J6, J4 };
        for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) gram[i, j] = Dot(Apply(gens[i], v0f), Apply(gens[j], v0f));
        BrokenOk = scalar && mSpace.Count == 9 && sig.OrderBy(s => s).SequenceEqual(new[] { "(1,1)|Y|=0:1", "(1,1)|Y|=1:2", "(3,1)|Y|=2/3:6" }.OrderBy(s => s));
        rep.Check("broken-generators-classified-nine", BrokenOk,
            $"the 9 broken generators (orthogonal complement of h in k) split under h as {string.Join(", ", sig)} with Y normalised so that the vector-rep doublet has |Y| = 1/2: one complex colour triplet with |Y| = 2/3 (in su(4), J6-charge 2, i.e. B-L = 4/3 in the unit where the colour-triplet spinor states carry 1/3 and the colour-singlet ones -1: they connect the two and carry both baryon and lepton number), one charged colour singlet pair with |Y| = 1 (in su(2)_R), and one neutral combination of J6 and J4 orthogonal to Y. Mass-squared form scalar on each block: {scalar}");
        rep.Tables["brokenGenerators"] = new
        {
            count = mSpace.Count,
            blocks = broken,
            neutralSector = new { gramOfJ6AndJ4OnV0 = new[] { new[] { gram[0, 0].ToString(), gram[0, 1].ToString() }, new[] { gram[1, 0].ToString(), gram[1, 1].ToString() } }, note = "rank one: Y = 2 J6 - 3 J4 stays massless, the orthogonal combination is massive; with separate couplings g4, gR the massive eigenvalue is (3 g4^2 + 2 gR^2)|v|^2 in the normalisation N(X) = tr(X^T X)/2" },
            evidence = "computed; the baryon/lepton reading of the J6 charge is inferred from the computed charges",
        };

        // (c) electroweak sector
        var vecBlocks = Blocks(Enumerable.Range(0, 10).Select(i => { var e = Zero(10); e[i] = Fr.One; return e; }).ToList(), RepVector);
        var vecSig = vecBlocks.Select(b => $"{b.Label}:{b.Vectors.Count}").ToList();
        var half = Fr.Of(1, 2);
        var doublets = new List<object>();
        var hTable = new List<object>();
        int doubletsInFive = 0;
        foreach (var c in Components)
        {
            var bl = Blocks(c.Basis.Select(ToFr).ToList(), Apply);
            hTable.Add(new { component = c.Name, blocks = bl.Select(b => new { block = b.Label, realDimension = b.Vectors.Count }).ToList() });
            int d = bl.Where(b => b.Su3 == "1" && b.SuL == "2" && b.YAbs == half).Sum(b => b.Vectors.Count);
            doubletsInFive += d;
            doublets.Add(new { component = c.Name, realDimensionOfColourSingletDoubletsWithHalfUnitY = d });
        }
        int vecDoublet = vecBlocks.Where(b => b.Su3 == "1" && b.SuL == "2" && b.YAbs == half).Sum(b => b.Vectors.Count);
        bool lUnbroken = SuL.All(x => Apply(x, v0f).All(t => t.IsZero)) && Apply(Y10, v0f).All(t => t.IsZero);
        EwOk = lUnbroken && vecDoublet == 4;
        rep.Check("electroweak-symmetry-not-broken-by-v0-and-doublet-located", EwOk,
            $"su(2)_L and Y annihilate v0 ({lUnbroken}): electroweak breaking is NOT achieved by the five-form vacuum. Vector 10 under h: {string.Join(", ", vecSig)}; it contains one complex colour-singlet su(2)_L doublet with |Y| = 1/2 (real dimension {vecDoublet}). Lambda^5 itself also contains such doublets (total real dimension {doubletsInFive}, in B2 and B4), but none in W");
        rep.Tables["electroweak"] = new { su2LAndYUnbroken = lUnbroken, vectorRepBlocks = vecSig, doubletInVectorRealDimension = vecDoublet, doubletsInsideLambda5 = doublets };
        rep.Tables["hDecompositionOfLambda5"] = hTable;
        DoubletsInFive = doubletsInFive;
    }

    public static int DoubletsInFive;
    public static bool ToyOk;

    public static void Part7(Report rep)
    {
        // SO(3) on traceless symmetric 3x3 matrices, V = -9 p2 + p2^2 + 2 p3
        Fr[,] Sym(int a, int b) { var m = Mx.Zero(3); m[a, b] = Fr.One; m[b, a] = Fr.One; return m; }
        var basis = new[] { Mx.Diag(1, -1, 0), Mx.Diag(1, 1, -2), Sym(0, 1), Sym(0, 2), Sym(1, 2) };
        var norms = basis.Select(b => Mx.Tr(Mx.Mul(b, b))).ToArray();
        Fr[,] Mat(Fr[] x) => Mx.Combo(basis, x);
        Fr F(Fr[] x)
        {
            var s = Mat(x); var s2 = Mx.Mul(s, s);
            var p2 = Mx.Tr(s2); var p3 = Mx.Tr(Mx.Mul(s2, s));
            return -Q(9) * p2 + p2 * p2 + Q(2) * p3;
        }
        var gens = new List<Fr[,]>();
        for (int a = 0; a < 3; a++) for (int b = a + 1; b < 3; b++) { var m = Mx.Zero(3); m[a, b] = Fr.One; m[b, a] = -Fr.One; gens.Add(m); }
        Fr[] Act(Fr[,] x, Fr[] v) { var c = Mx.Comm(x, Mat(v)); return basis.Select((b, i) => Mx.Tr(Mx.Mul(b, c)) / norms[i]).ToArray(); }
        var unit = Enumerable.Range(0, 5).Select(i => { var e = Zero(5); e[i] = Fr.One; return e; }).ToList();
        var results = new List<object>();
        bool ok = true;
        var expect = new[] { (Fr.One, (3, 0, 2)), (Fr.Of(-3, 4), (1, 2, 2)) };
        foreach (var (t, inertiaExpected) in expect)
        {
            var v = Zero(5); v[1] = t;
            bool crit = unit.All(e => FirstDeriv(F, v, e).IsZero);
            var h = new Fr[5, 5];
            for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) h[i, j] = SecondDeriv(F, v, unit[i], unit[j]);
            // coordinates are orthogonal but not orthonormal; inertia is basis independent
            var orbit = gens.Select(g => Act(g, v)).ToList();
            var r = OrbitKernel(orbit, h);
            ok &= crit && r.orbitDim == 2 && r.annihilatesOrbit && r.inertia == inertiaExpected;
            results.Add(new { point = $"S = {t} * diag(1,1,-2)", value = F(v).ToString(), critical = crit, stabiliserDimension = 3 - r.orbitDim, orbitDimension = r.orbitDim, hessianAnnihilatesOrbit = r.annihilatesOrbit, inertia = Lx.I3(r.inertia), strictLocalMinimumModuloGroup = r.strictMinimumModuloGroup });
        }
        ToyOk = ok;
        rep.Check("control-toy-potential-so3-on-the-five-gives-the-uniaxial-vacuum", ok,
            "SO(3) on the 5, V = -9 tr S^2 + (tr S^2)^2 + 2 tr S^3, through the same finite-difference Hessian and orbit-kernel code: the uniaxial point diag(1,1,-2) (stabiliser so(2), orbit dimension 2) is critical with Hessian inertia (3,0,2) = strict minimum modulo the group; the other uniaxial critical point -3/4 diag(1,1,-2) has inertia (1,2,2) (saddle). Textbook pattern: the cubic term selects the sign of the uniaxial vacuum");
        rep.Tables["toyControl"] = results;
    }
}
