#!/usr/bin/env python3
"""VERIFIER 681 route A: the phase680 verifier's float64 matrix-representation machinery (mrep/hess/geo of chk/680, read-only),
applied to the 216 invariants in the BASIS of the phase672 exploration (inv_1_2.pkl 'vecs'), so that every matrix can be compared entry
by entry with the exact tables used in route B (and by the study's lineage).
 stage 'lin'  : pairing Gram P, source P c, P D (E3A part and Top^ part separately)  -> routeA_lin.npz
 stage 'pt' kappa idx [rnum rden]: at the critical point (float Newton on the tables from the stored guess idx):
                full-space residual of G(T) (independent of the tables), second variation of the cubic on all 216 columns,
                P H compared with the tables entrywise, block inertias / kernel compression / index from route-A matrices alone.
INHERITED from the phase680 verifier: geo.Geom (frame, Levi-Civita data), mrep.Rep, hess.Ctx.O_of_W, the formulas for c, D, N (copied from e_bg.py)."""
import sys, time, pickle, json
sys.dont_write_bytecode = True
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/chk/680')
from fractions import Fraction as Fr
import numpy as np
import geo, hess, mrep
HERE = '/tmp/claude-1000/s/072839315055/scratchpad/chk/681/'
t0 = time.time()
def P(*a):
    print(' '.join(str(z) for z in a)); sys.stdout.flush()
stage = sys.argv[1]
cx = hess.Ctx('S'); R = cx.R; g = cx.g; Gm = geo.Geom('S')
d0 = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/inv_1_2.pkl', 'rb')); vecs = d0['vecs']; assert list(d0['g']) == list(g)
n = vecs.shape[0]
bd = np.zeros((n, 14, 128, 128))
for i in range(n):
    nz = np.nonzero(vecs[i])[0]; bd[i] = R.dense(nz, vecs[i][nz].astype(float))
garr = np.array(g, float)
Bp = (bd.transpose(0, 1, 3, 2) / garr[None, :, None, None]).reshape(n, -1) / (-128.0)        # <b_i, X> = Bp[i] . X.flatten
def pairv(X): return Bp @ X.reshape(-1)
P('basis fields built (%.0fs)' % (time.time() - t0))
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
if stage == 'lin':
    Pg = np.array([pairv(bd[j]) for j in range(n)]).T
    PD0 = np.zeros((n, n)); PDO = np.zeros((n, n))
    for j in range(n):
        a0, a1 = cx.O_of_W(nabla(bd[j])); PD0[:, j] = pairv(a0); PDO[:, j] = pairv(a1)
    np.savez(HERE + 'routeA_lin.npz', Pg=Pg, PD0=PD0, PDO=PDO, Pc0=pairv(c0), PcO=pairv(cO))
    P('saved routeA_lin.npz ; P symmetric dev %.2e (max %.3e) (%.0fs)' % (np.abs(Pg - Pg.T).max(), np.abs(Pg).max(), time.time() - t0))
    sys.exit(0)
import lib681
kap = float(sys.argv[2]); idx = int(sys.argv[3]); rtag = '0_1'; rT = 0.0
M = lib681.Member(rtag); dg = json.load(open(lib681.G679)); piv = dg['wIndexG']
cW, DW, QW = M.restrict(piv)
Tw, ok = lib681.newton_float(cW, DW, QW, np.array(dg['multiStartZeros'][sys.argv[2]][idx], float), kap)
T216 = np.zeros(n); T216[piv] = Tw
T = np.tensordot(T216, bd, axes=(0, 0))
c = c0 + rT * cO
def Dop(t):
    a0, a1 = cx.O_of_W(nabla(t)); return a0 + rT * a1
def Nop(T):
    a0, a1 = cx.O_of_W(R.wedge_sym(T, T)); P0, PO = R.P_of_T(T)
    return 0.5 * (a0 + rT * a1) + R.Y_of(P0, T) + rT * R.Y_of(PO, T)
Gf = c + Dop(T) + Nop(T) / 3.0 + kap * T
P('=== route A at r = 0, kappa = %g, stored guess #%d (Newton on tables converged %s)' % (kap, idx, ok))
P('FULL-SPACE residual of the field equation G(T) = c + D T + N(T)/3 + kappa T in the matrix representation: max |entry| over 14x128x128 = %.3e  (scale max|c| %.3e, max|T| %.3e, max |N(T)/3| %.3e)' % (
    np.abs(Gf).max(), np.abs(c).max(), np.abs(T).max(), np.abs(Nop(T)).max() / 3))
act = R.pair(T, c) + 0.5 * R.pair(T, Dop(T)) + R.c3(T, rT) / 3.0 + 0.5 * kap * R.pair(T, T)
P('action density (route A) %.12f ; <T,T> %.10f' % (act, R.pair(T, T)))
L = np.load(HERE + 'routeA_lin.npz'); Pg = L['Pg']; PD = L['PD0'] + rT * L['PDO']
pT = cx.prep_T(T); FX = np.zeros((n, n)); FY = np.zeros((n, n)); P0, PO = pT['P']
for j in range(n):
    Wm = R.wedge_sym(T, bd[j]); a0, a1 = cx.O_of_W(Wm)
    FX[:, j] = pairv(a0 + rT * a1); FY[:, j] = pairv(R.Y_of(P0, bd[j]) + rT * R.Y_of(PO, bd[j]))
H3 = FX + FX.T + FY
PH_A = PD + H3 / 3.0 + kap * Pg
PH_B = M.Pf @ M.Jfull(T216, kap)
sc = np.abs(PH_B).max()
P('second variation of the cubic on all 216 columns: symmetric dev %.2e (max %.3e) (%.0fs)' % (np.abs(H3 - H3.T).max(), np.abs(H3).max(), time.time() - t0))
P('ENTRYWISE comparison with the exact tables (route B): pairing Gram max |dev| %.3e (max entry %.3e) ; P D: %.3e (max %.3e) ; P c: %.3e (max %.3e) ; P H(T) = P D + (1/3) D^2 c3 + kappa P: %.3e (max %.3e)' % (
    np.abs(Pg - M.Pf).max(), np.abs(M.Pf).max(), np.abs(PD - M.Pf @ M.Df).max(), np.abs(M.Pf @ M.Df).max(), np.abs(L['Pc0'] - M.Pf @ M.cf).max(), np.abs(M.Pf @ M.cf).max(), np.abs(PH_A - PH_B).max(), sc))
K0 = (PH_A + PH_A.T) / 2; An = (PD - PD.T) / 2
P('antisymmetric part of P H equals that of P D: dev %.2e ; equals (al/2) P A_I of the tables: dev %.2e (max %.3e)' % (np.abs((PH_A - PH_A.T) / 2 - An).max(), np.abs(An - float(M.al) / 2 * M.PAf).max(), np.abs(An).max()))
# blocks from the sparsity pattern of route-A matrices alone
thr = 1e-7 * sc
adj = (np.abs(K0) > thr) | (np.abs(An) > thr)
lab = -np.ones(n, int); nc = 0
for s in range(n):
    if lab[s] >= 0: continue
    st = [s]; lab[s] = nc
    while st:
        u = st.pop()
        for v in np.nonzero(adj[u])[0]:
            if lab[v] < 0: lab[v] = nc; st.append(v)
    nc += 1
P('connected components of the pattern of (K0, antisymmetric part), threshold 1e-7 relative: sizes', sorted(int((lab == q).sum()) for q in range(nc)))
for q in sorted(range(nc), key=lambda q: (lab == q).sum()):
    ix = np.nonzero(lab == q)[0]; Kb = K0[np.ix_(ix, ix)]; Ab = An[np.ix_(ix, ix)]; Pb = Pg[np.ix_(ix, ix)]
    e = np.linalg.eigvalsh(Kb); ep = np.linalg.eigvalsh((Pb + Pb.T) / 2); u, s, vt = np.linalg.svd(Ab); rk = int((s > 1e-9 * s[0]).sum()); Z = vt[rk:].T
    ez = np.linalg.eigvalsh(Z.T @ Kb @ Z)
    import scipy.linalg as sla
    # exponents: finite generalised eigenvalues of (K0, -A): K0 v = s (-A) v  [scale of s is arbitrary here: A is the antisymmetric part of P D]
    Um, s2, V2 = np.linalg.svd(Z.T @ Kb); Wb = V2[Z.shape[1]:].T
    S = Wb.T @ Kb @ Wb; Ap = Wb.T @ Ab @ Wb; ev = np.linalg.eigvals(-np.linalg.solve(Ap, S)); z = ev ** 2
    tol = 1e-6 * np.abs(z).max()
    zr = z[np.abs(z.imag) <= tol].real
    P('  block n %d: inertia K0 (%d,%d) [pairing (%d,%d)] ; rank antisym %d ; on kernel (%d,%d) ; index (%d,%d) ; min |eig| K0 %.2e, kernel %.2e ; z (each twice): negative %d positive %d non-real %d' % (
        len(ix), (e > 0).sum(), (e < 0).sum(), (ep > 0).sum(), (ep < 0).sum(), rk, (ez > 0).sum(), (ez < 0).sum(), (e > 0).sum() - (ez > 0).sum(), (e < 0).sum() - (ez < 0).sum(), np.abs(e).min(), np.abs(ez).min(),
        (zr < 0).sum() // 2, (zr > 0).sum() // 2, (len(z) - len(zr)) // 2))
P('done (%.0fs)' % (time.time() - t0))
