namespace P665;

public sealed class MemberResult
{
    public Q Lam, L;
    public (int Pos, int Neg) Sig, FibreSig;
    public Dictionary<string, string> RicRatio = new();
    public bool Einstein, XmTangentNormal, IsotropyStabilises;
    public int NablaNonzero, DimSpanR, DimLieX, DimLieR, DimHol, StabUpper;
    public bool ClosuresExact;          // true when the small closures were recomputed over the rationals
    // only at the locally symmetric member:
    public bool HasSmall;
    public int DimSum, DimHolPlusIsotropy, CommutantUpper;
    public bool HolStabilises, HolClosed, SpanREqualsHol;
    public (int Pos, int Neg, int Zero) Killing, TraceForm;
}

public static class Analysis
{
    public static MemberResult Run(Aff aff, Q lam, Q L)
    {
        int n = aff.n;
        var h = new Hom<Q>(aff, L, Q.One - (Q)n * lam, Q.One);
        var m = new Member(h);
        int Nm = m.Nm; int full = Nm * (Nm - 1) / 2;
        var r = new MemberResult { Lam = lam, L = L };
        r.Sig = (h.G.Count(x => x.Sign > 0), h.G.Count(x => x.Sign < 0));
        r.FibreSig = (Enumerable.Range(0, Nm).Count(a => aff.Kind[a] != 'e' && h.G[a].Sign > 0), Enumerable.Range(0, Nm).Count(a => aff.Kind[a] != 'e' && h.G[a].Sign < 0));
        var ratios = new Dictionary<char, HashSet<Q>>();
        for (int a = 0; a < Nm; a++) { if (!ratios.TryGetValue(aff.Kind[a], out var s)) ratios[aff.Kind[a]] = s = new HashSet<Q>(); s.Add(h.Ric[a, a] / h.G[a]); }
        foreach (var (k, v) in ratios) r.RicRatio[k.ToString()] = string.Join(",", v);
        r.Einstein = h.RicciOffDiagonalZero() && ratios.Values.SelectMany(x => x).Distinct().Count() == 1;

        // D: the four tangent-normal connection matrices
        var X = Enumerable.Range(0, n).Select(i => h.Lam[i]).ToList();
        r.XmTangentNormal = true;
        foreach (var x in X) for (int i = 0; i < Nm; i++) for (int j = 0; j < Nm; j++) if ((i < n) == (j < n) && !x[i, j].IsZero) r.XmTangentNormal = false;

        // nabla R = Lambda(Z).R, exact
        int nz = 0;
        for (int z = 0; z < Nm; z++) nz += Member.CountNonzero(m.ActOnR(h.Lam[z]));
        r.NablaNonzero = nz;

        // curvature operators
        var rops = new List<Q[,]>();
        for (int a = 0; a < Nm; a++) for (int b = a + 1; b < Nm; b++) rops.Add(h.R[a, b]);
        var e0 = new Echelon(); var rbasis = new List<Q[,]>();
        foreach (var a in rops) if (e0.Add(m.SoVec(a))) rbasis.Add(a);
        r.DimSpanR = e0.Dim;

        var lamAll = Enumerable.Range(0, Nm).Select(z => h.Lam[z]).ToList();
        r.DimLieX = m.LieClosureDimP(X);
        r.DimLieR = m.LieClosureDimP(rbasis);
        r.DimHol = m.LieClosureDimP(rbasis, rbasis.Concat(lamAll).ToList());
        r.StabUpper = full - m.StabiliserRankP();
        r.IsotropyStabilises = h.Adh.All(k => Member.CountNonzero(m.ActOnR(k)) == 0);

        if (r.DimLieX < full || r.DimLieR < full || r.DimHol < full)
        {
            // small algebras: redo over the rationals (exact dimensions), then the invariants
            var cx = m.LieClosure(X, null, 40); var cr = m.LieClosure(rbasis, null, 40); var ch = m.LieClosure(rbasis, rbasis.Concat(lamAll).ToList(), 40);
            if (cx != null && cr != null && ch != null)
            {
                r.ClosuresExact = true; r.HasSmall = true;
                r.DimLieX = cx.Value.E.Dim; r.DimLieR = cr.Value.E.Dim; r.DimHol = ch.Value.E.Dim;
                var es = new Echelon();
                foreach (var a in cx.Value.Elems) es.Add(m.SoVec(a));
                foreach (var a in ch.Value.Elems) es.Add(m.SoVec(a));
                r.DimSum = es.Dim;
                var ei = new Echelon();
                foreach (var a in ch.Value.Elems) ei.Add(m.SoVec(a));
                foreach (var k in h.Adh) ei.Add(m.SoVec(k));
                r.DimHolPlusIsotropy = ei.Dim;
                r.SpanREqualsHol = ch.Value.Elems.All(a => e0.Contains(m.SoVec(a))) && e0.Dim == ch.Value.E.Dim;
                var basis = ch.Value.Elems; int nb = basis.Count;
                r.HolStabilises = basis.All(a => Member.CountNonzero(m.ActOnR(a)) == 0);
                var vecs = basis.Select(m.SoVec).ToList();
                var f = new Q[nb, nb][]; bool closed = true;
                for (int i = 0; i < nb && closed; i++) for (int j = 0; j < nb; j++)
                    {
                        var c = Lin.Coordinates(vecs, m.SoVec(Lin.Comm(basis[i], basis[j])));
                        if (c == null) { closed = false; break; }
                        f[i, j] = c;
                    }
                r.HolClosed = closed;
                if (closed)
                {
                    var ad = new Q[nb][,];
                    for (int i = 0; i < nb; i++) { ad[i] = new Q[nb, nb]; for (int j = 0; j < nb; j++) for (int k = 0; k < nb; k++) ad[i][k, j] = f[i, j][k]; }
                    var kf = new Q[nb, nb]; var tf = new Q[nb, nb];
                    for (int i = 0; i < nb; i++) for (int j = 0; j < nb; j++) { kf[i, j] = Lin.Tr(Lin.Mul(ad[i], ad[j])); tf[i, j] = Lin.Tr(Lin.Mul(basis[i], basis[j])); }
                    r.Killing = Lin.Inertia(kf); r.TraceForm = Lin.Inertia(tf);
                }
                // commutant in gl(Nm): rank mod p of X -> A X - X A, stacked over the basis
                var ech = new ModP.Ech();
                foreach (var a in basis)
                {
                    var ap = ModP.Of(a);
                    for (int i = 0; i < Nm; i++) for (int j = 0; j < Nm; j++)
                        {
                            var row = new long[Nm * Nm];
                            for (int k = 0; k < Nm; k++)
                            {
                                row[k * Nm + j] = (row[k * Nm + j] + ap[i, k]) % ModP.P;
                                row[i * Nm + k] = (row[i * Nm + k] + ModP.P - ap[k, j]) % ModP.P;
                            }
                            ech.Add(row);
                        }
                }
                r.CommutantUpper = Nm * Nm - ech.Dim;
            }
        }
        return r;
    }
}
