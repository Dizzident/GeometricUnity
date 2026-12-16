"""[float discovery] Non-minimal tempered series for the plain Dirac spinor, n=4, zero base momentum.
Ansatz on the quotient group B/N' :  F = (unitary A-character) * y1^{ds1} e^{i q x1 - q y1} [* y2^{ds2} e^{i q' x2 - q' y2}] * psi0,
x1 = n_21, y1 = a_2/a_1 (hyperbolic-plane factor 1), x2 = n_43, y2 = a_4/a_3 (factor 2). ds>0 <=> square-integrable in that plane.
Dirac equation on F psi0 is algebraic:  Mfull(kappa) psi0 = 0  and  W_j psi0 = 0.
"""
import numpy as np, sympy as sp, itertools, sys
from core import Model, Cl
np.set_printoptions(linewidth=200, precision=6, suppress=True)
n = 4; lval = 1.0; Hval = 0.3
m = Model(n, sp.Integer(1), sp.Rational(3, 10)); d = m.dim
# explicit gamma matrices (7 qubits)
s0 = np.eye(2); sx = np.array([[0, 1], [1, 0]], complex); sy = np.array([[0, -1j], [1j, 0]]); sz = np.diag([1, -1]).astype(complex)
def kron(*a):
    o = np.eye(1)
    for x in a: o = np.kron(o, x)
    return o
gl = []
for j in range(d // 2):
    for p in (sx, sy):
        gl.append(kron(*([sz] * j + [p] + [s0] * (d // 2 - j - 1))))
glow = [gl[a] * (1j if m.eta[a] < 0 else 1) for a in range(d)]     # g_a, g_a^2 = eta_a
gup = [glow[a] * m.eta[a] for a in range(d)]
Gam = np.array([[[float(m.Gam[k][a][b]) for b in range(d)] for a in range(d)] for k in range(d)])
div = np.array([float(x) for x in m.div])
Sterm = np.zeros((128, 128), complex)
for a in range(d):
    for b in range(d):
        for c in range(d):
            if Gam[b][a][c] != 0: Sterm += Gam[b][a][c] / 4 * gup[a] @ gup[b] @ gup[c]
t = m.idx[('T',)]
V = [m.idx[('V', r)] for r in range(n - 1)]
vs = np.array([[float(x) for x in v] for v in m.vs])
def gam_dir(dvec):   # Clifford image of unit traceless diagonal direction
    u = np.array(dvec, float); u = u / np.linalg.norm(u)
    return sum((vs[r] @ u) * gup[V[r]] for r in range(n - 1)), u
def Ham(kV):  # kappa_V = kV (complex 3-vector incl. -div/2); omega psi = Ham psi
    rest = Sterm + gup[t] * (-div[t] / 2) + sum(kV[r] * gup[V[r]] for r in range(n - 1))
    return -1j * gup[t] @ rest
def Wmat(i, j, eps):  # plane (i>j): x = n_ij, y = a_i/a_j
    dv = np.zeros(n); dv[j] = 1; dv[i] = -1      # e_jj - e_ii direction gets +eps q y
    gu, u = gam_dir(dv)
    return (1j * gup[m.idx[('N', i, j)]] + eps * gu) / (np.sqrt(2) * lval), u
def null(M, tol=1e-9):
    U, S, Vh = np.linalg.svd(M); r = (S > tol).sum(); return Vh[r:].conj().T
kunit = -div[V] / 2
# sanity: minimal series
k0 = np.array([0.37, -0.52, 0.81])
ev = np.linalg.eigvals(Ham(1j * k0 + kunit))
print("minimal series check: omega^2 - |k|^2 =", np.unique(np.round(ev.real**2 - k0 @ k0, 8)), " max|imag|", abs(ev.imag).max())
def scan(planes, eps, dsgrid, kperp_coeffs=(0.0,)):
    Ws, us = [], []
    for (i, j), e in zip(planes, eps):
        Wm, u = Wmat(i, j, e); Ws.append(Wm); us.append(u)
    K = null(np.vstack(Ws))
    # a real unit direction orthogonal to all plane directions (and traceless) for nu_P
    Uproj = np.array([vs @ u for u in us])
    perp = null(Uproj.astype(complex)).real
    found = []
    for ds in dsgrid:
        for kp in kperp_coeffs:
            kV = kunit.astype(complex)
            for u_, s_ in zip(Uproj, ds): kV = kV - s_ * u_ / (np.sqrt(2) * lval)   # y^{ds}: kappa(V_r) shift
            kre = perp[:, 0] * kp if perp.shape[1] else np.zeros(3)
            kV = kV + 1j * kre
            w2 = kre @ kre + 5 / (16 * lval**2) - sum(s_**2 for s_ in ds) / (2 * lval**2)
            for sgn in (1, -1):
                om = sgn * np.sqrt(complex(w2))
                Mx = (Ham(kV) - om * np.eye(128)) @ K
                S = np.linalg.svd(Mx, compute_uv=False)
                nz = (S < 1e-8).sum()
                if nz: found.append((tuple(ds), kp, om, nz))
    return K.shape[1], found
half = [i / 8 for i in range(0, 17)]
print("\n(2,1,1)-type: one hyperbolic plane (rows 2,1)")
for eps in ((1,), (-1,)):
    dimK, f = scan([(1, 0)], eps, [(s,) for s in half], kperp_coeffs=(0.0, 0.7))
    print(" eps", eps, "dim ker W", dimK)
    for x in f: print("   ds=%s kperp=%.2f omega=%s  #solutions=%d  m^2 L=%s" % (x[0], x[1], np.round(x[2], 6), x[3], np.round(x[2]**2 - x[1]**2, 6)))
print("\n(2,2)-type: two hyperbolic planes (rows 2,1) and (4,3)")
grid2 = [(a, b) for a in half[:9] for b in half[:9]]
for eps in ((1, 1), (1, -1)):
    dimK, f = scan([(1, 0), (3, 2)], eps, grid2, kperp_coeffs=(0.0, 0.7))
    print(" eps", eps, "dim ker W", dimK)
    for x in f: print("   ds=%s kperp=%.2f omega=%s  #solutions=%d  m^2 L=%s" % (x[0], x[1], np.round(x[2], 6), x[3], np.round(x[2]**2 - x[1]**2, 6)))
