// Phase683 - geometry of the total space at a point of the conformal slice, exact rational arithmetic.
// Frame of the kind used by the exploration (lib.py, class Geo): legs 0..3 horizontal, 4..12 traceless fibre, 13 fibre trace.
// The frame is orthogonal with a constant diagonal metric G (rational, not normalised in general, so that no square
// root is needed in any signature); for the round base an orthonormal rational frame is available and is used for
// the spinor part.
namespace Phase683;

public sealed class Geo
{
    public static readonly (int i, int j)[] Pairs = { (0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3) };
    public readonly int[] Eta4;
    public readonly int SL;
    public readonly Q LamF;
    public readonly Q[][,] X = new Q[10][,];   // fibre frame vectors as 4x4 matrices (legs 4..13)
    public readonly Q[] G = new Q[14];         // diagonal frame metric
    public readonly Q[,,] C = new Q[14, 14, 14];   // C[a,b,c] = <[a,b]_m, c>
    public readonly Q[,,] Om = new Q[14, 14, 14];  // Om[a,b,c] = <nabla_a b, c>
    public readonly Q[][,] Lam = new Q[14][,];     // (nabla_a e_b) = sum_c Lam[a][c,b] e_c
    /// <summary>+1: the recorded sign of the base-curvature bracket; -1: the negative control</summary>
    public int CurvatureBracketSign = +1;
    readonly Q[,]?[,] fibreBracket = new Q[14, 14][,];
    readonly bool[,] fibreBracketDone = new bool[14, 14];

    static Q[,] Z4() { var m = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m[i, j] = Q.Zero; return m; }
    public static Q[,] Mul4(Q[,] a, Q[,] b)
    {
        var m = Z4();
        for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) { if (a[i, k].IsZero) continue; for (int j = 0; j < 4; j++) m[i, j] += a[i, k] * b[k, j]; }
        return m;
    }
    static Q Tr(Q[,] a) => a[0, 0] + a[1, 1] + a[2, 2] + a[3, 3];
    public Q Ip(Q[,] a, Q[,] b) => (Q)(4 * SL) * (Tr(Mul4(a, b)) - LamF * Tr(a) * Tr(b));

    public Geo(int[] eta4, int sL, Q lam, bool orthonormalRoundFrame = false)
    {
        Eta4 = eta4; SL = sL; LamF = lam;
        if (orthonormalRoundFrame)
        {
            if (eta4.Any(e => e != 1) || sL != 1 || lam != Q.F(1, 2)) throw new InvalidOperationException("orthonormal rational frame: round base, L > 0, fibre parameter 1/2 only");
            Q q = Q.F(1, 4);
            (int, int, int, int)[] pp = { (0, 1, 2, 3), (0, 2, 1, 3), (0, 3, 1, 2) };
            int n = 0;
            foreach (var (a, b, c, d) in pp)
                foreach (int sg in new[] { 1, -1 })
                {
                    var m = Z4();
                    m[a, b] = q; m[b, a] = q; m[c, d] = q * sg; m[d, c] = q * sg;
                    X[n++] = m;
                }
            foreach (var pat in new[] { new[] { 1, 1, -1, -1 }, new[] { 1, -1, 1, -1 }, new[] { 1, -1, -1, 1 } })
            {
                var m = Z4();
                for (int i = 0; i < 4; i++) m[i, i] = q * pat[i];
                X[n++] = m;
            }
            var id = Z4();
            for (int i = 0; i < 4; i++) id[i, i] = q;
            X[n++] = id;
        }
        else
        {
            int n = 0;
            foreach (var (i, j) in Pairs)
            {
                var m = Z4();
                m[i, j] = Q.One; m[j, i] = (Q)(eta4[i] * eta4[j]);
                X[n++] = m;
            }
            foreach (var pat in new[] { new[] { 1, -1, 0, 0 }, new[] { 1, 1, -2, 0 }, new[] { 1, 1, 1, -3 } })
            {
                var m = Z4();
                for (int i = 0; i < 4; i++) m[i, i] = (Q)pat[i];
                X[n++] = m;
            }
            var id = Z4();
            for (int i = 0; i < 4; i++) id[i, i] = Q.One;
            X[n++] = id;
        }
        for (int i = 0; i < 4; i++) G[i] = (Q)eta4[i];
        for (int m = 0; m < 10; m++)
        {
            G[4 + m] = Ip(X[m], X[m]);
            if (G[4 + m].IsZero) throw new InvalidOperationException("degenerate fibre frame vector");
            for (int n = 0; n < m; n++) if (!Ip(X[m], X[n]).IsZero) throw new InvalidOperationException("fibre frame not orthogonal");
        }
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++) C[a, b, c] = Q.Zero;
        // [X_n, e_i] = sum_k X_n[k,i] e_k  (the fibre generators act on the horizontal legs as matrices)
        for (int n = 0; n < 10; n++)
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 4; k++)
                {
                    Q v = X[n][k, i] * G[k];
                    C[4 + n, i, k] += v;
                    C[i, 4 + n, k] -= v;
                }
        // Koszul formula for a frame with constant metric coefficients
        Q half = Q.F(1, 2);
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++)
            Om[a, b, c] = half * (C[a, b, c] - C[b, c, a] + C[c, a, b]);
        for (int a = 0; a < 14; a++)
        {
            Lam[a] = new Q[14, 14];
            for (int c = 0; c < 14; c++) for (int b = 0; b < 14; b++) Lam[a][c, b] = Om[a, b, c] / G[c];
        }
    }

    public int[] FrameSigns() => G.Select(g => g.Sign).ToArray();

    public bool MetricCompatible()
    {
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++)
            if (!(Om[a, b, c] + Om[a, c, b]).IsZero) return false;
        return true;
    }
    public bool TorsionFree()
    {
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++)
            if (Om[a, b, c] - Om[b, a, c] != C[a, b, c]) return false;
        return true;
    }

    /// <summary>action of a 4x4 matrix Z of the isotropy algebra on the 14 frame legs</summary>
    public Q[,] KAction(Q[,] z4)
    {
        var z = new Q[14, 14];
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) z[a, b] = Q.Zero;
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) z[i, j] = z4[i, j];
        for (int n = 0; n < 10; n++)
        {
            var zx = Mul4(z4, X[n]); var xz = Mul4(X[n], z4);
            var m = Z4();
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m[i, j] = zx[i, j] - xz[i, j];
            for (int k = 0; k < 10; k++) z[4 + k, 4 + n] = Ip(m, X[k]) / G[4 + k];
        }
        return z;
    }

    /// <summary>isotropy part of [a,b] as a 14x14 action matrix; ks = K/s on the slice</summary>
    public Q[,]? BracketK(int a, int b, Q ks)
    {
        if (a >= 4 && b >= 4)
        {
            if (fibreBracketDone[a, b]) return fibreBracket[a, b];
            var ab = Mul4(X[a - 4], X[b - 4]); var ba = Mul4(X[b - 4], X[a - 4]);
            var z = Z4(); bool any = false;
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { z[i, j] = ab[i, j] - ba[i, j]; any |= !z[i, j].IsZero; }
            fibreBracket[a, b] = any ? KAction(z) : null;
            fibreBracketDone[a, b] = true;
            return fibreBracket[a, b];
        }
        if (a < 4 && b < 4 && a != b && !ks.IsZero)
        {
            // Z_ab e_k = -K (g_bk e_a - g_ak e_b)
            var z = Z4();
            Q k = ks * CurvatureBracketSign;
            z[a, b] = -k * G[b];
            z[b, a] = k * G[a];
            return KAction(z);
        }
        return null;
    }

    static Q[,] Mul14(Q[,] a, Q[,] b)
    {
        var m = new Q[14, 14];
        for (int i = 0; i < 14; i++) for (int j = 0; j < 14; j++) m[i, j] = Q.Zero;
        for (int i = 0; i < 14; i++)
            for (int k = 0; k < 14; k++)
            {
                if (a[i, k].IsZero) continue;
                for (int j = 0; j < 14; j++) if (!b[k, j].IsZero) m[i, j] += a[i, k] * b[k, j];
            }
        return m;
    }

    /// <summary>curvature operator of the slice-frozen bracket formula: M[a,b] with (R(a,b) c)^d = M[a,b][d,c]</summary>
    public Q[,][,] CurvatureOperators(Q ks)
    {
        var res = new Q[14, 14][,];
        for (int a = 0; a < 14; a++)
            for (int b = 0; b < 14; b++)
            {
                var ab = Mul14(Lam[a], Lam[b]); var ba = Mul14(Lam[b], Lam[a]);
                var m = new Q[14, 14];
                for (int i = 0; i < 14; i++) for (int j = 0; j < 14; j++) m[i, j] = ab[i, j] - ba[i, j];
                for (int c = 0; c < 14; c++)
                {
                    Q coef = C[a, b, c] / G[c];
                    if (coef.IsZero) continue;
                    for (int i = 0; i < 14; i++) for (int j = 0; j < 14; j++) if (!Lam[c][i, j].IsZero) m[i, j] -= coef * Lam[c][i, j];
                }
                var bk = BracketK(a, b, ks);
                if (bk != null) for (int i = 0; i < 14; i++) for (int j = 0; j < 14; j++) m[i, j] -= bk[i, j];
                res[a, b] = m;
            }
        return res;
    }

    /// <summary>Ric[b,c] = sum_a (R(a,b) c)^a</summary>
    public static Q[,] Ricci(Q[,][,] rm)
    {
        var ric = new Q[14, 14];
        for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++)
        {
            Q s = Q.Zero;
            for (int a = 0; a < 14; a++) s += rm[a, b][a, c];
            ric[b, c] = s;
        }
        return ric;
    }

    /// <summary>true when the first Bianchi identity holds for the operators (lowered with the frame metric)</summary>
    public bool FirstBianchi(Q[,][,] rm)
    {
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++) for (int d = 0; d < 14; d++)
        {
            Q s = (rm[a, b][d, c] + rm[b, c][d, a] + rm[c, a][d, b]) * G[d];
            if (!s.IsZero) return false;
        }
        return true;
    }

    /// <summary>divergence of leg 13 for a frame in which leg 13 has unit norm</summary>
    public Q DivTraceLeg()
    {
        Q s = Q.Zero;
        for (int a = 0; a < 14; a++) s += Om[a, 13, a] / G[a];
        return s;
    }
}
