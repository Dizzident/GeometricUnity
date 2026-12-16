#!/usr/bin/env python3
"""x686 s1: EXACT Ricci blocks of Y at a point of the section, generic rational 3-jet of the section.
Y = bundle of symmetric 2-tensors over X^4, coordinates (x^c, g_pq p<=q).
G = g(dx,dx) + L [ tr(g^-1 Dg g^-1 Dg) - lam (tr g^-1 Dg)^2 ],
Dg_ab = dg_ab - (Gam^e_ca(x) g_eb + Gam^e_cb(x) g_ea) dx^c,  Gam = Levi-Civita of the section g0(x).
All arithmetic in Fractions (2-jets in the 14 coordinates).  Usage: s1_blocks.py  (runs a fixed list of cases)
"""
import sys, random, itertools
from fractions import Fraction as Fr
import numpy as np
from multiprocessing import Pool

N = 14
import os
MUT = int(os.environ.get('X686_MUT', '0'))
pairs = [(a, b) for a in range(4) for b in range(a, 4)]

def O(shape):
    a = np.empty(shape, dtype=object); a.fill(Fr(0)); return a

class J:
    """2-jet: f = c0 + c1.z + (1/2) z.c2.z ; c2 = matrix of second derivatives."""
    def __init__(s, c0, c1=None, c2=None):
        s.c0 = c0
        s.c1 = c1 if c1 is not None else O(c0.shape + (N,))
        s.c2 = c2 if c2 is not None else O(c0.shape + (N, N))
    def __add__(s, o): return J(s.c0 + o.c0, s.c1 + o.c1, s.c2 + o.c2)
    def __sub__(s, o): return J(s.c0 - o.c0, s.c1 - o.c1, s.c2 - o.c2)
    def scale(s, k): return J(s.c0 * k, s.c1 * k, s.c2 * k)

def E(spec, *ops):
    return np.einsum(spec, *ops)

def jmul(spec, A, B):
    ins, out = spec.split('->'); i1, i2 = ins.split(',')
    c0 = E(spec, A.c0, B.c0)
    c1 = E(f'{i1}X,{i2}->{out}X', A.c1, B.c0) + E(f'{i1},{i2}X->{out}X', A.c0, B.c1)
    m = E(f'{i1}X,{i2}Y->{out}XY', A.c1, B.c1)
    c2 = (E(f'{i1}XY,{i2}->{out}XY', A.c2, B.c0) + E(f'{i1},{i2}XY->{out}XY', A.c0, B.c2)
          + m + np.swapaxes(m, -1, -2))
    return J(c0, c1, c2)

def inv_exact(M):
    n = M.shape[0]
    A = [[Fr(M[i, j]) for j in range(n)] + [Fr(int(i == j)) for j in range(n)] for i in range(n)]
    for c in range(n):
        p = next(r for r in range(c, n) if A[r][c] != 0)
        A[c], A[p] = A[p], A[c]
        iv = 1 / A[c][c]; A[c] = [v * iv for v in A[c]]
        for r in range(n):
            if r != c and A[r][c] != 0:
                f = A[r][c]; A[r] = [v - f * w for v, w in zip(A[r], A[c])]
    R = O((n, n))
    for i in range(n):
        for j in range(n): R[i, j] = A[i][n + j]
    return R

def jinv(Gj):
    """inverse of a 4x4 matrix jet (series to second order)."""
    Ai = J(inv_exact(Gj.c0))
    d = J(O(Gj.c0.shape), Gj.c1, Gj.c2)
    t1 = jmul('ab,bc->ac', jmul('ab,bc->ac', Ai, d), Ai)
    t2 = jmul('ab,bc->ac', jmul('ab,bc->ac', t1, d), Ai)
    return Ai - t1 + t2

def rnd(rng, den=7, rngm=3):
    return Fr(rng.randint(-rngm, rngm), den)

def run(case):
    seed, sig, lam, L = case
    rng = random.Random(seed)
    lam = Fr(lam); L = Fr(L)
    eta = np.diag([Fr(s) for s in sig]).astype(object)
    # generic value at the point: A = P^T eta P
    while True:
        P = O((4, 4))
        for i in range(4):
            for j in range(4): P[i, j] = Fr(int(i == j)) + Fr(rng.randint(-2, 2), 5)
        A = P.T.dot(eta).dot(P)
        try:
            inv_exact(A); break
        except StopIteration:
            continue
    # section jet: g0 = A + B_c x^c + 1/2 C_cd x x + 1/6 D_cde x x x   (all symmetric in the right slots)
    B = O((4, 4, 4)); C = O((4, 4, 4, 4)); D = O((4, 4, 4, 4, 4))
    for a in range(4):
        for b in range(a, 4):
            for c in range(4):
                v = rnd(rng); B[a, b, c] = v; B[b, a, c] = v
                for d in range(c, 4):
                    v = rnd(rng)
                    for (p, q) in ((a, b), (b, a)):
                        C[p, q, c, d] = v; C[p, q, d, c] = v
                    for e in range(d, 4):
                        v = rnd(rng)
                        for (p, q) in ((a, b), (b, a)):
                            for perm in set(itertools.permutations((c, d, e))):
                                D[(p, q) + perm] = v
    # g0(x) as 2-jet (x-slots only)
    g0 = J(A.copy())
    g0.c1[:, :, :4] = B
    g0.c2[:, :, :4, :4] = C
    g0i = jinv(g0)
    # dg0[f,a,c] = d_c g0_fa as 2-jet
    dg = J(B.copy())
    dg.c1[:, :, :, :4] = C
    dg.c2[:, :, :, :4, :4] = D
    S = J(dg.c0 + np.swapaxes(dg.c0, 1, 2) - np.transpose(dg.c0, (2, 0, 1)),
          dg.c1 + np.swapaxes(dg.c1, 1, 2) - np.transpose(dg.c1, (2, 0, 1, 3)),
          dg.c2 + np.swapaxes(dg.c2, 1, 2) - np.transpose(dg.c2, (2, 0, 1, 3, 4)))
    # S[f,a,c] = d_c g_fa + d_a g_fc - d_f g_ac
    Gam = jmul('ef,fac->eac', g0i, S).scale(Fr(1, 2))      # Gam^e_{ac}
    # 4D curvature at the point
    G0 = Gam.c0; dG4 = Gam.c1[..., :4]                    # dG4[e,a,c,m] = d_m Gam^e_ac
    R4 = (E('ecam->eamc', dG4) - E('emac->eamc', dG4)
          + E('emf,fca->eamc', G0, G0) - E('ecf,fma->eamc', G0, G0))
    Ric4 = E('eaec->ac', R4)
    Ai = inv_exact(A)
    Rs4 = E('ac,ac->', Ai, Ric4)
    # fibre point jet g = A + Y
    g = J(A.copy())
    for i, (a, b) in enumerate(pairs):
        g.c1[a, b, 4 + i] = Fr(1); g.c1[b, a, 4 + i] = Fr(1)
    gi = jinv(g)
    GamU = Gam.scale(Fr(2)) if MUT == 1 else Gam      # negative control 1: not the section's connection
    th = jmul('eca,eb->abc', GamU, g)
    th = J(th.c0 + np.swapaxes(th.c0, 0, 1), th.c1 + np.swapaxes(th.c1, 0, 1), th.c2 + np.swapaxes(th.c2, 0, 1))
    Df = J(O((4, 4, N)))
    Df.c0[:, :, :4] = -th.c0; Df.c1[:, :, :4, :] = -th.c1; Df.c2[:, :, :4, :, :] = -th.c2
    for i, (a, b) in enumerate(pairs):
        Df.c0[a, b, 4 + i] += 1
        if a != b: Df.c0[b, a, 4 + i] += 1
    M = jmul('ab,bcA->acA', gi, Df)
    t1 = jmul('acA,caB->AB', M, M)
    tr = J(E('aaA->A', M.c0), E('aaAX->AX', M.c1), E('aaAXY->AXY', M.c2))
    t2 = jmul('A,B->AB', tr, tr)
    Gm = (t1 - t2.scale(lam if MUT != 2 else lam + Fr(1, 10))).scale(L)   # negative control 2: wrong trace term
    Gm.c0[:4, :4] += g.c0; Gm.c1[:4, :4] += g.c1; Gm.c2[:4, :4] += g.c2
    G0m = Gm.c0; dG = Gm.c1; ddG = Gm.c2
    assert (G0m == G0m.T).all()
    Gi = inv_exact(G0m)
    S1 = (E('DCB->DBC', dG) + dG - E('BCD->DBC', dG)) * Fr(1, 2)          # S1[D,B,C]
    Gy = E('AD,DBC->ABC', Gi, S1)
    dS = (E('DCBE->DBCE', ddG) + ddG - E('BCDE->DBCE', ddG)) * Fr(1, 2)
    dGi = -E('AP,PQE,QD->ADE', Gi, dG, Gi)
    dGy = E('ADE,DBC->ABCE', dGi, S1) + E('AD,DBCE->ABCE', Gi, dS)     # d_E Gam^A_BC
    Ric = (E('ADBA->BD', dGy) - E('AABD->BD', dGy)
           + E('AAF,FDB->BD', Gy, Gy) - E('ADF,FAB->BD', Gy, Gy))
    asym = (Ric != Ric.T).any()
    # adapted frame: H_c = d_c + theta_{pq,c} d_{g_pq},  V_i = d_{pair i}
    Fm = O((N, N))
    for c in range(4):
        Fm[c, c] = Fr(1)
        for i, (p, q) in enumerate(pairs): Fm[4 + i, c] = th.c0[p, q, c]
    for i in range(10): Fm[4 + i, 4 + i] = Fr(1)
    Gf = Fm.T.dot(G0m).dot(Fm); Rf = Fm.T.dot(Ric).dot(Fm)
    W = 1 / (4 * lam - 1)
    okG = (Gf[:4, :4] == A).all() and (Gf[:4, 4:] == 0).all()
    okH = (Rf[:4, :4] == Ric4 + A * (W / (4 * L))).all()
    okMix = (Rf[:4, 4:] == 0).all()
    # vertical: Ric_VV = -(5/(4L)) F + ((W+5)/(4L)) F.Pi , Pi = projector on the trace direction
    Pi = O((10, 10))
    for i, (p, q) in enumerate(pairs):
        for j, (r, s) in enumerate(pairs):
            Pi[i, j] = A[p, q] * Ai[r, s] * (1 if r == s else 2) / 4
    FV = Gf[4:, 4:]
    okV = (Rf[4:, 4:] == FV * (-Fr(5) / (4 * L)) + FV.dot(Pi) * ((W + 5) / (4 * L))).all()
    RY = E('AB,AB->', Gi, Ric)
    C_l = (5 * W - 45) / 4
    okR = (RY == Rs4 + C_l / L)
    # Einstein tensor norm with the natural contraction
    GE = Ric - G0m * (RY / 2)
    n2 = E('AB,AC,BD,CD->', GE, Gi, Gi, GE)
    a = W / 4 - C_l / 2; b = -Fr(5, 4) - C_l / 2
    Ric2 = E('ab,ac,bd,cd->', Ric4, Ai, Ai, Ric4)
    pred = Ric2 + Fr(5, 2) * Rs4**2 - (3 * a + 9 * b) * Rs4 / L + (5 * a * a + 9 * b * b) / L**2
    okN = (n2 == pred)
    # does the 3-jet matter / is the base generic?  report Ric4 tracefree part nonzero and d Gam nonzero
    generic = (Ric4 - A * (Rs4 / 4) != 0).any()
    return (case, dict(GframeBlockDiag=bool(okG), RicSym=not asym, HH=bool(okH), mixedZero=bool(okMix),
                       VV=bool(okV), scalar=bool(okR), normG2=bool(okN), baseNotEinstein=bool(generic),
                       R4=str(Rs4), RY=str(RY), normG2val=str(n2)))

if __name__ == '__main__':
    Eu = (1, 1, 1, 1); Lo = (1, -1, -1, -1); Lp = (-1, 1, 1, 1)
    cases = [(1, Eu, Fr(1, 2), 1), (2, Lo, Fr(1, 2), 1), (3, Eu, Fr(1, 2), Fr(-5, 3)), (4, Lp, Fr(1, 2), Fr(2, 3)),
             (5, Eu, Fr(0), 1), (6, Lo, Fr(1, 3), Fr(7, 2)), (7, Eu, Fr(2), 1), (8, Lo, Fr(3, 7), -1),
             (9, Eu, Fr(1, 2), 1), (10, Lo, Fr(1, 2), 1), (11, Lo, Fr(1, 2), Fr(3, 5)), (12, Eu, Fr(4, 15), 1),
             (13, (1, 1, -1, -1), Fr(1, 2), 1), (14, Lo, Fr(2, 7), 1), (15, Eu, Fr(1, 2), Fr(9, 4)), (16, Lo, Fr(1, 2), 1)]
    if MUT: cases = cases[:2]
    with Pool(4) as p:
        res = p.map(run, cases)
    allok = True
    for case, r in res:
        flags = {k: v for k, v in r.items() if isinstance(v, bool)}
        ok = all(flags.values()); allok &= ok
        print(f'seed={case[0]} sig={case[1]} lam={case[2]} L={case[3]}: ALL_OK={ok} {flags}')
        print(f'      R4={r["R4"]}  R_Y={r["RY"]}')
    print('ALL CASES EXACT-OK:', allok)
