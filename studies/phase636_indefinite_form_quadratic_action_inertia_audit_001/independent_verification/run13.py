import sys, itertools
from fractions import Fraction
import numpy as np
import scipy.sparse as sp
from core import *

# ===================== controls: Yang-Mills through same routines =====================
def ym_M(eta, Bsigns):
    d = len(eta); g = len(Bsigns)
    pairs = [(a, b) for a in range(d) for b in range(a + 1, d)]
    def M(xi):
        # sigma: Lambda^1 (x) ad -> Lambda^2 (x) ad ; (xi^al)_{ab} = xi_a al_b - xi_b al_a
        S = [[0] * (d * g) for _ in range(len(pairs) * g)]
        G = []
        for p, (a, b) in enumerate(pairs):
            for c in range(g):
                S[p * g + c][b * g + c] += xi[a]
                S[p * g + c][a * g + c] -= xi[b]
                G.append(eta[a] * eta[b] * Bsigns[c])
        m = d * g
        out = [[0] * m for _ in range(m)]
        for r, row in enumerate(S):
            nz = [(k, v) for k, v in enumerate(row) if v]
            for k1, v1 in nz:
                for k2, v2 in nz:
                    out[k1][k2] += G[r] * v1 * v2
        return out
    return M

def fp_M(eta):
    # linearised gravity: quadratic form h.M(xi).h with
    # L = 1/2 d_l h_mn d^l h^mn - d_m h^mn d^l h_ln + d_m h^mn d_n h - 1/2 d_l h d^l h
    d = len(eta)
    idx = [(a, b) for a in range(d) for b in range(a, d)]
    import sympy as s
    hs = s.symbols('h0:%d' % len(idx))
    def M(xi):
        h = [[0] * d for _ in range(d)]
        for k, (a, b) in enumerate(idx):
            h[a][b] = hs[k]; h[b][a] = hs[k]
        up = lambda v, a: eta[a] * v   # diagonal metric, eta = eta^-1
        xi2 = sum(eta[a] * xi[a] ** 2 for a in range(d))
        hh = sum(eta[a] * eta[b] * h[a][b] ** 2 for a in range(d) for b in range(d))
        tr = sum(eta[a] * h[a][a] for a in range(d))
        v = [sum(eta[a] * xi[a] * h[a][b] for a in range(d)) for b in range(d)]  # xi^a h_ab
        vv = sum(eta[b] * v[b] ** 2 for b in range(d))
        xv = sum(eta[b] * xi[b] * v[b] for b in range(d))
        Q = s.expand(s.Rational(1, 2) * xi2 * hh - vv + xv * tr - s.Rational(1, 2) * xi2 * tr ** 2)
        H = s.hessian(Q, hs)
        return [[Fraction(int(H[i, j])) for j in range(len(idx))] for i in range(len(idx))]
    return M

eta13 = [1, -1, -1, -1]
tl, sl, nl, nn = [1, 0, 0, 0], [0, 1, 0, 0], [1, 1, 0, 0], [1, 0, 0, 0]
print("== CONTROLS (1,3), residue with n=e0 at xi0=e0+e1 ==")
for name, Bs in [("Maxwell u(1)", [1]), ("YM compact 3 gens (su2-like)", [1, 1, 1]), ("YM compact 4 gens", [1] * 4),
                 ("YM u(1,1)-like (2+,2-)", [1, 1, -1, -1]), ("YM sl2R-like (1+,2-)", [1, -1, -1]),
                 ("deliberately indefinite toy (1+,1-)", [1, -1])]:
    M = ym_M(eta13, Bs)
    i0, ir, K, Rm = residue_exact(M, nl, nn)
    # gauge dirs
    print(f"{name:40s} timelike {inertia_exact(M(tl))} spacelike {inertia_exact(M(sl))} null {i0} residue {ir}")
M = fp_M(eta13)
i0, ir, K, Rm = residue_exact(M, nl, nn)
print(f"{'linearised gravity (Fierz-Pauli)':40s} timelike {inertia_exact(M(tl))} spacelike {inertia_exact(M(sl))} null {i0} residue {ir}")

# ===================== (1,3) analogue u(2,2), E3A =====================
def analyse(sig, kind="E3A", adform=None, label=""):
    cl = Cliff(sig)
    n, N = cl.n, cl.N
    comps = symbol_components(cl, kind)
    g = Gdiag(cl, adform=adform)
    dim = n * N
    print(f"\n== {label} signature {sig} kind {kind}: dim {dim}, B signs (+,-) = {(int((cl.B>0).sum()), int((cl.B<0).sum()))}"
          f"{' [POSITIVE ad form substituted]' if adform is not None else ''}")
    Mf = lambda xi: dense_int(M_of(comps, g, xi))
    return cl, comps, g, Mf

def struct_checks(cl, comps, g, xis):
    n, N = cl.n, cl.N
    ok_gp = ok_gauge = ok_anti = True
    for xi in xis:
        S = sigma_of(comps, xi).toarray()
        # gauge dirs xi (x) f_J in kernel
        for J in range(N):
            v = np.zeros(n * N, dtype=np.int64)
            for b in range(n):
                v[b * N + J] = xi[b]
            if np.any(S @ v):
                ok_gauge = False
        # gauge-perpendicular: xi^j S_j = 0
        C = np.zeros((N, n * N), dtype=np.int64)
        for j in range(n):
            for K in range(N):
                C[K, j * N + K] = cl.sig[j] * xi[j]
        if np.any(C @ S):
            ok_gp = False
        GS = np.diag(g) @ S
        if np.any(GS + GS.T):
            ok_anti = False
    return ok_gauge, ok_gp, ok_anti

def gauge_vectors(cl, xi):
    n, N = cl.n, cl.N
    out = []
    for J in range(N):
        v = [Fraction(0)] * (n * N)
        for b in range(n):
            v[b * N + J] = Fraction(xi[b])
        out.append(v)
    return out

def rank_exact(rows):
    if not rows:
        return 0
    return len(rows[0]) - len(nullspace_exact(rows))

def full_report(sig, kind, xi_t, xi_s, xi0, nv, adform=None, label="", extra_n=()):
    cl, comps, g, Mf = analyse(sig, kind, adform, label)
    n, N = cl.n, cl.N
    print("   struct checks (gauge in ker sigma, xi.S=0, G-antisymmetric sigma):", struct_checks(cl, comps, g, [xi_t, xi_s, xi0, [2, 1, 0, 3][:n] if n == 4 else xi0]))
    for nm, xi in (("timelike/e0", xi_t), ("spacelike/e1", xi_s)):
        S = sigma_of(comps, xi).toarray()
        rk = np.linalg.matrix_rank(S.astype(float))
        print(f"   M({nm}) inertia {inertia_exact(Mf(xi))}  rank sigma {rk}  (ker sigma beyond gauge {n*N-rk-N})")
    i0, ir, K, Rm = residue_exact(Mf, xi0, nv)
    print(f"   M(null {xi0}) inertia {i0}; residue on ker (n={nv}): {ir}")
    # even-order roots via inertia jump
    it = inertia_exact(Mf(xi_t)); is_ = inertia_exact(Mf(xi_s))
    # which side is t>0: (xi0+t n)^2 sign
    q = lambda v: sum(s * x * x for s, x in zip(sig, v))
    side = [a + b for a, b in zip(xi0, nv)]
    plus = it if q(side) > 0 else is_
    minus = is_ if q(side) > 0 else it
    H = (plus[0] - i0[0] - ir[0], plus[1] - i0[1] - ir[1])
    Hp = (minus[0] - i0[0] - ir[1], minus[1] - i0[1] - ir[0])
    print(f"   even-order remainder H (t>0 side) {H}, H' (t<0 side) {Hp}")
    # gauge quotient test: R vanishes on gauge directions inside kernel; inertia on quotient
    gv = gauge_vectors(cl, xi0)
    nR = len(Rm)
    Rg_zero = all(all(sum(Rm[i][j] * v[j] for j in range(nR) if v[j] != 0) * 1 == 0 or
                      all(sum(Rm[i][j] * v[j] for j in range(nR)) * k[i] == 0 for i in range(1)) for i in range(0)) for v in gv for k in K[:0])
    # explicit: for all kernel vectors k and gauge g: k^T R g == 0
    bad = 0
    for v in gv:
        Rv = [sum(Rm[i][j] * v[j] for j in range(nR) if v[j] != 0) for i in range(nR)]
        for k in K:
            if sum(k[i] * Rv[i] for i in range(nR) if k[i] != 0) != 0:
                bad += 1
    print(f"   gauge dirs in ker M(null): R(kernel, gauge) nonzero pairings = {bad} (0 => gauge in radical, inertia descends to quotient unchanged)")
    # ker sigma(xi0) also in radical?
    S0 = sigma_of(comps, xi0).toarray()
    Ks = nullspace_exact([[int(x) for x in r] for r in S0])
    bad2 = 0
    for v in Ks:
        Rv = [sum(Rm[i][j] * v[j] for j in range(nR) if v[j] != 0) for i in range(nR)]
        for k in K:
            if sum(k[i] * Rv[i] for i in range(nR) if k[i] != 0) != 0:
                bad2 += 1
    print(f"   dim ker M(null) {len(K)}, dim ker sigma(null) {len(Ks)}, gauge {N}; R(kernel, ker sigma) nonzero pairings = {bad2}")
    for nv2 in extra_n:
        try:
            _, ir2, _, _ = residue_exact(Mf, xi0, nv2)
            print(f"   residue with other n={nv2} (n.xi0={sum(s*a*b for s,a,b in zip(sig,xi0,nv2))}): {ir2}")
        except AssertionError as e:
            print("   err", e)
    return cl, comps, g, Mf

if __name__ == "__main__":
    sig = [1, -1, -1, -1]
    ex = ([0, 0, 1, 0], [1, -1, 0, 0], [2, 1, 1, 0], [0, 1, 0, 0], [3, 0, 2, 1])
    cl, comps, g, Mf = full_report(sig, "E3A", tl, sl, nl, nn, label="ANALOGUE u(2,2) TRUE form", extra_n=ex)
    full_report(sig, "E3A", tl, sl, nl, nn, adform=np.ones(16, dtype=np.int64), label="ANALOGUE positive ad form (formal)")
    full_report([-1, 1, 1, 1], "E3A", tl, sl, nl, nn, label="ANALOGUE (3,1)")
    # other null covectors (orbit independence)
    for xi0, nv in (([1, 0, 1, 0], [1, 0, 0, 0]), ([5, 3, 4, 0], [1, 0, 0, 0]), ([3, 2, 2, 1], [2, 1, 0, 0]), ([1, 0, 0, -1], [0, 0, 0, 1])):
        i0, ir, K, Rm = residue_exact(Mf, xi0, nv)
        print(f"   other null xi0={xi0}, n={nv}: null inertia {i0}, residue {ir}")
    # split of residue-supporting directions: compact vs noncompact restricted (formal)
    for nm, sel in (("compact k (B=+1)", cl.B > 0), ("noncompact p (B=-1)", cl.B < 0)):
        keep = np.concatenate([sel for _ in range(4)])
        idx = np.nonzero(keep)[0]
        def Mr(xi, idx=idx):
            M = M_of(comps, g, xi).toarray()
            return [[int(M[i, j]) for j in idx] for i in idx]
        i0, ir, K, Rm = residue_exact(Mr, nl, nn)
        print(f"   restricted to {nm}: M(e0) {inertia_exact(Mr(tl))}, null {i0}, residue {ir}")
