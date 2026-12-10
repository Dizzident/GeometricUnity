using Phase633;
using Phase654;

namespace Phase659;

/// <summary>Field layout: frame f^I_mu (16), connection omega_mu^{IJ} (24), observer v^i (3, optional), torsion multiplier (24, optional).</summary>
public sealed class Layout
{
    public static readonly int[] Eta = [1, -1, -1, -1];
    public static readonly (int I, int J)[] Pairs = [(0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3)];
    public static readonly int[,] PairIdx = new int[4, 4];
    static Layout()
    {
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) PairIdx[a, b] = -1;
        for (int k = 0; k < 6; k++) { PairIdx[Pairs[k].I, Pairs[k].J] = k; PairIdx[Pairs[k].J, Pairs[k].I] = k; }
    }

    public readonly bool HasV, HasMult;
    public readonly int N, VOff, MOff;
    public readonly int[] Grade;
    /// <summary>Kind (0 frame, 1 connection, 2 observer, 3 multiplier) and tensor indices of each coordinate.</summary>
    public readonly (int Kind, int[] Idx)[] Slots;

    public Layout(bool hasV, bool hasMult)
    {
        HasV = hasV; HasMult = hasMult;
        VOff = 40; MOff = 40 + (hasV ? 3 : 0);
        N = MOff + (hasMult ? 24 : 0);
        Grade = new int[N];
        Slots = new (int, int[])[N];
        for (int i = 0; i < 4; i++) for (int m = 0; m < 4; m++) Slots[4 * i + m] = (0, [i, m]);
        for (int m = 0; m < 4; m++) for (int a = 0; a < 6; a++) { Slots[16 + 6 * m + a] = (1, [m, Pairs[a].I, Pairs[a].J]); Grade[16 + 6 * m + a] = 1; }
        if (hasV) for (int i = 1; i <= 3; i++) Slots[VOff + i - 1] = (2, [i]);
        if (hasMult) for (int i = 0; i < 4; i++) for (int a = 0; a < 6; a++) { Slots[MOff + 6 * i + a] = (3, [i, Pairs[a].I, Pairs[a].J]); Grade[MOff + 6 * i + a] = 1; }
    }

    /// <summary>Coordinate and sign of a tensor component (sign 0 when it vanishes identically or does not exist).</summary>
    public (int Idx, int Sign) Comp(int kind, int[] ix)
    {
        switch (kind)
        {
            case 0: return (4 * ix[0] + ix[1], 1);
            case 1:
                if (ix[1] == ix[2]) return (0, 0);
                return (16 + 6 * ix[0] + PairIdx[ix[1], ix[2]], ix[1] < ix[2] ? 1 : -1);
            case 2:
                if (!HasV || ix[0] == 0) return (0, 0);
                return (VOff + ix[0] - 1, 1);
            default:
                if (!HasMult || ix[1] == ix[2]) return (0, 0);
                return (MOff + 6 * ix[0] + PairIdx[ix[1], ix[2]], ix[1] < ix[2] ? 1 : -1);
        }
    }
}

/// <summary>Linear field expression with real coefficients in the graded-real convention; Wt = derivative degree + field grade.</summary>
public sealed class Lin
{
    public readonly Fr[] C;
    public int Wt;
    public Lin(int n, int wt)
    {
        C = new Fr[n]; Wt = wt;
        for (int i = 0; i < n; i++) C[i] = Fr.Zero;
    }
    public bool IsZero => C.All(c => c.IsZero);
    public static Lin Field(Layout lay, int kind, params int[] ix)
    {
        var (idx, sign) = lay.Comp(kind, ix);
        var l = new Lin(lay.N, kind is 1 or 3 ? 1 : 0);
        if (sign != 0) l.C[idx] = sign;
        return l;
    }
    public static Lin operator +(Lin a, Lin b)
    {
        bool az = a.IsZero, bz = b.IsZero;
        if (!az && !bz && a.Wt != b.Wt) throw new InvalidOperationException("weight mismatch");
        var r = new Lin(a.C.Length, az ? b.Wt : a.Wt);
        for (int i = 0; i < r.C.Length; i++) r.C[i] = a.C[i] + b.C[i];
        return r;
    }
    public static Lin operator *(Fr s, Lin a)
    {
        var r = new Lin(a.C.Length, a.Wt);
        for (int i = 0; i < r.C.Length; i++) r.C[i] = s * a.C[i];
        return r;
    }
    public static Lin operator -(Lin a, Lin b) => a + (-Fr.One) * b;
    public Lin D(Fr p) { var r = p * this; r.Wt = Wt + 1; return r; }

    /// <summary>q += coef * (X Y) as a real symmetric form: X(-k) Y(k) = (-i)^{wx} i^{wy} (Cx.phi*)(Cy.phi).</summary>
    public static void AddProd(Fr[,] q, Fr coef, Lin x, Lin y)
    {
        if (coef.IsZero || x.IsZero || y.IsZero) return;
        int d = y.Wt - x.Wt;
        if ((d & 1) != 0) throw new InvalidOperationException("odd total weight: not a real term");
        Fr c = coef * Fr.Of(1, 2);
        if ((d / 2) % 2 != 0) c = -c;
        int n = x.C.Length;
        for (int i = 0; i < n; i++)
        {
            if (x.C[i].IsZero) continue;
            for (int j = 0; j < n; j++)
            {
                if (y.C[j].IsZero) continue;
                Fr t = c * x.C[i] * y.C[j];
                q[i, j] += t; q[j, i] += t;
            }
        }
    }
}

public sealed class Par
{
    public Fr E = Fr.One, ARot = Fr.Zero, ABoost = Fr.Zero, AX = Fr.Zero, Eps = Fr.Zero;
    public bool Mult;
    public int SignE = 1;
    public override string ToString() => $"E={E} aRot={ARot} aBoost={ABoost} eps={Eps}{(AX.IsZero ? "" : $" aX={AX}")}{(Mult ? " torsion-free" : "")}";
}

public static class Model
{
    private static readonly int[] Eta = Layout.Eta;

    /// <summary>Real symmetric quadratic form q(xi) with L2 = Phi^T q Phi (graded-real convention), for a general covector xi.</summary>
    public static Fr[,] Build(Layout lay, Par p, Fr[] xi)
    {
        var q = Mx.Zero(lay.N);
        Lin W(int mu, int i, int j) => Lin.Field(lay, 1, mu, i, j);
        Lin F(int i, int mu) => Lin.Field(lay, 0, i, mu);
        Lin R1(int mu, int nu, int i, int j) => W(nu, i, j).D(xi[mu]) - W(mu, i, j).D(xi[nu]);

        // first-order gravity: sE E e e^mu_I e^nu_J R_mu nu^{IJ}
        Fr cE = (Fr)p.SignE * p.E;
        if (!cE.IsZero)
        {
            var trf = new Lin(lay.N, 0);
            for (int k = 0; k < 4; k++) trf = trf + F(k, k);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    if (i == j) continue;
                    Lin.AddProd(q, cE, trf, R1(i, j, i, j));
                    for (int mu = 0; mu < 4; mu++)
                    {
                        // inverse frame: e^mu_I = delta - f^mu_I, f^mu_I = F(mu, I)
                        Lin.AddProd(q, -cE, F(mu, i), R1(mu, j, i, j));
                        Lin.AddProd(q, -cE, F(mu, j), R1(i, mu, i, j));
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        Lin.AddProd(q, cE * (Fr)Eta[k], W(i, i, k), W(j, k, j));
                        Lin.AddProd(q, -cE * (Fr)Eta[k], W(j, i, k), W(i, k, j));
                    }
                }
        }

        // gauge-kinetic term with the block form
        if (!p.ARot.IsZero || !p.ABoost.IsZero || !p.AX.IsZero)
        {
            var m = Mx.Zero(6);
            for (int a = 0; a < 3; a++) { m[a, a] = p.ABoost; m[3 + a, 3 + a] = p.ARot; }
            // dual pairing: (01,23) +, (02,13) -, (03,12) +
            m[0, 5] = p.AX; m[5, 0] = p.AX; m[1, 4] = -p.AX; m[4, 1] = -p.AX; m[2, 3] = p.AX; m[3, 2] = p.AX;
            for (int mu = 0; mu < 4; mu++)
                for (int nu = mu + 1; nu < 4; nu++)
                {
                    var r = new Lin[6];
                    for (int a = 0; a < 6; a++) r[a] = R1(mu, nu, Layout.Pairs[a].I, Layout.Pairs[a].J);
                    for (int a = 0; a < 6; a++)
                        for (int b = 0; b < 6; b++)
                            if (!m[a, b].IsZero) Lin.AddProd(q, Fr.Of(-1, 2) * (Fr)(Eta[mu] * Eta[nu]) * m[a, b], r[a], r[b]);
                }
        }

        // sigma-model term: + eps E eta^{mu mu} (d_mu v^i + omega_mu^{i0})^2
        if (lay.HasV && !p.Eps.IsZero)
            for (int mu = 0; mu < 4; mu++)
                for (int i = 1; i <= 3; i++)
                {
                    var x = Lin.Field(lay, 2, i).D(xi[mu]) + W(mu, i, 0);
                    Lin.AddProd(q, p.Eps * p.E * (Fr)Eta[mu], x, x);
                }

        // torsion multiplier
        if (lay.HasMult && p.Mult)
            for (int i = 0; i < 4; i++)
                for (int mu = 0; mu < 4; mu++)
                    for (int nu = mu + 1; nu < 4; nu++)
                    {
                        var t = F(i, nu).D(xi[mu]) - F(i, mu).D(xi[nu]) + (Fr)Eta[nu] * W(mu, i, nu) - (Fr)Eta[mu] * W(nu, i, mu);
                        Lin.AddProd(q, Fr.One, Lin.Field(lay, 3, i, mu, nu), t);
                    }
        return q;
    }

    /// <summary>The ten linearised gauge vectors (6 local Lorentz, 4 diffeomorphisms) in the graded-real convention.</summary>
    public static List<Fr[]> GaugeDirections(Layout lay, Fr[] xi)
    {
        var res = new List<Fr[]>();
        Fr[] Zero() { var v = new Fr[lay.N]; for (int i = 0; i < lay.N; i++) v[i] = Fr.Zero; return v; }
        foreach (var (a, b) in Layout.Pairs)
        {
            // lambda^{ab} = 1 = -lambda^{ba}
            var v = Zero();
            v[lay.Comp(0, [a, b]).Idx] += (Fr)Eta[b];     // delta f^a_mu = lambda^{a mu} eta_mu
            v[lay.Comp(0, [b, a]).Idx] -= (Fr)Eta[a];
            for (int mu = 0; mu < 4; mu++) v[lay.Comp(1, [mu, a, b]).Idx] -= xi[mu];
            if (lay.HasV && a == 0) v[lay.Comp(2, [b]).Idx] -= Fr.One; // delta v^i = lambda^{i0}
            res.Add(v);
        }
        for (int i = 0; i < 4; i++)
        {
            var v = Zero();
            for (int mu = 0; mu < 4; mu++) v[lay.Comp(0, [i, mu]).Idx] += xi[mu];
            res.Add(v);
        }
        return res;
    }

    /// <summary>Generator of the rotation in the (1,2) plane on field space.</summary>
    public static Fr[,] Rot12(Layout lay)
    {
        var l = Mx.Zero(lay.N);
        var g = new int[4, 4]; g[1, 2] = -1; g[2, 1] = 1;
        for (int c = 0; c < lay.N; c++)
        {
            var (kind, ix) = lay.Slots[c];
            for (int s = 0; s < ix.Length; s++)
                for (int a = 0; a < 4; a++)
                {
                    if (g[a, ix[s]] == 0) continue;
                    var jx = (int[])ix.Clone(); jx[s] = a;
                    var (idx, sign) = lay.Comp(kind, jx);
                    if (sign != 0) l[idx, c] += (Fr)(sign * g[a, ix[s]]);
                }
        }
        return l;
    }

    public static int RySign(Layout lay, int c) => lay.Slots[c].Idx.Count(x => x == 2) % 2 == 0 ? 1 : -1;
    public static int TSign(Layout lay, int c)
    {
        int s = lay.Slots[c].Idx.Count(x => x == 0) % 2 == 0 ? 1 : -1;
        return lay.Slots[c].Kind == 2 ? -s : s;
    }
}

/// <summary>A (reflection sign, helicity) sector with a time-reversal-adapted rational basis.</summary>
public sealed class Sector
{
    public string Name = "";
    public int Ry, Hel;
    public List<Fr[]> Basis = [];
    public List<int> T = [];
    public int Dim => Basis.Count;

    public static Sector Make(Layout lay, Fr[,] rot, int ry, int hel)
    {
        var s = new Sector { Ry = ry, Hel = hel, Name = $"({(ry > 0 ? "+" : "-")},{hel})" };
        var l2 = Mx.Mul(rot, rot);
        foreach (int t in new[] { 1, -1 })
        {
            var idx = Enumerable.Range(0, lay.N).Where(c => Model.RySign(lay, c) == ry && Model.TSign(lay, c) == t).ToList();
            if (idx.Count == 0) continue;
            var m = Ex.Sub(l2, idx);
            for (int i = 0; i < idx.Count; i++) m[i, i] += (Fr)(hel * hel);
            foreach (var kv in Ex.Kernel(m))
            {
                var v = new Fr[lay.N];
                for (int i = 0; i < lay.N; i++) v[i] = Fr.Zero;
                for (int i = 0; i < idx.Count; i++) v[idx[i]] = kv[i];
                s.Basis.Add(v); s.T.Add(t);
            }
        }
        return s;
    }

    public Fr[,] Restrict(Fr[,] q)
    {
        int n = q.GetLength(0), k = Dim;
        var qb = new Fr[k][];
        for (int a = 0; a < k; a++)
        {
            qb[a] = new Fr[n];
            for (int i = 0; i < n; i++)
            {
                Fr acc = Fr.Zero;
                for (int j = 0; j < n; j++) if (!q[i, j].IsZero && !Basis[a][j].IsZero) acc += q[i, j] * Basis[a][j];
                qb[a][i] = acc;
            }
        }
        var r = new Fr[k, k];
        for (int a = 0; a < k; a++)
            for (int b = 0; b < k; b++)
            {
                Fr acc = Fr.Zero;
                for (int i = 0; i < n; i++) if (!Basis[a][i].IsZero && !qb[b][i].IsZero) acc += Basis[a][i] * qb[b][i];
                r[a, b] = acc;
            }
        return r;
    }
}

/// <summary>Sector pencil in W = w^2 at fixed spatial momentum k along z: Phat(W) = H0 + W H1 + W^2 H2.</summary>
public sealed class WPencil
{
    public Fr[,] H0 = null!, H1 = null!, H2 = null!;
    public Fr[,] AtZeroFrequency = null!;
    public bool StructureOk = true;
    public int N;

    public static WPencil Make(Layout lay, Par p, Sector s, Fr k)
    {
        Fr[,] At(int w) => s.Restrict(Model.Build(lay, p, [(Fr)w, Fr.Zero, Fr.Zero, k]));
        var e0 = At(0); var e1 = At(1); var em = At(-1); var e2 = At(2);
        int n = s.Dim;
        var wp = new WPencil { N = n, H0 = Mx.Zero(n), H1 = Mx.Zero(n), H2 = Mx.Zero(n), AtZeroFrequency = e0 };
        Fr half = Fr.Of(1, 2);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                Fr a0 = e0[i, j], a1 = half * (e1[i, j] - em[i, j]), a2 = half * (e1[i, j] + em[i, j]) - e0[i, j];
                if (!(a0 + (Fr)2 * a1 + (Fr)4 * a2 - e2[i, j]).IsZero) wp.StructureOk = false;
                int ti = s.T[i], tj = s.T[j];
                if (ti == tj)
                {
                    if (!a1.IsZero) wp.StructureOk = false;
                    if (ti > 0) { wp.H0[i, j] = a0; wp.H1[i, j] = a2; }
                    else { wp.H1[i, j] = a0; wp.H2[i, j] = a2; }
                }
                else
                {
                    if (!a0.IsZero || !a2.IsZero) wp.StructureOk = false;
                    wp.H1[i, j] = a1;
                }
            }
        return wp;
    }

    public Fr[,] At(Fr w2) => Ex.Lin3(H0, H1, H2, w2);
    public Fr[,] Deriv(Fr w2)
    {
        var r = Mx.Zero(N);
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) r[i, j] = H1[i, j] + (Fr)2 * w2 * H2[i, j];
        return r;
    }
    public Pencil ToPencil(string name) => new() { Name = name, N = N, Eval = xi => At(xi[0] + xi[3]) };
}

public sealed class ShellRec
{
    public string Sector = "";
    public string W = "";
    public Fr? Rational;
    public string Approx = "";
    public int Sign;       // sign of W
    public int Mult, Pos, Neg, Jordan;
    public bool Mixed;
    public string Verdict = "";
}

public sealed class SectorResult
{
    public string Sector = "";
    public int Dim, GenericKernel, NonReal, StaticExtra;
    public bool StructureOk;
    public Fr Scale = Fr.One;
    public List<ShellRec> Shells = [];
    public Health Raw = null!;
}

public static class Scan
{
    /// <summary>Run one sector through the linked phase654 analyser in the variable W and translate the result.</summary>
    public static SectorResult Run(Layout lay, Par p, Sector s, Fr k, bool wantKernels = false)
    {
        var wp = WPencil.Make(lay, p, s, k);
        // The linked analyser samples the generic kernel at three fixed values of its variable. If a shell sits exactly on
        // one of them the sample is not generic; the variable is then rescaled (W = c x) and the analysis repeated.
        Health h = null!; Fr scale = Fr.One;
        foreach (var c in new[] { Fr.One, Fr.Of(3, 5), Fr.Of(7, 11), Fr.Of(13, 17) })
        {
            scale = c;
            h = Analyzer.Analyze(new Pencil { Name = $"{s.Name} {p} k={k} scale={c}", N = wp.N, Eval = xi => wp.At(c * (xi[0] + xi[3])) }, wantKernels, false);
            if (h.GenericKernelStable) break;
        }
        var r = new SectorResult { Sector = s.Name, Dim = s.Dim, GenericKernel = h.GenericKernel, NonReal = h.NonRealRoots, StructureOk = wp.StructureOk && h.DegreeTwoCheck && h.GenericKernelStable, Raw = h, Scale = scale };
        r.StaticExtra = (s.Dim - Ex.Rank(wp.AtZeroFrequency)) - h.GenericKernel;
        foreach (var sh in h.Shells)
        {
            if (sh.Rational is { } rq && rq.IsZero) continue; // spurious W = 0 kernel of the rescaling; the true w = 0 kernel is StaticExtra
            // the aggregated shell of the linked analyser keeps the decimal locator only inside its label
            string approx = sh.Rational is null && sh.U.Contains("~ ") ? sh.U[(sh.U.LastIndexOf("~ ", StringComparison.Ordinal) + 2)..] : "";
            if (approx.Length > 0 && !(scale - Fr.One).IsZero)
                approx = (double.Parse(approx, System.Globalization.CultureInfo.InvariantCulture) * (double)scale.N / (double)scale.D).ToString("G6", System.Globalization.CultureInfo.InvariantCulture);
            var rec = new ShellRec { Sector = s.Name, W = sh.U, Rational = sh.Rational is { } rr ? rr * scale : null, Approx = approx, Mult = sh.Rational is null ? sh.AlgMult : sh.Physical };
            rec.Sign = sh.Kind == "spacelike" ? -1 : 1;
            if (sh.Rational is null)
            {
                rec.Pos = System.Math.Max(sh.JumpPos, 0); rec.Neg = System.Math.Max(-sh.JumpPos, 0);
                rec.Mixed = System.Math.Abs(sh.JumpPos) != sh.AlgMult;
            }
            else { rec.Pos = sh.Pos; rec.Neg = sh.Neg; rec.Jordan = sh.NonSemisimple; }
            rec.Verdict = rec.Sign < 0 ? "imaginary-frequency" : rec.Jordan > 0 ? "jordan" : rec.Mixed ? "mixed-or-jordan" : rec.Neg > 0 ? (rec.Pos > 0 ? "both-signs" : "wrong-sign") : "positive";
            r.Shells.Add(rec);
        }
        return r;
    }
}

public sealed class PointResult
{
    public Par P = null!;
    public string K = "";
    public List<SectorResult> Sectors = [];
    public int GaugeTotal;
    public bool Healthy;
    public string Failures = "";
    public int PositiveModes; // counting both reflection copies of helicity >= 1

    public static PointResult Evaluate(Par p, Fr k, List<(Sector S, int Copies)> sectors, Layout lay, int expectedGauge, bool checkStatic)
    {
        var pr = new PointResult { P = p, K = k.ToString() };
        var fails = new SortedSet<string>();
        foreach (var (s, copies) in sectors)
        {
            var r = Scan.Run(lay, p, s, k);
            pr.Sectors.Add(r);
            pr.GaugeTotal += copies * r.GenericKernel;
            if (!r.StructureOk) fails.Add("structure");
            if (r.NonReal > 0) fails.Add("non-real root");
            if (checkStatic && r.StaticExtra != 0) fails.Add("static kernel");
            foreach (var sh in r.Shells)
            {
                if (sh.Verdict != "positive") fails.Add(sh.Verdict);
                else pr.PositiveModes += copies * sh.Mult;
            }
        }
        if (pr.GaugeTotal != expectedGauge) fails.Add($"gauge kernel {pr.GaugeTotal} != {expectedGauge}");
        pr.Healthy = fails.Count == 0;
        pr.Failures = pr.Healthy ? "healthy" : string.Join("; ", fails);
        return pr;
    }

    public string ShellText() => string.Join(" | ", Sectors.Select(s => s.Sector + ": " + (s.Shells.Count == 0 ? "-" : string.Join(", ", s.Shells.OrderBy(x => x.Approx.Length > 0 ? 1 : 0).Select(x =>
        $"W={(x.Rational is { } q ? q.ToString() : "~" + x.Approx)} x{x.Mult} [{x.Verdict}]"))) + (s.NonReal > 0 ? $" nonreal:{s.NonReal}" : "") + (s.StaticExtra != 0 ? $" static:{s.StaticExtra}" : "")));
}

public static class Fit
{
    /// <summary>Rational function y = P(x)/Q(x) of the smallest degree (deg P, deg Q &lt;= d) through all points; null if none up to maxDeg.</summary>
    public static (Pol Num, Pol Den)? Rational(Fr[] xs, Fr[] ys, int maxDeg)
    {
        for (int d = 0; d <= maxDeg; d++)
        {
            int unknowns = 2 * (d + 1);
            if (xs.Length < unknowns + 2) return null;
            var rows = new List<Fr[]>();
            for (int i = 0; i < xs.Length; i++)
            {
                var row = new Fr[unknowns];
                Fr pw = Fr.One;
                for (int j = 0; j <= d; j++) { row[j] = pw; row[d + 1 + j] = -ys[i] * pw; pw *= xs[i]; }
                rows.Add(row);
            }
            var ns = Mx.NullSpace(rows, unknowns);
            if (ns.Count == 0) continue;
            // any null vector is a valid representation; reduce by the gcd
            var num = new Pol(ns[0].Take(d + 1)); var den = new Pol(ns[0].Skip(d + 1));
            if (den.IsZero) continue;
            var g = Pol.Gcd(num, den);
            num = Pol.DivRem(num, g).Q; den = Pol.DivRem(den, g).Q;
            Fr lead = den.C[0].IsZero ? den.Lead : den.C[0];
            num = (Fr.One / lead) * num; den = (Fr.One / lead) * den;
            return (num, den);
        }
        return null;
    }

    public static Fr Eval((Pol Num, Pol Den) f, Fr x) => f.Num.Eval(x) / f.Den.Eval(x);
    public static string Text((Pol Num, Pol Den) f, string v) => $"({f.Num.ToString().Replace("u", v)}) / ({f.Den.ToString().Replace("u", v)})";
}
