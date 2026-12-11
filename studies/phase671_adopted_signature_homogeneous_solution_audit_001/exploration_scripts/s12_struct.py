#!/usr/bin/env python3
"""x672 structure of solutions (floating point unless stated): Jacobian on the 216 invariants, pairing signature, gauge directions,
stabiliser in so(7,7), curvature F_{B+T}, action density."""
import sys, pickle, time, glob
from fractions import Fraction as Fr
import numpy as np
import core, poly, wsys, tables
from core import NM, DIM, sgn, POP
tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'
lamF = Fr(int(tag.split('_')[0]), int(tag.split('_')[1]))
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
G = core.Geom(lamF); g = G.g
d = pickle.load(open('inv_%s.pkl' % tag, 'rb')); vecs = d['vecs']; meta = d['meta']; n = len(vecs)
S = poly.Sys(tag)
try: W = wsys.WS(tag)
except Exception: W = None
# exact Gram of the pairing on the invariant basis (upper comps): <T,S> = sum_b sum_J -s(J,J) GP[J] g_b t^b_J s^b_J
JJ = np.arange(NM); dJ = -(sgn(JJ, JJ) * G.GP)
diag = np.concatenate([dJ * g[b] for b in range(14)]).astype(np.int64)
Pg = (vecs * diag[None, :]) @ vecs.T
Pf = Pg.astype(float)
ev = np.linalg.eigvalsh(Pf)
P('pairing Gram on the 216 invariants: exact integer matrix, symmetric %s; inertia (float eig) (+%d, -%d, 0:%d)' % (np.array_equal(Pg, Pg.T), (ev > 1e-9).sum(), (ev < -1e-9).sum(), (np.abs(ev) <= 1e-9).sum()))
for name, mask in (('k', S.kpart == 1), ('p', S.kpart == 0), ('odd degree', S.deg % 2 == 1)):
    e = np.linalg.eigvalsh(Pf[np.ix_(mask, mask)]); P('   restricted to %s (dim %d): (+%d, -%d)' % (name, mask.sum(), (e > 1e-9).sum(), (e < -1e-9).sum()))
# gauge parameters: the 32 leg-2 invariants theta_I (x) eps
eps_idx = [k for k in range(n) if meta[k]['leg'] == 2]
V3 = vecs.reshape(n, 14, NM)
# dense multivector product
def mv_mul(X, Y):
    ix = np.nonzero(X)[0]; iy = np.nonzero(Y)[0]
    if len(ix) == 0 or len(iy) == 0: return np.zeros(NM)
    I = np.repeat(ix, len(iy)); J = np.tile(iy, len(ix))
    val = np.repeat(X[ix], len(iy)) * np.tile(Y[iy], len(ix)) * sgn(I, J) * G.GP[I & J]
    return np.bincount(I ^ J, weights=val, minlength=NM)
def comm(X, Y): return mv_mul(X, Y) - mv_mul(Y, X)
def lower(Tc):
    """coords (216) -> dense lower components 14 x NM (float)"""
    up = np.tensordot(Tc, V3.astype(float), axes=(0, 0))
    return up * np.array(g, float)[:, None]
cl = core.Cl(G); Bf = cl.Bform()
Bl = np.zeros((14, NM))
for a in range(14):
    for J, v in Bf[a].items(): Bl[a, J] = float(v)
sK = []
for k in range(6):
    x = np.zeros(NM)
    for J, v in cl.sigma(G.K[k]).items(): x[J] = float(v)
    sK.append(x)
Cf = np.array([[[float(G.C[a, b, c]) for c in range(20)] for b in range(14)] for a in range(14)])
def curvature(A):
    F = {}
    for a in range(14):
        for b in range(a + 1, 14):
            X = comm(A[a], A[b]) - np.tensordot(Cf[a, b, :14], A, axes=(0, 0))
            for k in range(6):
                if Cf[a, b, 14 + k] != 0: X = X - Cf[a, b, 14 + k] * sK[k]
            F[(a, b)] = X
    return F
def coords_of(Yl):
    return np.array([Yl[m_['pivot'] // NM, m_['pivot'] % NM] / (g[m_['pivot'] // NM] * m_['pivval']) for m_ in meta])
# so(7,7) generators acting on V
t0 = time.time()
gens = []
for c in range(14):
    for d_ in range(c + 1, 14):
        A = [[0] * 14 for _ in range(14)]; A[c][d_] = g[d_]; A[d_][c] = -g[c]
        gens.append(core.rho_sparse(A))
P('built 91 so(7,7) generators on m (x) Cl  (%.0fs)' % (time.time() - t0))
def stabiliser(Tfull_coords):
    up = (np.tensordot(Tfull_coords, V3.astype(float), axes=(0, 0)) + Bl / np.array(g, float)[:, None]).reshape(-1)
    Mx = np.array([gm @ up for gm in gens])
    sv = np.linalg.svd(Mx @ Mx.T, compute_uv=False)
    return int((sv < 1e-12 * sv[0]).sum()), sv
def analyse(label, kap, Tc):
    P('--- %s : kappa = %g, |T|_coord = %.5f, nonzero coords %d' % (label, kap, np.linalg.norm(Tc), (np.abs(Tc) > 1e-10).sum()))
    res = np.abs(S.F(Tc, kap)).max(); P('   residual (216-system, float): %.2e' % res)
    J = S.J(Tc, kap); sv = np.linalg.svd(J, compute_uv=False)
    kd = int((sv < 1e-9 * sv[0]).sum())
    P('   Jacobian 216x216: rank %d, kernel %d ; smallest singular values %s ; largest %.3e' % (n - kd, kd, ' '.join('%.2e' % x for x in sv[-7:]), sv[0]))
    for name, mask in (('k&P+ (59)', (S.kpart == 1) & (S.Ppar == 0)), ('k&P- (63)', (S.kpart == 1) & (S.Ppar == 1)), ('p&P+ (49)', (S.kpart == 0) & (S.Ppar == 0)), ('p&P- (45)', (S.kpart == 0) & (S.Ppar == 1))):
        idx = np.nonzero(mask)[0]; oth = np.nonzero(~mask)[0]
        s2 = np.linalg.svd(J[np.ix_(idx, idx)], compute_uv=False)
        P('      block %-10s: leak to complement %.1e ; kernel %d ; smin %.2e' % (name, np.abs(J[np.ix_(oth, idx)]).max(), int((s2 < 1e-9 * sv[0]).sum()), s2[-1]))
    H = Pf @ J; Hs = (H + H.T) / 2; Ha = (H - H.T) / 2
    e = np.linalg.eigvalsh(Hs); tol = 1e-9 * np.abs(e).max()
    P('   P.J: |antisymmetric part|/|symmetric part| = %.3f ; inertia of the symmetric part (+%d, -%d, 0:%d)' % (np.linalg.norm(Ha) / np.linalg.norm(Hs), (e > tol).sum(), (e < -tol).sum(), (np.abs(e) <= tol).sum()))
    ee = np.linalg.eigvals(J); P('   eigenvalues of J: real %d, complex %d ; real negative %d, real positive %d' % ((np.abs(ee.imag) < 1e-9 * np.abs(ee).max()).sum(), (np.abs(ee.imag) >= 1e-9 * np.abs(ee).max()).sum(), ((np.abs(ee.imag) < 1e-9 * np.abs(ee).max()) & (ee.real < 0)).sum(), ((np.abs(ee.imag) < 1e-9 * np.abs(ee).max()) & (ee.real > 0)).sum()))
    # gauge directions
    Tl = lower(Tc); A = Tl + Bl
    Gd = []
    for k in eps_idx:
        eps = V3[k, 13].astype(float) * g[13]
        dl = np.array([comm(A[a], eps) for a in range(14)])
        Gd.append(coords_of(dl))
    Gd = np.array(Gd); sg = np.linalg.svd(Gd, compute_uv=False)
    rk = int((sg > 1e-9 * sg[0]).sum())
    JG = J @ Gd.T
    if kd > 0:
        u, s_, vt = np.linalg.svd(J); ker = vt[n - kd:]
        proj = np.linalg.lstsq(Gd.T, ker.T, rcond=None)
        resid = np.linalg.norm(Gd.T @ proj[0] - ker.T, axis=0)
        kin = int((resid < 1e-6).sum())
        kdeg = sorted(set(int(S.deg[i]) for v in ker for i in np.nonzero(np.abs(v) > 1e-7)[0]))
    else: kin = 0; kdeg = []
    P('   gauge directions d_A eps = [A, eps], eps in the 32 Lorentz-invariant constants: span dim %d ; of these in ker J: %d (|J.Gd| min col norm %.2e) ; kernel vectors inside the gauge span: %d of %d ; Clifford degrees in the kernel: %s' % (rk, int((np.linalg.norm(JG, axis=0) < 1e-8 * np.linalg.norm(J)).sum()), np.linalg.norm(JG, axis=0).min(), kin, kd, kdeg))
    st, svs = stabiliser(Tc)
    upT = np.tensordot(Tc, V3.astype(float), axes=(0, 0)).reshape(-1); MxT = np.array([gm @ upT for gm in gens]); svT = np.linalg.svd(MxT @ MxT.T, compute_uv=False)
    P('   stabiliser of T alone (tensorial) in so(m): dim %d' % int((svT < 1e-12 * np.linalg.norm(upT) ** 2).sum()))
    P('   stabiliser of A = B + T in so(7,7) (acting on m and Cl): dim %d (so(1,3) alone = 6) ; next singular values %s' % (st, ' '.join('%.1e' % x for x in svs[-9:])))
    F = curvature(A)
    Fm = np.array([F[k_] for k_ in sorted(F)])
    nF = np.linalg.norm(Fm); bydeg = [np.linalg.norm(Fm[:, POP == dg]) for dg in range(15)]
    svF = np.linalg.svd(Fm, compute_uv=False); rF = int((svF > 1e-9 * svF[0]).sum()) if nF > 1e-9 else 0
    FBm = np.array([v for k_, v in sorted(curvature(Bl).items())])
    P('   F_{B+T}: norm %.4e (F_B: %.4e) ; rank of span{F_ab} %d (F_B: %d) ; norm by Clifford degree: %s' % (nF, np.linalg.norm(FBm), rF, np.linalg.matrix_rank(FBm, 1e-9), ' '.join('%d:%.2e' % (dg, x) for dg, x in enumerate(bydeg) if x > 1e-9 * max(nF, 1e-30))))
    PT = Pf @ Tc
    cub = np.einsum('kil,i,l->k', S.Qf, Tc, Tc)
    dens = PT @ (S.cf + 0.5 * S.Mf @ Tc + cub / 3 + 0.5 * kap * Tc)
    P('   <T,T> = %.6f ; action density <T, E3A(F_B + dT/2 + T^T/3)> + (kappa/2)<T,T> = %.6f  (pieces: <T,E3A F_B> %.5f, (1/2)<T,E3A dT> %.5f, (1/3)<T,E3A T^T> %.5f, (kappa/2)<T,T> %.5f)' % (PT @ Tc, dens, PT @ S.cf, 0.5 * PT @ (S.Mf @ Tc), PT @ cub / 3, 0.5 * kap * (PT @ Tc)))
def newtonW(T, kap):
    for _ in range(20):
        T = T - np.linalg.solve(W.J(T, kap), W.F(T, kap))
    return T
if tag == '1_2':
    segs = pickle.load(open('segments_%s.pkl' % tag, 'rb'))
    def from_seg(segk, segn, kap):
        for (lo, hi, p) in segs:
            j = int(np.argmin([abs(k_ - segk) for k_, _ in p]))
            if abs(p[j][0] - segk) < 0.05 * (1 + abs(segk)) and abs(np.linalg.norm(p[j][1]) - segn) < 2e-3 * (1 + segn):
                j = int(np.argmin([abs(k_ - kap) for k_, _ in p])); Tw = newtonW(p[j][1].copy(), kap)
                Tc = np.zeros(n); Tc[W.piv] = Tw; return Tc
    for (lab, sk, sn, kap) in (('perturbative branch', 15, 0.2658, 100.0), ('perturbative branch', 15, 0.2658, 20.0), ('perturbative branch', 15, 0.2658, 8.0),
                               ('branch C2 (second large-kappa branch)', 100, 0.4995, 100.0), ('branch C2', 100, 0.4995, 20.0), ('branch C2', 100, 0.4995, 5.0), ('branch C2', 100, 0.4995, 2.0),
                               ('branch C1 (low kappa)', 0.3, 0.8002, 1.0), ('branch C1 (low kappa)', 0.3, 0.8002, 0.0)):
        analyse(lab, kap, from_seg(sk, sn, kap))
    dd = pickle.load(open('wmulti_1_2_1.pkl', 'rb'))
    for T, sv in dd[0.0]:
        Tc = np.zeros(n); Tc[W.piv] = newtonW(T, 0.0); analyse('kappa = 0 multi-start solution in W', 0.0, Tc)
    for fn in sorted(glob.glob('multi_1_2_full_0_*.pkl')) + sorted(glob.glob('multi_1_2_kP_0_*.pkl')):
        dd = pickle.load(open(fn, 'rb'))
        for idx, T, sv in dd['sols'][:2]:
            Tc = np.zeros(n); Tc[idx] = T
            for _ in range(5): Tc = Tc - np.linalg.lstsq(S.J(Tc, 0.0), S.F(Tc, 0.0), rcond=1e-12)[0]
            analyse('kappa = 0 multi-start solution from ' + fn, 0.0, Tc)
else:
    # Einstein point: T = x Gamma_a e^a, 312 x^2 + kappa x - 15/2 = 0
    forms = None
    T0 = [{1 << a: Fr(1)} for a in range(14)]
    c0 = np.array([float(x) for x in tables.coords(G, meta, T0)])
    for kap in (100.0, 20.0, 8.0, 0.0):
        for sgn_ in (+1, -1):
            x = (-kap + sgn_ * np.sqrt(kap ** 2 + 9360)) / 624
            analyse('EINSTEIN POINT lambda=1/5, T = x Gamma, x = %.6f (%s root)' % (x, 'small/perturbative' if sgn_ > 0 else 'other'), kap, x * c0)
open('out_s12_struct_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')
