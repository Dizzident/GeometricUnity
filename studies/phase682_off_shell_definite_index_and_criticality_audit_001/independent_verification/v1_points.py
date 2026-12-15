#!/usr/bin/env python3
"""VERIFIER 682 item 1: off-shell points of the input JSON, table-free K0 (lib682v), exact rational assembly at the stored rational point,
inertia by 50-digit mpmath eigenvalues AND by exact Bareiss minors (lib681.inertia_exact, verifier-681 code), kernel of the antisymmetric part
exact (rational nullspace), compression on an mp-orthonormalised kernel basis.  usage: v1_points.py i0 i1 ..."""
import sys, time
sys.dont_write_bytecode = True
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/chk/681')
from fractions import Fraction as Fr
import numpy as np, mpmath as mp
import lib682v as L
from lib681 import inertia_exact, nullspace_exact
mp.mp.dps = 50
S = L.Sys(verbose=False); d = L.load_points(); blocks = S.named_blocks(); W = S.W
assert sorted(blocks['k,P+']) == sorted(W), 'stable subspace is not the 59-block'
def q(x): return mp.mpf(x.numerator) / x.denominator
t0 = time.time()
for pi in [int(a) for a in sys.argv[1:]]:
    p = d['offShell'][pi]; r = Fr(p['member']); kap = Fr(p['kappa']); Tw = L.fr_list(p['T'])
    assert float(kap) == p['kappaFloat'] and all(float(a) == b for a, b in zip(Tw, p['TFloat']))
    PH, PD, P, Pc = S.x_PH(Tw, kap, r)
    PG = S.x_PG(Tw, kap, r, PH, PD, P, Pc)
    n = S.n
    K0 = [[(PH[i][j] + PH[j][i]) / 2 for j in range(n)] for i in range(n)]
    An = [[(PD[i][j] - PD[j][i]) / 2 for j in range(n)] for i in range(n)]
    asym_dev = max(abs((PH[i][j] - PH[j][i]) / 2 - An[i][j]) for i in range(n) for j in range(n))
    offblock = 0
    lab = {}
    for nm, ix in blocks.items():
        for i in ix: lab[i] = nm
    offblock = max([abs(K0[i][j]) for i in range(n) for j in range(n) if lab[i] != lab[j]] + [abs(An[i][j]) for i in range(n) for j in range(n) if lab[i] != lab[j]])
    # residual: G = P^-1 (P G) ; float solve ; support
    Pf = np.array([[float(x) for x in rw] for rw in P]); PGf = np.array([float(x) for x in PG]); G = np.linalg.solve(Pf, PGf)
    notW = [i for i in range(n) if i not in W]
    print('=== point %d: member r = %s, named block %s, kappa = %.6f  (source %s) [%.0fs]' % (pi, p['member'], p['block'], float(kap), p['source'], time.time() - t0))
    print('    antisym(P H) - antisym(P D): exact max dev %s ; entries joining different blocks (K0, antisym): exact max %s ; max|G_k| on W %.5f, off W %.2e [float solve]' % (asym_dev, offblock, np.abs(G[W]).max(), np.abs(G[notW]).max()))
    for nm in ('p,P-', 'p,P+', 'k,P+', 'k,P-'):
        ix = blocks[nm]; nb = len(ix)
        Kb = [[K0[i][j] for j in ix] for i in ix]; Ab = [[An[i][j] for j in ix] for i in ix]
        Z = nullspace_exact(Ab); kz = len(Z)
        Km = mp.matrix([[q(x) for x in rw] for rw in Kb])
        eK = mp.eigsy(Km, eigvals_only=True); eK = [eK[i] for i in range(nb)]
        Zm = mp.matrix([[q(x) for x in v] for v in Z]).T            # nb x kz
        Q, R_ = mp.qr(Zm); Zo = Q[:, 0:kz]
        orth = max(abs(x) for x in (Zo.T * Zo - mp.eye(kz)))
        KZ = Zo.T * Km * Zo; KZ = (KZ + KZ.T) / 2
        eZ = mp.eigsy(KZ, eigvals_only=True); eZ = [eZ[i] for i in range(kz)]
        inK = (sum(1 for x in eK if x > 0), sum(1 for x in eK if x < 0)); inZ = (sum(1 for x in eZ if x > 0), sum(1 for x in eZ if x < 0))
        idx = (inK[0] - inZ[0], inK[1] - inZ[1])
        # exact route
        KZx = [[sum(Z[a][i] * Kb[i][j] * Z[b][j] for i in range(nb) for j in range(nb) if Z[a][i] != 0 and Z[b][j] != 0) for b in range(kz)] for a in range(kz)]
        xK = inertia_exact(Kb); xZ = inertia_exact(KZx)
        rank = nb - kz
        definite = (idx in ((rank, 0), (0, rank))) and min(abs(x) for x in eK) > 0 and min(abs(x) for x in eZ) > 0
        print('    block %-4s n %d rank(antisym) %d : inertia K0 %s (exact minors %s) ; on kernel %s (exact minors %s) ; INDEX %s %s ; min|eig K0| %s (max %s) ; min|eig kernel compression| %s (max %s) ; kernel-basis orthonormality %s' % (
            nm, nb, rank, inK, xK[:2] if xK else None, inZ, xZ[:2] if xZ else None, idx, 'DEFINITE' if definite else 'mixed',
            mp.nstr(min(abs(x) for x in eK), 6), mp.nstr(max(abs(x) for x in eK), 6), mp.nstr(min(abs(x) for x in eZ), 6), mp.nstr(max(abs(x) for x in eZ), 6), mp.nstr(orth, 3)) + ('   <== NAMED' if nm == p['block'] else ''))
        sys.stdout.flush()
