"""x675 s6: FLOAT pipeline (every number here is a labelled floating-point cross-check or a float-only statement).
Independent frame: the orthonormalised standard frame of x672/x674 (irrational normalisations), gammas of x674/lib.py.
(1) cross-check of the exact pipeline: exponent spectra of control and chiral backgrounds on all of V_F, both rays;
(2) background III: the anticommutator-type root (float Newton data) at the given kappas: exponents, turning values.
usage: s6_float.py check | III <tag> <kappa> """
import sys, math, pickle
from fractions import Fraction as Fr
import numpy as np
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x666'); sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x674')
import hom, lib
ETA = lib.ETA; G = [x.astype(float) for x in lib.G]; NS = 128; NV = 1920
FIVE = lib.FIVE
eta4, B, names, Nm, diags, Cst = hom.structure(4)
Cst = np.array(Cst, dtype=float)
g0 = [float(x) for x in hom.gram(4, names[:14], diags, Fr(1, 2), Fr(1), Fr(1), Fr(1))]
c = [1 / math.sqrt(abs(x)) for x in g0]
assert [int(np.sign(x)) for x in g0] == ETA
sc = np.array(c + [1.0] * 6)
C = Cst * sc[:, None, None] * sc[None, :, None] / sc[None, None, :]
g = np.array(ETA, dtype=float)
Lam = np.zeros((14, 14, 14))
for a in range(14):
    for b in range(14):
        for cc in range(14):
            Lam[a, cc, b] = 0.5 * C[a, b, cc] + 0.5 * (C[cc, a, b] * g[b] + C[cc, b, a] * g[a]) / g[cc]
K = np.array([[[C[k, b, cc] for b in range(14)] for cc in range(14)] for k in range(14, 20)])
F5 = [np.array([[float(x) for x in r] for r in B[a]]) * sc[a] for a in range(20)]
Gup = [ETA[a] * G[a] for a in range(14)]
GG = [[G[cc] @ Gup[d] for d in range(14)] for cc in range(14)]
def s_of(A):
    out = np.zeros((NS, NS))
    for cc in range(14):
        for d in range(14):
            if cc != d and abs(A[cc, d]) > 1e-15: out += 0.25 * A[cc, d] * GG[cc][d]
    return out
def rho(A):
    s = s_of(A); out = np.zeros((NV, NV))
    for b in range(15): out[b * NS:(b + 1) * NS, b * NS:(b + 1) * NS] = s
    I = np.eye(NS)
    for cc in range(14):
        for b in range(14):
            if abs(A[b, cc]) > 1e-15: out[cc * NS:(cc + 1) * NS, b * NS:(b + 1) * NS] -= A[b, cc] * I
    return out
G3 = {}
def build(Xs, nuZ):
    A = np.zeros((NV, NV)); n = NS
    for j in range(14):
        for b in range(14):
            if b == j: continue
            acc = np.zeros((n, n))
            for a in range(14):
                if a == j or a == b: continue
                if (j, a, b) not in G3: G3[(j, a, b)] = G[j] @ Gup[a] @ Gup[b]
                if np.any(Xs[a]): acc += G3[(j, a, b)] @ Xs[a]
            A[j * n:(j + 1) * n, b * n:(b + 1) * n] = acc
        A[j * n:(j + 1) * n, 14 * n:] = Xs[j]
        A[14 * n:, j * n:(j + 1) * n] = nuZ[j]
    return A
I128 = np.eye(NS); Z = np.zeros((NS, NS))
sig = [build([I128 if b == a else Z for b in range(14)], [ETA[a] * I128 if b == a else Z for b in range(14)]) for a in range(14)]
def kidx(i, j):
    i, j = min(i, j), max(i, j); return names[14:].index(('K', i, j))
def ops(r):
    nu = np.array([F5[a][r, r] for a in range(14)]); tr = np.array([np.trace(F5[a][:4, :4]) for a in range(14)])
    cov = lambda v: sum(v[a] * sig[a] for a in range(14) if abs(v[a]) > 1e-15)
    A_nu = cov(nu); A_I = cov(tr); Bm = sig[r]
    Cm = sum(sig[m] @ rho(Lam[m]) for m in range(14))
    CK = np.zeros((NV, NV))
    for i in range(4):
        if i == r: continue
        k = kidx(i, r); Kri = F5[14 + k][r, i]
        CK -= cov(np.array([F5[a][r, i] for a in range(14)])) @ rho(K[k]) / Kri
    return A_nu, A_I, Bm, Cm + CK
OM = lib.OM.astype(float)
def Mchiral(s, epsC, kap):
    T = [(21 if a in FIVE else 15) / (4 * kap) * ((I128 + s * OM) @ G[a]) for a in range(14)]
    return build(T, [-epsC * ETA[a] * T[a] for a in range(14)])
def Madj(T, Cm):
    Ta = [Cm.T @ t.T @ Cm for t in T]
    return build(T, [-ETA[a] * Ta[a] for a in range(14)])
fm = pickle.load(open('forms.pkl', 'rb'))
shift = {r: [f['shift'][r] for f in fm['forms'] if r in f['shift']][0] for r in (3, 0)}
def census(ev, tol=1e-6):
    z = ev ** 2
    sc_ = np.maximum(1.0, np.abs(z))
    osc = int(((np.abs(z.imag) < tol * sc_) & (z.real < -tol)).sum()); rea = int(((np.abs(z.imag) < tol * sc_) & (z.real > tol)).sum())
    zer = int((np.abs(z) <= tol).sum())
    return dict(total=len(z), oscillatory=osc, real=rea, zero=zer, complex=len(z) - osc - rea - zer)

mode = sys.argv[1]
if mode == 'check':
    import core
    geo = core.Geom(); sp = core.Spin(1)
    for r in (3, 0):
        A_nu, A_I, Bm, K0 = ops(r)
        al_nu, al_I = [float(x) for x in shift[r]]
        op = core.Ops(geo, sp, r)
        f = lambda X: X[0].astype(float) / X[1]
        eA, eI, eB, eK = f(op.A_nu), f(op.A_I), f(op.B), f(op.K0)
        for nm, Mf, Me in (('control', 0, 0), ('chiral+ kappa=1 eps_C=+1', Mchiral(1, 1, 1.0), core.Mop(sp, core.T_chiral4(sp, 1), 1) / 4.0),
                           ('chiral- kappa=3 eps_C=-1', Mchiral(-1, -1, 3.0), core.Mop(sp, core.T_chiral4(sp, -1), -1) / 12.0)):
            ev1 = np.linalg.eigvals(-np.linalg.solve(A_nu, K0 - al_nu / 2 * A_nu - al_I / 2 * A_I + Mf))
            ev2 = np.linalg.eigvals(-np.linalg.solve(eA, eK - al_nu / 2 * eA - al_I / 2 * eI + Me))
            # compare through power sums (robust for degenerate / defective spectra)
            ps = [abs((ev1 ** k).sum() - (ev2 ** k).sum()) / max(1.0, abs((ev2 ** k).sum())) for k in range(1, 9)]
            t1 = np.linalg.eigvals(-np.linalg.solve(Bm, K0 - al_nu / 2 * A_nu - al_I / 2 * A_I + Mf)); t2 = np.linalg.eigvals(-np.linalg.solve(eB, eK - al_nu / 2 * eA - al_I / 2 * eI + Me))
            ps2 = [abs((t1 ** k).sum() - (t2 ** k).sum()) / max(1.0, abs((t2 ** k).sum())) for k in range(1, 9)]
            print('[float] ray %d, %s: independent frame vs exact frame, relative difference of power sums 1..8 of the exponents: max %.2e ; of the turning values: max %.2e ; census (float frame):'
                  % (r, nm, max(ps), max(ps2)), census(ev1), flush=True)
else:
    tag = sys.argv[2]; kap = float(sys.argv[3])
    dd = np.load('e3a_root_%s.npz' % tag); T = list(dd['T'])
    Cp = lib.find_C(1).astype(float); Cmn = lib.find_C(-1).astype(float)
    t1 = [np.trace(T[a] @ G[a]) / (128 * ETA[a]) for a in range(14)]
    tt = sorted(set(round(4 * kap * x, 6) for x in t1))
    print('[float] background III, kappa = %.6f: degree-one coefficients 4 kappa t_a:' % kap, tt)
    mu = [sum(t1) - 2 * t1[a] for a in range(14)]
    print('[float] frozen leg values mu_a = sum t - 2 t_a:', sorted(set(round(x, 8) for x in mu)), ' squares:', sorted(set(round(x * x, 8) for x in mu)),
          ' ratio min/max: %.6f (33/35 = %.6f)' % (min(mu) / max(mu), 33 / 35))
    for r in (0, 3):
        A_nu, A_I, Bm, K0 = ops(r)
        al_nu, al_I = [float(x) for x in shift[r]]
        Kt = K0 - al_nu / 2 * A_nu - al_I / 2 * A_I
        ev0 = np.linalg.eigvals(-np.linalg.solve(A_nu, Kt))
        print('[float] ray %d control census of exponents on V_F:' % r, census(ev0))
        for cn, Cm in (('C+', Cp), ('C-', Cmn)):
            M = Madj(T, Cm)
            ev = np.linalg.eigvals(-np.linalg.solve(A_nu, Kt + M))
            print('[float] ray %d (%s), III %s: det-degree in s = 1920 (A_nu invertible, cond %.3g); census of exponents:' % (r, 'side T' if r == 0 else 'side S', cn, np.linalg.cond(A_nu)), census(ev))
            z = np.sort((ev ** 2).real[np.abs((ev ** 2).imag) < 1e-6])
            z0 = np.sort((ev0 ** 2).real[np.abs((ev0 ** 2).imag) < 1e-6])
            print('      real z~ range: [%.5f, %.5f] (control [%.5f, %.5f]); max |exponent shift| vs control (sorted |s~|): %.4g'
                  % (z.min(), z.max(), z0.min(), z0.max(), np.abs(np.sort(np.abs(ev)) - np.sort(np.abs(ev0))).max()))
            sgn_xi = -1.0 if r == 0 else 1.0          # ray-0 model: y^2 = -xi ; ray-3 model: y^2 = xi
            tv = np.linalg.eigvals(-np.linalg.solve(Bm, Kt + M)); xi = sgn_xi * tv ** 2
            tv0 = np.linalg.eigvals(-np.linalg.solve(Bm, Kt)); xi0 = sgn_xi * tv0 ** 2
            sel = lambda x: np.unique(np.round(x.real[(np.abs(x.imag) < 1e-6) & (np.abs(x.real) > 1e-8)], 5))
            a, b = sel(xi), sel(xi0)
            if len(a) == 0: a = np.array([np.nan])
            if len(b) == 0: b = np.array([np.nan])
            near = lambda arr, t: float('nan') if np.all(np.isnan(arr)) else round(float(arr[np.nanargmin(np.abs(arr - t))]), 5)
            print('      distinct real turning values xi (nan = none): %d (control %d); nearest to the frozen shells xi = -mu^2 = %s: %s ; control values nearest: %s'
                  % (len(a), len(b), [round(-x * x, 5) for x in sorted(set(round(v, 8) for v in mu))],
                     [near(a, -x * x) for x in sorted(set(round(v, 8) for v in mu))],
                     [near(b, -x * x) for x in sorted(set(round(v, 8) for v in mu))]))
            # exact-counterpart test: is the pencil singular at the frozen shells with s~ = 0 (smallest singular value) ?
            for x in sorted(set(round(v, 8) for v in mu)):
                yv = x if r == 0 else 1j * x          # frozen shell P.P = mu^2 <=> xi = -mu^2 (spacelike k, Clifford sign +1), s~ = 0
                sv = np.linalg.svd(yv * Bm + Kt + M, compute_uv=False)
                sv_fro = np.linalg.svd(yv * Bm + M, compute_uv=False)
                print('      at y = %s: smallest singular values of the exact pencil (s~=0): %s ; of the frozen pencil (connection dropped): %s'
                      % (yv, np.round(sv[-3:], 6), np.round(sv_fro[-3:], 9)))
