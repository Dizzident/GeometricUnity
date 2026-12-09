using System.Numerics;
using Phase633;
using static Phase639.Lx;

namespace Phase639;

public sealed class Wedge
{
    public int N { get; }
    public int K { get; }
    public List<int[]> Subsets { get; } = new();
    private readonly Dictionary<int, int> _index = new();
    public int Dim => Subsets.Count;

    public Wedge(int n, int k)
    {
        N = n; K = k;
        for (int mask = 0; mask < (1 << n); mask++)
        {
            if (BitOperations.PopCount((uint)mask) != k) continue;
            _index[mask] = Subsets.Count;
            Subsets.Add(Enumerable.Range(0, n).Where(i => ((mask >> i) & 1) == 1).ToArray());
        }
    }

    public Fr[,] Matrix(Fr[,] x)
    {
        var m = Mx.Zero(Dim);
        for (int c = 0; c < Dim; c++)
        {
            var sub = Subsets[c];
            int mask = sub.Aggregate(0, (acc, i) => acc | (1 << i));
            foreach (int j in sub)
                for (int r = 0; r < N; r++)
                {
                    var v = x[r, j];
                    if (v.IsZero) continue;
                    if (r == j) { m[c, c] += v; continue; }
                    if (((mask >> r) & 1) == 1) continue;
                    int lo = Math.Min(r, j), hi = Math.Max(r, j);
                    int between = sub.Count(i => i > lo && i < hi);
                    int newMask = (mask & ~(1 << j)) | (1 << r);
                    int row = _index[newMask];
                    m[row, c] += between % 2 == 0 ? v : -v;
                }
        }
        return m;
    }

    public Fr Norm(Fr[] v, int[] eta)
    {
        var t = Fr.Zero;
        for (int c = 0; c < Dim; c++)
        {
            if (v[c].IsZero) continue;
            int s = Subsets[c].Aggregate(1, (acc, i) => acc * eta[i]);
            t += F(s) * v[c] * v[c];
        }
        return t;
    }
}

public sealed record RepSpec(string Name, int RealDimension, bool ComplexCounted, Func<Fr[,], Fr[,]> Matrix, string InDraftBosons);

public static class PartReps
{
    public static void Run(Report rep)
    {
        var g = new So(6, 4);
        int n = 10;
        Fr[,] E(int i, int j) => Mx.E(n, i, j);
        var j6 = Mx.Add(E(0, 1), Mx.Add(E(2, 3), E(4, 5)));
        var j4 = Mx.Sub(E(6, 7), E(8, 9));
        var jj = Mx.Add(j6, j4);
        var y = Mx.Sub(Mx.Scale(F(2), j6), Mx.Scale(F(3), j4));
        var u32 = Mx.Centralizer(g.Basis, new[] { jj });
        var su32 = Mx.Where(u32, x => new[] { TrMul(jj, x) });
        var uk = Mx.Centralizer(g.Compact, new[] { jj });
        var der = Mx.Derived(uk);
        var su3 = Mx.Where(der, x => { var l = new List<Fr>(); for (int a = 0; a < n; a++) for (int b = 6; b < n; b++) { l.Add(x[a, b]); l.Add(x[b, a]); } return l.ToArray(); });
        var su2 = Mx.Where(der, x => { var l = new List<Fr>(); for (int a = 0; a < n; a++) for (int b = 0; b < 6; b++) { l.Add(x[a, b]); l.Add(x[b, a]); } return l.ToArray(); });
        var sm = der.Append(y).ToList();
        var su2L = new[] { Mx.Add(E(6, 7), E(8, 9)), Mx.Sub(E(6, 8), E(7, 9)), Mx.Add(E(6, 9), E(7, 8)) };
        var qem3 = Mx.Add(j6, Mx.Scale(F(3), E(8, 9))); // 3 Q = 3 T3 + Y/2 with T3 = (E67+E89)/2, Y/6 = J6/3 - J4/2
        var su3q = su3.Append(qem3).ToList();
        bool algOk = Mx.Eq(Mx.Mul(jj, jj), Mx.Scale(-Fr.One, Mx.Id(n))) && Mx.Eq(g.Theta(jj), jj) && u32.Count == 25 && su32.Count == 24 && uk.Count == 13 && der.Count == 11
                     && su3.Count == 8 && su2.Count == 3 && Mx.SameSpan(su2, su2L) && Mx.Contains(uk, y) && TrMul(jj, y).IsZero
                     && uk.All(x => Mx.IsZero(Mx.Comm(x, y))) && Mx.Rank(sm) == 12 && Mx.Contains(sm, qem3)
                     && Mx.Eq(Mx.Add(Mx.Scale(F(3, 2), su2L[0]), Mx.Scale(F(1, 2), y)), qem3)
                     && Mx.Centralizer(g.Basis, su32).Count == 1 && Mx.Contains(Mx.Centralizer(g.Basis, su32), jj);
        rep.Check("b3-algebras", algOk,
            $"J = J6 + J4 (J4 = E67 - E89, split); u(3,2) {u32.Count}, su(3,2) {su32.Count}, (so(6)+so(4)) cap u(3,2) {uk.Count} = su(3) {su3.Count} + su(2)_L {su2.Count} + span(J6, J4); Y = 2 J6 - 3 J4 is central there with tr(J Y) = 0; SM algebra dimension {Mx.Rank(sm)}; 3Q = (3/2)(E67+E89) + Y/2 = J6 + 3 E89; the centraliser of su(3,2) in so(6,4) is the line of J: {algOk}");

        // ---- representations ----
        var eta = g.Eta;
        var spinor = new Spinor(eta);
        var plus = Enumerable.Range(0, spinor.Dim).Where(s => spinor.Chirality(s) == 1).ToArray();
        bool spinBlockOk = true;
        Fr[,] SpinReal(Fr[,] x)
        {
            var xi = IntegerMultiple(x, out var scale);
            var r = spinor.Rho4(xi);
            for (int a = 0; a < spinor.Dim; a++)
                for (int b = 0; b < spinor.Dim; b++)
                    if (!r[a, b].IsZero && spinor.Chirality(a) != spinor.Chirality(b)) spinBlockOk = false;
            var m = Mx.Zero(32);
            var inv = Fr.Of(1, scale);
            for (int a = 0; a < 16; a++)
                for (int b = 0; b < 16; b++)
                {
                    var z = r[plus[a], plus[b]];
                    m[a, b] = F(z.Re) * inv; m[16 + a, 16 + b] = F(z.Re) * inv;
                    m[16 + a, b] = F(z.Im) * inv; m[a, 16 + b] = F(-z.Im) * inv;
                }
            return m; // realification of 4 rho(x) on the 16
        }
        var sym = new List<(int a, int b)>();
        for (int a = 0; a < n; a++) for (int b = a; b < n; b++) sym.Add((a, b));
        Fr[,] Sym2(Fr[,] x)
        {
            var m = Mx.Zero(sym.Count);
            var xt = Mx.T(x);
            for (int c = 0; c < sym.Count; c++)
            {
                var u = Mx.Zero(n);
                u[sym[c].a, sym[c].b] = Fr.One; u[sym[c].b, sym[c].a] = Fr.One;
                var r = Mx.Add(Mx.Mul(x, u), Mx.Mul(u, xt));
                for (int i = 0; i < sym.Count; i++) m[i, c] = r[sym[i].a, sym[i].b];
            }
            return m;
        }
        var wedges = Enumerable.Range(0, 6).Select(k => new Wedge(n, k)).ToArray();
        string formNote(int k) => $"yes: Lorentz-scalar degree-{k} Clifford elements along the normal directions (and degree 4+{k} with the tangent volume) lie in ad; recalled from phase630 (every form degree occurs once in u(64,64))";
        var reps = new List<RepSpec>
        {
            new("10 (vector, Lambda^1)", 10, false, x => x, formNote(1)),
            new("16 (half-spinor, complex)", 32, true, SpinReal, "no: spinor representations do not occur among the bosons; only as a fermion, or through a fermion bilinear (16 x 16 contains 10, 120, 126-type)"),
            new("45 (adjoint, Lambda^2)", 45, false, wedges[2].Matrix, formNote(2)),
            new("54 (symmetric traceless)", 55, false, Sym2, "no: not a Lambda^k; Sym^2_0 of the normal 10 is not a constituent of the Clifford algebra viewed as the sum of Lambda^k of the normal 10 (inferred)"),
            new("120 (Lambda^3)", 120, false, wedges[3].Matrix, formNote(3)),
            new("210 (Lambda^4)", 210, false, wedges[4].Matrix, formNote(4)),
            new("126 + conjugate (Lambda^5, real 252)", 252, false, wedges[5].Matrix, formNote(5)),
        };
        var algebras = new (string name, List<Fr[,]> gens)[]
        {
            ("so(6)+so(4)", g.Compact.ToList()),
            ("u(3,2)", u32),
            ("su(3,2)", su32),
            ("su(3)+su(2)", der),
            ("SM = su(3)+su(2)+u(1)_Y", sm),
            ("SM + J-u(1)", uk),
            ("su(3)+u(1)_Q", su3q),
        };
        var table = new List<object>();
        var counts = new Dictionary<(string rep, string alg), int>();
        var smInvariants = new Dictionary<string, List<Fr[]>>();
        var kInvariants = new Dictionary<string, List<Fr[]>>();
        var matCache = new Dictionary<(string, Fr[,]), Fr[,]>();
        Fr[,] Mat(RepSpec r, Fr[,] x)
        {
            if (!matCache.TryGetValue((r.Name, x), out var m)) { m = r.Matrix(x); matCache[(r.Name, x)] = m; }
            return m;
        }
        foreach (var r in reps)
        {
            var row = new Dictionary<string, object?> { ["representation"] = r.Name, ["occursAmongDraftBosons"] = r.InDraftBosons };
            int dim = r.RealDimension;
            foreach (var (name, gens) in algebras)
            {
                // sparse generators first keeps the incremental kernel small
                var inv = Invariants(gens.Select(x => Mat(r, x)), dim);
                int c = inv.Count;
                if (r.ComplexCounted) { if (c % 2 != 0) throw new InvalidOperationException("odd real dimension of complex invariants"); c /= 2; }
                if (r.Name.StartsWith("54")) c -= 1; // remove the invariant eta^{-1} (the trace part of Sym^2)
                counts[(r.Name, name)] = c;
                row[name] = c;
                if (name.StartsWith("SM =")) smInvariants[r.Name] = inv;
                if (name == "so(6)+so(4)") kInvariants[r.Name] = inv;
            }
            int smC = counts[(r.Name, "SM = su(3)+su(2)+u(1)_Y")], smJ = counts[(r.Name, "SM + J-u(1)")];
            row["smInvariantButNotJInvariant"] = smC - smJ;
            row["removesExactlyTheJU1"] = smC - smJ > 0;
            row["electroweakTypeVectors"] = counts[(r.Name, "su(3)+u(1)_Q")] - smC;
            row["countUnit"] = r.ComplexCounted ? "complex dimension" : "real dimension";
            table.Add(row);
            matCache.Clear();
        }
        rep.Tables["b3InvariantVectorTable"] = table;
        int C(string repPrefix, string alg) => counts.Single(kv => kv.Key.rep.StartsWith(repPrefix) && kv.Key.alg.StartsWith(alg)).Value;

        // charges of the SM singlet in the 16
        var spin16 = reps[1];
        var v16 = smInvariants[spin16.Name][0];
        Fr? ChargeOn16(Fr[,] x)
        {
            // 4 rho(x) v = 4 i q v ; i v = (-b ; a)
            var w = MulVec(SpinReal(x), v16);
            var iv = new Fr[32];
            for (int a = 0; a < 16; a++) { iv[a] = -v16[16 + a]; iv[16 + a] = v16[a]; }
            int p = Array.FindIndex(iv, t => !t.IsZero);
            var q = w[p] / iv[p] / F(4);
            for (int a = 0; a < 32; a++) if (!(w[a] - F(4) * q * iv[a]).IsZero) return null;
            return q;
        }
        var q16 = new { j6 = ChargeOn16(j6), j4 = ChargeOn16(j4), j = ChargeOn16(jj), y = ChargeOn16(y), threeQ = ChargeOn16(qem3) };
        var stab16 = Mx.Where(g.Basis, x => MulVec(SpinReal(x), v16));
        // electric-charge spectrum on the 16 (3Q is diagonal)
        var rq = spinor.Rho4(qem3);
        var qSet = new SortedSet<string>();
        bool qDiag = Gm.IsDiagonal(rq);
        foreach (int s in plus) { qDiag &= rq[s, s].Re == 0; qSet.Add(Fr.Of(rq[s, s].Im, 12).ToString()); }
        bool spinOk = spinBlockOk && qDiag && qSet.SetEquals(new[] { "0", "1/3", "-1/3", "2/3", "-2/3", "1", "-1" })
                      && q16.y is { IsZero: true } && q16.threeQ is { IsZero: true } && q16.j6 is not null && q16.j4 is not null && q16.j is { IsZero: false }
                      && stab16.Count == 24 && Mx.SameSpan(stab16, su32);
        rep.Check("b3-spinor-singlet-charges", spinOk,
            $"16: electric charges -i rho(Q) = {{{string.Join(", ", qSet)}}}; the SM singlet (right-handed-neutrino direction) has charges J6 = {q16.j6}, J4 = {q16.j4}, J = {q16.j}, Y = {q16.y}, Q = {q16.threeQ}; its stabiliser in so(6,4) has dimension {stab16.Count} and equals su(3,2): {stab16.Count == 24 && Mx.SameSpan(stab16, su32)}");

        // five-form singlet
        var rep5 = reps[6];
        var w5 = wedges[5];
        var inv5 = smInvariants[rep5.Name];
        var v5 = inv5[0];
        var mj5 = w5.Matrix(jj);
        var jv = MulVec(mj5, v5); var jjv = MulVec(mj5, jv);
        int p5 = Array.FindIndex(v5, t => !t.IsZero);
        var qsq = -(jjv[p5] / v5[p5]);
        bool q5Ok = Enumerable.Range(0, v5.Length).All(i => (jjv[i] + qsq * v5[i]).IsZero);
        var stab5 = Mx.Where(g.Basis, x => MulVec(w5.Matrix(x), v5));
        var stab5k = Mx.Where(g.Compact, x => MulVec(w5.Matrix(x), v5));
        var norm5 = w5.Norm(v5, eta);
        var su32Inv5 = Invariants(su32.Select(w5.Matrix), 252);
        bool fiveOk = inv5.Count == 2 && q5Ok && qsq == F(25) && stab5.Count == 24 && Mx.SameSpan(stab5, su32) && stab5k.Count == 12 && Mx.SameSpan(stab5k, sm) && !norm5.IsZero && su32Inv5.Count == 2;
        rep.Check("b3-five-form-singlet-is-the-complex-volume-form", fiveOk,
            $"Lambda^5 of the 10: SM-invariant vectors form a real plane ({inv5.Count}), equal to the su(3,2)-invariant plane ({su32Inv5.Count}) = span(Re Omega, Im Omega) of the complex volume form; rho(J)^2 = -{qsq} on it (J-charge 5); the stabiliser of one of them in so(6,4) has dimension {stab5.Count} and equals su(3,2): {Mx.SameSpan(stab5, su32)}; inside so(6)+so(4) it has dimension {stab5k.Count} and equals su(3)+su(2)+u(1)_Y: {Mx.SameSpan(stab5k, sm)}; induced norm = {norm5} (non-null)");

        // compact-reduction order parameters
        var w4 = wedges[4];
        var k4 = kInvariants[reps[5].Name];
        var stab4 = k4.Count == 1 ? Mx.Where(g.Basis, x => MulVec(w4.Matrix(x), k4[0])) : new List<Fr[,]>();
        var k54 = kInvariants[reps[3].Name];
        // pick the traceless combination: any invariant not proportional to eta^{-1} has the same stabiliser as its traceless part
        var s54 = k54.Count == 2 ? k54[0] : null;
        var stab54 = s54 == null ? new List<Fr[,]>() : Mx.Where(g.Basis, x => MulVec(Sym2(x), k54[0]).Concat(MulVec(Sym2(x), k54[1])).ToArray());
        bool compactOk = k4.Count == 1 && stab4.Count == 21 && Mx.SameSpan(stab4, g.Compact) && k54.Count == 2 && stab54.Count == 21;
        rep.Check("b4-compact-reduction-order-parameters", compactOk,
            $"so(6)+so(4)-invariant vectors: Lambda^4: {k4.Count} (the volume form of the negative 4-plane; stabiliser in so(6,4) of dimension {stab4.Count} = so(6)+so(4)), Sym^2: {k54.Count} (eta^-1 and one traceless element; joint stabiliser {stab54.Count}); none in 10, 16, 45, 120, Lambda^5");

        // electroweak-type vector in the 10
        var ew10 = Invariants(su3q, 10);
        var stabEw = ew10.Count > 0 ? Mx.Where(sm, x => MulVec(x, ew10[0])) : new List<Fr[,]>();
        var stabEwAll = ew10.Count > 0 ? Mx.Where(g.Basis, x => MulVec(x, ew10[0])) : new List<Fr[,]>();
        var ewNorm = ew10.Count > 0 ? Enumerable.Range(0, 10).Select(i => F(eta[i]) * ew10[0][i] * ew10[0][i]).Aggregate((a, b) => a + b) : Fr.Zero;
        bool ewOk = ew10.Count == 2 && stabEw.Count == 9 && Mx.SameSpan(stabEw, su3q);
        rep.Check("b4-electroweak-type-vectors", ewOk,
            $"10: vectors invariant under su(3)+u(1)_Q: {ew10.Count} real (none SM-invariant); stabiliser of one inside the SM algebra has dimension {stabEw.Count} = su(3)+u(1)_Q: {ewOk}; its stabiliser in so(6,4) has dimension {stabEwAll.Count}; it lies in the negative 4 (norm {ewNorm})");

        bool p11 = C("10", "SM =") == 0 && C("16", "SM =") == 1 && C("16", "SM + J") == 0
                   && C("45", "SM =") == 2 && C("45", "SM + J") == 2 && C("54", "SM =") == 1 && C("54", "SM + J") == 1
                   && C("120", "SM =") == 0 && C("210", "SM =") == 3 && C("210", "SM + J") == 3
                   && C("126", "SM =") == 2 && C("126", "SM + J") == 0 && fiveOk
                   && q16.j6 is { } a6 && (a6 == F(3, 2) || a6 == F(-3, 2)) && q16.j4 is { } a4 && (a4 == F(1) || a4 == F(-1)) && q16.j is { } aj && (aj == F(5, 2) || aj == F(-5, 2));
        rep.Predict("P11", p11, $"SM-singlet counts (SM / SM+J): 10 {C("10", "SM =")}/{C("10", "SM + J")}, 16 {C("16", "SM =")}/{C("16", "SM + J")}, 45 {C("45", "SM =")}/{C("45", "SM + J")}, 54 {C("54", "SM =")}/{C("54", "SM + J")}, 120 {C("120", "SM =")}/{C("120", "SM + J")}, 210 {C("210", "SM =")}/{C("210", "SM + J")}, Lambda^5 {C("126", "SM =")}/{C("126", "SM + J")}; 16 singlet charges J6 {q16.j6}, J4 {q16.j4}, J {q16.j}");
        bool p12 = C("54", "so(6)") == 1 && C("210", "so(6)") == 1 && C("10", "so(6)") == 0 && C("16", "so(6)") == 0 && C("45", "so(6)") == 0 && C("120", "so(6)") == 0 && C("126", "so(6)") == 0
                   && C("10", "su(3)+u(1)_Q") - C("10", "SM =") == 2 && C("16", "su(3)+u(1)_Q") - C("16", "SM =") == 1;
        rep.Predict("P12", p12, $"so(6)+so(4) invariants: 10 {C("10", "so(6)")}, 16 {C("16", "so(6)")}, 45 {C("45", "so(6)")}, 54 {C("54", "so(6)")}, 120 {C("120", "so(6)")}, 210 {C("210", "so(6)")}, Lambda^5 {C("126", "so(6)")}; electroweak-type: 10 {C("10", "su(3)+u(1)_Q") - C("10", "SM =")}, 16 {C("16", "su(3)+u(1)_Q") - C("16", "SM =")}");

        rep.Tables["b3SpinorSingletCharges"] = new { j6 = q16.j6?.ToString(), j4 = q16.j4?.ToString(), j = q16.j?.ToString(), hypercharge = q16.y?.ToString(), electricCharge = q16.threeQ?.ToString(), stabiliserInSo64 = "su(3,2), dimension " + stab16.Count };
        rep.Tables["b3FiveFormSinglet"] = new
        {
            smInvariantRealDimension = inv5.Count, jChargeSquared = qsq.ToString(), stabiliserInSo64Dimension = stab5.Count, stabiliserIsSu32 = Mx.SameSpan(stab5, su32),
            stabiliserInCompactDimension = stab5k.Count, stabiliserInCompactIsStandardModelAlgebra = Mx.SameSpan(stab5k, sm), norm = norm5.ToString(),
            identification = "the real part of a complex volume form Omega in Lambda^(5,0) of C^(3,2): exactly the object the draft's section 11.4 names ('privileging a complex volume form')",
            note = "Since the centraliser of su(3,2) in so(6,4) is the line of J, a five-form of this orbit type determines J up to sign: one order parameter supplies inputs 1 and 3 together.",
        };
        rep.Tables["b4BreakingRequirements"] = new object[]
        {
            new { breaking = "so(6,4) -> so(6)+so(4) (maximal compact)", representationsWithInvariantVector = "54 (traceless symmetric, 1) and Lambda^4 = 210 (1; equivalently Lambda^6); none in 10, 16, 45, 120, Lambda^5", presentInDraftBosons = "Lambda^4/Lambda^6 of the normal 10: yes (form degrees); 54: no", solved = false, note = "the order parameter must sit on the orbit of the volume form of a negative-definite 4-plane (a decomposable, timelike-type four-form); whether any potential prefers that orbit was not studied" },
            new { breaking = "su(2)+u(1)_Y -> u(1)_Q (electroweak type)", representationsWithInvariantVector = $"10 ({C("10", "su(3)+u(1)_Q") - C("10", "SM =")} real), 16 ({C("16", "su(3)+u(1)_Q") - C("16", "SM =")} complex), 45 ({C("45", "su(3)+u(1)_Q") - C("45", "SM =")}), 54 ({C("54", "su(3)+u(1)_Q") - C("54", "SM =")}), 120 ({C("120", "su(3)+u(1)_Q") - C("120", "SM =")}), 210 ({C("210", "su(3)+u(1)_Q") - C("210", "SM =")}), Lambda^5 ({C("126", "su(3)+u(1)_Q") - C("126", "SM =")})", presentInDraftBosons = "10 = Lambda^1 of the normal directions: yes", solved = false, note = "the doublet direction in the 10 lies in the negative 4; not studied dynamically" },
        };
    }
}
