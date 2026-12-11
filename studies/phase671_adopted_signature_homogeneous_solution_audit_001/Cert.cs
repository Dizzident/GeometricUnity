using System.Numerics;
using P665;

namespace P671;

/// <summary>One exact certificate for the reduced system on W over a kappa-interval [K0 - H, K0 + H].
/// Centre line c(s) = Tt + s T1 (dyadic rationals), kappa = K0 + s, weights w (dyadic), weighted max norm
/// |u|_w = max_k |u_k| / w_k. For every s in [-H, H] the map u -> u - Y Upsilon_{K0+s}(c(s) + u) is a contraction of
/// the ball |u|_w &lt;= RhoU into itself and maps the ball |u|_w &lt;= RhoS into itself: exactly one zero in the large ball,
/// and it lies in the small one.</summary>
public sealed class IntervalCert
{
    public Q K0, H, RhoS, RhoU, Quality, A, Bc, K2, Eta0, Delta0;
    public BigInteger[] T = Array.Empty<BigInteger>(), T1 = Array.Empty<BigInteger>(), Wi = Array.Empty<BigInteger>();
    public int PT, DetSign; public double NormT; public double[] Tf = Array.Empty<double>(), T1f = Array.Empty<double>();
    public Q Lo => K0 - H;
    public Q Hi => K0 + H;
    public Q Centre(int k, Q kappa) => new Q(T[k], BigInteger.One << PT) + (kappa - K0) * new Q(T1[k], BigInteger.One << Certifier.P1);
    public Q Weight(int k) => new Q(Wi[k], BigInteger.One << Certifier.PW);
    public Q[] CentreAtK0() => T.Select(t => new Q(t, BigInteger.One << PT)).ToArray();
    public Q MaxWeight => new Q(Wi.Max(), BigInteger.One << Certifier.PW);
}

/// <summary>Exact Newton-Kantorovich-type certificates for the reduced system (integer arithmetic; floating point only
/// proposes the centre, the tangent, the approximate inverse, the weights and the step).
///   Upsilon_{K0+s}(c(s)+u) = r0 + s e1 + s^2 e2 + (J0 + s G1) u + Q(u,u),
///   e1 = J0 T1 + Tt, e2 = T1 + Q(T1,T1), G1 = 2 Q(T1,.) + 1,
///   eta_i = |Y e_i|_w, delta0 = |1 - Y J0|_w, gamma = |Y G1|_w, K2 = max_k (1/w_k) sum_{a&lt;=b} |(YQ)_{k,ab}| w_a w_b.
/// With Bc = delta0 + h gamma &lt; 1, A = eta0 + h eta1 + h^2 eta2 and q = 4 K2 A / (1 - Bc)^2 &lt; 1:
///   N(u) = u - Y Upsilon(c(s)+u) satisfies |N(u)|_w &lt;= Bc r + A + K2 r^2 on |u|_w &lt;= r and has Lipschitz constant
///   &lt;= Bc + 2 K2 r there. For r = RhoS = (1+q) A / (1-Bc): self-map. For r = RhoU = theta (1-Bc) / (2 K2) with
///   theta &lt; 1 and q &lt;= 2 theta - theta^2: self-map and contraction. delta0 &lt; 1 makes Y invertible, so a zero of
///   Y Upsilon is a zero of Upsilon. (Rows are pre-multiplied by positive integers L_k; this is absorbed in Y.)</summary>
public sealed class Certifier
{
    public const int P1 = 44, PY = 44, PW = 30, PK = 30;
    public readonly WSys S; public readonly int M;
    [ThreadStatic] public static string? Why;
    readonly BigInteger[] _L, _ci; readonly BigInteger[,] _Mi; readonly double[] _Lf;
    readonly (int a, int b)[] _cols; readonly (int k, long v)[][] _colEntries; readonly (int col, long v)[][] _rowEntries;

    public Certifier(WSys s)
    {
        S = s; int m = M = s.Mdim; _L = new BigInteger[m]; _ci = new BigInteger[m]; _Mi = new BigInteger[m, m]; _Lf = new double[m];
        static BigInteger Lcm(BigInteger a, BigInteger b) => a / BigInteger.GreatestCommonDivisor(a, b) * b;
        var colIdx = new SortedDictionary<(int, int), List<(int, long)>>();
        for (int k = 0; k < m; k++)
        {
            BigInteger l = s.C[k].D; for (int i = 0; i < m; i++) l = Lcm(l, s.M[k, i].D); foreach (var (_, _, co) in s.Qd[k]) l = Lcm(l, co.D);
            _L[k] = l; _Lf[k] = (double)l; _ci[k] = (s.C[k] * new Q(l, 1)).N; for (int i = 0; i < m; i++) _Mi[k, i] = (s.M[k, i] * new Q(l, 1)).N;
        }
        for (int k = 0; k < m; k++)
            foreach (var (a, b, co) in s.Qd[k])
            {
                if (!colIdx.TryGetValue((a, b), out var lst)) colIdx[(a, b)] = lst = new();
                lst.Add((k, checked((long)(co * new Q(_L[k], 1)).N)));
            }
        _cols = colIdx.Keys.ToArray(); _colEntries = colIdx.Values.Select(l => l.ToArray()).ToArray();
        var rows = new List<(int, long)>[m]; for (int k = 0; k < m; k++) rows[k] = new();
        for (int c = 0; c < _cols.Length; c++) foreach (var (k, v) in _colEntries[c]) rows[k].Add((c, v));
        _rowEntries = rows.Select(r => r.ToArray()).ToArray();
    }

    BigInteger[] QApply(BigInteger[] x, BigInteger[] y)       // (Qm @ (x[a] y[b]))_k, integer rows
    {
        var r = new BigInteger[M]; var prod = new BigInteger[_cols.Length];
        for (int c = 0; c < _cols.Length; c++) prod[c] = x[_cols[c].a] * y[_cols[c].b];
        for (int k = 0; k < M; k++) { BigInteger s = BigInteger.Zero; foreach (var (c, v) in _rowEntries[k]) s += prod[c] * v; r[k] = s; }
        return r;
    }
    BigInteger[] Residual(BigInteger[] t, BigInteger k0, int PT)      // numerator over 2^(2PT+PK) of L (c + M t + Q(t,t) + kappa0 t)
    {
        int m = M; var q = QApply(t, t); var r = new BigInteger[m];
        for (int k = 0; k < m; k++)
        {
            BigInteger mt = BigInteger.Zero; for (int i = 0; i < m; i++) if (!_Mi[k, i].IsZero) mt += _Mi[k, i] * t[i];
            r[k] = (_ci[k] << (2 * PT + PK)) + (mt << (PT + PK)) + (q[k] << PK) + _L[k] * t[k] * (k0 << PT);
        }
        return r;
    }

    /// <summary>Certificate centred at kappa0 (rounded to 2^-30). hint: maximal half-width to try (null: own estimate).
    /// maxQuality: the step is reduced until q = 4 K2 A / (1-Bc)^2 is at most this value (must be below 1).
    /// polish: exact Newton corrections of the dyadic centre (for point certificates at high precision).</summary>
    public IntervalCert? Certify(double kap0f, double[] tStart, double? hint = null, int PT = 60, bool polish = false, double maxQuality = 0.999, bool allowPoint = false)
    {
        int m = M; BigInteger k0 = Fl.RoundScaled(kap0f, PK); double kap0 = (double)k0 / (double)(1L << PK);
        var T = (double[])tStart.Clone();
        if (!S.Newton(ref T, kap0)) { Why = "newton"; return null; }
        double tsMax = tStart.Max(Math.Abs), dev = 0; for (int i = 0; i < m; i++) dev = Math.Max(dev, Math.Abs(T[i] - tStart[i]));
        if (dev > 0.5 * tsMax + 1e-12) { Why = "jump"; return null; }         // jumped away from the starting guess
        var Jf = S.J(T, kap0); var Yo = Fl.Inverse(Jf); if (Yo == null) { Why = "singular"; return null; }
        var T1 = new double[m]; for (int k = 0; k < m; k++) { double s = 0; for (int i = 0; i < m; i++) s -= Yo[k, i] * T[i]; T1[k] = s; }
        int detSign = Fl.DetSign(Jf);
        // floating-point proposals for the weights and the step
        int nc = _cols.Length; var yqAbs = new double[m, nc];
        for (int c = 0; c < nc; c++) foreach (var (kk, v) in _colEntries[c]) { double vf = v / _Lf[kk]; for (int k = 0; k < m; k++) yqAbs[k, c] += Yo[k, kk] * vf; }
        for (int k = 0; k < m; k++) for (int c = 0; c < nc; c++) yqAbs[k, c] = Math.Abs(yqAbs[k, c]);
        var e2v = new double[m]; var g1 = new double[m, m];
        for (int k = 0; k < m; k++) { e2v[k] = T1[k]; g1[k, k] = 1.0; foreach (var (a, b, co) in S.Qf[k]) { e2v[k] += co * T1[a] * T1[b]; g1[k, a] += co * T1[b]; g1[k, b] += co * T1[a]; } }
        var e2 = new double[m]; var g1Abs = new double[m, m];
        for (int k = 0; k < m; k++) { double s = 0; for (int i = 0; i < m; i++) s += Yo[k, i] * e2v[i]; e2[k] = Math.Abs(s); }
        for (int k = 0; k < m; k++) for (int i = 0; i < m; i++) { double s = 0; for (int j = 0; j < m; j++) s += Yo[k, j] * g1[j, i]; g1Abs[k, i] = Math.Abs(s); }
        double tMax = T.Max(Math.Abs), t1Max = T1.Max(Math.Abs), e2Max = e2.Max();
        var cands = new List<double[]>
        {
            T.Select(x => Math.Abs(x) + 1e-3 * tMax).ToArray(),
            T1.Select(x => Math.Abs(x) + 1e-3 * t1Max).ToArray(),
            Enumerable.Range(0, m).Select(i => Math.Abs(T[i]) + Math.Abs(T1[i]) / (t1Max > 0 ? t1Max : 1) * tMax + 1e-3 * tMax).ToArray(),
            e2.Select(x => x + 1e-3 * e2Max).ToArray(),
        };
        double bestH = -1; double[] w = cands[0];
        foreach (var cw0 in cands)
        {
            double mx = cw0.Max(); if (!(mx > 0) || !double.IsFinite(mx)) continue; var cw = cw0.Select(x => x / mx).ToArray();
            double k2 = 0, a2 = 0, b1 = 0;
            for (int k = 0; k < m; k++)
            {
                double s = 0; for (int c = 0; c < nc; c++) s += yqAbs[k, c] * cw[_cols[c].a] * cw[_cols[c].b];
                k2 = Math.Max(k2, s / cw[k]); a2 = Math.Max(a2, e2[k] / cw[k]);
                double g = 0; for (int i = 0; i < m; i++) g += g1Abs[k, i] * cw[i]; b1 = Math.Max(b1, g / cw[k]);
            }
            double h = 1.0 / (b1 + 2 * Math.Sqrt(k2 * a2));
            if (h > bestH) { bestH = h; w = cw; }
        }
        if (!(bestH > 0) || !double.IsFinite(bestH)) { Why = "no step proposal"; return null; }
        try
        {
            var y = new BigInteger[m, m]; var y128 = new Int128[m, m];
            for (int k = 0; k < m; k++) for (int i = 0; i < m; i++) { y[k, i] = Fl.RoundScaled(Yo[k, i] / _Lf[i], PY); y128[k, i] = (Int128)y[k, i]; }
            var t = T.Select(x => Fl.RoundScaled(x, PT)).ToArray(); var t1 = T1.Select(x => Fl.RoundScaled(x, P1)).ToArray();
            var wi = w.Select(x => BigInteger.Max(Fl.RoundScaled(x, PW), BigInteger.One)).ToArray();
            var r0 = Residual(t, k0, PT);
            if (polish)
                for (int round = 0; round < 3; round++)
                {
                    // exact Newton correction with the fixed approximate inverse: t <- t - round( y r0 / 2^(PY+PT+PK) )
                    bool changed = false;
                    var tn = (BigInteger[])t.Clone(); int sh = PY + PT + PK;
                    for (int k = 0; k < m; k++)
                    {
                        BigInteger s = BigInteger.Zero; for (int i = 0; i < m; i++) s += y[k, i] * r0[i];
                        var corr = (s + (BigInteger.One << (sh - 1))) >> sh;
                        if (!corr.IsZero) { tn[k] -= corr; changed = true; }
                    }
                    if (!changed) break;
                    t = tn; r0 = Residual(t, k0, PT);
                }
            // J0 (over 2^(PT+PK)), G1 (over 2^P1)
            var J0 = new BigInteger[m, m]; var G1 = new BigInteger[m, m];
            for (int k = 0; k < m; k++) for (int i = 0; i < m; i++) J0[k, i] = _Mi[k, i] << (PT + PK);
            for (int c = 0; c < nc; c++)
            {
                var (a, b) = _cols[c];
                foreach (var (k, v) in _colEntries[c])
                {
                    J0[k, a] += (v * t[b]) << PK; J0[k, b] += (v * t[a]) << PK;
                    G1[k, a] += v * t1[b]; G1[k, b] += v * t1[a];
                }
            }
            for (int k = 0; k < m; k++) { J0[k, k] += _L[k] * k0 << PT; G1[k, k] += _L[k] << P1; }
            var e1 = new BigInteger[m];
            for (int k = 0; k < m; k++) { BigInteger s = BigInteger.Zero; for (int i = 0; i < m; i++) s += J0[k, i] * t1[i]; e1[k] = s + (_L[k] * t[k] << (PK + P1)); }
            var qe = QApply(t1, t1); var e2x = new BigInteger[m]; for (int k = 0; k < m; k++) e2x[k] = (_L[k] * t1[k] << P1) + qe[k];
            Q WNorm(BigInteger[] v, int shift)
            {
                Q best = Q.Zero;
                for (int k = 0; k < m; k++) { BigInteger s = BigInteger.Zero; for (int i = 0; i < m; i++) s += y[k, i] * v[i]; var q = new Q(BigInteger.Abs(s), wi[k]); if (q > best) best = q; }
                return best * new Q(BigInteger.One << PW, BigInteger.One << shift);
            }
            Q eta0 = WNorm(r0, PY + 2 * PT + PK), eta1 = WNorm(e1, PY + PT + PK + P1), eta2 = WNorm(e2x, PY + 2 * P1);
            BigInteger D = BigInteger.One << (PY + PT + PK); Q delta0 = Q.Zero, gamma = Q.Zero;
            for (int k = 0; k < m; k++)
            {
                BigInteger sj = BigInteger.Zero, sg = BigInteger.Zero;
                for (int i = 0; i < m; i++)
                {
                    BigInteger yj = BigInteger.Zero, yg = BigInteger.Zero;
                    for (int j = 0; j < m; j++) { var ykj = y[k, j]; if (ykj.IsZero) continue; yj += ykj * J0[j, i]; yg += ykj * G1[j, i]; }
                    if (i == k) yj -= D;
                    sj += BigInteger.Abs(yj) * wi[i]; sg += BigInteger.Abs(yg) * wi[i];
                }
                var dq = new Q(sj, wi[k] * D); if (dq > delta0) delta0 = dq;
                var gq = new Q(sg, wi[k] << (PY + P1)); if (gq > gamma) gamma = gq;
            }
            if (!(delta0 < Q.One)) { Why = "delta0 >= 1"; return null; }
            Q k2x = Q.Zero; var yq = new Int128[nc];
            for (int k = 0; k < m; k++)
            {
                Array.Clear(yq);
                checked { for (int c = 0; c < nc; c++) { Int128 s = 0; foreach (var (kk, v) in _colEntries[c]) s += y128[k, kk] * v; yq[c] = s; } }
                BigInteger acc = BigInteger.Zero;
                for (int c = 0; c < nc; c++) { if (yq[c] == 0) continue; acc += (BigInteger)Int128.Abs(yq[c]) * wi[_cols[c].a] * wi[_cols[c].b]; }
                var kq = new Q(acc, wi[k] << (PY + PW)); if (kq > k2x) k2x = kq;
            }
            Q mq = Fl.Exact(maxQuality); if (!(mq < Q.One)) throw new ArgumentException("maxQuality must be below 1");
            double hf = hint ?? Math.Min(bestH, gamma.IsZero ? bestH : 0.9 * Fl.D(Q.One - delta0) / Fl.D(gamma));
            for (int trial = 0; trial < 80; trial++)
            {
                var h = new Q(new BigInteger(Math.Floor(hf * (double)(1L << 40))), BigInteger.One << 40);
                if (h.Sign > 0)
                {
                    var res = Build(h);
                    if (res != null) return res;
                }
                hf *= 0.8;
            }
            Why = $"no admissible step: eta0 {Fl.D(eta0):E2} eta1 {Fl.D(eta1):E2} eta2 {Fl.D(eta2):E2} delta0 {Fl.D(delta0):E2} gamma {Fl.D(gamma):E2} K2 {Fl.D(k2x):E2} hf0 {(hint ?? Math.Min(bestH, gamma.IsZero ? bestH : 0.9 * Fl.D(Q.One - delta0) / Fl.D(gamma))):E2}";
            return allowPoint ? Build(Q.Zero) : null;

            IntervalCert? Build(Q h)
            {
                Q bc = delta0 + h * gamma; if (!(bc < Q.One)) return null;
                Q a = eta0 + h * eta1 + h * h * eta2; Q omb = Q.One - bc;
                Q q = k2x.IsZero ? Q.Zero : (Q)4 * k2x * a / (omb * omb);
                if (q > mq) return null;
                Q rhoS = (Q.One + q) * a / omb;
                // theta = 7/8 needs q <= 2 theta - theta^2 = 63/64; otherwise the two balls coincide
                Q rhoU = k2x.IsZero ? rhoS * 1024 : (q > Q.F(63, 64) ? (Q)2 * a / omb : Q.F(7, 8) * omb / ((Q)2 * k2x));
                if (rhoU < rhoS) rhoU = rhoS;
                return new IntervalCert { K0 = new Q(k0, BigInteger.One << PK), H = h, RhoS = rhoS, RhoU = rhoU, Quality = q, A = a, Bc = bc, K2 = k2x, Eta0 = eta0, Delta0 = delta0, T = t, T1 = t1, Wi = wi, PT = PT, DetSign = detSign, NormT = Math.Sqrt(T.Sum(x => x * x)), Tf = T, T1f = T1 };
            }
        }
        catch (OverflowException) { Why = "overflow"; return null; }
    }

    /// <summary>Exact re-check of the two radii of a certificate from its stored exact data (independent of how the
    /// step was chosen): q &lt; 1, self-map of the small ball, self-map and contraction of the large ball.</summary>
    public static bool RadiiValid(IntervalCert c)
    {
        Q omb = Q.One - c.Bc; if (!(omb.Sign > 0)) return false;
        bool Self(Q r) => !(c.K2 * r * r - omb * r + c.A > Q.Zero);
        bool Contr(Q r) => c.Bc + (Q)2 * c.K2 * r < Q.One;
        return Self(c.RhoS) && Self(c.RhoU) && Contr(c.RhoU) && !(c.RhoU < c.RhoS) && c.Delta0 < Q.One;
    }

    /// <summary>At kappa*, the small ball of certificate i lies inside the uniqueness ball of certificate j (exact):
    /// then the two certified solutions coincide at kappa*.</summary>
    public static bool BallInside(IntervalCert ci, IntervalCert cj, Q kappa)
    {
        if (kappa < ci.Lo || kappa > ci.Hi || kappa < cj.Lo || kappa > cj.Hi) return false;
        for (int k = 0; k < ci.T.Length; k++)
        {
            var d = ci.Centre(k, kappa) - cj.Centre(k, kappa); if (d.Sign < 0) d = -d;
            if (d + ci.RhoS * ci.Weight(k) > cj.RhoU * cj.Weight(k)) return false;
        }
        return true;
    }
    /// <summary>At kappa, the small ball of certificate i lies inside the SMALL ball of certificate j (exact).</summary>
    public static bool SmallInsideSmall(IntervalCert ci, IntervalCert cj, Q kappa)
    {
        if (kappa < ci.Lo || kappa > ci.Hi || kappa < cj.Lo || kappa > cj.Hi) return false;
        for (int k = 0; k < ci.T.Length; k++)
        {
            var d = ci.Centre(k, kappa) - cj.Centre(k, kappa); if (d.Sign < 0) d = -d;
            if (d + ci.RhoS * ci.Weight(k) > cj.RhoS * cj.Weight(k)) return false;
        }
        return true;
    }
    public static bool SameSolutionAt(IntervalCert a, IntervalCert b, Q kappa) => BallInside(a, b, kappa) || BallInside(b, a, kappa);

    /// <summary>Certified cover of [ka, kb] along one branch, stepping upward from a floating-point starting guess.</summary>
    public List<IntervalCert> Cover(double ka, double kb, double[] seed, out string status, out int retries, out List<string> hops, Func<double, IEnumerable<double[]>>? altSeeds = null, int expectSign = 0, double maxQuality = 0.999)
    {
        var list = new List<IntervalCert>(); retries = 0; status = "ok"; hops = new List<string>();
        Q target = Fl.Exact(kb), start = Fl.Exact(ka);
        var first = Certify(ka, seed, null, 60, false, maxQuality);
        if (first == null || first.Lo > start) { status = $"no certificate at the start ({Why})"; return list; }
        if (expectSign != 0 && first.DetSign != expectSign) { status = "the starting guess lies on a curve with the other determinant sign"; return list; }
        list.Add(first); Q end = first.Hi; double hprev = Fl.D(first.H) * 1.1; var last = first; int sign = first.DetSign;
        while (end < target)
        {
            double k0f = Fl.D(end) + 0.85 * hprev; double lk = Fl.D(last.K0);
            var guess = new double[M]; for (int i = 0; i < M; i++) guess[i] = last.Tf[i] + (k0f - lk) * last.T1f[i];
            var res = Certify(k0f, guess, null, 60, false, maxQuality);
            // a certificate with the other determinant sign lies on another curve: never accepted silently
            bool bad = res == null || res.DetSign != sign;
            if (bad || res!.Lo > end)
            {
                string why = res == null ? (Why ?? "") : res.DetSign != sign ? "determinant sign changed" : $"gap, H = {Fl.D(res.H):E2}";
                hprev = bad ? hprev * 0.5 : Math.Min(hprev * 0.6, Fl.D(res!.H)); retries++;
                if (hprev < 1e-8 && altSeeds != null)
                {
                    // recorded change of curve: a certificate centred at the current end, started from other guesses
                    IntervalCert? hop = null; double ke = Fl.D(end);
                    foreach (var sd in altSeeds(ke))
                    {
                        var c = Certify(ke, sd, null, 60, true, maxQuality);
                        if (c != null && !(c.Lo > end) && c.Hi > end && Fl.D(c.H) > 1e-7 && (hop == null || c.H > hop.H)) hop = c;
                    }
                    if (hop != null)
                    {
                        hops.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"kappa = {ke:F6} (determinant sign {sign} -> {hop.DetSign}, norm {last.NormT:F5} -> {hop.NormT:F5})"));
                        list.Add(hop); end = hop.Hi; hprev = Fl.D(hop.H) * 1.1; last = hop; sign = hop.DetSign; continue;
                    }
                }
                if (hprev < 1e-10) { status = $"stuck at kappa = {Fl.D(end):F8} ({why})"; break; }
                continue;
            }
            list.Add(res); end = res.Hi; hprev = Fl.D(res.H) * 1.12; last = res;
        }
        return list;
    }
}

/// <summary>Exact large-|kappa| box (the perturbative root): rational w &gt; 0, v &gt; 0 and kappa* with
///   |c| + |M| w + |Q|(w,w) &lt;= kappa* w   (N(T) = -(c + M T + Q(T,T))/kappa maps the box |T_i| &lt;= w_i into itself),
///   |M| v + |Q|(w,v) + |Q|(v,w) &lt; kappa* v   (N is a contraction in the v-weighted max norm on the box),
/// both componentwise and checked in rational arithmetic. Then for every real kappa with |kappa| &gt;= kappa* there is
/// exactly one solution in the box.</summary>
public static class Tail
{
    public sealed class Result { public bool SelfMap, Contraction; public Q KStar; public Q[] W = Array.Empty<Q>(); public double MaxW; public string Note = ""; }

    static double[]? Fix(double[] ca, double[,] ma, (int a, int b, double co)[][] qa, double kap, int maxIt)
    {
        int m = ca.Length; var w = new double[m];
        for (int it = 0; it < maxIt; it++)
        {
            var wn = new double[m]; double diff = 0, mx = 0;
            for (int k = 0; k < m; k++)
            {
                double s = ca[k]; for (int i = 0; i < m; i++) s += ma[k, i] * w[i]; foreach (var (a, b, co) in qa[k]) s += co * w[a] * w[b];
                wn[k] = s / kap; if (!double.IsFinite(wn[k]) || wn[k] > 1e6) return null; mx = Math.Max(mx, wn[k]); diff = Math.Max(diff, Math.Abs(wn[k] - w[k]));
            }
            w = wn; if (diff < 1e-15 * (1 + mx)) return w;
        }
        return null;
    }
    /// <summary>Float-only: bisection for the smallest kappa at which the majorant iteration converges.</summary>
    public static double MajorantThreshold(Q[] c, Q[,] M, (int a, int b, Q co)[][] Qd)
    {
        var (ca, ma, qa) = Abs(c, M, Qd, 0.0);
        double lo = 1.0, hi = 1e5;
        while (hi / lo > 1.0005) { double mid = Math.Sqrt(lo * hi); if (Fix(ca, ma, qa, mid, 4000) == null) lo = mid; else hi = mid; }
        return hi;
    }
    static (double[], double[,], (int, int, double)[][]) Abs(Q[] c, Q[,] M, (int a, int b, Q co)[][] Qd, double pad)
    {
        int m = c.Length; var ca = c.Select(x => Math.Abs(Fl.D(x)) + pad).ToArray(); var ma = new double[m, m];
        for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) ma[i, j] = Math.Abs(Fl.D(M[i, j]));
        var qa = Qd.Select(r => r.Select(e => (e.a, e.b, Math.Abs(Fl.D(e.co)))).ToArray()).ToArray();
        return (ca, ma, qa);
    }
    public static Result Check(Q[] c, Q[,] M, (int a, int b, Q co)[][] Qd, Q kStar, bool pad)
    {
        int m = c.Length; var res = new Result { KStar = kStar };
        var (ca, ma, qa) = Abs(c, M, Qd, pad ? 1e-12 : 0.0);
        var wf = Fix(ca, ma, qa, Fl.D(kStar) / 1.003, 200000);
        if (wf == null) { res.Note = "the floating-point majorant iteration did not converge"; return res; }
        var w = wf.Select(x => Fl.Exact(x) * (Q.One + new Q(1, BigInteger.One << 30))).ToArray();
        if (w.Any(x => !(x.Sign > 0))) { res.Note = "zero weight"; return res; }
        res.W = w; res.MaxW = wf.Max();
        // contraction weights from (0.999 kappa* - A) v = 1, A = |M| + |Q|(w,.) + |Q|(.,w)
        var am = new double[m, m]; double ks = Fl.D(kStar);
        for (int k = 0; k < m; k++) { for (int i = 0; i < m; i++) am[k, i] = -ma[k, i]; foreach (var (a, b, co) in qa[k]) { am[k, a] -= co * wf[b]; am[k, b] -= co * wf[a]; } am[k, k] += 0.999 * ks; }
        var ones = new double[m]; Array.Fill(ones, 1.0); var vf = Fl.Solve(am, ones);
        Q[]? v = null;
        if (vf != null && vf.Min() > 0) { double mx = vf.Max(); v = vf.Select(x => Fl.Exact(x / mx)).ToArray(); }
        bool ok1 = true, ok2 = v != null;
        for (int k = 0; k < m; k++)
        {
            Q lin = Q.Zero; for (int i = 0; i < m; i++) if (!M[k, i].IsZero) lin += Abs(M[k, i]) * w[i];
            Q qd = Q.Zero; foreach (var (a, b, co) in Qd[k]) qd += Abs(co) * w[a] * w[b];
            if (Abs(c[k]) + lin + qd > kStar * w[k]) ok1 = false;
            if (v != null)
            {
                Q lv = Q.Zero; for (int i = 0; i < m; i++) if (!M[k, i].IsZero) lv += Abs(M[k, i]) * v[i];
                foreach (var (a, b, co) in Qd[k]) lv += Abs(co) * (w[a] * v[b] + w[b] * v[a]);
                if (!(lv < kStar * v[k])) ok2 = false;
            }
        }
        res.SelfMap = ok1; res.Contraction = ok2; return res;
    }
    static Q Abs(Q q) => q.Sign < 0 ? -q : q;
}

/// <summary>Exact certificate that a square rational matrix S(T*) is invertible, given S0 = S at a rational centre and
/// a rational bound pert &gt;= |S(T*) - S0|_inf (maximal row sum): with Y an approximate inverse (floating point,
/// rounded to dyadic), delta = |1 - Y S0|_inf and |Y|_inf computed exactly, delta + |Y|_inf pert &lt; 1 implies that
/// Y S(T*) = 1 - (1 - Y S0) + Y (S(T*) - S0) is invertible.</summary>
public static class MinorCert
{
    public sealed class Result { public bool Ok; public Q Delta, YNorm, Total; public string Note = ""; }
    public static Result Invertible(Q[,] s0, Q pert)
    {
        int n = s0.GetLength(0); var res = new Result();
        var sf = new double[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) sf[i, j] = Fl.D(s0[i, j]);
        var yf = Fl.Inverse(sf); if (yf == null) { res.Note = "singular in floating point"; return res; }
        var dk = new BigInteger[n]; var sn = new BigInteger[n][]; long maxBits = 0;
        for (int k = 0; k < n; k++)
        {
            BigInteger l = BigInteger.One; for (int i = 0; i < n; i++) { var d = s0[k, i].D; l = l / BigInteger.GreatestCommonDivisor(l, d) * d; }
            dk[k] = l; sn[k] = new BigInteger[n]; for (int i = 0; i < n; i++) sn[k][i] = s0[k, i].N * (l / s0[k, i].D); maxBits = Math.Max(maxBits, (long)l.GetBitLength());
        }
        int py = 64 + (int)maxBits; var y = new BigInteger[n][];
        for (int k = 0; k < n; k++) { y[k] = new BigInteger[n]; for (int i = 0; i < n; i++) y[k][i] = BigInteger.Divide(Fl.RoundScaled(yf[k, i], 60) << (py - 60), dk[i]); }
        BigInteger one = BigInteger.One << py; BigInteger dmax = BigInteger.Zero, ymax = BigInteger.Zero;
        // columns of sn as arrays for the product
        var snT = new BigInteger[n][]; for (int i = 0; i < n; i++) { snT[i] = new BigInteger[n]; for (int j = 0; j < n; j++) snT[i][j] = sn[j][i]; }
        for (int k = 0; k < n; k++)
        {
            BigInteger sd = BigInteger.Zero, sy = BigInteger.Zero; var yk = y[k];
            for (int i = 0; i < n; i++)
            {
                BigInteger s = BigInteger.Zero; var col = snT[i];
                for (int j = 0; j < n; j++) { if (col[j].IsZero || yk[j].IsZero) continue; s += yk[j] * col[j]; }
                if (i == k) s -= one;
                sd += BigInteger.Abs(s); sy += BigInteger.Abs(yk[i]) * dk[i];
            }
            if (sd > dmax) dmax = sd; if (sy > ymax) ymax = sy;
        }
        res.Delta = new Q(dmax, one); res.YNorm = new Q(ymax, one); res.Total = res.Delta + res.YNorm * pert; res.Ok = res.Total < Q.One;
        return res;
    }
}
