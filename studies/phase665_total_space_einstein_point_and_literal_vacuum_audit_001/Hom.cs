namespace P665;

/// <summary>aff(n) as (n+1)x(n+1) matrices [[M,b],[0,0]], base point (x = 0, g = eta), eta = diag(+1,-1,...,-1).
/// Basis: e_i (translations), S_ij (i&lt;j, eta-symmetric off-diagonal), D_k (traceless diagonal), I (identity),
/// then K_ij (so(eta), the isotropy algebra). m = span(e, S, D, I).</summary>
public sealed class Aff
{
    public readonly int n, Nm, Ng;
    public readonly int[] Eta;
    public readonly char[] Kind;
    public readonly (int i, int j)[] Idx;
    public readonly Q[][,] Basis;
    public readonly int[][] Diags;
    public readonly Q[,,] C; // [B_a, B_b] = C[a,b,k] B_k

    public Aff(int n)
    {
        this.n = n;
        Eta = Enumerable.Range(0, n).Select(i => i == 0 ? 1 : -1).ToArray();
        var kinds = new List<char>(); var idx = new List<(int, int)>(); var basis = new List<Q[,]>();
        for (int i = 0; i < n; i++) { var a = new Q[n + 1, n + 1]; a[i, n] = 1; basis.Add(a); kinds.Add('e'); idx.Add((i, -1)); }
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            { var a = new Q[n + 1, n + 1]; a[i, j] = 1; a[j, i] = Eta[i] * Eta[j]; basis.Add(a); kinds.Add('S'); idx.Add((i, j)); }
        var diags = new List<int[]>();
        for (int k = 1; k < n; k++) { var d = new int[n]; for (int i = 0; i < k; i++) d[i] = 1; d[k] = -k; diags.Add(d); }
        diags.Add(Enumerable.Repeat(1, n).ToArray());
        for (int k = 0; k < diags.Count; k++)
        { var a = new Q[n + 1, n + 1]; for (int i = 0; i < n; i++) a[i, i] = diags[k][i]; basis.Add(a); kinds.Add(k < n - 1 ? 'D' : 'I'); idx.Add((k, -1)); }
        Nm = basis.Count;
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            { var a = new Q[n + 1, n + 1]; a[i, j] = 1; a[j, i] = -Eta[i] * Eta[j]; basis.Add(a); kinds.Add('K'); idx.Add((i, j)); }
        Ng = basis.Count; Kind = kinds.ToArray(); Idx = idx.ToArray(); Basis = basis.ToArray(); Diags = diags.ToArray();
        C = new Q[Ng, Ng, Ng];
        for (int a = 0; a < Ng; a++)
            for (int b = 0; b < Ng; b++)
            {
                var d = Lin.Comm(Basis[a], Basis[b]);
                var c = Coords(d);
                // exact reconstruction check
                var rec = new Q[n + 1, n + 1];
                for (int k = 0; k < Ng; k++) if (!c[k].IsZero) for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) rec[i, j] += c[k] * Basis[k][i, j];
                if (!Lin.IsZero(Lin.Sub(rec, d))) throw new InvalidOperationException("basis decomposition failed");
                for (int k = 0; k < Ng; k++) C[a, b, k] = c[k];
            }
    }

    public Q[] Coords(Q[,] A)
    {
        var c = new List<Q>();
        for (int i = 0; i < n; i++) c.Add(A[i, n]);
        var half = Q.F(1, 2);
        Q S(int i, int j) => (A[i, j] + (Q)(Eta[i] * Eta[j]) * A[j, i]) * half;
        Q K(int i, int j) => (A[i, j] - (Q)(Eta[i] * Eta[j]) * A[j, i]) * half;
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) c.Add(S(i, j));
        foreach (var d in Diags)
        {
            Q s = Q.Zero; int nn = 0;
            for (int i = 0; i < n; i++) { s += (Q)d[i] * S(i, i); nn += d[i] * d[i]; }
            c.Add(s / nn);
        }
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) c.Add(K(i, j));
        return c.ToArray();
    }

    /// <summary>[h, m] inside m and [h, h] inside h (reductive decomposition).</summary>
    public bool Reductive()
    {
        for (int k = Nm; k < Ng; k++)
        {
            for (int b = 0; b < Nm; b++) for (int c = Nm; c < Ng; c++) if (!C[k, b, c].IsZero) return false;
            for (int b = Nm; b < Ng; b++) for (int c = 0; c < Nm; c++) if (!C[k, b, c].IsZero) return false;
        }
        return true;
    }
}

/// <summary>Nomizu / Koszul construction of the Levi-Civita connection and curvature of the invariant metric
///   &lt;e_i,e_j&gt; = h eta_ij,   &lt;S,S'&gt; = 4L( tr(SS') - lambda trS trS' )   on m,
/// diagonal in the basis above with  g(I) = 4 L n w,  w = 1 - n lambda.
///   Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y),  &lt;U(X,Y),Z&gt; = (1/2)(&lt;[Z,X]_m,Y&gt; + &lt;X,[Z,Y]_m&gt;)
///   R(X,Y) = [Lambda(X),Lambda(Y)] - Lambda([X,Y]_m) - ad([X,Y]_h)|_m,    Ric(Y,Z) = tr(X -> R(X,Y)Z).</summary>
public sealed class Hom<T> where T : struct, INum<T>
{
    public readonly Aff A;
    public readonly int Nm;
    public readonly T[] G;
    public readonly T[][,] Lam;   // Lam[a][c,b] = (Lambda(e_a) e_b)^c
    public readonly T[][,] Adh;   // Adh[k-Nm][c,b] = ([K_k, e_b])^c
    public readonly T[,][,] R;    // R[a,b][c,d] = (R(e_a,e_b) e_d)^c
    public readonly T[,] Ric;

    public Hom(Aff aff, T L, T w, T h)
    {
        A = aff; Nm = aff.Nm; int n = aff.n, Ng = aff.Ng;
        G = new T[Nm];
        for (int a = 0; a < Nm; a++)
        {
            G[a] = aff.Kind[a] switch
            {
                'e' => T.FromQ(aff.Eta[aff.Idx[a].i]) * h,
                'S' => T.FromQ(8 * aff.Eta[aff.Idx[a].i] * aff.Eta[aff.Idx[a].j]) * L,
                'D' => T.FromQ(4 * aff.Diags[aff.Idx[a].i].Sum(x => x * x)) * L,
                'I' => T.FromQ(4 * n) * L * w,
                _ => throw new InvalidOperationException(),
            };
        }
        var gi = G.Select(x => x.Inv()).ToArray();
        var C = aff.C; var half = T.FromQ(Q.F(1, 2));
        Lam = new T[Nm][,];
        for (int a = 0; a < Nm; a++)
        {
            Lam[a] = new T[Nm, Nm];
            for (int b = 0; b < Nm; b++)
                for (int c = 0; c < Nm; c++)
                {
                    T v = default;
                    if (!C[a, b, c].IsZero) v += half * T.FromQ(C[a, b, c]);
                    if (!C[c, a, b].IsZero) v += half * T.FromQ(C[c, a, b]) * G[b] * gi[c];
                    if (!C[c, b, a].IsZero) v += half * T.FromQ(C[c, b, a]) * G[a] * gi[c];
                    Lam[a][c, b] = v;
                }
        }
        Adh = new T[Ng - Nm][,];
        for (int k = Nm; k < Ng; k++)
        {
            Adh[k - Nm] = new T[Nm, Nm];
            for (int b = 0; b < Nm; b++) for (int c = 0; c < Nm; c++) Adh[k - Nm][c, b] = T.FromQ(C[k, b, c]);
        }
        R = new T[Nm, Nm][,];
        for (int a = 0; a < Nm; a++)
            for (int b = 0; b < Nm; b++)
            {
                var ab = Mul(Lam[a], Lam[b]); var ba = Mul(Lam[b], Lam[a]);
                var m = new T[Nm, Nm];
                for (int i = 0; i < Nm; i++) for (int j = 0; j < Nm; j++) m[i, j] = ab[i, j] - ba[i, j];
                for (int c = 0; c < Nm; c++)
                    if (!C[a, b, c].IsZero) { var f = T.FromQ(C[a, b, c]); for (int i = 0; i < Nm; i++) for (int j = 0; j < Nm; j++) if (!Lam[c][i, j].IsZero) m[i, j] -= f * Lam[c][i, j]; }
                for (int k = Nm; k < Ng; k++)
                    if (!C[a, b, k].IsZero) { var f = T.FromQ(C[a, b, k]); for (int i = 0; i < Nm; i++) for (int j = 0; j < Nm; j++) if (!Adh[k - Nm][i, j].IsZero) m[i, j] -= f * Adh[k - Nm][i, j]; }
                R[a, b] = m;
            }
        Ric = new T[Nm, Nm];
        for (int b = 0; b < Nm; b++)
            for (int c = 0; c < Nm; c++)
            {
                T s = default;
                for (int a = 0; a < Nm; a++) s += R[a, b][a, c];
                Ric[b, c] = s;
            }
    }

    public static T[,] Mul(T[,] a, T[,] b)
    {
        int n = a.GetLength(0);
        var m = new T[n, n];
        for (int i = 0; i < n; i++)
            for (int l = 0; l < n; l++)
            {
                var x = a[i, l];
                if (x.IsZero) continue;
                for (int j = 0; j < n; j++) if (!b[l, j].IsZero) m[i, j] += x * b[l, j];
            }
        return m;
    }

    /// <summary>g_i A[i,j] + g_j A[j,i] = 0 for all i, j.</summary>
    public bool InSo(T[,] a)
    {
        for (int i = 0; i < Nm; i++) for (int j = 0; j < Nm; j++) if (!(G[i] * a[i, j] + G[j] * a[j, i]).IsZero) return false;
        return true;
    }
    public bool LambdaInSo() => Lam.All(InSo);
    public bool CurvatureInSo() { for (int a = 0; a < Nm; a++) for (int b = 0; b < Nm; b++) if (!InSo(R[a, b])) return false; return true; }
    public bool FirstBianchi()
    {
        for (int a = 0; a < Nm; a++) for (int b = 0; b < Nm; b++) for (int c = 0; c < Nm; c++) for (int e = 0; e < Nm; e++)
                        if (!(R[a, b][e, c] + R[b, c][e, a] + R[c, a][e, b]).IsZero) return false;
        return true;
    }
    /// <summary>R_{cdab} = R_{abcd} with R_{cdab} = g_c R[a,b][c,d].</summary>
    public bool PairSymmetry()
    {
        for (int a = 0; a < Nm; a++) for (int b = 0; b < Nm; b++) for (int c = 0; c < Nm; c++) for (int d = 0; d < Nm; d++)
                        if (!(G[c] * R[a, b][c, d] - G[a] * R[c, d][a, b]).IsZero) return false;
        return true;
    }
    public bool TorsionFree()
    {
        // Lambda(X)Y - Lambda(Y)X = [X,Y]_m
        for (int a = 0; a < Nm; a++) for (int b = 0; b < Nm; b++) for (int c = 0; c < Nm; c++)
                    if (!(Lam[a][c, b] - Lam[b][c, a] - T.FromQ(A.C[a, b, c])).IsZero) return false;
        return true;
    }
    public bool RicciOffDiagonalZero()
    {
        for (int a = 0; a < Nm; a++) for (int b = 0; b < Nm; b++) if (a != b && !Ric[a, b].IsZero) return false;
        return true;
    }
}

/// <summary>Exact analysis of one rational member (lambda, L) of the n = 4 family.</summary>
public sealed class Member
{
    public readonly Hom<Q> H;
    public readonly int Nm;
    public readonly Q[] G;
    public readonly Q[,,,] R4;   // R4[a,b,c,d] = R[a,b][c,d]
    public Member(Hom<Q> h)
    {
        H = h; Nm = h.Nm; G = h.G;
        R4 = new Q[Nm, Nm, Nm, Nm];
        for (int a = 0; a < Nm; a++) for (int b = 0; b < Nm; b++) for (int c = 0; c < Nm; c++) for (int d = 0; d < Nm; d++) R4[a, b, c, d] = h.R[a, b][c, d];
    }

    public Q[] SoVec(Q[,] a)
    {
        var v = new Q[Nm * (Nm - 1) / 2]; int k = 0;
        for (int i = 0; i < Nm; i++) for (int j = i + 1; j < Nm; j++) v[k++] = G[i] * a[i, j];
        return v;
    }
    public long[] SoVecP(long[,] a, long[] gp)
    {
        var v = new long[Nm * (Nm - 1) / 2]; int k = 0;
        for (int i = 0; i < Nm; i++) for (int j = i + 1; j < Nm; j++) v[k++] = gp[i] * a[i, j] % ModP.P;
        return v;
    }

    /// <summary>(A.R)(a,b) = [A, R(a,b)] - R(Aa,b) - R(a,Ab); exact; A given as a list of nonzero entries A[p,q] = v.</summary>
    public Q[,,,] ActOnR(Q[,] A)
    {
        int N = Nm; var T = new Q[N, N, N, N];
        for (int p = 0; p < N; p++)
            for (int q = 0; q < N; q++)
            {
                var v = A[p, q];
                if (v.IsZero) continue;
                for (int a = 0; a < N; a++)
                    for (int b = 0; b < N; b++)
                        for (int d = 0; d < N; d++)
                        {
                            var r1 = R4[a, b, q, d]; if (!r1.IsZero) T[a, b, p, d] += v * r1;      // (A R)^p_d
                            var r2 = R4[a, b, d, p]; if (!r2.IsZero) T[a, b, d, q] -= v * r2;      // (R A)^d_q
                            var r3 = R4[p, a, b, d]; if (!r3.IsZero) T[q, a, b, d] -= v * r3;      // R(A e_q, .) with A e_q = v e_p
                            var r4 = R4[a, p, b, d]; if (!r4.IsZero) T[a, q, b, d] -= v * r4;
                        }
            }
        return T;
    }
    public static int CountNonzero(Q[,,,] t) { int c = 0; foreach (var x in t) if (!x.IsZero) c++; return c; }

    public long[] ActOnRP(List<(int p, int q, long v)> A, long[] R4p)
    {
        int N = Nm; long P = ModP.P; var T = new long[N * N * N * N];
        int Ix(int a, int b, int c, int d) => ((a * N + b) * N + c) * N + d;
        foreach (var (p, q, v) in A)
            for (int a = 0; a < N; a++)
                for (int b = 0; b < N; b++)
                    for (int d = 0; d < N; d++)
                    {
                        long r1 = R4p[Ix(a, b, q, d)]; if (r1 != 0) { int i = Ix(a, b, p, d); T[i] = (T[i] + v * r1) % P; }
                        long r2 = R4p[Ix(a, b, d, p)]; if (r2 != 0) { int i = Ix(a, b, d, q); T[i] = (T[i] + (P - v) * r2) % P; }
                        long r3 = R4p[Ix(p, a, b, d)]; if (r3 != 0) { int i = Ix(q, a, b, d); T[i] = (T[i] + (P - v) * r3) % P; }
                        long r4 = R4p[Ix(a, p, b, d)]; if (r4 != 0) { int i = Ix(a, q, b, d); T[i] = (T[i] + (P - v) * r4) % P; }
                    }
        return T;
    }

    /// <summary>Lie algebra generated by gens (closure under brackets with closeWith, default gens), mod p.</summary>
    public int LieClosureDimP(IReadOnlyList<Q[,]> gens, IReadOnlyList<Q[,]>? closeWith = null)
    {
        var gp = G.Select(ModP.Of).ToArray();
        var e = new ModP.Ech(); var queue = new Queue<long[,]>();
        var gensP = gens.Select(ModP.Of).ToList();
        var cw = new List<long[,]>();
        if (closeWith == null)
        {
            foreach (var a in gensP) if (e.Add(SoVecP(a, gp))) { queue.Enqueue(a); cw.Add(a); }
        }
        else
        {
            foreach (var a in gensP) if (e.Add(SoVecP(a, gp))) queue.Enqueue(a);
            cw = closeWith.Select(ModP.Of).ToList();
        }
        int full = Nm * (Nm - 1) / 2;
        while (queue.Count > 0 && e.Dim < full)
        {
            var a = queue.Dequeue();
            foreach (var b in cw)
            {
                var c = ModP.Comm(b, a);
                if (e.Add(SoVecP(c, gp))) queue.Enqueue(c);
            }
        }
        return e.Dim;
    }

    /// <summary>Exact Lie closure; returns the echelon and a list of independent elements. Aborts (null) above maxDim.</summary>
    public (Echelon E, List<Q[,]> Elems)? LieClosure(IReadOnlyList<Q[,]> gens, IReadOnlyList<Q[,]>? closeWith, int maxDim)
    {
        var e = new Echelon(); var elems = new List<Q[,]>(); var queue = new Queue<Q[,]>();
        foreach (var a in gens) if (e.Add(SoVec(a))) { elems.Add(a); queue.Enqueue(a); }
        var cw = closeWith ?? elems.ToList();
        while (queue.Count > 0)
        {
            var a = queue.Dequeue();
            foreach (var b in cw)
            {
                var c = Lin.Comm(b, a);
                if (e.Add(SoVec(c))) { elems.Add(c); queue.Enqueue(c); if (e.Dim > maxDim) return null; }
            }
        }
        return (e, elems);
    }

    /// <summary>Basis of so(m, g): A_(ij)[i,j] = 1/g_i, A_(ij)[j,i] = -1/g_j.</summary>
    public IEnumerable<(int i, int j, Q vij, Q vji)> SoBasis()
    {
        for (int i = 0; i < Nm; i++) for (int j = i + 1; j < Nm; j++) yield return (i, j, Q.One / G[i], -(Q.One / G[j]));
    }

    /// <summary>Rank mod p of so(m) -> tensors, A -> A.R. 91 - rank is an UPPER bound on the stabiliser dimension.</summary>
    public int StabiliserRankP()
    {
        int N = Nm; var R4p = new long[N * N * N * N]; int k = 0;
        foreach (var x in R4) R4p[k++] = ModP.Of(x);
        var e = new ModP.Ech();
        foreach (var (i, j, vij, vji) in SoBasis())
            e.Add(ActOnRP(new List<(int, int, long)> { (i, j, ModP.Of(vij)), (j, i, ModP.Of(vji)) }, R4p));
        return e.Dim;
    }
}
