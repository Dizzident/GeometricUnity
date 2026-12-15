"""VERIFIER t_phi: is the member -r equivalent to the member r?  Candidate: Phi = (b/a)^charge, a = (1+r)/2, b = (1-r)/2,
charge = +-1 on odd Clifford elements X with Om^ X = +-X, 0 on even elements.  Tests on RANDOM (non-invariant) fields, float64:
 (1) Phi is an isometry of the pairing; (2) sigma_{-r}(p) Phi = Phi sigma_r(p) for random covectors p (hence for O d_B: Phi commutes
 with rho(Lambda) since Om is invariant); (3) source: c_{-r} = Phi c_r; (4) cubic: c3_{-r}(Phi T) = c3_r(T);
 (5) hence the full action I_{-r}(Phi T) = I_r(T) and Phi maps critical points and fluctuation operators of r to those of -r."""
import sys, numpy as np
import hess, geo
side = sys.argv[1]; cx = hess.Ctx(side); R = cx.R; g = cx.g; Om = R.Omh
rng = np.random.default_rng(11)
def parts(X):
    ev = 0.5 * (X + Om @ X @ Om); od = X - ev
    return ev, 0.5 * (od + Om @ od), 0.5 * (od - Om @ od)       # charge 0, +1, -1
def Phi(t, r):
    a = (1 + r) / 2; b = (1 - r) / 2
    out = np.zeros_like(t)
    for j in range(14):
        e, p, m = parts(t[j]); out[j] = e + (b / a) * p + (a / b) * m
    return out
def sigma(p, t, r):
    Wm = np.einsum('a,bik->abik', p, t); X0, XO = cx.O_of_W(Wm); return X0 + r * XO
def c3(T, r): return R.c3(T, r)
for r in (2.0, 0.5, -0.3):
    T = rng.standard_normal((14, 128, 128)); s = rng.standard_normal((14, 128, 128)); p = rng.standard_normal(14)
    e1 = abs(R.pair(Phi(s, r), Phi(T, r)) - R.pair(s, T)) / abs(R.pair(s, T))
    lhs = sigma(p, Phi(T, r), -r); rhs = Phi(sigma(p, T, r), r)
    e2 = np.abs(lhs - rhs).max() / np.abs(rhs).max()
    e4 = abs(c3(Phi(T, r), -r) - c3(T, r)) / abs(c3(T, r))
    # source: c_r = (1 + r Om^) c0 with c0_j = coefficient * G_j
    c0 = np.array([(-5.25 if (j < 4 or j == 13) else -3.75) * R.G[j] for j in range(14)])
    cr = np.array([c0[j] + r * Om @ c0[j] for j in range(14)]); cm = np.array([c0[j] - r * Om @ c0[j] for j in range(14)])
    e3 = np.abs(Phi(cr, r) - cm).max()
    # is the naive guess (reflection-type / identity) an equivalence? c3_{-r}(T) vs c3_r(T)
    e5 = abs(c3(T, -r) - c3(T, r)) / abs(c3(T, r))
    print('r = %5.2f: isometry rel.dev %.1e ; sigma_{-r} Phi - Phi sigma_r rel.dev %.1e ; Phi c_r - c_{-r} max %.1e ; c3_{-r}(Phi T) - c3_r(T) rel.dev %.1e ; (control: c3_{-r}(T) vs c3_r(T) rel. difference %.2f: members differ as functions)' % (r, e1, e2, e3, e4, e5))
# the critical points: is x(-2) = Phi x(2) ?
import vlib
C13 = cx.C13.astype(np.float64)
try:
    b1 = np.load(vlib.W + 'bg_%s_r2_1_k400.npz' % side); b2 = np.load(vlib.W + 'bg_%s_r-2_1_k400.npz' % side)
    def fld(b):
        co = np.zeros(C13.shape[1]); co[b['stab']] = b['x']; return cx.combo_dense(C13 @ co)
    T1 = fld(b1); T2 = fld(b2); rT = float(b1['rT'])
    print('critical points of r = 2 and r = -2 at kappa = 400: max |T(-2) - Phi T(2)| = %.2e ; max |T(-2) - T(2)| = %.2e ; max|T| %.2e' % (np.abs(T2 - Phi(T1, rT)).max(), np.abs(T2 - T1).max(), np.abs(T1).max()))
except Exception as ex: print('no bg files', ex)
