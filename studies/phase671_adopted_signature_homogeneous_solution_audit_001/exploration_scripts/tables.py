"""x672: exact structure tables of the quadratic map on the invariants.
Operator family  O(w)_j = sum_{a<b} g^a g^b ( cL M G_jab w_ab + cR w_ab M G_jab ),  M = 1 or the volume monomial e_N (un-normalised).
  Q2(T,S)_j = sum_{a != b; a,b != j} g^a g^b ( cL M G_jab T_a S_b + cR T_a S_b M G_jab )      [O(T^T) = Q2(T,T)]
  L1(A)     = O( w_ab = - C_ab^c A_c )
  ch        = O( w_ab = - C_ab^k sigma(K_k) )
  Upsilon(T) = Q2(b0+T, b0+T) + L1(b0+T) + ch + kappa T ,  b0 = coordinates of B = sigma o Lambda.
Coordinates of an invariant Y: c_k = Y_lower[j_k][K_k] / (g_{j_k} pivval_k)  (pivot rows of the invariant basis).
"""
import sys, math, pickle, time, os
from fractions import Fraction as Fr
import numpy as np
import multiprocessing as mp
import core
from core import Cl, NM, sgn, POP

_S = {}

def _init(G, vecs, meta, cL, cR, omega):
    g = G.g
    n = len(vecs)
    Dl = np.zeros((14, NM, n), dtype=np.int64)
    V = vecs.reshape(n, 14, NM)
    for b in range(14): Dl[b] = (V[:, b, :] * g[b]).T
    mask = (Dl != 0).any(axis=2)
    legs = []
    for a in range(14):
        ii, II = np.nonzero(V[:, a, :])
        legs.append((ii, II, V[ii, a, II] * g[a]))
    lc = 1
    for v in g: lc = lc * abs(v) // math.gcd(lc, abs(v))
    _S.update(G=G, g=g, n=n, Dl=Dl, mask=mask, legs=legs, Dg=lc * lc, meta=meta, cL=cL, cR=cR, omega=omega, GP=G.GP, maxD=int(np.abs(Dl).max()))

def _row(k):
    S = _S; g = S['g']; n = S['n']; GP = S['GP']; cL = S['cL']; cR = S['cR']
    piv = S['meta'][k]['pivot']; j = piv // NM; Kp = piv % NM
    q = np.zeros((n, n), dtype=np.int64); bound = np.zeros(n, dtype=np.float64)
    N = NM - 1
    for a in range(14):
        if a == j: continue
        ii, II, uu = S['legs'][a]
        if len(ii) == 0: continue
        for b in range(14):
            if b == j or b == a: continue
            # G_j G_a G_b = x e_m
            m = (1 << j) | (1 << a); x = int(sgn(1 << j, 1 << a))
            x *= int(sgn(m, 1 << b)); m |= (1 << b)
            mu = m
            if S['omega']:
                x *= int(sgn(N, m)) * int(GP[m]); mu = N ^ m
            K = Kp ^ mu
            f = x * (cL * int(sgn(mu, K)) + cR * int(sgn(K, mu))) * int(GP[mu & K])
            if f == 0: continue
            f *= S['Dg'] // (g[a] * g[b]) if (S['Dg'] % (g[a] * g[b]) == 0) else None
            J = II ^ K
            sel = S['mask'][b][J]
            if not sel.any(): continue
            Is = II[sel]; Js = J[sel]
            coef = uu[sel] * sgn(Is, Js) * GP[Is & Js] * f
            rows = S['Dl'][b][Js]
            np.add.at(q, ii[sel], coef[:, None] * rows)
            np.add.at(bound, ii[sel], np.abs(coef).astype(np.float64))
    return k, q, float(bound.max()) * S['maxD'] * 1.0

def build_Q(G, vecs, meta, cL=-1, cR=-1, omega=False, procs=4, log=print):
    n = len(vecs)
    _init(G, vecs, meta, cL, cR, omega)
    t0 = time.time()
    q = np.zeros((n, n, n), dtype=np.int64); bmax = 0.0
    with mp.get_context('fork').Pool(procs) as pool:
        for k, qk, bd in pool.imap_unordered(_row, range(n), chunksize=4):
            q[k] = qk; bmax = max(bmax, bd)
    assert bmax < 2.0 ** 62, 'int64 overflow bound violated'
    den = np.array([_S['Dg'] * G.g[meta[k]['pivot'] // NM] * meta[k]['pivval'] for k in range(n)], dtype=np.int64)
    log('Q table built: %.1fs ; a-priori bound on |accumulated integer| = %.3g < 2^62 ; nnz %d of %d' % (time.time() - t0, bmax, int(np.count_nonzero(q)), q.size))
    return q, den

def coords(G, meta, Y):
    """exact coordinates (Fractions) of an invariant one-form Y (list of 14 dict multivectors, lower)"""
    out = []
    for m in meta:
        j = m['pivot'] // NM; K = m['pivot'] % NM
        out.append(Fr(Y[j].get(K, 0)) / (G.g[j] * m['pivval']))
    return out

def from_coords(G, basis_forms, c):
    Y = [dict() for _ in range(14)]
    for ck, Bk in zip(c, basis_forms):
        if ck != 0:
            for a in range(14):
                if Bk[a]: Y[a] = Cl.add(Y[a], Bk[a], ck)
    return Y

def linear_parts(G, cl, vecs, meta, forms, cL=-1, cR=-1, omega=False, log=print, verify=12):
    """b0, ch, L1 (exact Fractions).  L1[k][i]"""
    n = len(vecs); C = G.C
    pre = cl.volume() if omega else None
    Bf = cl.Bform()
    b0 = coords(G, meta, Bf)
    assert from_coords(G, forms, b0) == Bf, 'B not in span'
    sK = [cl.sigma(G.K[k]) for k in range(6)]
    w = {}
    for a in range(14):
        for b in range(a + 1, 14):
            X = {}
            for k in range(6):
                if C[a, b, 14 + k] != 0: X = Cl.add(X, sK[k], -C[a, b, 14 + k])
            if X: w[(a, b)] = X
    Y = cl.E3(w, cL, cR, pre); ch = coords(G, meta, Y)
    assert from_coords(G, forms, ch) == Y, 'h-term not in span'
    L1 = [[Fr(0)] * n for _ in range(n)]
    for i in range(n):
        A = forms[i]; w = {}
        for a in range(14):
            for b in range(a + 1, 14):
                X = {}
                for c in range(14):
                    if C[a, b, c] != 0 and A[c]: X = Cl.add(X, A[c], -C[a, b, c])
                if X: w[(a, b)] = X
        Y = cl.E3(w, cL, cR, pre); ci = coords(G, meta, Y)
        if i < verify or i % 17 == 0: assert from_coords(G, forms, ci) == Y, 'L1 image not in span'
        for k in range(n): L1[k][i] = ci[k]
    return b0, ch, L1
