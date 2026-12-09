using System.Numerics;
using Phase633;
using Phase639;

namespace Phase640;

/// <summary>
/// so(p,q) with eta = diag(+^p, -^q), basis X_ij = E_ij eta, base-point involution sigma0 = eta (as an element of
/// O(p,q)); coset points are involutions sigma = g sigma0 g^-1; dressed forms:
///   vector   M(phi)        = eta sigma                 (= g^-T g^-1)
///   adjoint  M_ad(X,Y)     = -tr(X sigma Y sigma)
///   spinor   M_S(phi)      = B_S Theta_phi,  Theta_phi = phase * Clifford image of the volume form of the negative plane.
/// </summary>
public sealed class CosetModel
{
    public readonly int P, Qn, N, DimG;
    public readonly int[] Eta;
    public readonly Fr[,] EtaM;
    public readonly List<Fr[,]> Basis = [];
    public readonly List<(int I, int J)> Labels = [];
    public readonly bool[] Compact;
    public readonly int[] CompactIdx, NonCompactIdx;
    public readonly List<Fr[,]> Ad = [];
    public readonly Fr[,] GramAd0;      // -tr(X sigma0 Y sigma0): positive
    public readonly Fr[,] GramInv;      // -tr(X Y): the invariant form
    public readonly Dictionary<int, Fr> Omega0;
    public readonly string Tag;

    // spinor data (even N, even q)
    public readonly bool HasSpinor;
    public readonly Spinor? Sp;
    public readonly CM[] Gam = [];
    public readonly int[] PlusIdx = [];
    public readonly CM? BS;              // invariant Hermitian form on the full spinor space (Hermitian, squares to 1)
    public readonly bool PhaseIsI;
    private readonly Dictionary<int, CM> _gammaProducts = [];

    public CosetModel(int p, int q)
    {
        P = p; Qn = q; N = p + q; Tag = $"so({p},{q})";
        Eta = Enumerable.Range(0, N).Select(i => i < p ? 1 : -1).ToArray();
        EtaM = Mx.Diag(Eta);
        for (int i = 0; i < N; i++)
            for (int j = i + 1; j < N; j++) { Basis.Add(Mx.Mul(Mx.E(N, i, j), EtaM)); Labels.Add((i, j)); }
        DimG = Basis.Count;
        Compact = Labels.Select(l => Eta[l.I] == Eta[l.J]).ToArray();
        CompactIdx = Enumerable.Range(0, DimG).Where(a => Compact[a]).ToArray();
        NonCompactIdx = Enumerable.Range(0, DimG).Where(a => !Compact[a]).ToArray();
        foreach (var x in Basis)
        {
            var ad = Mx.Zero(DimG);
            for (int b = 0; b < DimG; b++)
            {
                var c = CoordsOf(Mx.Comm(x, Basis[b]));
                for (int a = 0; a < DimG; a++) ad[a, b] = c[a];
            }
            Ad.Add(ad);
        }
        GramAd0 = AdjointForm(EtaM);
        GramInv = Mx.Zero(DimG);
        for (int a = 0; a < DimG; a++)
            for (int b = 0; b < DimG; b++) GramInv[a, b] = -Lx.TrMul(Basis[a], Basis[b]);
        Omega0 = Ext.Wedge(Enumerable.Range(p, q).Select(UnitVector));

        HasSpinor = N % 2 == 0 && q % 2 == 0;
        if (HasSpinor)
        {
            Sp = new Spinor(Eta);
            Gam = Sp.Gamma.Select(CM.FromGi).ToArray();
            PlusIdx = Enumerable.Range(0, Sp.Dim).Where(s => Sp.Chirality(s) == 1).ToArray();
            var a = GammaProduct(((1 << q) - 1) << p);
            if (a.IsHermitian()) { BS = a; PhaseIsI = false; }
            else { BS = a.Scale(Fr.Zero, Fr.One); PhaseIsI = true; }
            if (!BS.IsHermitian()) throw new InvalidOperationException("no Hermitian phase for the invariant spinor form");
        }
    }

    public Fr[] UnitVector(int k)
    {
        var v = new Fr[N];
        for (int i = 0; i < N; i++) v[i] = i == k ? Fr.One : Fr.Zero;
        return v;
    }

    /// <summary>Coordinates in the basis X_ij: c_ij = (Y eta)[i,j].</summary>
    public Fr[] CoordsOf(Fr[,] y)
    {
        var ye = Mx.Mul(y, EtaM);
        var c = new Fr[DimG];
        for (int a = 0; a < DimG; a++) c[a] = ye[Labels[a].I, Labels[a].J];
        return c;
    }

    public bool InAlgebra(Fr[,] y) => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(y), EtaM), Mx.Mul(EtaM, y)));
    public bool InGroup(Fr[,] g) => Mx.Eq(Q.Mul3(Mx.T(g), EtaM, g), EtaM);

    public Fr[,] AdjointForm(Fr[,] sigma)
    {
        var xs = Basis.Select(x => Mx.Mul(x, sigma)).ToArray();
        var gram = Mx.Zero(DimG);
        for (int a = 0; a < DimG; a++)
            for (int b = a; b < DimG; b++) { var v = -Lx.TrMul(xs[a], xs[b]); gram[a, b] = v; gram[b, a] = v; }
        return gram;
    }

    public Fr[,] AdOfGroup(Fr[,] g)
    {
        var gi = Lx.Inverse(g);
        var m = Mx.Zero(DimG);
        for (int b = 0; b < DimG; b++)
        {
            var c = CoordsOf(Q.Mul3(g, Basis[b], gi));
            for (int a = 0; a < DimG; a++) m[a, b] = c[a];
        }
        return m;
    }

    public Fr[,] RandomAlgebra(Rng rng, int range, int den, bool nonCompactOnly = false)
    {
        var c = new Fr[DimG];
        for (int a = 0; a < DimG; a++)
            c[a] = nonCompactOnly && Compact[a] ? Fr.Zero : Q.F(rng.Next(-range, range), den);
        return Mx.Combo(Basis, c);
    }

    public Dictionary<int, Fr> OmegaAt(Fr[,] g) =>
        Ext.Wedge(Enumerable.Range(P, Qn).Select(k => Lx.MulVec(g, UnitVector(k))));

    /// <summary>Involution on the vector as a quadratic polynomial in the volume form of the negative plane.</summary>
    public Fr[,] SigmaFromForm(Dictionary<int, Fr> omega)
    {
        var t = Ext.Contraction(omega, Eta);
        var sign = Qn % 2 == 0 ? Q.F(-2) : Q.F(2);
        return Mx.Add(Mx.Id(N), Mx.Scale(sign, t));
    }

    public CM GammaProduct(int mask)
    {
        if (_gammaProducts.TryGetValue(mask, out var m)) return m;
        m = CM.Id(Gam[0].N);
        for (int k = 0; k < N; k++) if ((mask & (1 << k)) != 0) m = m.Mul(Gam[k]);
        _gammaProducts[mask] = m;
        return m;
    }

    /// <summary>Clifford image sum_I omega_I gamma_I (orthogonal basis, increasing multi-indices).</summary>
    public CM Clifford(Dictionary<int, Fr> form)
    {
        var r = new CM(Gam[0].N);
        foreach (var (mask, c) in form) r = r.Add(GammaProduct(mask).Scale(c));
        return r;
    }

    /// <summary>Theta_phi = phase * c(omega_phi): the spin lift of the involution, linear in the form.</summary>
    public CM ThetaFromForm(Dictionary<int, Fr> omega)
    {
        var c = Clifford(omega);
        return PhaseIsI ? c.Scale(Fr.Zero, Fr.One) : c;
    }

    /// <summary>Dressed Hermitian form on the full spinor space, from the form alone.</summary>
    public CM SpinorFormFromForm(Dictionary<int, Fr> omega) => BS!.Mul(ThetaFromForm(omega));

    /// <summary>rho(X) on the full spinor space: (1/4) sum (X eta)_ij gamma_i gamma_j.</summary>
    public CM Rho(Fr[,] x)
    {
        var xe = Mx.Mul(x, EtaM);
        var r = new CM(Gam[0].N);
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
                if (i != j && !xe[i, j].IsZero) r = r.Add(GammaProduct2(i, j).Scale(xe[i, j] * Q.F(1, 4)));
        return r;
    }

    private readonly Dictionary<(int, int), CM> _pair = [];
    private CM GammaProduct2(int i, int j)
    {
        if (_pair.TryGetValue((i, j), out var m)) return m;
        m = Gam[i].Mul(Gam[j]);
        _pair[(i, j)] = m;
        return m;
    }

    /// <summary>Spin-group element c + s gamma_i gamma_j, with c^2 + eta_i eta_j s^2 = 1, and its inverse.</summary>
    public (CM S, CM Sinv) PlaneElement(int i, int j, Fr c, Fr s)
    {
        if (!(c * c + (Fr)(Eta[i] * Eta[j]) * s * s - Fr.One).IsZero) throw new ArgumentException("not a unit plane element");
        var gg = GammaProduct2(i, j);
        var id = CM.Id(gg.N);
        return (id.Scale(c).Add(gg.Scale(s)), id.Scale(c).Sub(gg.Scale(s)));
    }

    /// <summary>The vector-representation element g with S gamma_i S^-1 = sum_j g_ji gamma_j; null if S is not in the Clifford group.</summary>
    public Fr[,]? VectorImage(CM s, CM sinv)
    {
        int d = Gam[0].N;
        var g = Mx.Zero(N);
        for (int i = 0; i < N; i++)
        {
            var conj = s.Mul(Gam[i]).Mul(sinv);
            var rest = conj;
            for (int j = 0; j < N; j++)
            {
                var (re, im) = Gam[j].Mul(conj).Tr();
                if (!im.IsZero) return null;
                var coeff = re * (Fr)Eta[j] / (Fr)d;
                g[j, i] = coeff;
                rest = rest.Sub(Gam[j].Scale(coeff));
            }
            if (!rest.IsZero()) return null;
        }
        return g;
    }
}
