using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

/// <summary>Exact spectral data of sigma(p)^2 for the anticommutator symbol on V in an orthonormal frame, by blocks:
/// candidate integer eigenvalues from the characteristic polynomial modulo a prime (a PROPOSAL only), then for each
/// candidate a verified exact kernel. If the kernel dimensions add up to the block size, the block is semisimple with
/// exactly these eigenvalues. The form G = diag(g^jj (-scal(e_J e_J))) restricted to each kernel gives exact inertias.</summary>
public static class FrozenSpectrum
{
    public sealed class Line { public long Dim, Pos, Neg, Zero; public int SignPatterns; }
    public sealed class Result
    {
        public SortedDictionary<long, Line> Eig = new(); public long Accounted, Blocks, Distinct, Incomplete; public int MaxBlock; public long Fallbacks;
        public long RankSymbol;
    }
    sealed class ArrCmp : IEqualityComparer<long[]>
    {
        public bool Equals(long[]? a, long[]? b) => a is not null && b is not null && a.AsSpan().SequenceEqual(b);
        public int GetHashCode(long[] a) { var h = new HashCode(); foreach (long v in a) h.Add(v); return h.ToHashCode(); }
    }
    /// <summary>Characteristic polynomial modulo p (Hessenberg form), coefficients ascending.</summary>
    public static ulong[] CharPolyMod(long[,] b, P667.Fp f)
    {
        int n = b.GetLength(0); var h = new ulong[n][];
        for (int i = 0; i < n; i++) { h[i] = new ulong[n]; for (int j = 0; j < n; j++) h[i][j] = f.Of(b[i, j]); }
        for (int m = 1; m < n - 1; m++)
        {
            int piv = -1; for (int i = m; i < n; i++) if (h[i][m - 1] != 0) { piv = i; break; }
            if (piv < 0) continue;
            if (piv != m) { (h[piv], h[m]) = (h[m], h[piv]); for (int r = 0; r < n; r++) (h[r][piv], h[r][m]) = (h[r][m], h[r][piv]); }
            ulong inv = f.Inv(h[m][m - 1]);
            for (int i = m + 1; i < n; i++)
            {
                if (h[i][m - 1] == 0) continue;
                ulong t = f.Mul(h[i][m - 1], inv), nt = f.Neg(t);
                for (int c = 0; c < n; c++) h[i][c] = f.Red(h[i][c] + nt * h[m][c]);
                for (int r = 0; r < n; r++) h[r][m] = f.Red(h[r][m] + t * h[r][i]);
            }
        }
        var pol = new ulong[n + 1][]; pol[0] = new ulong[] { 1 };
        for (int k = 1; k <= n; k++)
        {
            var pk = new ulong[k + 1]; var prev = pol[k - 1]; ulong d = f.Neg(h[k - 1][k - 1]);
            for (int i = 0; i < prev.Length; i++) { pk[i + 1] = f.Red(pk[i + 1] + prev[i]); pk[i] = f.Red(pk[i] + d * prev[i]); }
            ulong t = 1;
            for (int i = 1; i < k; i++)
            {
                t = f.Mul(t, h[k - i][k - i - 1]); if (t == 0) break;
                ulong c = f.Neg(f.Mul(t, h[k - i - 1][k - 1])); if (c == 0) continue;
                var q = pol[k - i - 1]; for (int j = 0; j < q.Length; j++) pk[j] = f.Red(pk[j] + c * q[j]);
            }
            pol[k] = pk;
        }
        return pol[n];
    }
    static List<BigInteger[]> KernelExact(long[,] m, ref long fallbacks)
    {
        var ker = P667.ExactKernel.Kernel(m, out _, out _);
        if (ker != null) return ker;
        Interlocked.Increment(ref fallbacks);
        return XLA.Nullspace(XLA.ToBig(m));
    }

    /// <summary>sigma = anticommutator symbol at the integer covector p in the frame fo (orthonormal: denominators 1).</summary>
    public static Result Run(Frame fo, long[] p, bool inertia)
    {
        var res = new Result(); var f = new P667.Fp(2147483629UL);
        var sg = SOp.Symbol(fo, p, -1, -1); if (!sg.Den.IsOne) throw new InvalidOperationException("orthonormal frame expected");
        var s2 = Csr.Realize(sg * sg); var id = Csr.Realize(SOp.Identity(fo));
        var blocks = new Blocks(s2, id); var rp = blocks.RowPos();
        res.Blocks = blocks.Comp.Count; res.MaxBlock = blocks.MaxRows;
        // diagonal of the pairing
        long Gd(int idx) => checked(-fo.G[idx / Frame.NM] * fo.Coef(idx % Frame.NM, idx % Frame.NM));     // g^jj = g_jj in an orthonormal frame
        var distinct = new Dictionary<long[], int>(new ArrCmp()); var reps = new List<int>(); var which = new int[blocks.Comp.Count];
        for (int blk = 0; blk < blocks.Comp.Count; blk++)
        {
            var (rows, cols) = blocks.Comp[blk]; if (!rows.AsSpan().SequenceEqual(cols)) throw new InvalidOperationException("block not square on one index set");
            var d = blocks.Dense(s2, blk, rp); int n = rows.Length; var key = new long[n * n + n + 1]; key[0] = n; int q = 1;
            foreach (long x in d) key[q++] = x; foreach (int r in rows) key[q++] = Gd(r);
            if (!distinct.TryGetValue(key, out int idd)) { idd = reps.Count; distinct[key] = idd; reps.Add(blk); }
            which[blk] = idd;
        }
        res.Distinct = reps.Count;
        var per = new List<(long k, int dim, int pos, int neg, int zero)>[reps.Count]; var complete = new bool[reps.Count]; long fb = 0;
        Parallel.For(0, reps.Count, Report.PO, t =>
        {
            int blk = reps[t]; var rows = blocks.Comp[blk].rows; var d = blocks.Dense(s2, blk, rp); int n = rows.Length;
            long bound = 0; for (int i = 0; i < n; i++) { long sm = 0; for (int j = 0; j < n; j++) sm += Math.Abs(d[i, j]); bound = Math.Max(bound, sm); }
            var cp = CharPolyMod(d, f); var list = new List<(long, int, int, int, int)>(); int tot = 0;
            for (long k = -bound; k <= bound; k++)
            {
                ulong x = f.Of(k), v = 0; for (int i = cp.Length - 1; i >= 0; i--) v = f.Red(f.Mul(v, x) + cp[i]);
                if (v != 0) continue;
                var m = (long[,])d.Clone(); for (int i = 0; i < n; i++) m[i, i] = checked(m[i, i] - k);
                var ker = KernelExact(m, ref fb); if (ker.Count == 0) continue;
                tot += ker.Count; int pos = 0, neg = 0, zero = 0;
                if (inertia && k != 0)
                {
                    var gram = new BigInteger[ker.Count, ker.Count];
                    for (int a = 0; a < ker.Count; a++) for (int b = a; b < ker.Count; b++) { BigInteger sm = BigInteger.Zero; for (int i = 0; i < n; i++) if (!ker[a][i].IsZero && !ker[b][i].IsZero) sm += ker[a][i] * ker[b][i] * Gd(rows[i]); gram[a, b] = sm; gram[b, a] = sm; }
                    (pos, neg, zero) = XLA.Inertia(gram);
                }
                list.Add((k, ker.Count, pos, neg, zero));
            }
            per[t] = list; complete[t] = tot == n;
        });
        res.Fallbacks = fb;
        for (int blk = 0; blk < blocks.Comp.Count; blk++)
        {
            int t = which[blk]; if (!complete[t]) res.Incomplete++;
            foreach (var (k, dim, pos, neg, zero) in per[t])
            {
                if (!res.Eig.TryGetValue(k, out var l)) res.Eig[k] = l = new Line();
                l.Dim += dim; l.Pos += pos; l.Neg += neg; l.Zero += zero; res.Accounted += dim;
                l.SignPatterns |= (pos > 0 && neg == 0 ? 1 : 0) | (neg > 0 && pos == 0 ? 2 : 0) | (pos > 0 && neg > 0 ? 4 : 0);
            }
        }
        // every index of V lies in exactly one block (the identity is in the pattern)
        return res;
    }
}

public static partial class Parts
{
    static readonly long[] MuOverFour = { 1, 4, 9, 12, 16, 22, 25, 30, 36, 40, 42, 49, 64, 81, 100, 121, 144 };
    static readonly long[] ExplorationPairs = { 45135, 286, 715, 26, 1287, 156, 1716, 572, 3146, 2574, 3432, 1287, 715, 286, 78, 13, 1 };

    /// <summary>Part E on the full space: the commutator member at zero displacement.</summary>
    public static void CommutatorFullV(Report rep, Mech mech, Geom geo, bool quick)
    {
        var f = mech.F;
        // ---- conjugation to the anticommutator symbol
        var U = mech.RO.Scaled(Q.F(1, mech.Root)); bool uSq = (U * U).Same(mech.Id), conj = true, adjA = true, adjC = true, twisted = true;
        for (int a = 0; a < NAX; a++)
        {
            if (!(mech.SymC[a] * U).Plus(U * mech.SymA[a]).IsZero) conj = false;
            if (!mech.SymA[a].Adjoint().Plus(mech.SymA[a]).IsZero) adjA = false;
            if (!mech.SymC[a].Adjoint().Same(mech.SymC[a])) adjC = false;
            var tw = mech.Alpha * mech.SymC[a]; if (!tw.Adjoint().Plus(tw).IsZero) twisted = false;
        }
        bool commU = mech.RhoLam.Concat(mech.RhoK).All(rho => (rho * U).Same(U * rho));
        rep.Check("E1-commutator-member-is-conjugate-to-anticommutator-symbol", uSq && conj && commU && adjA && adjC && twisted,
            $"U t := t Omega^ (right multiplication), U^2 = 1: {uSq}; sigma_C(theta^a) U = -U sigma_A(theta^a) as tables for all 14 axes (hence all covectors; the exploration tested 5): {conj}; U commutes with rho(Lambda(e_a)) and rho(K_k): {commU}, so U commutes with d_B and kappa + E3C d_B = U (kappa - E3A d_B) U^-1 on the literal background. Pairing: sigma_A adjoint = -sigma_A: {adjA}; sigma_C adjoint = +sigma_C: {adjC}; (grade involution) sigma_C is anti-self-adjoint, i.e. sigma_C is antisymmetric only for the twisted pairing <s, alpha t>: {twisted}");
        // ---- symbol rank
        var dirs = new List<(string name, long[] p)> { ("horizontal e0", Cov((0, 1))), ("trace axis I", Cov((13, 1))), ("mixed e0 + 2 S12", Cov((0, 1), (7, 2))), ("null e0 + e1", Cov((0, 1), (1, 1))), ("null e0 + S01 + S02", Cov((0, 1), (4, 1), (5, 1))) };
        if (quick) dirs = dirs.Take(1).ToList();
        var ranks = new List<string>(); bool rankOk = true; int fbs = 0;
        foreach (var (name, p) in dirs)
        {
            var m = Csr.Realize(mech.SymbolA(p).Primitive()); var (r, fb) = new Blocks(m).RankExact(m); fbs += fb;
            ranks.Add($"{name} (u = {NormInv(f.G, p)}): {r}"); if (r != 122850) rankOk = false;
        }
        rep.Check("E2-symbol-rank", rankOk,
            $"rank of sigma_A(p) (= rank of sigma_C(p) by E1), exact by verified kernels on blocks ({fbs} big-integer fallbacks): {string.Join("; ", ranks)}; kernel {DIM - 122850} = 16384 gauge directions + 90142");
        // ---- frozen pencil
        var sign = f.G.Select(x => (long)Math.Sign(x)).ToArray();
        var fo = new Frame(sign, 1); var fm = new Frame(sign, -1);
        int axPos = 0, axNeg = 13;
        var rPos = FrozenSpectrum.Run(fo, Mech.Axis(axPos), true); Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] frozen spectrum, positive-norm axis: {rPos.Blocks} blocks ({rPos.Distinct} distinct, largest {rPos.MaxBlock})");
        var rNeg = FrozenSpectrum.Run(fo, Mech.Axis(axNeg), true); Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] negative-norm axis: {rNeg.Blocks} blocks ({rNeg.Distinct} distinct)");
        var rFlip = FrozenSpectrum.Run(fm, Mech.Axis(axNeg), false); Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] other Clifford sign: {rFlip.Blocks} blocks");
        FrozenSpectrum.Result? rMix = quick ? null : FrozenSpectrum.Run(fo, Cov((0, 2), (13, 1)), false);
        if (rMix != null) Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] mixed covector 2 theta^0 + theta^13 (u = 3): {rMix.Blocks} blocks ({rMix.Distinct} distinct, largest {rMix.MaxBlock})");
        var mu = MuOverFour.Select(x => 4 * x).ToArray();
        bool Semisimple(FrozenSpectrum.Result r) => r.Incomplete == 0 && r.Accounted == DIM;
        bool SetIs(FrozenSpectrum.Result r, long factor) => r.Eig.Keys.Where(k => k != 0).OrderBy(k => Math.Abs(k)).SequenceEqual(mu.Select(m => m * factor).OrderBy(k => Math.Abs(k)));
        long[] Pairs(FrozenSpectrum.Result r, long factor) => mu.Select(m => r.Eig.TryGetValue(m * factor, out var l) ? l.Dim / 2 : 0).ToArray();
        long zeroPos = rPos.Eig.TryGetValue(0, out var z0) ? z0.Dim : 0, zeroNeg = rNeg.Eig.TryGetValue(0, out var z1) ? z1.Dim : 0;
        var pairsPos = Pairs(rPos, 1); var pairsNeg = Pairs(rNeg, -1);
        bool shells = Semisimple(rPos) && Semisimple(rNeg) && SetIs(rPos, 1) && SetIs(rNeg, -1) && pairsPos.SequenceEqual(pairsNeg) && pairsPos.Sum() == 61425 && zeroPos == DIM - 122850 && zeroNeg == DIM - 122850;
        bool mixOk = rMix == null || (Semisimple(rMix) && SetIs(rMix, 3) && Pairs(rMix, 3).SequenceEqual(pairsPos));
        bool agree = pairsPos.SequenceEqual(ExplorationPairs);
        rep.Check("E3-frozen-pencil-seventeen-shells", shells && mixOk,
            $"orthonormal (7,7) frame, Clifford sign +1; sigma = sigma_A(p). On every block of sigma^2 the verified exact kernels of sigma^2 - k (k integer) add up to the block: semisimple with integer eigenvalues only: axis of norm +1: {Semisimple(rPos)}, axis of norm -1: {Semisimple(rNeg)}. Non-zero eigenvalues of sigma(p)^2 are mu u with mu = 4 x {{{string.Join(",", MuOverFour)}}} (17 values) on both axes: {SetIs(rPos, 1) && SetIs(rNeg, -1)}; multiplicities in pairs ({string.Join(",", pairsPos)}), the same on both axes: {pairsPos.SequenceEqual(pairsNeg)}, sum {pairsPos.Sum()} = 122850/2; eigenvalue 0: {zeroPos} = dim V - rank sigma, so ker sigma^2 = ker sigma. Hence det(kappa + i sigma(p)) = kappa^{zeroPos} prod_mu (kappa^2 + mu u)^(m_mu): 17 shells u = -kappa^2/mu, a function of u = g^-1(p,p) only [sigma(Lp) = L sigma(p) L^-1 for L in O(7,7)]" + (rMix == null ? "" : $"; mixed covector with u = 3: eigenvalues 3 mu with the same multiplicities, semisimple: {mixOk}") + $". Multiplicities agree with the exploration's list: {agree}. Blocks {rPos.Blocks} ({rPos.Distinct} distinct, size up to {rPos.MaxBlock}); big-integer kernel fallbacks {rPos.Fallbacks + rNeg.Fallbacks}");
        bool flip = Semisimple(rFlip) && SetIs(rFlip, 1) && Pairs(rFlip, 1).SequenceEqual(pairsPos);
        rep.Check("E4-shell-sign-flips-with-clifford-sign", flip && shells,
            $"relation G_a G_b + G_b G_a = -2 g_ab (Clifford sign -1), axis of norm -1: eigenvalues of sigma^2 are +mu = -mu u (same 17 values and multiplicities, semisimple): {flip}; shells u = +kappa^2/mu there, against u = -kappa^2/mu for the sign +1: the sign of u on the shells is a convention-dependent quantity");
        // residue signs on the axis of negative norm (the shells u = -kappa^2/mu < 0 are reached along it for the sign +1)
        var table = new List<Dictionary<string, object>>(); bool bothExceptTop = true, nondeg = true;
        foreach (long m in mu)
        {
            var l = rNeg.Eig.TryGetValue(-m, out var ll) ? ll : new FrozenSpectrum.Line(); var lp = rPos.Eig.TryGetValue(m, out var l2) ? l2 : new FrozenSpectrum.Line();
            if (l.Zero != 0) nondeg = false;
            bool both = l.Pos > 0 && l.Neg > 0; if (both != (m != 576)) bothExceptTop = false;
            table.Add(new() { ["mu"] = m, ["pairs"] = l.Dim / 2, ["formPositivePairs"] = l.Pos / 2, ["formNegativePairs"] = l.Neg / 2, ["signPatternsOverBlocks"] = (l.SignPatterns & 1) != 0 && (l.SignPatterns & 2) != 0 ? "+ and -" : (l.SignPatterns & 4) != 0 ? "mixed within blocks" + ((l.SignPatterns & 3) != 0 ? " and definite blocks" : "") : (l.SignPatterns & 1) != 0 ? "+" : "-", ["positiveNormAxisInertia"] = $"({lp.Pos},{lp.Neg},{lp.Zero})" });
        }
        rep.Table("frozenShellsCommutatorMember", table, true);
        var top = rNeg.Eig.TryGetValue(-576, out var lt) ? lt : new FrozenSpectrum.Line();
        rep.Check("E5-residue-signs-on-shells", bothExceptTop && nondeg && shells,
            $"exact inertia of the pairing on ker(sigma^2 - mu u), axis of norm -1, in pairs (positive, negative): " + string.Join(" ", table.Select(t => $"{t["mu"]}:({t["formPositivePairs"]},{t["formNegativePairs"]})")) + $"; non-degenerate on every eigenspace: {nondeg}; both signs on every shell except mu = 576 (one pair, inertia of the two-dimensional eigenspace ({top.Pos},{top.Neg})): {bothExceptTop}");
    }
}
