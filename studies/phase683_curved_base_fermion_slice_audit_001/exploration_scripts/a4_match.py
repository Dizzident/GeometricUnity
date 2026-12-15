# x684: connection problem of the 3x3 reduced slice system, lowest sphere harmonic, Clifford sign cs = -1 (real form).
#   Phi = e^{tau} A,  Phi' = N1(tau) Phi,
#   N1 = [[a1, r3, 0], [-r3, -a9, 2 lam_B z], [0, -2 lam_B z, a9]],  z = sqrt(u) = e^{-tau/2},
#   a1 = eps (99 - 132 u) = 2 eps mu_H,  a9 = eps (105 - 120 u) = 2 eps mu_9,  r3 = sqrt(3), lam_B = 1 (lowest harmonic: |B| = 2).
# FLOAT (scipy, rtol 1e-11).  "decaying" = square-integrable in tau with the weight e^{2 tau} of the total space.
import numpy as np, sys
from scipy.integrate import solve_ivp
r3 = np.sqrt(3.0)
def N1(tau, eps, lamB=1.0, link=(99., 132., 105., 120.)):
    u = np.exp(-tau); z = np.exp(-tau/2)
    a1 = eps*(link[0] - link[1]*u); a9 = eps*(link[2] - link[3]*u)
    return np.array([[a1, r3, 0], [-r3, -a9, 2*lamB*z], [0, -2*lamB*z, a9]])
def ends(eps, lamB=1.0):
    """tau_minus, tau_plus"""
    umax = max(45.0/(120*abs(eps)), 50.0)
    return -np.log(umax), 46.0
def subspace(M, sign):
    w, V = np.linalg.eig(M)
    idx = [i for i in range(3) if sign*w[i].real > 0]
    if not idx: return np.zeros((3, 0))
    Q = V[:, idx]
    Q = np.linalg.svd(np.hstack([Q.real, Q.imag]))[0][:, :len(idx)]   # real orthonormal basis of the invariant subspace
    return Q
def propagate(eps, t0, t1, Y0, lamB=1.0, dense=False):
    f = lambda t, y: (N1(t, eps, lamB) @ y.reshape(3, -1)).reshape(-1)
    sol = solve_ivp(f, (t0, t1), Y0.reshape(-1), method="DOP853", rtol=1e-11, atol=1e-200, dense_output=dense)
    return sol
def analyse(eps, lamB=1.0):
    tm, tp = ends(eps, lamB)
    Em = subspace(N1(tm, eps, lamB), +1)    # decaying towards tau -> -inf
    Mp = N1(tp, eps, lamB)
    Ep = subspace(Mp, -1)                   # decaying towards tau -> +inf
    Gp = subspace(Mp.T, +1)                 # left vectors of the growing modes at +inf
    dm, dp = Em.shape[1], Ep.shape[1]
    out = {"eps": eps, "d_minus": dm, "d_plus": dp}
    if dm == 0 or dp == 0:
        out["delta"] = None; return out
    sol = propagate(eps, tm, tp, Em, lamB)
    Y = sol.y[:, -1].reshape(3, dm)
    # scale columns
    Yn = Y/np.linalg.norm(Y, axis=0)
    if dm + dp == 3:
        out["delta"] = np.linalg.det(np.hstack([Yn, Ep]))
        # sign-stable variant: component of the propagated vector(s) along the growing left vectors
    else:
        s = np.linalg.svd(np.hstack([Yn, Ep]), compute_uv=False)
        out["delta"] = s[-1]/s[0]
    return out
if __name__ == "__main__":
    print("eps_c = sqrt(3)/102 =", r3/102, "   certified range of the plain link: |eps| <= 8/603 =", 8/603)
    for sgn in [+1, -1]:
        print(f"sign of eps = {sgn:+d}")
        prev = None
        for e in list(np.linspace(0.002, 0.0168, 75)) + [0.0171, 0.018, 0.02, 0.03, 0.05, 0.1, 0.3, 1.0]:
            o = analyse(sgn*e)
            d = o["delta"]
            flag = ""
            if prev is not None and d is not None and o["d_minus"] + o["d_plus"] == 3 and prev[1] == (o["d_minus"], o["d_plus"]) and prev[0]*d < 0:
                flag = "  <-- sign change"
            print(f"  eps={sgn*e:+.5f}  dims (-inf,+inf)=({o['d_minus']},{o['d_plus']})  delta={d:+.6e}{flag}")
            prev = (d, (o["d_minus"], o["d_plus"])) if d is not None else None
