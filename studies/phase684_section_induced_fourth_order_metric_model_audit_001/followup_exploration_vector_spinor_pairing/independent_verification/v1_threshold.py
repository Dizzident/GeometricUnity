"""[float] V1: Kronecker structure of the pencil A s + B via T = (A s0 + B)^-1 A (rank T^k stabilises at the number of
finite exponents; the drops give the sizes of the blocks at infinity), generic and exactly at the thresholds w = 0.
Also: off-axis exponent counts at shape momentum zero for the cases quoted in the claims."""
import numpy as np, scipy.linalg as sl
def svd(M, uv=True):
    try: return np.linalg.svd(M, compute_uv=uv)
    except np.linalg.LinAlgError: return sl.svd(M, compute_uv=uv, lapack_driver='gesvd')
from fractions import Fraction as F
from rs import Sys, leg_t
from v12_pencil import analyse
S = Sys(F(1, 4)); Gh, Gf = 5.25, 3.75
def ranks(t, kV, s0=0.731 + 0.377j, kmax=6):
    B = S.M(S.kappa_min(kV), t); A = S.A()
    Tm = np.linalg.solve(A * s0 + B, A); out = []; P = np.eye(A.shape[0], dtype=complex)
    for k in range(1, kmax + 1):
        P = P @ Tm; P = P / np.linalg.norm(P); sv = svd(P, False); sv = sv / sv[0]
        r = int((sv > 1e-8).sum()); gap = sv[r - 1] / (sv[r] if r < len(sv) and sv[r] > 0 else 1e-300)
        out.append((r, f"{gap:.0e}"))
    # finite deflating subspace = range of T^kmax; form on it
    U, sv, Vh = svd(P); r = out[-1][0]; Vf = U[:, :r]
    Om = np.kron(np.eye(14), S.beta) @ A; Q = Vf.conj().T @ Om @ Vf; Q = (Q + Q.conj().T) / 2; q = np.linalg.eigvalsh(Q)
    return out, (int((q > 1e-9).sum()), int((q < -1e-9).sum()), int((abs(q) <= 1e-9).sum()))
kV = np.array([0.37, -0.52, 0.81])
cs, ts = np.sqrt(7 / 416), np.sqrt(7 / 7362)
for name, t in (("S=0", leg_t(S, 'uniform', 0)), ("uniform c=0.3", leg_t(S, 'uniform', 0.3)), ("link tau=0.05", leg_t(S, 'link', 0.05, Gh, Gf)),
                ("uniform c=c* (w=0)", leg_t(S, 'uniform', cs)), ("link tau=tau* (w=0)", leg_t(S, 'link', ts, Gh, Gf))):
    rk, sig = ranks(t, kV)
    print(f"{name:22s} rank T^k (k=1..6) with relative gap: {rk}   form on the finite subspace (+,-,0): {sig}")
print("\noff-axis exponents at SHAPE MOMENTUM ZERO and at k = (0.37,-0.52,0.81):")
for name, t in (("S=0", leg_t(S, 'uniform', 0)), ("link tau=0.02", leg_t(S, 'link', 0.02, Gh, Gf)), ("link tau=0.028", leg_t(S, 'link', 0.028, Gh, Gf)),
                ("uniform c=0.12", leg_t(S, 'uniform', 0.12)), ("link tau=0.033", leg_t(S, 'link', 0.033, Gh, Gf)), ("uniform c=0.3", leg_t(S, 'uniform', 0.3))):
    for kk in (np.zeros(3), kV, np.array([3.0, 1.0, -2.0])):
        o = analyse(S, t, kk, name, verbose=False)
        print(f"  {name:16s} k={kk}: off-axis {o['n_off']:4d}, max|Re| {o['maxre']:.3g}, max|Im| {abs(o['ev'].imag).max():.4g}, form {o['sig']}")
print("\napproach to the threshold (uniform c, k = (0.37,-0.52,0.81)): largest |exponent| and form")
for c in (0.12, 0.128, 0.1295, 0.1299, 0.131, 0.14):
    o = analyse(S, leg_t(S, 'uniform', c), kV, '', verbose=False)
    print(f"  c={c}: w={2.625 - 156 * c * c:+.5f}  max|s| {abs(o['ev']).max():.4g}  off-axis {o['n_off']}  form {o['sig']}")
