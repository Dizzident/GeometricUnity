// Phase677 - the operator family: the 16 two-sided multiplications, the four gauge-perpendicular operators, and the exact
// conversion of the 20 raw operators of the linked phase632 tables into coefficient tensors.
using P666;

namespace P677;

public sealed class Family
{
    public readonly Ca Ca; public readonly int N;
    public readonly string[] ENames; public readonly Dictionary<long, Gq>[] Elem;
    public readonly Dictionary<long, Gq> L, R, Lp, Rp, E3A, E3C, OE3A, OE3C;

    public Family(Ca ca)
    {
        Ca = ca; N = ca.N; int n = N;
        var names = new List<string>(); var vecs = new List<Dictionary<long, Gq>>();
        foreach (var (pn, pb) in new[] { ("1", Ca.Id), ("Om", ca.Om) })
        {
            var cl = new Dictionary<long, Gq>(); var cr = new Dictionary<long, Gq>(); var ll = new Dictionary<long, Gq>(); var rr = new Dictionary<long, Gq>();
            for (int j = 0; j < n; j++)
            {
                for (int a = 0; a < n; a++)
                {
                    Tv.Term(cl, j, a, j, ca.Mul(pb, ca.Gu(a)), Ca.Id, Gq.One);          // P g^a F_aj
                    Tv.Term(cr, j, a, j, Ca.Id, ca.Mul(pb, ca.Gu(a)), Gq.One);          // F_aj P g^a
                    for (int b = a + 1; b < n; b++)
                    {
                        Tv.Term(ll, j, a, b, ca.Prod(pb, ca.G(j), ca.Gu(a), ca.Gu(b)), Ca.Id, Gq.One);   // P g_j g^a g^b F_ab
                        Tv.Term(rr, j, a, b, Ca.Id, ca.Prod(ca.Gu(a), ca.Gu(b), ca.G(j), pb), Gq.One);   // F_ab g^a g^b g_j P
                    }
                }
            }
            names.Add($"c_left[{pn}]"); vecs.Add(cl); names.Add($"c_right[{pn}]"); vecs.Add(cr);
            names.Add($"LL[{pn}]"); vecs.Add(ll); names.Add($"RR[{pn}]"); vecs.Add(rr);
            foreach (var (qn, qb) in new[] { ("1", Ca.Id), ("Om", ca.Om) })
            {
                var lr = new Dictionary<long, Gq>(); var rl = new Dictionary<long, Gq>();
                for (int j = 0; j < n; j++)
                    for (int a = 0; a < n; a++)
                        for (int b = a + 1; b < n; b++)
                        {
                            Tv.Term(lr, j, a, b, ca.Mul(pb, ca.G(j)), ca.Prod(qb, ca.Gu(a), ca.Gu(b)), Gq.One);   // P g_j F_ab Q g^a g^b
                            Tv.Term(rl, j, a, b, ca.Prod(qb, ca.Gu(a), ca.Gu(b)), ca.Mul(pb, ca.G(j)), Gq.One);   // Q g^a g^b F_ab P g_j
                        }
                names.Add($"LR[{pn};{qn}]"); vecs.Add(lr); names.Add($"RL[{pn};{qn}]"); vecs.Add(rl);
            }
        }
        ENames = names.ToArray(); Elem = vecs.ToArray();
        L = Mk(true, Ca.Id); R = Mk(false, Ca.Id); Lp = Mk(true, ca.Om); Rp = Mk(false, ca.Om);
        E3A = Tv.Comb((-1, L), (-1, R)); E3C = Tv.Comb((Gq.I, L), (-Gq.I, R));
        OE3A = Tv.Comb((-1, Lp), (-1, Rp)); OE3C = Tv.Comb((Gq.I, Lp), (-Gq.I, Rp));
    }

    /// <summary>L: g_j g^a g^b F_ab; R: F_ab g_j g^a g^b; with P = Om in front of the triple for the primed ones; j, a, b distinct.</summary>
    private Dictionary<long, Gq> Mk(bool left, SB p)
    {
        var t = new Dictionary<long, Gq>();
        for (int j = 0; j < N; j++)
            for (int a = 0; a < N; a++)
                for (int b = a + 1; b < N; b++)
                {
                    if (j == a || j == b) continue;
                    if (Mut.Level == 1 && left && p.B == 0 && j == 0 && a == 1 && b == 2) continue;      // negative control: one term of L dropped
                    var tri = Ca.Mul(p, Ca.Tri(j, a, b));
                    if (left) Tv.Term(t, j, a, b, tri, Ca.Id, Gq.One); else Tv.Term(t, j, a, b, Ca.Id, tri, Gq.One);
                }
        return t;
    }

    public Dictionary<long, Gq>[] Named => [L, R, Lp, Rp];
    public static readonly string[] NamedNames = ["L", "R", "L'", "R'"];

    /// <summary>
    /// The 20 raw operators of the linked phase632 tables as coefficient tensors. For each (operator, pair, component) the
    /// two-sided template is fixed by the printed bracket shape (C(X,Y) = XY - YX, A(X,Y) = i(XY + YX)); one scalar is
    /// calibrated at the first basis input where the template is non-zero, and the result is then compared with the
    /// table on EVERY basis input. Table values are twice the true ones on the real basis f_J = phase e_J.
    /// </summary>
    public static (Dictionary<long, Gq>[] Raw, string[] Names, long Mismatch, long Inputs, bool RealFlag, long Scalars, SortedSet<string> ScalarValues) ConvertRaw(Ca ca)
    {
        var geo = new Phase632.Geo(ca.P, ca.N - ca.P); var ops = new Phase632.Ops(geo);
        int n = ca.N, dim = 1 << n, nops = Phase632.Ops.NOps;
        var local = new List<(int Op, long Key, Gq C)>[geo.NPairs];
        long mismatch = 0, inputs = 0, scalars = 0; var vals = new SortedSet<string>();
        Parallel.For(0, geo.NPairs, Report.PO, pair =>
        {
            var list = new List<(int, long, Gq)>(); long mm = 0, cnt = 0, sc = 0; var lv = new HashSet<string>();
            int a = geo.PairA[pair], b = geo.PairB[pair];
            var terms = new (int I, int K, int Re, int Im)[4];
            for (int op = 0; op < nops; op++)
                for (int j = 0; j < n; j++)
                {
                    int nt = 0, tb = 0;
                    if (op < 4)
                    {
                        int t = j == b ? a : j == a ? b : -1;
                        if (t >= 0)
                        {
                            int y = ops.VecBlade[op >> 1][t]; tb = y;
                            if ((op & 1) == 0) { terms[0] = (y, 0, 1, 0); terms[1] = (0, y, -1, 0); } else { terms[0] = (y, 0, 0, 1); terms[1] = (0, y, 0, 1); }
                            nt = 2;
                        }
                    }
                    else
                    {
                        int oi = (op - 4) >> 2, ki = (op - 4) & 3;
                        int y1 = ops.VecBlade[oi >> 1][j], y2 = ops.BivBlade[ki >> 1][pair]; tb = y1 ^ y2;
                        // inner bracket of Y2 with X: a1 Y2 X + a2 X Y2; outer bracket of Y1 with Z: b1 Y1 Z + b2 Z Y1
                        (int Re, int Im) a1 = (ki & 1) == 0 ? (1, 0) : (0, 1), a2 = (ki & 1) == 0 ? (-1, 0) : (0, 1);
                        (int Re, int Im) b1 = (oi & 1) == 0 ? (1, 0) : (0, 1), b2 = (oi & 1) == 0 ? (-1, 0) : (0, 1);
                        static (int, int) Mu((int Re, int Im) x, (int Re, int Im) y, int s) => (s * (x.Re * y.Re - x.Im * y.Im), s * (x.Re * y.Im + x.Im * y.Re));
                        var (r0, i0) = Mu(b1, a1, ca.Sgn(y1, y2)); terms[0] = (y1 ^ y2, 0, r0, i0);
                        var (r1, i1) = Mu(b1, a2, 1); terms[1] = (y1, y2, r1, i1);
                        var (r2, i2) = Mu(b2, a1, 1); terms[2] = (y2, y1, r2, i2);
                        var (r3, i3) = Mu(b2, a2, ca.Sgn(y2, y1)); terms[3] = (0, y1 ^ y2, r3, i3);
                        nt = 4;
                    }
                    bool cal = false; long nr = 0, ni = 0, dr = 0, di = 0;
                    for (int jm = 0; jm < dim; jm++)
                    {
                        cnt++;
                        int v2 = ops.Comp2(op, pair, jm, j, out int ob);
                        if (Mut.Level == 2 && op == 7 && pair == 0 && j == 5 && jm == 1234) v2 += 2;      // negative control: one table value misread
                        long tr = 0, ti = 0;
                        if (v2 != 0)
                        {
                            if (nt == 0 || ob != (jm ^ tb)) { mm++; continue; }
                            bool pi = Phase632.Geo.PhaseIsI(Ca.Deg(jm)), po = Phase632.Geo.PhaseIsI(Ca.Deg(ob));
                            if (po && !pi) ti = v2; else if (!po && pi) ti = -v2; else tr = v2;
                        }
                        long mr = 0, mi = 0;
                        for (int t = 0; t < nt; t++) { int s = ca.Sgn(terms[t].I, jm) * ca.Sgn(terms[t].I ^ jm, terms[t].K); mr += s * terms[t].Re; mi += s * terms[t].Im; }
                        if (!cal)
                        {
                            if (mr != 0 || mi != 0) { cal = true; nr = tr; ni = ti; dr = mr; di = mi; }
                            else if (tr != 0 || ti != 0) mm++;
                            continue;
                        }
                        if (tr * dr - ti * di != nr * mr - ni * mi || tr * di + ti * dr != nr * mi + ni * mr) mm++;
                    }
                    if (cal && (nr != 0 || ni != 0))
                    {
                        Gq s = new Gq(nr, ni, 2) / new Gq(dr, di); sc++; lv.Add(s.ToString());
                        for (int t = 0; t < nt; t++) list.Add((op, Tv.Key(j, a, b, terms[t].I, terms[t].K), s * new Gq(terms[t].Re, terms[t].Im)));
                    }
                }
            local[pair] = list;
            Interlocked.Add(ref mismatch, mm); Interlocked.Add(ref inputs, cnt); Interlocked.Add(ref scalars, sc);
            lock (vals) foreach (var s in lv) vals.Add(s);
        });
        var raw = Enumerable.Range(0, nops).Select(_ => new Dictionary<long, Gq>()).ToArray();
        foreach (var list in local) foreach (var (op, key, c) in list) Tv.Add(raw[op], key, c);
        return (raw, Enumerable.Range(0, nops).Select(Phase632.Ops.OpName).ToArray(), mismatch, inputs, ops.RealFormPreserved, scalars, vals);
    }
}
