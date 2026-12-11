# x670 part D: the supporting computation. Exact integer / rational arithmetic.
# Operator model C6: fermions in V = S (x) W, covariant derivative D_a = M_a in End(V), G_a acts as G_a (x) 1,
# integration by parts D_a(psibar) = -psibar M_a, F_ab = [M_a, M_b].
#   "draft setting":   M_a generic in End(S (x) W)   (the algebra acts on the SAME spinor index)
#   "internal model":  M_a = 1_S (x) m_a             (the algebra commutes with the Clifford algebra)
import sys
from fractions import Fraction as Fr
import numpy as np
from cl import gammas, lcg, mono
import grass
from grass import GE, Reg, ZERO

OUT = []


def P(*a):
    s = " ".join(str(x) for x in a)
    print(s)
    OUT.append(s)
    sys.stdout.flush()


def build(m, w):
    G, sig = gammas(m)
    n, N = 2 * m, 2 ** m
    Iw = np.eye(w, dtype=np.int64)
    Gv = [np.kron(g, Iw) for g in G]
    g3 = {}
    for j in range(n):
        for a in range(n):
            for b in range(a + 1, n):
                if j != a and j != b:
                    g3[(j, a, b)] = Gv[j] @ Gv[a] @ Gv[b]
    return G, sig, Gv, g3, n, N


def G3(g3, j, a, b):
    """antisymmetric G_jab for arbitrary order of (a,b); None if indices coincide"""
    if j == a or j == b or a == b:
        return None, 0
    if a < b:
        return g3[(j, a, b)], 1
    return g3[(j, b, a)], -1


def rand_M(n, d, rnd, mode, N=None, w=None, G=None, sparse=False):
    Ms = []
    for a in range(n):
        if mode == "internal":
            mm = np.array([[rnd(-2, 2) for _ in range(w)] for _ in range(w)], dtype=np.int64)
            Ms.append(np.kron(np.eye(N, dtype=np.int64), mm))
        elif sparse:
            A = np.zeros((d, d), dtype=np.int64)
            for _ in range(3):
                k = rnd(0, 5)
                I = sorted(set(rnd(0, n - 1) for _ in range(k)))
                A = A + rnd(-2, 2) * mono(G, I)
            A = A + np.diag(np.array([rnd(-1, 1) for _ in range(d)], dtype=np.int64))
            Ms.append(A)
        else:
            Ms.append(np.array([[rnd(-2, 2) for _ in range(d)] for _ in range(d)], dtype=np.int64))
    return Ms


def contractions(Ms, sig, g3, n):
    """L_j = sum_{a<b} G_jab F^ab, R_j = sum_{a<b} F^ab G_jab, F_ab = [M_a,M_b]; indices raised with sig."""
    d = Ms[0].shape[0]
    L, R = [], []
    for j in range(n):
        Lj = np.zeros((d, d), dtype=np.int64)
        Rj = np.zeros((d, d), dtype=np.int64)
        for a in range(n):
            for b in range(a + 1, n):
                if j in (a, b):
                    continue
                F = (Ms[a] @ Ms[b] - Ms[b] @ Ms[a]) * (sig[a] * sig[b])
                Lj += g3[(j, a, b)] @ F
                Rj += F @ g3[(j, a, b)]
        L.append(Lj)
        R.append(Rj)
    return L, R


def kin_variation(kind, Ms, Ts, Ps, sig, g3, n):
    """Kern_{jb} with S_kin = sum_{j,b} g^jj g^bb zetabar_j Kern_{jb} zeta_b.
    Returns P1_j (zetabar_j ... eta) = sum_b g^bb Kern_jb M_b and P2_b (etabar ... zeta_b) = - sum_j g^jj M_j Kern_jb,
    both with the outer index LOWER and the corresponding g factor stripped (so the variation is
    sum_j g^jj zetabar_j P1_j eta + sum_b g^bb etabar P2_b zeta_b)."""
    d = Ms[0].shape[0]
    Kern = {}
    for j in range(n):
        for b in range(n):
            if j == b:
                continue
            K = np.zeros((d, d), dtype=object)
            K[:, :] = Fr(0)
            for a in range(n):
                Gm, s = G3(g3, j, a, b)
                if Gm is None:
                    continue
                Gm = Gm.astype(object) * Fr(s * sig[a])
                if kind == "K1":            # G_jab M^a
                    K = K + Gm.dot(Ms[a].astype(object))
                elif kind == "K1p":         # M^a G_jab
                    K = K + Ms[a].astype(object).dot(Gm)
                elif kind == "K2":
                    K = K + (Gm.dot(Ms[a].astype(object)) + Ms[a].astype(object).dot(Gm)) * Fr(1, 2)
                elif kind == "K3":          # G_jab P^a + (2/3){T^a, G_jab}
                    K = K + Gm.dot(Ps[a].astype(object)) + (Gm.dot(Ts[a].astype(object)) + Ts[a].astype(object).dot(Gm)) * Fr(2, 3)
            Kern[(j, b)] = K
    P1, P2 = [], []
    for j in range(n):
        acc = np.zeros((d, d), dtype=object)
        acc[:, :] = Fr(0)
        for b in range(n):
            if b != j:
                acc = acc + Kern[(j, b)].dot(Ms[b].astype(object)) * Fr(sig[b])
        P1.append(acc)
    for b in range(n):
        acc = np.zeros((d, d), dtype=object)
        acc[:, :] = Fr(0)
        for j in range(n):
            if b != j:
                acc = acc - Ms[j].astype(object).dot(Kern[(j, b)]) * Fr(sig[j])
        P2.append(acc)
    return Kern, P1, P2


def kin_variation_int(Ms, sig, g3, n):
    """K1 only, int64 arithmetic (for N = 128): returns P1, P2 as in kin_variation."""
    d = Ms[0].shape[0]
    Kern = {}
    for j in range(n):
        for b in range(n):
            if j == b:
                continue
            K = np.zeros((d, d), dtype=np.int64)
            for a in range(n):
                Gm, s = G3(g3, j, a, b)
                if Gm is None:
                    continue
                K += (s * sig[a]) * (Gm @ Ms[a])
            Kern[(j, b)] = K
    P1, P2 = [], []
    for j in range(n):
        acc = np.zeros((d, d), dtype=np.int64)
        for b in range(n):
            if b != j:
                acc += sig[b] * (Kern[(j, b)] @ Ms[b])
        P1.append(acc)
    for b in range(n):
        acc = np.zeros((d, d), dtype=np.int64)
        for j in range(n):
            if b != j:
                acc -= sig[j] * (Ms[j] @ Kern[(j, b)])
        P2.append(acc)
    mx = max(int(np.abs(x).max()) for x in P1 + P2)
    assert mx < 2 ** 40, "int64 safety margin"
    return Kern, P1, P2


def stack(lst):
    return np.concatenate([np.array(x, dtype=object).ravel() for x in lst])


def rank_Q(vecs):
    """exact rank of a small set of long rational vectors (Gram determinant route via fraction elimination)."""
    V = [list(map(Fr, v)) for v in vecs]
    r = 0
    piv_rows = []
    for v in V:
        v = v[:]
        for (p, c) in piv_rows:
            if v[c] != 0:
                f = v[c] / p[c]
                v = [x - f * y for x, y in zip(v, p)]
        nzidx = next((i for i, x in enumerate(v) if x != 0), None)
        if nzidx is not None:
            piv_rows.append((v, nzidx))
            r += 1
    return r


def solve_combo(target, basis):
    """exact coefficients c with target = sum c_k basis_k, or None"""
    k = len(basis)
    # pick pivots greedily
    rows = [list(map(Fr, b)) for b in basis]
    t = list(map(Fr, target))
    L = len(t)
    idx = []
    red = [r[:] for r in rows]
    coefs = [[Fr(int(i == j)) for j in range(k)] for i in range(k)]
    piv = []
    for i in range(k):
        v = red[i]
        c = coefs[i]
        for (pv, pc, pi) in piv:
            if v[pi] != 0:
                f = v[pi] / pv[pi]
                v = [x - f * y for x, y in zip(v, pv)]
                c = [x - f * y for x, y in zip(c, pc)]
        pi = next((q for q, x in enumerate(v) if x != 0), None)
        if pi is None:
            continue
        piv.append((v, c, pi))
    sol = [Fr(0)] * k
    tt = t[:]
    for (pv, pc, pi) in piv:
        if tt[pi] != 0:
            f = tt[pi] / pv[pi]
            tt = [x - f * y for x, y in zip(tt, pv)]
            sol = [s + f * y for s, y in zip(sol, pc)]
    if any(x != 0 for x in tt):
        return None
    return sol


def analyse(m, w, mode, seed, sparse=False, label=""):
    G, sig, Gv, g3, n, N = build(m, w)
    d = N * w
    rnd = lcg(seed)
    Ts = rand_M(n, d, rnd, mode, N=N, w=w, G=Gv, sparse=sparse)
    if w > 1:
        Ps = [np.kron(np.eye(N, dtype=np.int64), np.array([[rnd(-2, 2) for _ in range(w)] for _ in range(w)], dtype=np.int64))
              for _ in range(n)]
    else:
        Ps = [rnd(1, 3) * np.eye(d, dtype=np.int64) for _ in range(n)]
    Ms = [Ps[a] + Ts[a] for a in range(n)]
    L, R = contractions(Ms, sig, g3, n)
    P("")
    P("[n=%d, V = S(x)W with dim W = %d, %s%s] %s" % (n, w, mode, ", sparse data" if sparse else "", label))
    big = d > 16
    if big:
        vL = np.concatenate([x.ravel() for x in L])
        vR = np.concatenate([x.ravel() for x in R])
    else:
        vL, vR = stack(L), stack(R)
    P("   L(F) == R(F):", bool(np.all(vL == vR)), "; L(F) == 0:", not vL.any(),
      "; E3C'(F) = -(L-R) vanishes identically:", bool(np.all(vL == vR)))
    for kind in ("K1", "K1p", "K2", "K3"):
        if big and kind in ("K1p", "K2", "K3"):
            continue
        if big:
            Kern, P1, P2 = kin_variation_int(Ms, sig, g3, n)
            v1 = np.concatenate([x.ravel() for x in P1])
            v2 = np.concatenate([x.ravel() for x in P2])
        else:
            Kern, P1, P2 = kin_variation(kind, Ms, Ts, Ps, sig, g3, n)
            v1, v2 = stack(P1), stack(P2)
        # channel 1: zetabar ... eta
        e1 = bool(np.all(v1 == vL))
        if big:
            P("   %s: (zetabar,eta) channel  P1 == L(F) exactly: %s" % (kind, e1))
            rem2 = v2 + vL
            P("        (etabar,zeta) channel  P2 == -L(F): %s ; remainder non-zero entries %d of %d"
              % (not rem2.any(), int(np.count_nonzero(rem2 != 0)), rem2.size))
            # independence of L and R: find a 2x2 minor
            nzidx = np.nonzero(vL != vR)[0]
            indep = False
            if len(nzidx):
                i0 = int(nzidx[0])
                for i1 in nzidx[1:200]:
                    if vL[i0] * vR[int(i1)] - vL[int(i1)] * vR[i0] != 0:
                        indep = True
                        break
            P("        L(F), R(F) linearly independent (non-zero 2x2 minor found):", indep)
            # E3A residual
            res = v1 * 2 - (vL + vR)
            P("        with an E3A-type expression lambda*(L+R): P1 - (1/2)(L+R) = (1/2)(L-R); non-zero entries of (L-R): %d"
              % int(np.count_nonzero(res != 0)))
            continue
        r_LR = rank_Q([vL, vR])
        c1 = solve_combo(v1, [vL, vR])
        c2 = solve_combo(v2, [vL, vR])
        P("   %s: rank{L,R} = %d ; (zetabar,eta) channel P1 = aL + bR with (a,b) = %s ; (etabar,zeta) channel P2 = aL + bR with (a,b) = %s"
          % (kind, r_LR, None if c1 is None else tuple(str(x) for x in c1), None if c2 is None else tuple(str(x) for x in c2)))
        if kind == "K1":
            rem = v2 + vL
            # predicted remainder: -sum_{j,a} [T^j, G_jab] M^a  (lower b, g stripped)
            pred = []
            for b in range(n):
                acc = np.zeros((d, d), dtype=object)
                acc[:, :] = Fr(0)
                for j in range(n):
                    for a in range(n):
                        Gm, s = G3(g3, j, a, b)
                        if Gm is None:
                            continue
                        Gm = Gm.astype(object) * Fr(s * sig[a] * sig[j])
                        Tj = Ts[j].astype(object)
                        acc = acc - (Tj.dot(Gm) - Gm.dot(Tj)).dot(Ms[a].astype(object))
                pred.append(acc)
            P("        K1: P1 == L(F) exactly: %s ; P2 + L(F) == -sum [T^j,G_jab] M^a : %s ; that remainder is zero: %s"
              % (e1, bool(np.all(rem == stack(pred))), not rem.any()))
            # literal-extension normalisation: k = -nE/N, EL = nE*E3A(F), c = -1 :  k P1 + (c/N) EL = (nE/N) R
            tot = -v1 + (vL + vR)
            P("        literal normalisation (kinetic -nE/N, EL = nE E3A(F), delta varpi = -(eta zetabar - zeta etabar)): "
              "(zetabar,eta) channel sum = (nE/N) * R(F): %s ; it vanishes: %s" % (bool(np.all(tot == vR)), not tot.any()))
    return


def grassmann_sign_check(m, seed):
    """n = 2m small: derive the two channels and the compensating term with an explicit Grassmann algebra."""
    G, sig, Gv, g3, n, N = build(m, 1)
    d = N
    rnd = lcg(seed)
    Ms = rand_M(n, d, rnd, "draft")
    reg = Reg()
    z = [[reg.new("z%d_%d" % (j, i), 1) for i in range(d)] for j in range(n)]
    zb = [[reg.new("zb%d_%d" % (j, i), -1) for i in range(d)] for j in range(n)]
    eta = [reg.new("eta%d" % i, 1) for i in range(d)]
    etab = [reg.new("etab%d" % i, -1) for i in range(d)]
    # fields as lists of GE
    Z = [[GE.gen(z[j][i]) for i in range(d)] for j in range(n)]
    ZB = [[GE.gen(zb[j][i]) for i in range(d)] for j in range(n)]
    E = [GE.gen(eta[i]) for i in range(d)]
    EB = [GE.gen(etab[i]) for i in range(d)]

    def matvec(M, v):
        out = []
        for i in range(d):
            acc = GE()
            for k in range(d):
                if M[i, k] != 0:
                    acc = acc + v[k].scale(Fr(M[i, k]))
            out.append(acc)
        return out

    def vecmat(v, M):
        out = []
        for k in range(d):
            acc = GE()
            for i in range(d):
                if M[i, k] != 0:
                    acc = acc + v[i].scale(Fr(M[i, k]))
            out.append(acc)
        return out

    def dot(a, b):
        acc = GE()
        for i in range(d):
            acc = acc + a[i] * b[i]
        return acc

    def Skin(ZBx, Zx):
        S = GE()
        for j in range(n):
            for b in range(n):
                for a in range(n):
                    Gm, s = G3(g3, j, a, b)
                    if Gm is None:
                        continue
                    S = S + dot(ZBx[j], matvec(Gm @ Ms[a], Zx[b])).scale(s * sig[j] * sig[a] * sig[b])
        return S
    # variation: delta zeta_b = M_b eta, delta zetabar_j = -etabar M_j
    dZ = [matvec(Ms[b], E) for b in range(n)]
    dZB = [[x.scale(-1) for x in vecmat(EB, Ms[j])] for j in range(n)]
    dS = Skin(ZB, dZ) + Skin(dZB, Z)
    L, R = contractions(Ms, sig, g3, n)
    # predicted: sum_j g^jj zetabar_j L_j eta + sum_b g^bb etabar P2_b zeta_b
    Kern, P1, P2 = kin_variation("K1", Ms, Ms, Ms, sig, g3, n)
    pred = GE()
    for j in range(n):
        pred = pred + dot(ZB[j], matvec(np.array(P1[j], dtype=object), E)).scale(sig[j])
        pred = pred + dot(EB, matvec(np.array(P2[j], dtype=object), Z[j])).scale(sig[j])
    ok = (dS == pred)
    # compensating term: -(1/N) sum_j g^jj tr( c (eta zetabar_j - zeta_j etabar) X_j ), X arbitrary matrices
    X = [np.array([[rnd(-2, 2) for _ in range(d)] for _ in range(d)], dtype=np.int64) for _ in range(n)]
    c = Fr(-1)
    comp = GE()
    for j in range(n):
        for i in range(d):
            for k in range(d):
                if X[j][k, i] != 0:
                    ent = (E[i] * ZB[j][k] - Z[j][i] * EB[k]).scale(c)
                    comp = comp + ent.scale(Fr(-sig[j] * int(X[j][k, i]), N))
    pred2 = GE()
    for j in range(n):
        pred2 = pred2 + dot(ZB[j], matvec(X[j], E)).scale(Fr(c * sig[j], N))
        pred2 = pred2 - dot(EB, matvec(X[j], Z[j])).scale(Fr(c * sig[j], N))
    ok2 = (comp == pred2)
    P("[n=%d] explicit Grassmann algebra (independent generators for every component of zeta, zetabar, eta, etabar):" % n)
    P("   delta_eta(zetabar^j G_jab M^a zeta^b) == zetabar^j P1_j eta + etabar P2_b zeta^b with P1 = L(F):", ok,
      "(P1 == L: %s)" % bool(np.all(stack(P1) == stack(L))))
    P("   -(1/N) g^jj tr(c(eta zetabar_j - zeta_j etabar) X_j) == (c/N)[zetabar^j X_j eta - etabar X_j zeta^j] for arbitrary X_j:", ok2)


def true_gradient(m, seed):
    """true Euler-Lagrange expression of the literal bosonic action on constant T, against the formula
    (2/3) nE [ E3A(T^T)_j + mid_j ] + kappa T_j,  mid_j = - sum_{a,b} T^a G_jab T^b,  and against span{L(F),R(F)}."""
    from superaction import Setup
    su = Setup(m)
    n, N = su.n, su.N
    sig = su.sig
    rnd = lcg(seed)
    T = [[[Fr(rnd(-2, 2)) for _ in range(N)] for _ in range(N)] for _ in range(n)]
    t = [Fr(0)] * n
    u = [Fr(0)] * n
    nE, kappa = Fr(3), Fr(5)
    Pi = su.Pi(T, t, with_fermions=False)
    pairs = []
    for a in range(len(su.dummy)):
        for b in range(a + 1, len(su.dummy)):
            pairs.append((su.dummy[a], su.dummy[b]))
    k = 0
    where = {}
    for J in range(n):
        for i in range(N):
            for kk in range(N):
                a, b = pairs[k]
                k += 1
                Pi[J].a[i][kk] = Pi[J].a[i][kk] + GE.gen(a) * GE.gen(b)
                where[(a, b)] = (J, i, kk)
    S = su.action(Pi, u, nE=nE, kappa=kappa)
    # dI = sum_J g^JJ (-1/N) tr(delta_J EL_J) = sum (-g^JJ/N) delta_J[i][kk] EL_J[kk][i]
    EL = [np.zeros((N, N), dtype=object) for _ in range(n)]
    for J in range(n):
        EL[J][:, :] = Fr(0)
    for key, v in S.c2.items():
        J, i, kk = where[key]
        EL[J][kk, i] = v * Fr(-N) * sig[J]
    Tm = [np.array(T[J], dtype=object) for J in range(n)]
    g3 = su.g3
    naive, mid, Lf, Rf = [], [], [], []
    for j in range(n):
        acc = np.zeros((N, N), dtype=object)
        acc[:, :] = Fr(0)
        md = acc.copy()
        Lj = acc.copy()
        Rj = acc.copy()
        for a in range(n):
            for b in range(n):
                Gm, s = G3(g3, j, a, b)
                if Gm is None:
                    continue
                Gm = Gm.astype(object) * Fr(s * sig[a] * sig[b])
                TT = Tm[a].dot(Tm[b])
                acc = acc - (Gm.dot(TT) + TT.dot(Gm))
                md = md - Tm[a].dot(Gm).dot(Tm[b])
                Lj = Lj + Gm.dot(TT)
                Rj = Rj + TT.dot(Gm)
        naive.append(acc)
        mid.append(md)
        Lf.append(Lj)
        Rf.append(Rj)
    pred = [(naive[j] + mid[j]) * (Fr(2, 3) * nE) + Tm[j] * kappa for j in range(n)]
    P("[n=%d] true gradient of the literal bosonic action at a generic constant T (dual-number differentiation, exact):" % n)
    P("   EL_true == (2/3) nE [E3A(T^T) + mid] + kappa T,  mid_j = -sum T^a G_jab T^b :", bool(np.all(stack(EL) == stack(pred))))
    P("   EL_true == nE E3A(T^T) + kappa T (the form of draft eq 9.7/9.8):",
      bool(np.all(stack(EL) == stack([naive[j] * nE + Tm[j] * kappa for j in range(n)]))))
    c = solve_combo(stack([EL[j] - Tm[j] * kappa for j in range(n)]), [stack(Lf), stack(Rf)])
    P("   (EL_true - kappa T) in span{L(F), R(F)}, F = T^T :", c is not None, "" if c is None else c)
    # on the ansatz T = x G
    x = Fr(1, 2)
    Tg = [np.array(su.G[J], dtype=object) * x for J in range(n)]
    mid_g = []
    nai_g = []
    for j in range(n):
        md = np.zeros((N, N), dtype=object)
        md[:, :] = Fr(0)
        na = md.copy()
        for a in range(n):
            for b in range(n):
                Gm, s = G3(g3, j, a, b)
                if Gm is None:
                    continue
                Gm = Gm.astype(object) * Fr(s * sig[a] * sig[b])
                md = md - Tg[a].dot(Gm).dot(Tg[b])
                TT = Tg[a].dot(Tg[b])
                na = na - (Gm.dot(TT) + TT.dot(Gm))
        mid_g.append(md)
        nai_g.append(na)
    cn = set()
    cm = set()
    for j in range(n):
        Gj = np.array(su.G[j], dtype=object)
        nzp = np.nonzero(Gj)
        i0, k0 = int(nzp[0][0]), int(nzp[1][0])
        cn.add(nai_g[j][i0, k0] / (Gj[i0, k0] * x * x))
        cm.add(mid_g[j][i0, k0] / (Gj[i0, k0] * x * x))
        assert bool(np.all(nai_g[j] == Gj * (nai_g[j][i0, k0] / Gj[i0, k0])))
        assert bool(np.all(mid_g[j] == Gj * (mid_g[j][i0, k0] / Gj[i0, k0])))
    P("   on T = x G: E3A(T^T)_j = %s x^2 G_j, mid_j = %s x^2 G_j, true gradient of the cubic term = %s x^2 G_j  [2(n-1)(n-2) = %d]"
      % ([str(v) for v in cn], [str(v) for v in cm], str(Fr(2, 3) * (list(cn)[0] + list(cm)[0])), 2 * (n - 1) * (n - 2)))


def main():
    P("x670 part D - supporting computation (exact)")
    P("L(F)_j = sum_{a<b} G_jab F^ab, R(F)_j = sum_{a<b} F^ab G_jab, E3A = -(L+R), E3C' = -(L-R).")
    P("Kinetic terms: K1 = zetabar^j G_jab D^a zeta^b ; K1p = zetabar^j D^a G_jab zeta^b ; K2 = (K1+K1p)/2 ;")
    P("               K3 = zetabar^j [G_jab d^a + (2/3){T^a,G_jab}] zeta^b (the literal super-extension's).")
    P("Variation: delta zeta = D eta, delta zetabar = D etabar. Channel 1 = terms zetabar...eta, channel 2 = terms etabar...zeta.")
    P("A compensating delta varpi = c(eta zetabar - zeta etabar) acting on a bosonic action with Euler-Lagrange expression EL")
    P("contributes (c/N)[zetabar^j EL_j eta - etabar EL_j zeta^j].")
    P("")
    grassmann_sign_check(2, 5)
    grassmann_sign_check(3, 6)
    analyse(2, 1, "draft", 11, label="generic M_a on S")
    analyse(2, 2, "draft", 12, label="generic M_a on S(x)W")
    analyse(2, 2, "internal", 13, label="M_a = 1 (x) m_a")
    analyse(3, 1, "draft", 14, label="generic M_a on S")
    analyse(3, 2, "internal", 15, label="M_a = 1 (x) m_a")
    analyse(7, 1, "draft", 16, sparse=True, label="Cl(7,7), M_a = sums of Clifford monomials + diagonal (integers)")
    analyse(7, 2, "internal", 17, label="Cl(7,7) (x) W, M_a = 1 (x) m_a")
    P("")
    true_gradient(2, 21)
    true_gradient(3, 22)
    with open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_D_support.txt", "w") as f:
        f.write("\n".join(OUT) + "\n")


if __name__ == "__main__":
    main()
