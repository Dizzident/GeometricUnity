"""[float discovery] Non-minimal tempered series for one-forms, zero base momentum, general n (n=2,3,4).
Ansatz F = (unitary A-character)(k_perp) * y^{ds} e^{i q x - q y} * v, x=n_21, y=a_2/a_1; operators act on polynomials in y:
 e_21 -> i q y ; e_11 -> kappa_11 - (theta - q y) ; e_22 -> kappa_22 + (theta - q y), theta = y d/dy.
Wave operator on F v gives c0 + c1 y (+ c2 y^2, identically 0). Need c1 = 0 and c0 = 0.
"""
import numpy as np, sympy as sp, sys
from core import Model
np.set_printoptions(linewidth=200, precision=6, suppress=True)
def null(M, tol=1e-9):
    U, S, Vh = np.linalg.svd(M); r = (S > tol).sum(); return Vh[r:].conj().T
def run(n, Hval=0.3, q=1.0):
    m = Model(n, sp.Integer(1), sp.Rational(3, 10)); d = m.dim
    Gam = np.array([[[float(m.Gam[k][a][b]) for b in range(d)] for a in range(d)] for k in range(d)])
    eta = np.array(m.eta, float); div = np.array([float(x) for x in m.div])
    G = [np.array([[-eta[c] * Gam[c][a][b] for c in range(d)] for b in range(d)]) for a in range(d)]
    Ric = np.array(m.ricci().tolist(), float); RicM = Ric * eta[None, :]
    t = m.idx[('T',)]; V = [m.idx[('V', r)] for r in range(n - 1)]
    vs = np.array([[float(x) for x in v] for v in m.vs])
    dv = np.zeros(n); dv[0] = 1; dv[1] = -1; u = dv / np.sqrt(2); uV = vs @ u       # e_11 - e_22 direction
    perp = null(uV[None, :].astype(complex)).real if n > 2 else np.zeros((1, 0))
    N21 = m.idx[('N', 1, 0)]
    # operator E_a on poly: list of (coef0 matrix-scalar, coef_y, coef_theta)
    def solve(ds, kp, hodge):
        kV = (-div[V] / 2).astype(complex) - ds * uV / np.sqrt(2)
        if perp.shape[1]: kV = kV + 1j * kp * perp[:, 0]
        c0 = np.zeros(d, complex); cy = np.zeros(d, complex); cth = np.zeros(d, complex)
        c0[t] = -div[t] / 2     # omega = 0 here; omega^2 added as eigenvalue
        for r in range(n - 1):
            c0[V[r]] = kV[r]; cy[V[r]] = q * uV[r] / np.sqrt(2); cth[V[r]] = -uV[r] / np.sqrt(2)
        cy[N21] = 1j * q / np.sqrt(2)
        I = np.eye(d)
        # apply (E_a + G_a) to poly p (dict deg->matrix acting on v)
        def app(a, p):
            out = {}
            for k, Mx in p.items():
                out[k] = out.get(k, 0) + (c0[a] + cth[a] * k) * Mx + G[a] @ Mx
                out[k + 1] = out.get(k + 1, 0) + cy[a] * Mx
            return out
        tot = {}
        for a in range(d):
            p = app(a, app(a, {0: I}))
            for k, Mx in p.items(): tot[k] = tot.get(k, 0) + eta[a] * Mx
            for c in range(d):
                g = eta[a] * eta[c] * Gam[c][a][a]
                if g != 0:
                    for k, Mx in app(c, {0: I}).items(): tot[k] = tot.get(k, 0) - g * Mx
        if hodge: tot[0] = tot[0] - RicM
        assert np.abs(tot.get(2, 0)).max() < 1e-12
        Nsp = null(tot[1]) if np.abs(tot[1]).max() > 1e-12 else I.astype(complex)
        # c0: tot[0] v + omega^2 v = 0  => omega^2 = -eig(tot[0]) restricted to vectors in Nsp
        res = []
        ev, evec = np.linalg.eig(tot[0])
        for lamv in np.unique(np.round(ev, 7)):
            Esp = null(tot[0] - lamv * I)
            # intersection of Esp and Nsp
            inter = null(np.hstack([Esp, -Nsp])) if Nsp.shape[1] else np.zeros((0, 0))
            if inter.shape[1]:
                vecs = Esp @ inter[:Esp.shape[1]]
                legs = sorted({m.labels[a][0] for a in range(d) if np.abs(vecs[a]).max() > 1e-8})
                res.append((-lamv - kp**2, inter.shape[1], legs))
        return res
    for hodge in (True, False):
        print(f"n={n} {'HODGE' if hodge else 'ROUGH'}  (H={Hval}, L=1; m^2 = omega^2 - k_perp^2)")
        for kp in ((0.0, 0.6) if n > 2 else (0.0,)):
            for ds in [i / 8 for i in range(1, 17)]:
                r = solve(ds, kp, hodge)
                for (m2, mult, legs) in r:
                    print(f"   ds={ds:5.3f} kperp={kp}: m^2={m2.real:+.6f}{'' if abs(m2.imag)<1e-9 else ' IMAG'} mult={mult} legs={legs}")
    sc = -(n * Hval / 2)**2 + n * (n * n - 1) / 48
    print("   reference minimal-series: scalar m^2 =", sc)
for n in (2, 3, 4): run(n)
