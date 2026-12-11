#!/usr/bin/env python3
"""x668 S15 (FLOATING POINT illustration, labelled; no verdict rests on it): fibre profile of solutions on side T that decay
at xi -> +infinity, sector (part k, b=0) which contains the Clifford-degree-1 metric-like components.
Index-1 reduction: Psi~ = Y y + Z z, Z = ker A_nu (exact basis from s5), z = -(Z^t K0 Z)^-1 Z^t (i om B + K0) Y y,
      (Y^t A Y) dy/dt = -[ Y^t (i om B + K0) Y - Y^t (i om B + K0) Z (Z^t K0 Z)^-1 Z^t (i om B + K0) Y ] y ,   t = log om.
Start at om_max in the decaying subspace (local exponents with negative real part), integrate inwards (stable direction).
Reported along the solution: the conserved flux J = Psi~^+ (i G A) Psi~ (must stay 0 for a decaying solution: total
reflection), the G-norm, and the two base-base degree-1 components (theta^3 (x) Gamma_3 : h_parallel ; sum_i theta^i (x)
Gamma_i : h_transverse-trace) in the UNITARY normalisation (Psi = om^-2 Psi~).
usage: s15_profile.py rho [nsol]"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.linalg as sla
from scipy.integrate import solve_ivp
import seclib
t0 = time.time()
rho = Fr(sys.argv[1]); nsol = int(sys.argv[2]) if len(sys.argv) > 2 else 3
x0 = math.sqrt(float(rho))
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S = seclib.Sec('T', -1, 0, 'I'); c = float(S.cval(rho)); n = S.n
st = pickle.load(open(seclib.DIR + 'struct_T_eps-1.pkl', 'rb'))[0]
P('=== x668 S15 FLOAT profile, sector %s, rho = %s, c = %.3f' % (S.name, rho, c))
G = S.G.astype(float); H = S.Hn.astype(float) / S.Hd; A = S.An.astype(float) / S.Ad; B = S.Bn.astype(float) / S.Bd; Cs = S.Csn.astype(float) / float(S.Csd)
K0 = Cs + x0 * (H - c * G)
# Euclid-orthonormalise the basis with G (positive definite on this sector): G = L L^t ; work in coordinates u = L^t Psi
L = np.linalg.cholesky(G); Li = np.linalg.inv(L)
tr = lambda M: Li @ M @ Li.T
A_, B_, K_ = tr(A), tr(B), tr(K0)
# kernel of A_: from the exact kernel (even and odd parts)
E, O = S.E, S.O
Zfull = np.zeros((n, st['Ze'].shape[1] + st['Zo'].shape[1]))
Zfull[np.ix_(E, np.arange(st['Ze'].shape[1]))] = st['Ze'].astype(float)
Zfull[np.ix_(O, st['Ze'].shape[1] + np.arange(st['Zo'].shape[1]))] = st['Zo'].astype(float)
Zc = L.T @ Zfull
Q, _ = np.linalg.qr(Zc); Z = Q                               # orthonormal basis of ker A_
U, sv, Vt = np.linalg.svd(A_); N = int((sv > 1e-9 * sv[0]).sum())
Y = U[:, :N]                                                 # orthonormal basis of im A_ = (ker A_)^perp
P('N = %d ; |Z^t Y| = %.1e ; |A_ Z| = %.1e ; |Z^t B_ Z| = %.1e' % (N, np.abs(Z.T @ Y).max(), np.abs(A_ @ Z).max(), np.abs(Z.T @ B_ @ Z).max()))
Ayy = Y.T @ A_ @ Y; Kyy = Y.T @ K_ @ Y; Kyz = Y.T @ K_ @ Z; Kzz = Z.T @ K_ @ Z; Byy = Y.T @ B_ @ Y; Byz = Y.T @ B_ @ Z
Kzz_inv = np.linalg.inv(Kzz); Ainv = np.linalg.inv(Ayy)
# W(om) = Kyy + i om Byy - (Kyz + i om Byz) Kzz^-1 (Kzy + i om Bzy), Kzy = Kyz^t, Bzy = -Byz^t
#       = W0 + om W1 + om^2 W2 ,  W0 = Kyy - a X a^t,  W1 = i (Byy + a X b^t - b X a^t),  W2 = - b X b^t   (a = Kyz, b = Byz, X = Kzz^-1)
aX = Kyz @ Kzz_inv; bX = Byz @ Kzz_inv
R0 = -Ainv @ (Kyy - aX @ Kyz.T)
R1 = -Ainv @ (1j * (Byy + aX @ Byz.T - bX @ Kyz.T))
R2 = -Ainv @ (-(bX @ Byz.T)).astype(complex)
def Rmat(om):
    return R0 + om * R1 + (om * om) * R2
def rhs(t, y):
    om = math.exp(t)
    return R0 @ y + om * (R1 @ y) + (om * om) * (R2 @ y)
def full(om, y):
    z = -Kzz_inv @ ((Kyz.T - 1j * om * Byz.T) @ y)
    return Y @ y + Z @ z                                     # coordinates u = L^t Psi~
iA = 1j * A_
# degree-1 base-base components: identify the invariant basis vectors
inv = pickle.load(open(seclib.DIR + 'inv_T.pkl', 'rb')); T = inv['T'].tocsc()
d = seclib.load('T', -1); ix = d['blocks'][0]['ix']
from cl import NM
lab = {}
for j in np.nonzero(S.deg == 1)[0]:
    col = T[:, ix[j]].tocoo()
    pairs = sorted(set((int(r) // NM, int(math.log2(int(r) % NM))) for r in col.row))
    lab[j] = pairs
piece = [0, 0, 0, 1, 2, 2, 3, 2, 3, 3, 2, 2, 4, 5]
j_par = [j for j, pr in lab.items() if pr == [(3, 3)]]; j_tr = [j for j, pr in lab.items() if pr == [(0, 0), (1, 1), (2, 2)]]
P('degree-1 invariants (form axis, Clifford axis): %s' % {int(j): pr for j, pr in lab.items()})
P('base-base ones: theta^3 Gamma_3 -> index %s ; sum_i theta^i Gamma_i -> index %s' % (j_par, j_tr))
om_max = math.sqrt(2.2 * float(rho) * (c + 48) * (c + 56 / 3) / 4)
ev, V = sla.eig(Rmat(om_max))
dec = np.argsort(ev.real)[:N // 2]
P('om_max = %.2f : local exponents: %d with Re < 0 (range %.2f .. %.2f), %d with Re > 0 ; sqrt(2) om_max = %.2f' % (om_max, int((ev.real < 0).sum()), ev.real.min(), ev.real[ev.real < 0].max(), int((ev.real > 0).sum()), math.sqrt(2) * om_max))
xis = [om_max ** 2 * f for f in (1.0, 0.8, 0.6, 0.5, 0.45, 0.4, 0.3, 0.2, 0.1, 0.05, 0.02, 0.01, 0.003, 0.001, 0.0003)]
ts = [0.5 * math.log(x) for x in xis]
rng = np.random.default_rng(7)
Linv_T = Li.T                                                # Psi~ = L^-t u
for k in range(nsol):
    cf = rng.normal(size=N // 2) + 1j * rng.normal(size=N // 2)
    if k == 1: cf = np.zeros(N // 2, dtype=complex); cf[0] = 1.0          # the fastest-decaying single local mode
    if k == 2: cf = np.zeros(N // 2, dtype=complex); cf[-1] = 1.0         # the slowest-decaying single local mode
    y0 = V[:, dec] @ cf; y0 /= np.linalg.norm(y0)
    sol = solve_ivp(rhs, (ts[0], ts[-1]), y0, t_eval=ts, method='DOP853', rtol=1e-7, atol=1e-300)
    P('--- solution %d (%s): integration %s, %d rhs evaluations (%.0fs)' % (k, ['random decaying combination', 'single fastest-decaying local mode', 'single slowest-decaying local mode'][min(k, 2)], sol.message, sol.nfev, time.time() - t0))
    P('      xi          |u|^2 (G-norm)   flux J / |u|^2     |h_par|/|u|      |h_tr|/|u|      deg-1 share   deg-2 share')
    for i, x in enumerate(xis):
        y = sol.y[:, i]; u = full(math.sqrt(x), y)
        nrm = float(np.real(np.vdot(u, u))); J = float(np.real(np.vdot(u, iA @ u)))
        psi = Linv_T @ u
        gpsi = G @ psi
        sh = lambda dd: float(np.real(np.vdot(psi[S.deg == dd], gpsi[S.deg == dd]))) / nrm
        P('   %10.3f   %12.4e   %+10.2e      %10.3e    %10.3e    %8.4f     %8.4f' % (x, nrm, J / nrm, abs(psi[j_par[0]]) * math.sqrt(G[j_par[0], j_par[0]] / nrm), abs(psi[j_tr[0]]) * math.sqrt(G[j_tr[0], j_tr[0]] / nrm), sh(1), sh(2)))
u1 = float(rho) * (c + 48) * (c + 56 / 3) / 4
P('frozen hook-1 shell u_1 = %.1f ; om_max^2 = %.1f' % (u1, om_max ** 2))
open(seclib.DIR + 'out_s15_profile_rho%s.txt' % str(rho).replace('/', 'o'), 'w').write('\n'.join(out) + '\n')
