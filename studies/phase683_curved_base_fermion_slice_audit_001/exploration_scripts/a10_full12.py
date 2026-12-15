# cross-check of the 3x3 reduction: the full 12-dimensional reduced system built directly with Clifford sign -1
# (complex matrices from the 1920-dimensional operator), subspace propagation with re-orthonormalisation.  FLOAT.
import numpy as np, pickle
from scipy.integrate import solve_ivp
r = pickle.load(open("red_cs-1_eps1_rep4.pkl", "rb"))
S = r["S13"]; Si = np.linalg.inv(S); n = 12
m = {k: 2*Si@r[k] for k in ["C", "M0", "M1", "B"]}; I = np.eye(n)
def N(tau, eps):
    u = np.exp(-tau)
    return m["C"] + I + eps*(m["M0"] - u*m["M1"]) - np.sqrt(u)*m["B"]
def inv_sub(M, sign):
    w, V = np.linalg.eig(M); idx = [i for i in range(n) if sign*w[i].real > 1e-9]
    Q, _ = np.linalg.qr(V[:, idx]); return Q
def smin(eps, tp=40.0):
    umax = max(40.0/(120*eps), 4.0*(2/(120*eps))**2, 30.0); tm = -np.log(umax)
    Y = inv_sub(N(tm, eps), +1)
    d = Y.shape[1]
    ts = np.linspace(tm, tp, int((tp-tm)/0.5)+2)
    for a, b in zip(ts[:-1], ts[1:]):
        f = lambda t, y: (N(t, eps) @ y.reshape(n, d)).reshape(-1)
        sol = solve_ivp(f, (a, b), Y.reshape(-1).astype(complex), method="DOP853", rtol=1e-11, atol=1e-300)
        Y, _ = np.linalg.qr(sol.y[:, -1].reshape(n, d))
    E = inv_sub(N(tp, eps), -1)
    s = np.linalg.svd(np.hstack([Y, E]), compute_uv=False)
    return d, E.shape[1], s
zs = np.load("zeros_lowest.npy")
for e0 in zs[:3]:
    for fac in [1 - 1e-3, 1 - 1e-5, 1.0, 1 + 1e-5, 1 + 1e-3]:
        d, dp, s = smin(e0*fac)
        print(f"eps = eps_k * {fac:.5f} = {e0*fac:.10f}: d_minus={d}, d_plus={dp}; smallest singular values of [Y(tau_+), E_+]: {np.array2string(s[-5:], precision=3)}")
for e in [0.0100, 0.0125]:
    d, dp, s = smin(e); print(f"generic eps = {e}: d_minus={d}, d_plus={dp}; smallest singular values {np.array2string(s[-5:], precision=3)}")
