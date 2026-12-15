#!/usr/bin/env python3
"""VERIFIER 682 t1: table-free trilinear tensor of the cubic on the 216 invariants (basis inv_1_2 'vecs'), float64 matrix representation.
H3_part[m][i,j] = D^2 c3_part(b_m)[b_i,b_j] (three placements), part = E3A / Top^.  Also linear data P, PD0, PDO, Pc0, PcO (recomputed).
INHERITED: geo.Geom, mrep.Rep, hess.Ctx.O_of_W (chk/680), formulas copied from chk/681 a1_routeA.py. usage: t1_tensor.py lo hi"""
import sys, time, pickle
sys.dont_write_bytecode = True
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/chk/680')
import numpy as np
import geo, hess, mrep
HERE = '/tmp/claude-1000/s/072839315055/scratchpad/chk/682/'
lo, hi = int(sys.argv[1]), int(sys.argv[2]); t0 = time.time()
cx = hess.Ctx('S'); R = cx.R; g = cx.g
d0 = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/inv_1_2.pkl', 'rb')); vecs = d0['vecs']; assert list(d0['g']) == list(g)
n = vecs.shape[0]
bd = np.zeros((n, 14, 128, 128))
for i in range(n):
    nz = np.nonzero(vecs[i])[0]; bd[i] = R.dense(nz, vecs[i][nz].astype(float))
garr = np.array(g, float)
Bp = (bd.transpose(0, 1, 3, 2) / garr[None, :, None, None]).reshape(n, -1) / (-128.0)
def pairv(X): return Bp @ X.reshape(-1)
if lo == 0:
    Gm = geo.Geom('S')
    def spin(A):
        S = np.zeros((128, 128))
        for d_ in range(14):
            for c_ in range(14):
                if A[d_][c_] != 0: S += 0.25 * float(A[d_][c_]) * (R.G[d_] @ R.Gup[c_])
        return S
    F = np.zeros((14, 14, 128, 128))
    for a in range(14):
        for b in range(a + 1, 14):
            Fab = spin(Gm.Rmat(a, b)); F[a, b] = Fab; F[b, a] = -Fab
    X0, XO = cx.O_of_W(F.copy()); c0 = 0.5 * X0; cO = 0.5 * XO
    sL = [spin(Gm.Lam[a]) for a in range(14)]
    LamF = np.array([[[float(Gm.Lam[a][c_][b]) for b in range(14)] for c_ in range(14)] for a in range(14)])
    def nabla(t):
        Wd = np.zeros((14, 14, 128, 128))
        for a in range(14):
            Wd[a] = sL[a] @ t - t @ sL[a] - np.einsum('cb,cik->bik', LamF[a], t)
        return Wd
    Pg = np.array([pairv(bd[j]) for j in range(n)]).T
    PD0 = np.zeros((n, n)); PDO = np.zeros((n, n))
    for j in range(n):
        a0, a1 = cx.O_of_W(nabla(bd[j])); PD0[:, j] = pairv(a0); PDO[:, j] = pairv(a1)
    # Clifford degree content of each invariant, from vecs directly
    cols = [np.nonzero(vecs[i])[0] for i in range(n)]
    cdeg = [sorted(set(bin(int(c) & 16383).count('1') for c in cc)) for cc in cols]
    np.savez(HERE + 'lin.npz', Pg=Pg, PD0=PD0, PDO=PDO, Pc0=pairv(c0), PcO=pairv(cO))
    pickle.dump(dict(cdeg=cdeg, meta=d0['meta']), open(HERE + 'cdeg.pkl', 'wb'))
    print('lin saved (%.0fs)' % (time.time() - t0)); sys.stdout.flush()
H0 = np.zeros((hi - lo, n, n)); HO = np.zeros((hi - lo, n, n))
for m in range(lo, hi):
    T = bd[m]; P0, PO = R.P_of_T(T)
    FX0 = np.zeros((n, n)); FXO = np.zeros((n, n)); FY0 = np.zeros((n, n)); FYO = np.zeros((n, n))
    for j in range(n):
        a0, a1 = cx.O_of_W(R.wedge_sym(T, bd[j]))
        FX0[:, j] = pairv(a0); FXO[:, j] = pairv(a1); FY0[:, j] = pairv(R.Y_of(P0, bd[j])); FYO[:, j] = pairv(R.Y_of(PO, bd[j]))
    H0[m - lo] = FX0 + FX0.T + FY0; HO[m - lo] = FXO + FXO.T + FYO
    if (m - lo) % 5 == 0: print(m, '%.0fs' % (time.time() - t0)); sys.stdout.flush()
np.savez(HERE + 'h3_%d_%d.npz' % (lo, hi), H0=H0, HO=HO)
print('done (%.0fs)' % (time.time() - t0))
