# x684: zeros of the matching function of the real 3x3 slice system (cs = -1, lowest sphere harmonic), FLOAT.
#   Phi' = N1(tau; eps) Phi, eps > 0;  unique solution decaying as tau -> -inf (u -> inf);
#   Delta(eps) = (left vector of the growing mode at tau -> +inf) . Phi(tau_+) * exp(-lambda_g tau_+).
#   Delta(eps) = 0  <=>  a solution square-integrable at both ends exists (for |eps| < eps_c = sqrt(3)/102).
#   The adjoint of system(eps) is system(-eps), so the same eps solve the mirrored block.
import numpy as np, sys
from scipy.integrate import solve_ivp
from scipy.optimize import brentq
r3 = np.sqrt(3.0)
LINK = (99., 132., 105., 120.)
def N1(tau, eps, lamB=1.0, link=LINK, c3=r3):
    u = np.exp(-tau); z = np.exp(-tau/2)
    a1 = eps*(link[0] - link[1]*u); a9 = eps*(link[2] - link[3]*u)
    return np.array([[a1, c3, 0], [-c3, -a9, 2*lamB*z], [0, -2*lamB*z, a9]])
def delta(eps, lamB=1.0, link=LINK, c3=r3, tp=60.0, ret_sol=False, rtol=1e-12):
    umax = max(40.0/(link[3]*eps), 4.0*(2*lamB/(link[3]*eps))**2, 30.0)
    tm = -np.log(umax)
    M = N1(tm, eps, lamB, link, c3)
    w, V = np.linalg.eig(M)
    i = np.argmax(w.real); assert abs(w[i].imag) < 1e-9 and w[i].real > 0, w
    y0 = V[:, i].real; y0 = y0/y0[1]            # phi2 component = +1
    f = lambda t, y: N1(t, eps, lamB, link, c3) @ y
    sol = solve_ivp(f, (tm, tp), y0, method="DOP853", rtol=rtol, atol=1e-300, dense_output=ret_sol)
    Mp = N1(tp, eps, lamB, link, c3)
    wl, Vl = np.linalg.eig(Mp.T)
    j = np.argmax(wl.real); assert abs(wl[j].imag) < 1e-9
    l = Vl[:, j].real; l = l/l[2]              # psi3 component = +1
    d = (l @ sol.y[:, -1])*np.exp(-wl[j].real*tp)
    # remove the trivial eps-dependence of the start: the decaying solution behaves like exp(-(link3 eps) u) at large u
    d *= np.exp(min(link[3]*eps*umax, 600.0)) if False else 1.0
    return (d, sol, tm) if ret_sol else d
if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "scan"
    epsc = r3/102
    print("eps_c =", epsc, " 8/603 =", 8/603)
    grid = 1.0/np.linspace(1/0.0169, 1/0.0012, 1600)
    vals = np.array([delta(e) for e in grid])
    zs = []
    for k in range(len(grid)-1):
        if vals[k]*vals[k+1] < 0:
            zs.append(brentq(delta, grid[k+1], grid[k], xtol=1e-15, rtol=1e-13))
    zs = np.array(sorted(zs, reverse=True))
    print("zeros eps_k (largest first), 1/eps_k, differences of 1/eps_k:")
    inv = 1/zs
    for k, e in enumerate(zs):
        chk = [delta(e, rtol=1e-10), delta(e, tp=80.0)]
        print(f"  k={k+1:2d}  eps={e:.12f}  1/eps={inv[k]:.8f}  diff={(inv[k]-inv[k-1]) if k else float('nan'):.6f}  ratio eps_1/eps_k={zs[0]/e:.9f}   (resid at other tolerances {chk[0]:.1e}, {chk[1]:.1e})")
    np.save("zeros_lowest.npy", zs)
